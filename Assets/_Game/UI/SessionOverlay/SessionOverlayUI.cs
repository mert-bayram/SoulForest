using UnityEngine;
using UnityEngine.UIElements;
using SoulForest.Network;

namespace SoulForest.UI
{
    /// <summary>
    /// In-session overlay: shows the room code (selectable + copy button) and a leave button.
    /// Child of the session NetworkManager, so it survives scene changes.
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    public class SessionOverlayUI : MonoBehaviour
    {
        // In-session overlay also opens the "Ayarlar" panel (same controls as the main menu settings page).
        PanelRenderer panelRenderer;
        GameSession session;
        int uiVersion = -1;

        VisualElement panel;
        Label modeLabel;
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
            panelRenderer.RegisterUIReloadCallback(OnUIReload);
            if (session != null)
                session.Changed += Refresh;
        }

        void OnDisable()
        {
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

            panel = root.Q("session-overlay");
            modeLabel = root.Q<Label>("mode");
            codeRow = root.Q("code-row");
            codeField = root.Q<TextField>("code");
            leaveButton = root.Q<Button>("leave-button");

            UIPointer.Track(panel); // clicks on the overlay must not re-lock the cursor
            codeField.isReadOnly = true; // still selectable for Ctrl+C
            root.Q<Button>("copy-button").clicked += CopyCode;
            leaveButton.clicked += Leave;

            settingsPanel = root.Q("settings-panel");
            MenuSkin.StyleScrollbar(settingsPanel as ScrollView);
            settingsStatus = root.Q<Label>("settings-status");
            UIPointer.Track(settingsPanel);
            settings = new SettingsPage(root.Q("settings"));
            keys = new KeyBindingsPage(root.Q("bindings"), text => settingsStatus.text = text ?? "");
            root.Q<Button>("settings-button").clicked += ToggleSettings;
            root.Q<Button>("settings-close").clicked += CloseSettings;
            root.Q<Button>("reset-keys").clicked += () => keys.ResetAll();
            settingsPanel.style.display = DisplayStyle.None;
            UISounds.Attach(root);
            Refresh();
        }

        public void ToggleSettings()
        {
            if (settingsPanel == null) return;
            if (UIPointer.SettingsOpen) { CloseSettings(); return; }
            settings.Build();
            keys.Build();
            settingsStatus.text = "";
            settingsPanel.style.display = DisplayStyle.Flex;
            UIPointer.SettingsOpen = true;
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
        }

        public void CloseSettings()
        {
            keys?.Cancel();
            if (settingsPanel != null) settingsPanel.style.display = DisplayStyle.None;
            if (UIPointer.SettingsOpen) GameSettings.Flush();
            UIPointer.SettingsOpen = false;
        }

        public void CopyCode()
        {
            var code = session != null ? session.SessionCode : null;
            if (!string.IsNullOrEmpty(code))
                GUIUtility.systemCopyBuffer = code;
        }

        public async void Leave()
        {
            if (session != null && !session.IsBusy)
                await session.LeaveAsync();
        }

        void Refresh()
        {
            if (panel == null)
                return;

            var mode = session != null ? session.CurrentMode : GameSession.Mode.None;
            bool hidden = mode == GameSession.Mode.None || session.InLobby;
            panel.style.display = hidden ? DisplayStyle.None : DisplayStyle.Flex;
            if (hidden) CloseSettings();

            modeLabel.text = mode switch
            {
                GameSession.Mode.Host => "Host: arkadaşlarına bu kodu gönder",
                GameSession.Mode.Client => "Bağlı",
                GameSession.Mode.SinglePlayer => "Single Player",
                _ => string.Empty,
            };

            var code = session != null ? session.SessionCode : null;
            codeRow.style.display = string.IsNullOrEmpty(code) ? DisplayStyle.None : DisplayStyle.Flex;
            codeField.SetValueWithoutNotify(code ?? string.Empty);
            leaveButton.SetEnabled(session != null && !session.IsBusy);
        }
    }
}
