using Unity.Collections;
using Unity.Netcode;

namespace Walogamejam.Network
{
    // Owner publishes its local nickname so the host and other peers can label results.
    public sealed class PlayerName : NetworkBehaviour
    {
        readonly NetworkVariable<FixedString64Bytes> value = new(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public string Value => value.Value.Length > 0 ? value.Value.ToString() : "Oyuncu " + (OwnerClientId + 1);

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;
            var nick = PlayerProfile.Nickname ?? "";
            if (nick.Length > 20) nick = nick.Substring(0, 20); // fits 64 UTF-8 bytes
            value.Value = new FixedString64Bytes(nick);
        }
    }
}
