using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace SoulForest.Network
{
    /// <summary>
    /// Temporary local test UI: Host / Client buttons over Unity Transport (127.0.0.1).
    /// Only for opening the test scene directly. When the scene is loaded from the main menu,
    /// a session NetworkManager already exists, so this test NetworkManager removes itself.
    /// </summary>
    [RequireComponent(typeof(NetworkManager))]
    public class NetworkTestHUD : MonoBehaviour
    {
        [SerializeField] string address = "127.0.0.1";
        [SerializeField] ushort port = 7777;

        bool IsDuplicate => NetworkManager.Singleton != null && NetworkManager.Singleton != GetComponent<NetworkManager>();

        void Awake()
        {
            if (IsDuplicate)
                Destroy(gameObject);
        }

        void OnGUI()
        {

            SoulForest.UI.GameFont.Apply();
            var nm = NetworkManager.Singleton;
            if (nm == null || IsDuplicate)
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
                    GUILayout.Label(L10n.F("Bağlı: {0}", nm.ConnectedClientsIds.Count));
                GUILayout.Label(L10n.T("Esc: imleç serbest, tık: kilitle"));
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
