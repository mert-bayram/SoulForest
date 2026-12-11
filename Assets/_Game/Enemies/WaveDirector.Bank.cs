using Unity.Netcode;
using UnityEngine;

namespace Walogamejam.Enemies
{
    // Shared team bank (GAME_DESIGN "Hazırlık, shop, eklenti, banka"). Host writes, everyone reads.
    // Lives on the arena's WaveDirector so there is exactly one per match; reset when wave 1 starts.
    public sealed partial class WaveDirector
    {
        readonly NetworkVariable<int> bank = new();

        public int Bank => bank.Value;

        // Host only. Returns the amount actually moved (clamped to what is available).
        public int ServerBankDeposit(int amount)
        {
            if (!IsServer || amount <= 0) return 0;
            bank.Value += amount;
            return amount;
        }

        public int ServerBankWithdraw(int amount)
        {
            if (!IsServer || amount <= 0) return 0;
            amount = Mathf.Min(amount, bank.Value);
            bank.Value -= amount;
            return amount;
        }

        void ServerResetBank()
        {
            if (IsServer) bank.Value = 0;
        }
    }
}
