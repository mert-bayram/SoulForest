using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace SoulForest.Network
{
    // Owner publishes its local nickname so the host and other peers can label results.
    public sealed class PlayerName : NetworkBehaviour
    {
        readonly NetworkVariable<FixedString64Bytes> value = new(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // Host measures each client's round trip; the host itself is 0.
        readonly NetworkVariable<ushort> ping = new();
        float nextPing;

        public int PingMs => ping.Value;

        public string Value => value.Value.Length > 0 ? value.Value.ToString() : L10n.T("Oyuncu ") + (OwnerClientId + 1);

        void Update()
        {
            if (!IsSpawned || !IsServer || Time.unscaledTime < nextPing) return;
            nextPing = Time.unscaledTime + 1f;
            ulong rtt = OwnerClientId == NetworkManager.ServerClientId ? 0
                : NetworkManager.NetworkConfig.NetworkTransport.GetCurrentRtt(OwnerClientId);
            ping.Value = (ushort)System.Math.Min(rtt, ushort.MaxValue);
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;
            var nick = PlayerProfile.Nickname ?? "";
            if (nick.Length > 20) nick = nick.Substring(0, 20); // fits 64 UTF-8 bytes
            value.Value = new FixedString64Bytes(nick);
        }
    }
}
