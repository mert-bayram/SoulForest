using Unity.Netcode;
using UnityEngine;
using Walogamejam.Enemies;

namespace Walogamejam.Economy
{
    // Team bank moves (only between waves, through the shop). Purchases are made with personal gold; when that
    // is short, the missing part is withdrawn from the bank first (ServerSpendWithBank).
    public sealed partial class PlayerWallet
    {
        /// <summary>Deposit / withdraw amount meaning "everything".</summary>
        public const int BankAll = int.MaxValue;

        public static int BankGold => WaveDirector.Instance != null && WaveDirector.Instance.IsSpawned ? WaveDirector.Instance.Bank : 0;
        public static bool BankOpen => PlayerProgression.SpendingOpen;

        /// <summary>Personal gold plus the bank: what a purchase can use.</summary>
        public int Spendable => Gold + BankGold;

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void DepositRpc(int amount)
        {
            if (!BankOpen || amount <= 0) return;
            amount = Mathf.Min(amount, gold.Value);
            if (amount <= 0) return;
            gold.Value -= amount;
            WaveDirector.Instance.ServerBankDeposit(amount);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void WithdrawRpc(int amount)
        {
            if (!BankOpen || amount <= 0) return;
            gold.Value += WaveDirector.Instance.ServerBankWithdraw(amount);
        }

        // Host only: spend personal gold, withdrawing the shortfall from the bank first. False (nothing moved) if both together are short.
        // Host: gives back a cancelled purchase (turret placement); the bank part returns to the bank.
        public void ServerRefund(int personal, int fromBank)
        {
            if (!IsServer) return;
            if (personal > 0) gold.Value += personal;
            if (fromBank > 0) WaveDirector.Instance?.ServerBankDeposit(fromBank);
        }

        public bool ServerSpendWithBank(int amount)
        {
            if (!IsServer || amount < 0) return false;
            int missing = amount - gold.Value;
            if (missing > 0)
            {
                if (!BankOpen || BankGold < missing) return false;
                gold.Value += WaveDirector.Instance.ServerBankWithdraw(missing);
            }
            if (!ServerSpendGold(amount)) return false;
            PurchaseConfirmedRpc();
            return true;
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        void PurchaseConfirmedRpc()
        {
            Walogamejam.Audio.AudioManager.Play2D(Walogamejam.Audio.SoundId.ShopBuy);
        }
    }
}
