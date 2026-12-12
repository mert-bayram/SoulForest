#if UNITY_EDITOR || DEBUG
using UnityEngine;
using UnityEngine.InputSystem;
using Walogamejam.Economy;

namespace Walogamejam.UI
{
    // Test panel for augments (Editor and Development builds only). F9 opens it during a match: every card can be
    // given (+) or removed (−) at any time, even mid-wave, and gold can be added. Goes through the host like a pick,
    // so instant effects, team effects and class rules behave as in play (class filter only applies to draws).
    public sealed class AugmentDebugPanel : MonoBehaviour
    {
        static AugmentDebugPanel instance;
        bool open;
        Vector2 scroll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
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
            var wallet = PlayerWallet.Local;
            if (!open || wallet == null) return;
            GUILayout.BeginArea(new Rect(10, 10, 560, Screen.height - 20), GUI.skin.box);
            GUILayout.Label("Eklenti test paneli (F9) — yalnız Editor/Development");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1000 altın")) wallet.DebugAddGoldRpc(1000);
            if (GUILayout.Button("+10000 altın")) wallet.DebugAddGoldRpc(10000);
            GUILayout.EndHorizontal();
            scroll = GUILayout.BeginScrollView(scroll);
            for (int id = 0; id < AugmentCatalog.Cards.Length; id++)
            {
                var card = AugmentCatalog.Cards[id];
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{id}. {card.Name} ({AugmentCatalog.Tiers[card.Tier]}) ×{wallet.Copies(id)}", GUILayout.Width(250));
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
