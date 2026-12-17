#if UNITY_EDITOR || DEBUG
using UnityEngine;
using UnityEngine.InputSystem;
using SoulForest.Economy;

namespace SoulForest.UI
{
    // Test panel for augments. Turned off (2026-12-12): it is no longer created, so F9 does nothing in any match, in the
    // Editor or in a build. To use it again locally, put back [RuntimeInitializeOnLoadMethod(AfterSceneLoad)] on Create.
    // Every card can be given (+) or removed (−) at any time, and gold can be added; goes through the host like a pick.
    public sealed class AugmentDebugPanel : MonoBehaviour
    {
        static AugmentDebugPanel instance;
        bool open;
        Vector2 scroll;

        static void Create()
        {
            if (instance != null) return;
            var go = new GameObject("Augment debug panel (F9)") { hideFlags = HideFlags.DontSave };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<AugmentDebugPanel>();
        }

        void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.f9Key.wasPressedThisFrame) return;
            if (!open && PlayerWallet.Local == null) return;
            open = !open;
            UIPointer.PanelOpen = open;
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
        }

        void OnGUI()
        {

            GameFont.Apply();
            var wallet = PlayerWallet.Local;
            if (!open || wallet == null) return;
            GUILayout.BeginArea(new Rect(10, 10, 560, Screen.height - 20), GUI.skin.box);
            GUILayout.Label(L10n.T("Eklenti test paneli (F9) — yalnız Editor/Development"));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L10n.T("+1000 altın"))) wallet.DebugAddGoldRpc(1000);
            if (GUILayout.Button(L10n.T("+10000 altın"))) wallet.DebugAddGoldRpc(10000);
            GUILayout.EndHorizontal();
            scroll = GUILayout.BeginScrollView(scroll);
            foreach (int id in AugmentCatalog.ActiveIds)
            {
                var card = AugmentCatalog.Cards[id];
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{id}. {L10n.T(card.Name)} ×{wallet.Copies(id)}", GUILayout.Width(250));
                if (GUILayout.Button("+", GUILayout.Width(30))) wallet.DebugGrantAugmentRpc(id, 1);
                if (GUILayout.Button("−", GUILayout.Width(30))) wallet.DebugGrantAugmentRpc(id, -1);
                GUILayout.Label(card.Effect, GUILayout.Width(220));
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
#endif
