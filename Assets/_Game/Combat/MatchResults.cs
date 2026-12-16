using System;
using System.Collections.Generic;
using Unity.Netcode;

namespace SoulForest.Combat
{
    public struct PlayerMatchResult : INetworkSerializable
    {
        public ulong ClientId;
        public string Name;
        public float Damage;          // real health removed from enemies (MVP / XP input)
        public float FriendlyDamage;  // separate stat, excluded from MVP / XP
        public float StandingSeconds; // standing during active waves only
        public bool Mvp;

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            Name ??= "";
            s.SerializeValue(ref ClientId);
            s.SerializeValue(ref Name);
            s.SerializeValue(ref Damage);
            s.SerializeValue(ref FriendlyDamage);
            s.SerializeValue(ref StandingSeconds);
            s.SerializeValue(ref Mvp);
        }
    }

    public sealed class MatchResult
    {
        public int WaveReached;
        public PlayerMatchResult[] Players;
    }

    // Single place for end-of-match data. Host tallies during the match; every peer receives the final result.
    // Persistent XP / prestige reads Last or subscribes to Published (see CONTRACTS.md, C-MATCH-RESULT).
    public static class MatchResults
    {
        public static MatchResult Last { get; private set; }
        public static event Action<MatchResult> Published;

        static readonly Dictionary<ulong, PlayerMatchResult> Tally = new();

        // Host only.
        public static void BeginMatch()
        {
            Tally.Clear();
            Last = null;
        }

        internal static PlayerMatchResult Row(ulong id) => Tally.TryGetValue(id, out var row) ? row : default;

        internal static void Restore(ulong id, Network.RunPlayer player)
        {
            Tally[id] = new PlayerMatchResult { ClientId = id, Damage = player.damage,
                FriendlyDamage = player.friendly, StandingSeconds = player.standing };
        }

        public static void AddDamage(ulong clientId, float amount) => Edit(clientId, (ref PlayerMatchResult r) => r.Damage += amount);
        public static void AddFriendlyDamage(ulong clientId, float amount) => Edit(clientId, (ref PlayerMatchResult r) => r.FriendlyDamage += amount);
        public static void AddStanding(ulong clientId, float seconds) => Edit(clientId, (ref PlayerMatchResult r) => r.StandingSeconds += seconds);

        delegate void Change(ref PlayerMatchResult result);

        static void Edit(ulong clientId, Change change)
        {
            if (!Tally.TryGetValue(clientId, out var r)) r = new PlayerMatchResult { ClientId = clientId };
            change(ref r);
            Tally[clientId] = r;
        }

        // Host only: final rows for the given players. MVP formula is provisional (TBD in GAME_DESIGN):
        // damage share of the best + standing share of the best, highest total wins.
        public static MatchResult Build(int waveReached, IEnumerable<(ulong id, string name)> players)
        {
            var rows = new List<PlayerMatchResult>();
            foreach (var (id, name) in players)
            {
                Tally.TryGetValue(id, out var r);
                r.ClientId = id;
                r.Name = name;
                r.Mvp = false;
                rows.Add(r);
            }
            float maxDamage = 0, maxTime = 0;
            foreach (var r in rows) { maxDamage = Math.Max(maxDamage, r.Damage); maxTime = Math.Max(maxTime, r.StandingSeconds); }
            int best = -1;
            float bestScore = -1;
            for (int i = 0; i < rows.Count; i++)
            {
                float score = (maxDamage > 0 ? rows[i].Damage / maxDamage : 0) + (maxTime > 0 ? rows[i].StandingSeconds / maxTime : 0);
                if (score > bestScore) { bestScore = score; best = i; }
            }
            if (best >= 0) { var mvp = rows[best]; mvp.Mvp = true; rows[best] = mvp; }
            return new MatchResult { WaveReached = waveReached, Players = rows.ToArray() };
        }

        // Every peer (host included) when the match ends.
        public static void Publish(MatchResult result)
        {
            Last = result;
            Published?.Invoke(result);
        }
    }
}
