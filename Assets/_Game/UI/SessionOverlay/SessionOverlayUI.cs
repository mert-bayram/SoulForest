using UnityEngine;
using UnityEngine.UIElements;
using Walogamejam.Network;

namespace Walogamejam.UI
{
    /// <summary>
    /// In-session overlay: shows the room code (selectable + copy button) and a leave button.
    /// Child of the session NetworkManager, so it survives scene changes.
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    public class SessionOverlayUI : MonoBehaviour
    {
        PanelRenderer panelRenderer;
        GameSession session;
        int uiVersion = -1;

        VisualElement panel;
        Label modeLabel;
        VisualElement codeRow;
        TextField codeField;
        Button leaveButton;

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
            Refresh();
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
            panel.style.display = mode == GameSession.Mode.None || session.InLobby ? DisplayStyle.None : DisplayStyle.Flex;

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
