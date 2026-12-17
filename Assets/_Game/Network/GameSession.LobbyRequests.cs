using System;
using System.Threading;
using System.Threading.Tasks;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace SoulForest.Network
{
    // Every Lobby (session) request this game makes goes through LobbyRequestAsync: one request at a time, at least
    // LobbyMinGapSeconds apart, retried with exponential backoff when the service answers "rate limited" (429).
    // Unity Lobby limits are per player and per endpoint (get: 1/s, update lobby/player: 5 per 5 s, query: 1/s);
    // a single queue with a 1.5 s gap stays under all of them. Lobby heartbeats are sent by the Multiplayer SDK.
    public partial class GameSession
    {
        const float LobbyMinGapSeconds = 1.5f;
        const int LobbyMaxRetries = 4;          // waits 2, 4, 8, 16 s before giving up
        const float LobbyFirstBackoffSeconds = 2f;

        readonly SemaphoreSlim lobbyGate = new(1, 1);
        float lastLobbyRequest = -100f;
        static float lastQueryRequest = -100f;

        bool LobbyRequestRunning => lobbyGate.CurrentCount == 0;
        float SinceLastLobbyRequest => Time.realtimeSinceStartup - lastLobbyRequest;

        Task LobbyRequestAsync(string what, Func<Task> call) =>
            LobbyRequestAsync<bool>(what, async () => { await call(); return true; });

        async Task<T> LobbyRequestAsync<T>(string what, Func<Task<T>> call)
        {
            await lobbyGate.WaitAsync();
            try
            {
                return await WithRateLimitRetry(what, () => lastLobbyRequest, t => lastLobbyRequest = t, () =>
                {
                    if (this == null || session == null) throw new OperationCanceledException(L10n.T("Lobi oturumu kapandı."));
                    return call();
                });
            }
            finally
            {
                lastLobbyRequest = Time.realtimeSinceStartup;
                lobbyGate.Release();
            }
        }

        // Spacing + retry for a request; `last`/`setLast` hold the time of the previous request of this queue.
        static async Task<T> WithRateLimitRetry<T>(string what, Func<float> last, Action<float> setLast, Func<Task<T>> call)
        {
            float backoff = LobbyFirstBackoffSeconds;
            for (int attempt = 0; ; attempt++)
            {
                float wait = last() + LobbyMinGapSeconds - Time.realtimeSinceStartup;
                if (wait > 0f) await Task.Delay(TimeSpan.FromSeconds(wait));
                setLast(Time.realtimeSinceStartup);
                try
                {
                    return await call();
                }
                catch (Exception ex) when (IsRateLimited(ex) && attempt < LobbyMaxRetries)
                {
                    float delay = backoff + UnityEngine.Random.Range(0f, 0.5f);
                    Debug.Log($"[Lobi] {what}: hız sınırı, {delay:0.0} sn sonra tekrar deneniyor ({attempt + 1}/{LobbyMaxRetries}).");
                    await Task.Delay(TimeSpan.FromSeconds(delay));
                    backoff *= 2f;
                }
            }
        }

        static Task<T> QueryRequestAsync<T>(Func<Task<T>> call) =>
            WithRateLimitRetry("Oda listesi", () => lastQueryRequest, t => lastQueryRequest = t, call);

        /// <summary>True for Lobby/Relay "too many requests" answers, however the SDK wraps them.</summary>
        public static bool IsRateLimited(Exception ex)
        {
            for (var e = ex; e != null; e = e.InnerException)
            {
                if (e is SessionException se && se.Error == SessionError.RateLimitExceeded) return true;
                if (e is RequestFailedException rf && (rf.ErrorCode == CommonErrorCodes.TooManyRequests || rf.ErrorCode % 1000 == 429)) return true;
                var msg = e.Message ?? "";
                if (msg.IndexOf("rate_limit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    msg.IndexOf("rate limit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    msg.IndexOf("too many requests", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }
    }
}
