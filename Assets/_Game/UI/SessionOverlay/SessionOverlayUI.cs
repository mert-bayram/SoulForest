using UnityEngine;
using UnityEngine.UIElements;
using SoulForest.Network;

namespace SoulForest.UI
{
    // The shop owns the cursor. Its gear opens the same settings controls as the main menu.
    [RequireComponent(typeof(PanelRenderer))]
    public class SessionOverlayUI : MonoBehaviour
    {
        internal static SessionOverlayUI Instance { get; private set; }
        bool shopVisible;
        PanelRenderer panelRenderer;
        GameSession session;
        int uiVersion = -1;

        Button gear;
        VisualElement codeRow;
        TextField codeField;
        Button leaveButton;
        VisualElement settingsPanel;
        Label settingsStatus;
        SettingsPage settings;
        KeyBindingsPage keys;

        public VisualElement Root { get; private set; }

        void Awake()
        {
            panelRenderer = GetComponent<PanelRenderer>();
            session = GetComponentInParent<GameSession>();
        }

        void OnEnable()
        {
            Instance = this;
            panelRenderer.RegisterUIReloadCallback(OnUIReload);
            if (session != null)
                session.Changed += Refresh;
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            shopVisible = false;
            panelRenderer.UnregisterUIReloadCallback(OnUIReload);
            if (session != null)
                session.Changed -= Refresh;
            CloseSettings();
        }

        void OnUIReload(PanelRenderer renderer, VisualElement root, int version)
        {
            if (version == uiVersion)
                return;
            uiVersion = version;
            Root = root;

            gear = root.Q<Button>("settings-button");
            codeRow = root.Q("code-row");
            codeField = root.Q<TextField>("code");
            leaveButton = root.Q<Button>("leave-button");

            codeField.isReadOnly = true; // still selectable for Ctrl+C
            root.Q<Button>("copy-button").clicked += CopyCode;
            leaveButton.clicked += Leave;

            settingsPanel = root.Q("settings-panel");
            MenuSkin.StyleScrollbar(root.Q<ScrollView>("settings-scroll"));
            settingsStatus = root.Q<Label>("settings-status");
            settings = new SettingsPage(root.Q("settings"));
            keys = new KeyBindingsPage(root.Q("bindings"), text => settingsStatus.text = text ?? "");
            gear.clicked += ToggleSettings;
            root.Q<Button>("settings-close").clicked += CloseSettings;
            root.Q<Button>("reset-keys").clicked += () => keys.ResetAll();
            settingsPanel.style.display = DisplayStyle.None;
            UISounds.Attach(root);
            Refresh();
        }

        internal void SetShopVisible(bool visible)
        {
            shopVisible = visible;
            Refresh();
        }

        // Both IMGUI (before the shop matrix) and UI Toolkit use top-left screen coordinates.
        internal bool GearContains(Vector2 position) =>
            shopVisible && !UIPointer.SettingsOpen && gear?.panel != null &&
            gear.worldBound.Contains(RuntimePanelUtils.ScreenToPanel(gear.panel, position));

        internal void BackToShop()
        {
            if (keys?.Listening != true) CloseSettings();
        }

        public void ToggleSettings()
        {
            if (settingsPanel == null || !shopVisible) return;
            if (UIPointer.SettingsOpen) { CloseSettings(); return; }
            settings.Build();
            keys.Build();
            settingsStatus.text = "";
            gear.style.display = DisplayStyle.None;
            settingsPanel.style.display = DisplayStyle.Flex;
            Root.Q<ScrollView>("settings-scroll").scrollOffset = Vector2.zero;
            UIPointer.SettingsOpen = true;
        }

        public void CloseSettings()
        {
            keys?.Cancel();
            if (settingsPanel != null) settingsPanel.style.display = DisplayStyle.None;
            if (UIPointer.SettingsOpen) GameSettings.Flush();
            UIPointer.SettingsOpen = false;
            if (gear != null) gear.style.display = shopVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void CopyCode()
        {
            var code = session != null ? session.SessionCode : null;
            if (!string.IsNullOrEmpty(code))
                GUIUtility.systemCopyBuffer = code;
        }

        public async void Leave()
        {
            if (session != null && session.IsBusy) return;
            SetShopVisible(false);
            if (session != null)
                await session.LeaveAsync();
#if UNITY_EDITOR
            else
            {
                // ForestPlayTest starts a local host without a GameSession.
                var host = Unity.Netcode.NetworkManager.Singleton;
                if (host != null)
                {
                    host.Shutdown();
                    await System.Threading.Tasks.Task.Yield();
                    if (host != null) Destroy(host.gameObject);
                }
                if (this != null && Application.isPlaying)
                    UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
            }
#endif
        }

        void Refresh()
        {
            if (gear == null) return;
            if (session != null && (session.CurrentMode == GameSession.Mode.None || session.InLobby))
                shopVisible = false;
            if (!shopVisible) CloseSettings();
            gear.style.display = shopVisible && !UIPointer.SettingsOpen ? DisplayStyle.Flex : DisplayStyle.None;

            var code = session != null ? session.SessionCode : null;
            codeRow.style.display = string.IsNullOrEmpty(code) ? DisplayStyle.None : DisplayStyle.Flex;
            codeField.SetValueWithoutNotify(code ?? string.Empty);
            leaveButton.SetEnabled(session == null || !session.IsBusy);
        }
    }
}
