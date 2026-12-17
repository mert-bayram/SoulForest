using System;
using Unity.Netcode;
using UnityEngine;
using SoulForest.Combat;
using SoulForest.Enemies;

namespace SoulForest.Economy
{
    public enum PlayerStat : byte { MaxHealth, HealthRegen, Armor, Mana, Strength, AbilityPower }

    // Match level, skill points and the six stat upgrades (CONTRACTS.md, C-PROGRESSION). Player prefab root, after PlayerWallet.
    // Level is derived from PlayerWallet.Xp on every peer; skill points are granted by the host at wave end.
    // Spending: owner asks, host checks (preparation only, enough points) and pushes the result into KnightCombat.
    // Also receives the owner's permanent (prestige) bonuses at spawn and applies them on the host.
    public sealed class PlayerProgression : NetworkBehaviour
    {
        public const int StatCount = 6;

        [Header("Level curve: XP for level L -> L+1 = first + extra x (L - 1)")]
        [SerializeField, Min(1)] int firstLevelXp = 50;
        [SerializeField, Min(0)] int extraXpPerLevel = 25;

        [Header("Gain per upgrade (balance TBD)")]
        [SerializeField, Min(0)] float maxHealthPerPoint = 15;
        [Tooltip("Health per second.")]
        [SerializeField, Min(0)] float regenPerPoint = .5f;
        [Tooltip("Armor points; damage taken x armorScale / (armorScale + armor).")]
        [SerializeField, Min(0)] float armorPerPoint = 5;
        [SerializeField, Min(1)] float armorScale = 100;
        [SerializeField, Min(0)] float manaPerPoint = 15;
        [Tooltip("Attack power +x per upgrade (0.1 = +10%).")]
        [SerializeField, Min(0)] float strengthPerPoint = .1f;
        [Tooltip("Ability power +x per upgrade (0.1 = +10%).")]
        [SerializeField, Min(0)] float abilityPowerPerPoint = .1f;

        public static PlayerProgression Local { get; private set; }

        readonly NetworkVariable<int> awardedLevel = new(1);
        readonly NetworkVariable<int> skillPoints = new();
        NetworkList<int> ranks;

        PlayerWallet wallet;
        KnightCombat knight;
        // Host: permanent bonus ranks reported by the owner.
        int prestigeGold, prestigeXp, prestigeHealth;

        public int Level => LevelFor(wallet != null ? wallet.Xp : 0, out _, out _);
        public int SkillPoints => skillPoints.Value;
        public int Rank(PlayerStat stat) => ranks != null && ranks.Count > (int)stat ? ranks[(int)stat] : 0;
        public int Cost(PlayerStat stat) => CostForRank(Rank(stat));
        public static bool SpendingOpen => WaveDirector.Instance != null && WaveDirector.Instance.IsSpawned
                                           && WaveDirector.Instance.Phase == WavePhase.Preparation;

        void Awake() => ranks = new NetworkList<int>();

        public override void OnNetworkSpawn()
        {
            wallet = GetComponent<PlayerWallet>();
            knight = GetComponent<KnightCombat>();
            if (IsServer)
            {
                ranks.Clear();
                for (int i = 0; i < StatCount; i++) ranks.Add(0);
                ServerApply();
            }
            if (IsOwner)
            {
                Local = this;
                ReportPrestigeRpc(PersistentProgress.Rank(PrestigeUpgrade.GoldGain),
                    PersistentProgress.Rank(PrestigeUpgrade.XpGain), PersistentProgress.Rank(PrestigeUpgrade.StartHealth));
            }
        }

        public override void OnNetworkDespawn()
        {
            if (Local == this) Local = null;
        }

        // XP needed from `level` to the next one.
        public int XpForNext(int level) => firstLevelXp + extraXpPerLevel * Mathf.Max(0, level - 1);

        public int LevelFor(int xp, out int intoLevel, out int needed)
        {
            int level = 1;
            needed = XpForNext(level);
            while (xp >= needed)
            {
                xp -= needed;
                level++;
                needed = XpForNext(level);
            }
            intoLevel = xp;
            return level;
        }

        public static int CostForRank(int rank) => 1;

        // Both the owner panel and the server derive stats from replicated ranks and cards.
        float Regen => Mathf.Max(0, regenPerPoint * Rank(PlayerStat.HealthRegen) + wallet.Bonus(AugStat.Regen));
        float Strength => Mathf.Max(.1f, 1 + strengthPerPoint * Rank(PlayerStat.Strength) + .01f * wallet.Bonus(AugStat.Attack));
        float AbilityPower => Mathf.Max(.1f, 1 + abilityPowerPerPoint * Rank(PlayerStat.AbilityPower) + .01f * wallet.Bonus(AugStat.AbilityPower));

        float Armor(int extraRate = 0)
        {
            float trained = Mathf.Min(armorPerPoint * Rank(PlayerStat.Armor), 9f * armorScale);
            return trained + AugmentCatalog.ArmorBonus(wallet.ArmorRate + extraRate, trained, armorScale);
        }

        float ArmorReduction
        {
            get
            {
                float armor = Armor();
                return armor / (armorScale + armor);
            }
        }
        static int Whole(float value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
        internal int ArmorChange(int rate) => Whole(Armor(rate)) - Whole(Armor());

        public string Describe(PlayerStat stat) => stat switch
        {
            PlayerStat.MaxHealth => knight != null ? Whole(knight.MaxHealth).ToString() : "-",
            PlayerStat.HealthRegen => L10n.F("{0}/sn", Whole(Regen)),
            PlayerStat.Armor => L10n.F("{0} ({1}%{2})", Whole(Armor()), (ArmorReduction < 0 ? "−" : ""), Whole(Mathf.Abs(ArmorReduction) * 100)),
            PlayerStat.Mana => knight != null ? Whole(knight.MaxMana).ToString() : "-",
            PlayerStat.Strength => L10n.F("%{0}", Whole(Strength * 100)),
            _ => L10n.F("%{0}", Whole(AbilityPower * 100)),
        };

        // Owner (UI): ask the host for one upgrade.
        public void RequestUpgrade(PlayerStat stat)
        {
            if (IsOwner && SpendingOpen && SkillPoints >= Cost(stat)) UpgradeRpc(stat);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void UpgradeRpc(PlayerStat stat)
        {
            if ((int)stat >= StatCount || !SpendingOpen) return;
            int cost = Cost(stat);
            if (skillPoints.Value < cost) return;
            skillPoints.Value -= cost;
            ranks[(int)stat] = ranks[(int)stat] + 1;
            ServerApply();
        }

        // Permanent bonuses live in the owner's local save; the host trusts the reported ranks after clamping (co-op).
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void ReportPrestigeRpc(int gold, int xp, int health)
        {
            prestigeGold = Mathf.Clamp(gold, 0, PersistentProgress.MaxRank);
            prestigeXp = Mathf.Clamp(xp, 0, PersistentProgress.MaxRank);
            prestigeHealth = Mathf.Clamp(health, 0, PersistentProgress.MaxRank);
            ServerApply();
        }

        internal void ServerApply()
        {
            if (!IsServer) return;
            if (wallet != null)
            {
                wallet.GoldMultiplier = Mathf.Max(0f, 1 + PersistentProgress.Bonus(PrestigeUpgrade.GoldGain, prestigeGold) + .01f * wallet.Bonus(AugStat.Gold));
                wallet.XpMultiplier = Mathf.Max(0f, 1 + PersistentProgress.Bonus(PrestigeUpgrade.XpGain, prestigeXp) + .01f * wallet.Bonus(AugStat.XP));
            }
            if (knight == null || !knight.IsSpawned) return;
            float health = knight.BaseMaxHealth * (1 + PersistentProgress.Bonus(PrestigeUpgrade.StartHealth, prestigeHealth))
                           + maxHealthPerPoint * Rank(PlayerStat.MaxHealth);
            float mana = knight.BaseMaxMana + manaPerPoint * Rank(PlayerStat.Mana) + wallet.Bonus(AugStat.Mana);
            knight.ServerSetStats((health + wallet.Bonus(AugStat.Health)) * wallet.Factor(AugStat.HealthPct),
                mana * wallet.Factor(AugStat.ManaPct, 0f),
                Regen, ArmorReduction, Strength, AbilityPower);
            knight.ServerSetMeleeScale(wallet.Factor(AugStat.MeleeSize));
        }

        // Total XP needed to reach `level` from level 1.
        int XpAt(int level)
        {
            int total = 0;
            for (int l = 1; l < level; l++) total += XpForNext(l);
            return total;
        }

        // Host (Unutuş Pınarı / Kadim Fısıltı): move `delta` levels, never below level 1; progress inside the level is kept.
        // Gained levels pay their skill points at once; after a loss, points resume only above the highest awarded level.
        internal void ServerShiftLevels(int delta)
        {
            if (!IsServer || wallet == null || delta == 0) return;
            int level = LevelFor(wallet.Xp, out int into, out _);
            int target = Mathf.Max(1, level + delta);
            wallet.ServerSetXp(XpAt(target) + Mathf.Min(into, XpForNext(target) - 1));
            if (delta > 0) ServerAward();
        }

        static readonly string[] StatNames = { "Azami can", "Can yenilenmesi", "Zırh", "Mana", "Saldırı gücü", "Yetenek gücü" };

        // Host (Değişken Ay), wave start: per copy one random stat +2 ranks, another -1 (not below 0). Free, no points used.
        internal void ServerShuffleStats(int times)
        {
            if (!IsServer || times <= 0) return;
            var changes = new byte[times * 2];
            for (int i = 0; i < times; i++)
            {
                int up = UnityEngine.Random.Range(0, StatCount);
                int down = (up + UnityEngine.Random.Range(1, StatCount)) % StatCount;
                ranks[up] = ranks[up] + 2;
                ranks[down] = Mathf.Max(0, ranks[down] - 1);
                changes[2 * i] = (byte)up;
                changes[2 * i + 1] = (byte)down;
            }
            ServerApply();
            if (IsSpawned) ShuffleNoticeRpc(changes);
        }

        // Send stat IDs, so the owner sees the notice in their own language.
        [Rpc(SendTo.Owner)]
        void ShuffleNoticeRpc(byte[] changes)
        {
            var notes = new System.Text.StringBuilder(L10n.T("Değişken Ay: "));
            for (int i = 0; i < changes.Length; i += 2)
            {
                if (i > 0) notes.Append("   ");
                notes.Append($"+2 {L10n.T(StatNames[changes[i]])}, −1 {L10n.T(StatNames[changes[i + 1]])}");
            }
            CombatText.Banner(notes.ToString());
        }

        // Host: wave end, one skill point per level gained since the last award.
        void ServerAward()
        {
            int level = Level;
            if (level <= awardedLevel.Value) return;
            skillPoints.Value += level - awardedLevel.Value;
            awardedLevel.Value = level;
        }

        // Host: match start. Level, points and stats back to zero; permanent bonuses are kept and re-applied.
        internal void Capture(Network.RunPlayer state)
        {
            state.points = skillPoints.Value;
            state.awarded = awardedLevel.Value;
            state.ranks = new int[StatCount];
            for (int i = 0; i < StatCount; i++) state.ranks[i] = Rank((PlayerStat)i);
        }

        internal void Restore(Network.RunPlayer state)
        {
            skillPoints.Value = state.points;
            awardedLevel.Value = state.awarded;
            for (int i = 0; i < ranks.Count; i++) ranks[i] = state.ranks[i];
            ServerApply();
        }

        void ServerReset()
        {
            skillPoints.Value = 0;
            awardedLevel.Value = 1;
            for (int i = 0; i < ranks.Count; i++) ranks[i] = 0;
            ServerApply();
        }

        public static void ServerAwardAll() => ForEach(p => p.ServerAward());
        public static void ServerResetAll() => ForEach(p => p.ServerReset());

        static void ForEach(Action<PlayerProgression> action)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer) return;
            foreach (var client in nm.ConnectedClientsList)
                if (client.PlayerObject != null && client.PlayerObject.TryGetComponent<PlayerProgression>(out var p) && p.IsSpawned)
                    action(p);
        }
    }
}
