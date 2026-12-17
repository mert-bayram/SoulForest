using System;
using Unity.Netcode;
using UnityEngine;
using SoulForest.Combat;

namespace SoulForest.Economy
{
    public enum PrestigeUpgrade { GoldGain, XpGain, StartHealth }

    // Permanent progression (prestige), saved on this computer only (PlayerPrefs). Shared by every class.
    // Permanent XP comes from the end-of-match result (damage + standing time); in-match XP bonuses do not raise it.
    // Spent in the main menu / lobby "Kalıcı gelişim" page; PlayerProgression reports the ranks to the host at spawn.
    public static class PersistentProgress
    {
        public const int MaxRank = 5;
        const string SaveKey = "SoulForest.prestige.v1";

        // Provisional formula (GAME_DESIGN: weights TBD).
        public const float XpPerDamage = .1f, XpPerStandingSecond = .5f;
        static readonly int[] Costs = { 100, 200, 400, 700, 1100 };
        static readonly float[] PerRank = { .10f, .10f, .05f }; // gold +10%, XP +10%, starting max health +5% per rank

        [Serializable]
        sealed class Data
        {
            public int xp, totalEarned;
            public int[] ranks = new int[3];
        }

        static Data data;
        static MatchResult awarded;
        static string run;
        static int pending, paid;

        internal static void Track(string id, int xp)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (run != id)
            {
                Settle();
                run = id;
                pending = paid = 0;
            }
            pending = Mathf.Max(pending, xp);
        }

        // A disconnect may be followed by migration, reconnection or the final result.
        // Credit only the as-yet unpaid part of this run.
        internal static void Settle()
        {
            if (pending <= paid) return;
            Credit(pending - paid);
            paid = pending;
        }

        static void Credit(int xp)
        {
            var d = Load();
            d.xp += xp;
            d.totalEarned += xp;
            Save();
        }

        public static event Action Changed;
        public static int Xp => Load().xp;
        public static int TotalEarned => Load().totalEarned;
        // Permanent XP earned by the last finished match on this computer (result screen).
        public static int LastAward { get; private set; }

        public static int Rank(PrestigeUpgrade upgrade) => Load().ranks[(int)upgrade];
        public static float Bonus(PrestigeUpgrade upgrade, int rank) => PerRank[(int)upgrade] * Mathf.Clamp(rank, 0, MaxRank);
        public static int NextCost(PrestigeUpgrade upgrade) => Rank(upgrade) >= MaxRank ? -1 : Costs[Rank(upgrade)];

        public static string Name(PrestigeUpgrade upgrade) => upgrade switch
        {
            PrestigeUpgrade.GoldGain => L10n.T("Maç içi altın kazancı"),
            PrestigeUpgrade.XpGain => L10n.T("Maç içi XP kazancı"),
            _ => L10n.T("Başlangıç max can"),
        };

        public static bool TryBuy(PrestigeUpgrade upgrade)
        {
            var d = Load();
            int cost = NextCost(upgrade);
            if (cost < 0 || d.xp < cost) return false;
            d.xp -= cost;
            d.ranks[(int)upgrade]++;
            Save();
            return true;
        }

        public static int MatchXp(PlayerMatchResult row) =>
            Mathf.RoundToInt(row.Damage * XpPerDamage + row.StandingSeconds * XpPerStandingSecond);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            data = null;
            awarded = null;
            run = null;
            pending = paid = 0;
            LastAward = 0;
            Changed = null;
            MatchResults.Published -= OnPublished;
            MatchResults.Published += OnPublished;
        }

        // Every peer saves its own row, once per published result.
        static void OnPublished(MatchResult result)
        {
            if (result == null || ReferenceEquals(result, awarded) || NetworkManager.Singleton == null) return;
            awarded = result;
            LastAward = 0;
            ulong me = NetworkManager.Singleton.LocalClientId;
            foreach (var row in result.Players)
                if (row.ClientId == me) LastAward = MatchXp(row);
            var id = Network.GameSession.Instance?.RunKey;
            if (string.IsNullOrEmpty(id))
            {
                if (LastAward > 0) Credit(LastAward);
                return;
            }
            Track(id, LastAward);
            Settle();
        }

        static Data Load()
        {
            if (data != null) return data;
            data = new Data();
            var json = PlayerPrefs.GetString(SaveKey, "");
            if (!string.IsNullOrEmpty(json))
                try { JsonUtility.FromJsonOverwrite(json, data); } catch (ArgumentException) { data = new Data(); }
            if (data.ranks == null || data.ranks.Length != 3) Array.Resize(ref data.ranks, 3);
            return data;
        }

        static void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
