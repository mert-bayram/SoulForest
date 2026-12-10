using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Multiplayer;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Walogamejam.Network
{
    public partial class GameSession
    {
        public bool InLobby { get; private set; }
        public bool LocalReady => session == null ? soloReady : Ready(session.CurrentPlayer);
        public bool CanEdit => InLobby && CurrentMode != Mode.Client && !LocalReady && !IsBusy && !starting;
        public bool FriendlyFire => Setting("friendly", "0") == "1";
        public int WaveInterval => int.TryParse(Setting("interval", "60"), out var n) ? n : 60;
        public string LobbyError { get; private set; }
        public int Countdown => deadline < 0 ? 0 : Mathf.Max(1, Mathf.CeilToInt(deadline - Time.unscaledTime));
        public IReadOnlyList<IReadOnlyPlayer> Members => session?.Players;
        public string HostId => session?.Host;
        bool soloReady, starting, soloMage;
        public bool LocalMage => session == null ? soloMage : MageSelected(session.CurrentPlayer);
        public static bool MageSelected(IReadOnlyPlayer player) =>
            player.Properties.TryGetValue("character", out var value) && value.Value == "mage";

        public bool SpawnAsMage(ulong clientId)
        {
            if (session == null) return soloMage;
            return session.Players.Any(p => MageSelected(p) && p.Properties.TryGetValue("client", out var value)
                && ulong.TryParse(value.Value, out var id) && id == clientId);
        }

        public async Task SelectMageAsync(bool mage)
        {
            if (!InLobby || IsBusy || starting || LocalReady) return;
            if (session == null) { soloMage = mage; return; }
            await SaveLobbyChange(async () =>
            {
                session.CurrentPlayer.SetProperty("character", new PlayerProperty(mage ? "mage" : "knight"));
                await session.SaveCurrentPlayerDataAsync();
            });
        }
        string soloInterval = "60", soloFriendly = "0";
        float deadline = -1;

        static Dictionary<string, PlayerProperty> LobbyPlayerProperties() => new()
        {
            ["nickname"] = new PlayerProperty(PlayerProfile.Nickname),
            ["ready"] = new PlayerProperty("0")
        };

        public static string MemberName(IReadOnlyPlayer p) =>
            p.Properties.TryGetValue("nickname", out var nick) ? nick.Value : "Oyuncu";
        public static bool Ready(IReadOnlyPlayer p) =>
            p.Properties.TryGetValue("ready", out var flag) && flag.Value == "1";

        string Setting(string key, string fallback)
        {
            if (session == null) return key == "interval" ? soloInterval : soloFriendly;
            return session.Properties.TryGetValue(key, out var property) ? property.Value : fallback;
        }

        public static async Task<IList<ISessionInfo>> FindRoomsAsync()
        {
            await SignInAsync();
            return (await MultiplayerService.Instance.QuerySessionsAsync(new QuerySessionsOptions { Count = 50 })).Sessions;
        }

        public async Task ToggleReadyAsync()
        {
            if (!InLobby || IsBusy || starting) return;
            var ready = !LocalReady;
            if (session == null) { soloReady = ready; return; }
            await SaveLobbyChange(async () =>
            {
                session.CurrentPlayer.SetProperty("client", new PlayerProperty(networkManager.LocalClientId.ToString()));
                session.CurrentPlayer.SetProperty("ready", new PlayerProperty(ready ? "1" : "0"));
                await session.SaveCurrentPlayerDataAsync();
            });
        }

        public async Task ConfigureAsync(int seconds, bool friendly)
        {
            if (!CanEdit) return;
            string interval = Mathf.Clamp(Mathf.RoundToInt(seconds / 5f) * 5, 10, 120).ToString();
            string fire = friendly ? "1" : "0";
            if (session == null) { soloInterval = interval; soloFriendly = fire; return; }
            await SaveLobbyChange(async () =>
            {
                var host = session.AsHost();
                host.SetProperty("interval", new SessionProperty(interval));
                host.SetProperty("friendly", new SessionProperty(fire));
                await host.SavePropertiesAsync();
            });
        }

        public async Task KickAsync(string id)
        {
            if (CurrentMode != Mode.Host || !InLobby || IsBusy || starting || id == HostId) return;
            await SaveLobbyChange(() => session.AsHost().RemovePlayerAsync(id));
        }

        async Task SaveLobbyChange(Func<Task> save)
        {
            SetBusy(true);
            LobbyError = null;
            try { await save(); }
            catch (Exception ex)
            {
                LobbyError = "Lobi güncellenemedi: " + ex.Message;
                if (session != null) try { await session.RefreshAsync(); } catch (Exception) { }
            }
            finally { SetBusy(false); }
        }

        bool EveryoneReady() => session == null ? soloReady :
            session.Players.Count > 0 && session.Players.All(Ready) &&
            (!networkManager.IsServer || networkManager.ConnectedClientsIds.Count == session.Players.Count);

        void Update()
        {
            if (InLobby && SceneManager.GetActiveScene().name == gameSceneName) { InLobby = false; Changed?.Invoke(); }
            if (!InLobby || starting || returningToMenu) return;
            if (IsBusy || !EveryoneReady()) { deadline = -1; return; }
            if (deadline < 0) deadline = Time.unscaledTime + 3;
            if (networkManager.IsServer && Time.unscaledTime >= deadline) StartReadyMatch();
        }

        async void StartReadyMatch()
        {
            starting = true;
            try
            {
                if (session != null)
                {
                    var host = session.AsHost();
                    host.IsLocked = true;
                    await host.SavePropertiesAsync();
                    await session.RefreshAsync();
                }
                if (returningToMenu) return;
                if (EveryoneReady())
                {
                    var result = networkManager.SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
                    if (result != SceneEventProgressStatus.Started) throw new InvalidOperationException(result.ToString());
                    InLobby = false;
                    Changed?.Invoke();
                }
            }
            catch (Exception ex) { LobbyError = "Maç başlatılamadı: " + ex.Message; }
            finally
            {
                if (InLobby && !returningToMenu)
                {
                    if (session != null && session.IsHost && session.IsLocked)
                    {
                        session.AsHost().IsLocked = false;
                        await SaveLobbyChange(() => session.AsHost().SavePropertiesAsync());
                    }
                    if (LobbyError != null && LocalReady)
                    {
                        if (session == null) soloReady = false;
                        else
                        {
                            session.CurrentPlayer.SetProperty("ready", new PlayerProperty("0"));
                            try { await session.SaveCurrentPlayerDataAsync(); } catch (Exception) { }
                        }
                    }
                }
                deadline = -1;
                starting = false;
            }
        }
    }
}
