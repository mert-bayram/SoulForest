using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Walogamejam.Player;

namespace Walogamejam.Environment.Editor
{
    internal static class ForestPlayTest
    {
        const string TestMenu = "Tools/Walogamejam/Play From Current Scene";
        const string TestKey = "Walogamejam.PlayFromCurrentScene";

        [InitializeOnLoadMethod]
        static void InitializePlayScene() => EditorApplication.delayCall += ApplyPlayScene;

        static void ApplyPlayScene()
        {
            bool current = SessionState.GetBool(TestKey, false);
            EditorSceneManager.playModeStartScene = current ? null :
                AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_Game/Scenes/MainMenu.unity");
            Menu.SetChecked(TestMenu, current);
        }

        [MenuItem(TestMenu)]
        static void TogglePlayScene()
        {
            SessionState.SetBool(TestKey, !SessionState.GetBool(TestKey, false));
            ApplyPlayScene();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ScheduleStart() => EditorApplication.delayCall += StartFromArena;

        static void StartFromArena()
        {
            var scene = SceneManager.GetActiveScene();
            if (!Application.isPlaying || scene.path != "Assets/_Game/Scenes/ForestArena.unity" || NetworkManager.Singleton != null)
                return;

            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Player/Player.prefab");
            var ground = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Environment/Models/plane.fbx");
            if (player == null || ground == null)
            {
                Debug.LogError("ForestArena: oyuncu prefabı veya zemin modeli bulunamadı.");
                return;
            }

            Physics.SyncTransforms();
            foreach (var collider in Object.FindObjectsByType<MeshCollider>())
            {
                if (collider.gameObject.scene != scene ||
                    AssetDatabase.GetAssetPath(collider.sharedMesh) != AssetDatabase.GetAssetPath(ground))
                    continue;

                var bounds = collider.bounds;
                var origin = new Vector3(bounds.center.x, bounds.max.y + 2f, bounds.center.z);
                if (!collider.Raycast(new Ray(origin, Vector3.down), out var hit, bounds.size.y + 4f))
                    continue;

                var spawn = new GameObject("Forest playtest spawn");
                spawn.transform.position = hit.point + Vector3.up * 0.05f;
                spawn.AddComponent<PlayerSpawnPoint>();
                var host = new GameObject("Forest local playtest");
                var transport = host.AddComponent<UnityTransport>();
                var manager = host.AddComponent<NetworkManager>();
                manager.NetworkConfig = new NetworkConfig { NetworkTransport = transport, PlayerPrefab = player, EnableSceneManagement = false };
                transport.SetConnectionData(true, "127.0.0.1", 0, "127.0.0.1");
                if (!manager.StartHost()) Debug.LogError("ForestArena: yerel oyuncu başlatılamadı.");
                return;
            }
            Debug.LogError("ForestArena: plane.fbx üzerinde doğulabilecek bir Mesh Collider yüzeyi bulunamadı.");
        }
    }
}
