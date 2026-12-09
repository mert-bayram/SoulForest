using UnityEngine;
using UnityEngine.UIElements;
using Walogamejam.Network;

namespace Walogamejam.UI
{
    /// <summary>Main menu controller: nickname, Host, Join by code, Single Player. Visuals live in MainMenu.uxml/uss.</summary>
    [RequireComponent(typeof(PanelRenderer))]
    public class MainMenuUI : MonoBehaviour
    {
        PanelRenderer panelRenderer;
        int uiVersion = -1;

        TextField nicknameField;
        TextField joinCodeField;
        Button hostButton;
        Button joinButton;
        Button singleButton;
        Button quitButton;
        Label statusLabel;

        public VisualElement Root { get; private set; }

        void Awake() => panelRenderer = GetComponent<PanelRenderer>();

        void OnEnable()
        {
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            panelRenderer.RegisterUIReloadCallback(OnUIReload);
        }

        void OnDisable() => panelRenderer.UnregisterUIReloadCallback(OnUIReload);

        void OnUIReload(PanelRenderer renderer, VisualElement root, int version)
        {
            if (version == uiVersion)
                return;
            uiVersion = version;
            Root = root;

            nicknameField = root.Q<TextField>("nickname");
            joinCodeField = root.Q<TextField>("join-code");
            hostButton = root.Q<Button>("host-button");
            joinButton = root.Q<Button>("join-button");
            singleButton = root.Q<Button>("single-button");
            quitButton = root.Q<Button>("quit-button");
            statusLabel = root.Q<Label>("status");

            nicknameField.maxLength = PlayerProfile.MaxNicknameLength;
            nicknameField.SetValueWithoutNotify(PlayerProfile.Nickname);
            nicknameField.RegisterValueChangedCallback(e => PlayerProfile.Nickname = e.newValue);

            hostButton.clicked += OnHostClicked;
            joinButton.clicked += OnJoinClicked;
            singleButton.clicked += OnSingleClicked;
            quitButton.clicked += Application.Quit;

            var pending = GameSession.PendingMenuMessage;
            GameSession.PendingMenuMessage = null;
            SetStatus(pending, isError: !string.IsNullOrEmpty(pending));
            SetInteractable(true);
        }

        public async void OnHostClicked()
        {
            if (!TryBegin(out var session, "Oda açılıyor..."))
                return;
            var error = await session.HostAsync();
            if (this != null)
                Finish(error);
        }

        public async void OnJoinClicked()
        {
            if (!TryBegin(out var session, "Odaya bağlanılıyor..."))
                return;
            var error = await session.JoinAsync(joinCodeField.value);
            if (this != null) // on success the game scene replaced the menu
                Finish(error);
        }

        public void OnSingleClicked()
        {
            if (!TryBegin(out var session, "Yükleniyor..."))
                return;
            Finish(session.StartSinglePlayer());
        }

        bool TryBegin(out GameSession session, string status)
        {
            session = GameSession.Instance;
            if (session == null)
            {
                SetStatus("NetworkManager/GameSession sahnede yok.", isError: true);
                return false;
            }
            if (string.IsNullOrWhiteSpace(nicknameField.value))
            {
                SetStatus("Önce bir nickname gir.", isError: true);
                return false;
            }
            PlayerProfile.Nickname = nicknameField.value;
            SetInteractable(false);
            SetStatus(status, isError: false);
            return true;
        }

        void Finish(string error)
        {
            if (error == null)
                return; // scene change in progress
            SetStatus(error, isError: true);
            SetInteractable(true);
        }

        void SetInteractable(bool value)
        {
            nicknameField.SetEnabled(value);
            joinCodeField.SetEnabled(value);
            hostButton.SetEnabled(value);
            joinButton.SetEnabled(value);
            singleButton.SetEnabled(value);
        }

        void SetStatus(string text, bool isError)
        {
            statusLabel.text = text ?? string.Empty;
            statusLabel.EnableInClassList("error", isError);
        }
    }
}
