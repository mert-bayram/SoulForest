using Unity.Netcode;
using UnityEngine;
using Walogamejam.Combat;
using Walogamejam.Enemies;
using Walogamejam.Network;

namespace Walogamejam.Economy
{
    public sealed partial class PlayerWallet
    {
        NetworkList<int> augments, choices;
        readonly NetworkVariable<int> drawVersion = new(), usedRerolls = new();
        // Summed effect per AugStat, rebuilt from the copies list (host and owner can read it: owner-side movement uses it too).
        readonly int[] effects = new int[System.Enum.GetValues(typeof(AugStat)).Length];
        bool effectsDirty = true;

        public int DrawVersion => drawVersion.Value;
        public bool Choosing => choices.Count == 3;
        // -1 when the slot is not offered (the host may clear choices while a UI pass is still drawing them).
        public int Choice(int slot) => slot >= 0 && slot < choices.Count ? choices[slot] : -1;
        public bool CanRedraw(int slot) => (usedRerolls.Value & (1 << slot)) == 0;
        public int Copies(int id) => id >= 0 && id < augments.Count ? augments[id] : 0;

        public int Bonus(AugStat stat)
        {
            if (effectsDirty) RebuildEffects();
            return effects[(int)stat];
        }

        // Percentage bonus as a multiplier (at least `min`).
        public float Factor(AugStat stat, float min = .1f) => Mathf.Max(min, 1f + .01f * Bonus(stat));

        // Price after the ItemPrice / TurretPrice augments (rounded up, at least 1).
        public int ScalePrice(int price, AugStat stat) => price <= 0 ? price : Mathf.Max(1, Mathf.CeilToInt(price * Factor(stat)));

        void RebuildEffects()
        {
            effectsDirty = false;
            System.Array.Clear(effects, 0, effects.Length);
            if (augments == null) return;
            for (int id = 0; id < augments.Count && id < AugmentCatalog.Cards.Length; id++)
            {
                int n = augments[id];
                if (n == 0) continue;
                foreach (var e in AugmentCatalog.Cards[id].Effects)
                    if (!e.Instant) effects[(int)e.Stat] += n * e.Value;
            }
        }

        void AugmentsChanged(NetworkListEvent<int> change) => effectsDirty = true;

        void ResetAugments()
        {
            choices.Clear();
            augments.Clear();
            for (int i = 0; i < AugmentCatalog.Cards.Length; i++) augments.Add(0);
            effectsDirty = true;
            usedRerolls.Value = 0;
            drawVersion.Value++;
        }

        bool ValidRequest(int wave, int version) =>
            PlayerProgression.SpendingOpen && WaveDirector.Instance.Wave == wave && drawVersion.Value == version;

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void BuyAugmentRpc(int tier, int wave, int version)
        {
            if (!ValidRequest(wave, version) || choices.Count != 0 || tier < 0 || tier >= AugmentCatalog.Prices.Length) return;
            if (augments.Count == 0) ResetAugments();
            if (Pool(tier, -1).Count < 3) return; // not enough cards for this class
            if (!ServerSpendWithBank(AugmentCatalog.Prices[tier])) return;
            for (int i = 0; i < 3; i++) choices.Add(RandomUnused(tier, -1));
            usedRerolls.Value = 0;
            drawVersion.Value++;
        }

        AugClass MyClass()
        {
            var knight = GetComponent<KnightCombat>();
            var c = knight != null ? knight.Character : CharacterClass.Knight;
            var mine = c switch { CharacterClass.Archer => AugClass.Archer | AugClass.ArrowUser, CharacterClass.Mage => AugClass.Mage, _ => AugClass.Knight };
            if (Bonus(AugStat.ArrowNova) > 0) mine |= AugClass.ArrowUser; // Ok Fırtınası arrows use the arrow augments
            return mine;
        }

        System.Collections.Generic.List<int> Pool(int tier, int replacing)
        {
            var pool = new System.Collections.Generic.List<int>();
            var mine = MyClass();
            for (int id = 0; id < AugmentCatalog.Cards.Length; id++)
            {
                var card = AugmentCatalog.Cards[id];
                if (card.Tier != tier || (choices.Contains(id) && id != replacing) || id == replacing) continue;
                if (card.Single && Copies(id) > 0) continue;
                if (!card.FitsClass(mine)) continue;
                pool.Add(id);
            }
            return pool;
        }

        int RandomUnused(int tier, int replacing)
        {
            var pool = Pool(tier, replacing);
            return pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : replacing;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void PickAugmentRpc(int slot, bool reroll, int wave, int version)
        {
            if (!ValidRequest(wave, version) || !Choosing || slot < 0 || slot >= 3) return;
            if (!reroll) { FinishDraw(slot); return; }
            if (!CanRedraw(slot)) return;
            choices[slot] = RandomUnused(AugmentCatalog.TierOf(choices[slot]), choices[slot]);
            usedRerolls.Value |= 1 << slot;
            drawVersion.Value++;
        }

        internal void ResolvePendingDraw()
        {
            if (IsServer && Choosing) FinishDraw(Random.Range(0, 3));
        }

        void FinishDraw(int slot)
        {
            int id = choices[slot];
            choices.Clear();
            ChangeCopies(id, 1);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void DiscardAugmentRpc(int id, int wave, int version)
        {
            if (ValidRequest(wave, version) && !Choosing && Copies(id) > 0 && !AugmentCatalog.Cards[id].OnlyInstant) ChangeCopies(id, -1);
        }

        void ChangeCopies(int id, int change)
        {
            augments[id] += change;
            effectsDirty = true;
            drawVersion.Value++;
            if (change > 0)
                foreach (var e in AugmentCatalog.Cards[id].Effects)
                    if (e.Instant) ServerApplyInstant(e);
            GetComponent<PlayerProgression>().ServerApply();
        }

        // Host: effects applied once, when the card is picked (CONTENT_CATALOG "anlık").
        void ServerApplyInstant(AugEffect e)
        {
            switch (e.Stat)
            {
                case AugStat.GoldNow:
                    gold.Value = Mathf.Max(0, gold.Value + e.Value);
                    break;
                case AugStat.GoldLoseAll:
                    gold.Value = 0;
                    break;
                case AugStat.LevelNow:
                    GetComponent<PlayerProgression>().ServerShiftLevels(e.Value);
                    break;
                case AugStat.TeamGold:
                    foreach (var client in NetworkManager.ConnectedClientsList)
                        if (client.PlayerObject != null && client.PlayerObject.TryGetComponent<PlayerWallet>(out var w))
                            w.gold.Value += e.Value;
                    break;
                case AugStat.NextWaveHealth:
                case AugStat.NextWaveCount:
                    if (WaveDirector.Instance != null) WaveDirector.Instance.ServerAddNextWave(e.Stat, e.Value);
                    break;
            }
        }

        // Host: XP set directly (level gain/loss augments).
        internal void ServerSetXp(int value) => xp.Value = Mathf.Max(0, value);

#if UNITY_EDITOR || DEBUG
        // Debug panel (AugmentDebugPanel): grant a card at any time, or add gold. Not in release builds.
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void DebugGrantAugmentRpc(int id, int change)
        {
            if (id < 0 || id >= AugmentCatalog.Cards.Length || change == 0) return;
            if (augments.Count == 0) ResetAugments();
            if (change < 0 && Copies(id) == 0) return;
            ChangeCopies(id, change > 0 ? 1 : -1);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void DebugAddGoldRpc(int amount) => gold.Value = Mathf.Max(0, gold.Value + amount);
#endif
    }
}
