using System;
using Unity.Netcode;
using UnityEngine;

namespace SoulForest.Economy
{
    // Single source of a player's match gold and XP (CONTRACTS.md, C-ECONOMY).
    // Host writes, everyone reads. Stat panel / shop (weapons, Şeytanın Gözü) / bank read from here and spend through the host methods.
    public sealed partial class PlayerWallet : NetworkBehaviour
    {
        readonly NetworkVariable<int> gold = new();
        readonly NetworkVariable<int> xp = new();

        // Host-side sub-unit remainders so equal splits do not lose value to rounding (rounding rule TBD).
        float goldCarry, xpCarry;

        public static PlayerWallet Local { get; private set; }
        // Any wallet's gold or XP changed (every peer). Argument is the wallet that changed.
        public static event Action<PlayerWallet> Changed;

        public int Gold => gold.Value;
        public int Xp => xp.Value;

        // Personal multipliers applied to the player's own share (items/add-ons set these on the host later).
        public float GoldMultiplier { get; set; } = 1f;
        public float XpMultiplier { get; set; } = 1f;

        public override void OnNetworkSpawn()
        {
            if (IsOwner) Local = this;
            augments.OnListChanged += AugmentsChanged;
            effectsDirty = true;
            gold.OnValueChanged += Notify;
            xp.OnValueChanged += Notify;
        }

        public override void OnNetworkDespawn()
        {
            augments.OnListChanged -= AugmentsChanged;
            gold.OnValueChanged -= Notify;
            xp.OnValueChanged -= Notify;
            if (Local == this) Local = null;
        }

        void Notify(int previous, int current) => Changed?.Invoke(this);

        public static PlayerWallet For(ulong clientId)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null) return null;
            if (nm.IsServer)
                return nm.ConnectedClients.TryGetValue(clientId, out var c) && c.PlayerObject != null ? c.PlayerObject.GetComponent<PlayerWallet>() : null;
            foreach (var wallet in FindObjectsByType<PlayerWallet>(FindObjectsInactive.Exclude))
                if (wallet.OwnerClientId == clientId) return wallet;
            return null;
        }

        // Host only: adds already-split amounts; the personal multiplier is applied here.
        public void ServerAdd(float goldShare, float xpShare)
        {
            if (!IsServer) return;
            float goldMul = GoldMultiplier;
            // Ruh Değişimi solo: no team mate to swap with, so the cost is -15% gold per copy instead (CONTENT_CATALOG).
            int swaps = Bonus(AugStat.Swap);
            if (swaps > 0 && NetworkManager.ConnectedClientsList.Count <= 1) goldMul *= Mathf.Max(0f, 1f - .15f * swaps);
            goldCarry += goldShare * goldMul;
            var combat = GetComponent<SoulForest.Combat.KnightCombat>();
            float weaponXp = combat != null && combat.Weapon == SoulForest.Combat.WeaponKind.Starwand ? 1.2f : 1f;
            xpCarry += xpShare * XpMultiplier * weaponXp;
            int g = Mathf.FloorToInt(goldCarry), x = Mathf.FloorToInt(xpCarry);
            goldCarry -= g;
            xpCarry -= x;
            if (g != 0) gold.Value += g;
            if (x != 0) xp.Value += x;
        }

        // Host only: shop/bank spending. False when there is not enough gold.
        public bool ServerSpendGold(int amount)
        {
            if (!IsServer || amount < 0 || gold.Value < amount) return false;
            gold.Value -= amount;
            return true;
        }

        public void ServerReset()
        {
            if (!IsServer) return;
            ResetAugments();
            GetComponent<SoulForest.Combat.KnightCombat>()?.ServerResetWeaponShop();
            gold.Value = 0;
            xp.Value = 0;
            goldCarry = xpCarry = 0;
            GoldMultiplier = XpMultiplier = 1f;
        }

        // Host only: equal split between connected players (down players included), then each personal multiplier.
        public static void ServerShare(float totalGold, float totalXp)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer || (totalGold <= 0 && totalXp <= 0)) return;
            int count = 0;
            foreach (var client in nm.ConnectedClientsList)
                if (client.PlayerObject != null && client.PlayerObject.GetComponent<PlayerWallet>() != null) count++;
            if (count == 0) return;
            foreach (var client in nm.ConnectedClientsList)
            {
                var wallet = client.PlayerObject != null ? client.PlayerObject.GetComponent<PlayerWallet>() : null;
                if (wallet != null) wallet.ServerAdd(totalGold / count, totalXp / count);
            }
        }

        public static void ServerResetAll()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer) return;
            foreach (var client in nm.ConnectedClientsList)
                if (client.PlayerObject != null && client.PlayerObject.TryGetComponent<PlayerWallet>(out var wallet)) wallet.ServerReset();
        }
    }
}
