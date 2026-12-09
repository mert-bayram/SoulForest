using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Walogamejam.Network
{
    /// <summary>
    /// Temporary local test UI: Host / Client buttons over Unity Transport (127.0.0.1).
    /// Replaced later by the real menu + Relay session.
    /// </summary>
    [RequireComponent(typeof(NetworkManager))]
    public class NetworkTestHUD : MonoBehaviour
    {
        [SerializeField] string address = "127.0.0.1";
        [SerializeField] ushort port = 7777;

        void OnGUI()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null)
                return;

            GUILayout.BeginArea(new Rect(10, 10, 220, 160), GUI.skin.box);
            if (!nm.IsClient && !nm.IsServer)
            {
                address = GUILayout.TextField(address);
                if (GUILayout.Button("Host"))
                {
                    Configure(nm);
                    nm.StartHost();
                }
                if (GUILayout.Button("Client"))
                {
                    Configure(nm);
                    nm.StartClient();
                }
            }
            else
            {
                GUILayout.Label(nm.IsHost ? "Host" : nm.IsServer ? "Server" : "Client");
                GUILayout.Label($"ClientId: {nm.LocalClientId}");
                if (nm.IsServer)
                    GUILayout.Label($"Bağlı: {nm.ConnectedClientsIds.Count}");
                GUILayout.Label("Esc: imleç serbest, tık: kilitle");
                if (GUILayout.Button("Shutdown"))
                    nm.Shutdown();
            }
            GUILayout.EndArea();
        }

        void Configure(NetworkManager nm)
        {
            if (nm.NetworkConfig.NetworkTransport is UnityTransport utp)
                utp.SetConnectionData(address, port);
        }
    }
}
