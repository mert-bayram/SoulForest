using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Walogamejam.Combat;
using Walogamejam.Enemies;
using Walogamejam.Network;

namespace Walogamejam.Economy
{
    // One paid deal presents three distinct offers. Each can be rerolled once before choosing one.
    public sealed partial class PlayerWallet
    {
        public const int GambleSlots = 3;

        [Header("Şeytanın Gözü (temporary balance)")]
        [Tooltip("Price of one deal in the preparation phase after wave 1.")]
        [SerializeField, Min(1)] int gambleBasePrice = 150;
        [Tooltip("Price growth per wave: price = base x (1 + this)^(wave - 1), rounded. 0.2 = +20% per wave.")]
        [SerializeField, Min(0)] float gamblePriceGrowth = .2f;

        /// <summary>Price per deal during this preparation phase.</summary>
        public int GamblePrice => GamblePriceFor(CurrentWave);
        public int GamblePriceFor(int wave) => (int)System.Math.Clamp(System.Math.Round(gambleBasePrice * System.Math.Pow(1d + gamblePriceGrowth, Mathf.Max(0, wave - 1))), 1d, int.MaxValue);
        const int TakenBits = 0, RerolledBits = 3; // gambleState: bit slot (taken), bit 3+slot (rerolled)

        NetworkList<int> gamble; // card id per slot; empty when nothing is rolled
        readonly NetworkVariable<int> gambleState = new(), gambleRolledFor = new(), gambleVersion = new();

        void Awake()
        {
            augments = new NetworkList<int>(null, NetworkVariableReadPermission.Owner);
            gamble = new NetworkList<int>(null, NetworkVariableReadPermission.Owner);
        }

        static int CurrentWave => WaveDirector.Instance != null ? WaveDirector.Instance.Wave : 0;

        /// <summary>Three paid offers are awaiting a choice in this preparation phase.</summary>
        public bool GambleRolled => gamble.Count == GambleSlots && gambleRolledFor.Value == CurrentWave + 1;
        /// <summary>Changes with every roll, reroll and take: requests carry it so a stale click does nothing.</summary>
        public int GambleVersion => gambleVersion.Value;
        /// <summary>Card id in a slot, -1 when empty or not rolled.</summary>
        public int GambleCard(int slot) => slot >= 0 && slot < gamble.Count ? gamble[slot] : -1;
        public bool GambleTaken(int slot) => (gambleState.Value & (1 << (TakenBits + slot))) != 0;
        public bool GambleRerolled(int slot) => (gambleState.Value & (1 << (RerolledBits + slot))) != 0;

        void ResetGamble()
        {
            gamble.Clear();
            gambleState.Value = 0;
            gambleRolledFor.Value = 0;
            gambleVersion.Value++;
        }

        /// <summary>Host resolves an unfinished paid deal before the next wave.</summary>
        internal void ServerClearGamble()
        {
            if (!IsServer || (gamble.Count == 0 && gambleState.Value == 0)) return;
            if (gambleRolledFor.Value != 0 && gamble.Count == GambleSlots)
            {
                int id = gamble[Random.Range(0, GambleSlots)];
                if (id >= 0) ChangeCopies(id, 1);
            }
            ResetGamble();
        }

        bool GambleOpen(int wave) => PlayerProgression.SpendingOpen && WaveDirector.Instance != null && WaveDirector.Instance.Wave == wave;

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void RollGambleRpc(int wave)
        {
            if (!GambleOpen(wave) || GambleRolled) return;
            if (!ServerSpendWithBank(GamblePriceFor(wave))) return;
            if (augments.Count == 0) ResetAugments();
            gamble.Clear();
            for (int i = 0; i < GambleSlots; i++) gamble.Add(RandomUnused(-1));
            gambleState.Value = 0;
            gambleRolledFor.Value = wave + 1;
            gambleVersion.Value++;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void TakeGambleRpc(int slot, int wave, int version)
        {
            if (!ValidGamble(slot, wave, version)) return;
            int id = gamble[slot];
            if (id < 0) return;
            gambleState.Value |= 1 << (TakenBits + slot);
            gambleRolledFor.Value = 0;
            gambleVersion.Value++;
            ChangeCopies(id, 1);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void RerollGambleRpc(int slot, int wave, int version)
        {
            if (!ValidGamble(slot, wave, version) || GambleRerolled(slot)) return;
            gamble[slot] = RandomUnused(gamble[slot]);
            gambleState.Value |= 1 << (RerolledBits + slot);
            gambleVersion.Value++;
        }

        bool ValidGamble(int slot, int wave, int version) =>
            GambleOpen(wave) && GambleRolled && gambleVersion.Value == version && slot >= 0 && slot < GambleSlots && !GambleTaken(slot);

        AugClass MyClass()
        {
            var knight = GetComponent<KnightCombat>();
            var c = knight != null ? knight.Character : CharacterClass.Knight;
            var mine = c switch { CharacterClass.Archer => AugClass.Archer | AugClass.ArrowUser, CharacterClass.Mage => AugClass.Mage, _ => AugClass.Knight };
            if (Bonus(AugStat.ArrowNova) > 0) mine |= AugClass.ArrowUser; // Ok Fırtınası arrows use the arrow augments
            return mine;
        }

        // Every card that fits the class, minus the cards already in a slot, the one being replaced and owned single cards.
        List<int> Pool(int replacing)
        {
            var pool = new List<int>();
            var mine = MyClass();
            for (int id = 0; id < AugmentCatalog.Cards.Length; id++)
            {
                var card = AugmentCatalog.Cards[id];
                if (id == replacing || gamble.Contains(id)) continue;
                if (card.Single && Copies(id) > 0) continue;
                if (!card.FitsClass(mine)) continue;
                pool.Add(id);
            }
            return pool;
        }

        int RandomUnused(int replacing)
        {
            var pool = Pool(replacing);
            return pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : replacing;
        }
    }
}
