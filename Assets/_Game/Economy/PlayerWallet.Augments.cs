using Unity.Netcode;
using UnityEngine;
using Walogamejam.Enemies;

namespace Walogamejam.Economy
{
    public sealed partial class PlayerWallet
    {
        NetworkList<int> augments, choices;
        readonly NetworkVariable<int> drawVersion = new(), usedRerolls = new();
        readonly int[] effects = new int[System.Enum.GetValues(typeof(AugStat)).Length];

        public int DrawVersion => drawVersion.Value;
        public bool Choosing => choices.Count == 3;
        // -1 when the slot is not offered (the host may clear choices while a UI pass is still drawing them).
        public int Choice(int slot) => slot >= 0 && slot < choices.Count ? choices[slot] : -1;
        public bool CanRedraw(int slot) => (usedRerolls.Value & (1 << slot)) == 0;
        public int Copies(int id) => id >= 0 && id < augments.Count ? augments[id] : 0;
        public int Bonus(AugStat stat) => effects[(int)stat];

        void ResetAugments()
        {
            choices.Clear();
            augments.Clear();
            for (int i = 0; i < AugmentCatalog.Cards.Length; i++) augments.Add(0);
            System.Array.Clear(effects, 0, effects.Length);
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
            if (!ServerSpendWithBank(AugmentCatalog.Prices[tier])) return;
            for (int i = 0; i < 3; i++) choices.Add(RandomUnused(tier));
            usedRerolls.Value = 0;
            drawVersion.Value++;
        }

        int RandomUnused(int tier)
        {
            var pool = new System.Collections.Generic.List<int>();
            for (int id = 0; id < AugmentCatalog.Cards.Length; id++)
            {
                if (AugmentCatalog.TierOf(id) != tier || choices.Contains(id)) continue;
                if (id == AugmentCatalog.AirJumpId && Copies(id) > 0) continue;
                pool.Add(id);
            }
            return pool[Random.Range(0, pool.Count)];
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void PickAugmentRpc(int slot, bool reroll, int wave, int version)
        {
            if (!ValidRequest(wave, version) || !Choosing || slot < 0 || slot >= 3) return;
            if (!reroll) { FinishDraw(slot); return; }
            if (!CanRedraw(slot)) return;
            choices[slot] = RandomUnused(AugmentCatalog.TierOf(choices[slot]));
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
            if (ValidRequest(wave, version) && !Choosing && Copies(id) > 0) ChangeCopies(id, -1);
        }

        void ChangeCopies(int id, int change)
        {
            augments[id] += change;
            var card = AugmentCatalog.Cards[id];
            effects[(int)card.Benefit] += change * card.Gain;
            effects[(int)card.Cost] += change * card.Loss;
            drawVersion.Value++;
            GetComponent<PlayerProgression>().ServerApply();
        }
    }
}
