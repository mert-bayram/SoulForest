using System;
using Unity.Netcode;
using UnityEngine;
using Walogamejam.Enemies;

namespace Walogamejam.Economy
{
    public enum OfferAction : byte { Buy, Lock, Reroll }

    public struct ShopOffer : INetworkSerializable, IEquatable<ShopOffer>
    {
        public int Item, Revision;
        public bool Locked, Rerolled;
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref Item);
            s.SerializeValue(ref Revision);
            s.SerializeValue(ref Locked);
            s.SerializeValue(ref Rerolled);
        }
        public bool Equals(ShopOffer other) => Revision == other.Revision && Item == other.Item &&
            Locked == other.Locked && Rerolled == other.Rerolled;
    }

    public sealed partial class PlayerWallet
    {
        public const int SlotCount = 4;
        public static readonly string[] ItemNames = { "Kızıl diken", "Ay taşı", "Kabuk tılsımı" };
        public static readonly string[] Effects = { "+%15 normal saldırı, −5 azami mana", "+20 azami mana, −5 azami can", "+20 azami can, −%5 normal saldırı" };
        static readonly int[] Prices = { 180, 120, 150 };
        NetworkList<ShopOffer> offers;
        NetworkList<int> stacks;
        readonly NetworkVariable<int> paidRolls = new();
        int refreshedWave;
        public int OfferCount => offers.Count;
        public ShopOffer Offer(int slot) => offers[slot];
        public int Stacks(int item) => item < stacks.Count ? stacks[item] : 0;
        public static int Price(int item) => Prices[item];
        public int ItemPrice(int item) => ScalePrice(Prices[item], AugStat.ItemPrice);
        public int RollPrice => 30 + Mathf.FloorToInt(20 * Mathf.Log(1 + paidRolls.Value));

        void Awake()
        {
            augments = new NetworkList<int>(null, NetworkVariableReadPermission.Owner);
            choices = new NetworkList<int>(null, NetworkVariableReadPermission.Owner);
            offers = new NetworkList<ShopOffer>();
            stacks = new NetworkList<int>();
        }

        void ResetShop()
        {
            refreshedWave = 0;
            offers.Clear();
            stacks.Clear();
            for (int i = 0; i < Prices.Length; i++) stacks.Add(0);
            paidRolls.Value = 0;
        }

        void Update()
        {
            if (!IsSpawned || !IsServer || !PlayerProgression.SpendingOpen) return;
            int wave = WaveDirector.Instance.Wave;
            if (refreshedWave == wave) return;
            if (stacks.Count == 0) ResetShop();
            refreshedWave = wave;
            paidRolls.Value = 0;
            for (int i = 0; i < SlotCount; i++)
            {
                var offer = i < offers.Count ? offers[i] : default;
                if (!offer.Locked) offer.Item = UnityEngine.Random.Range(0, Prices.Length);
                offer.Rerolled = false;
                offer.Revision++;
                if (i < offers.Count) offers[i] = offer;
                else offers.Add(offer);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void ChangeOfferRpc(int slot, int revision, OfferAction action)
        {
            if (!PlayerProgression.SpendingOpen || refreshedWave != WaveDirector.Instance.Wave ||
                slot < 0 || slot >= offers.Count) return;
            var offer = offers[slot];
            if (offer.Revision != revision || offer.Item < 0) return;
            switch (action)
            {
                case OfferAction.Buy:
                    if (!ServerSpendWithBank(ItemPrice(offer.Item))) return;
                    stacks[offer.Item]++;
                    GetComponent<PlayerProgression>().ServerApply();
                    offer.Item = -1;
                    offer.Locked = false;
                    break;
                case OfferAction.Lock:
                    offer.Locked = !offer.Locked;
                    break;
                case OfferAction.Reroll:
                    if (offer.Locked) return;
                    if (offer.Rerolled)
                    {
                        if (!ServerSpendGold(RollPrice)) return;
                        paidRolls.Value++;
                    }
                    offer.Rerolled = true;
                    offer.Item = (offer.Item + UnityEngine.Random.Range(1, Prices.Length)) % Prices.Length;
                    break;
                default: return;
            }
            offer.Revision++;
            offers[slot] = offer;
        }
    }
}
