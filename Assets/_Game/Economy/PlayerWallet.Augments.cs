using Unity.Netcode;
using UnityEngine;
using SoulForest.Enemies;

namespace SoulForest.Economy
{
    public sealed partial class PlayerWallet
    {
        NetworkList<int> augments;
        // Summed effect per AugStat, rebuilt from the copies list (host and owner can read it: owner-side movement uses it too).
        // Slot 10 was retired. Keep later stat IDs stable.
        readonly int[] effects = new int[(int)AugStat.ArrowDamage + 1];
        bool effectsDirty = true;
        int armorRate;
        internal int ArmorRate { get { if (effectsDirty) RebuildEffects(); return armorRate; } }

        public int Copies(int id) => id >= 0 && id < augments.Count ? augments[id] : 0;

        public int Bonus(AugStat stat)
        {
            if (effectsDirty) RebuildEffects();
            return effects[(int)stat];
        }

        // Percentage bonus as a multiplier (at least `min`).
        public float Factor(AugStat stat, float min = .1f) => Mathf.Max(min, 1f + .01f * Bonus(stat));

        // Price after the ItemPrice (shop weapons) / TurretPrice augments (rounded up, at least 1).
        public int ScalePrice(int price, AugStat stat) => price <= 0 ? price : Mathf.Max(1, Mathf.CeilToInt(price * Factor(stat)));

        void RebuildEffects()
        {
            effectsDirty = false;
            armorRate = 0;
            System.Array.Clear(effects, 0, effects.Length);
            if (augments == null) return;
            for (int id = 0; id < augments.Count && id < AugmentCatalog.Cards.Length; id++)
            {
                int n = augments[id];
                if (n == 0) continue;
                foreach (var e in AugmentCatalog.Cards[id].Effects)
                {
                    if (e.Stat == AugStat.Armor) armorRate += n * e.ArmorRate;
                    else if (!e.Instant) effects[(int)e.Stat] += n * e.Value;
                }
            }
            effects[(int)AugStat.Armor] = Mathf.RoundToInt(AugmentCatalog.ArmorBonus(armorRate));
        }

        void AugmentsChanged(NetworkListEvent<int> change) => effectsDirty = true;

        void ResetAugments()
        {
            augments.Clear();
            for (int i = 0; i < AugmentCatalog.Cards.Length; i++) augments.Add(0);
            effectsDirty = true;
            ResetGamble();
        }

        // Host: one more (or one less) copy of a card; instant effects run once when a copy is added.
        void ChangeCopies(int id, int change)
        {
            if (!AugmentCatalog.IsActive(id)) return;
            if (augments.Count == 0) ResetAugments();
            augments[id] += change;
            effectsDirty = true;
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
            if (!AugmentCatalog.IsActive(id) || change == 0) return;
            if (change < 0 && Copies(id) == 0) return;
            ChangeCopies(id, change > 0 ? 1 : -1);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void DebugAddGoldRpc(int amount) => gold.Value = Mathf.Max(0, gold.Value + amount);
#endif
    }
}
