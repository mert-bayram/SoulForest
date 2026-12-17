using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using SoulForest.Economy;
using SoulForest.Network;

namespace SoulForest.UI
{
    [ExecuteAlways, RequireComponent(typeof(PanelRenderer))]
    public class MainMenuUI : MonoBehaviour
    {
        PanelRenderer panel;
        string page;
        bool working;
        string rosterKey;
        KeyBindingsPage keys;
        SettingsPage settings;
        CodexPage codex;
        string progressReturn = "play";
        string settingsReturn = "home";
        bool rebindLastFrame;
        const string SoloPickKey = "menu.soloPick";
        static readonly string[] Pages = { "home", "menu", "play", "multi", "create", "find", "lobby", "keys", "progress", "codex" };
        public VisualElement Root { get; private set; }
        GameSession Session => GameSession.Instance;
        T Get<T>(string name) where T : VisualElement => Root.Q<T>(name);
        Button Btn(string name) => Get<Button>(name);
        void OnEnable()
        {
            panel = GetComponent<PanelRenderer>();
            if (Application.IsPlaying(gameObject))
            {
                UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocaleChanged += OnLanguageChanged;
                UnityEngine.Cursor.lockState = CursorLockMode.None;
                UnityEngine.Cursor.visible = true;
            }
            panel.RegisterUIReloadCallback(Build);
        }
        void OnDisable()
        {
            UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocaleChanged -= OnLanguageChanged;
            if (panel) panel.UnregisterUIReloadCallback(Build);
            keys?.Cancel();
        }

        void LocalizeLabels()
        {
            Root.Q<TextField>("nickname").textEdition.placeholder = L10n.T("Oyuncu adı");
            Root.Q<Button>("play-page").text = L10n.T("Oyna");
            Root.Q<Button>("quit-button").text = L10n.T("Çıkış");
            Root.Q<Button>("game-modes").text = L10n.T("Oyna");
            Root.Q<Button>("codex-page").text = L10n.T("Kodeks");
            Root.Q<Button>("menu-back").text = L10n.T("Geri");
            Root.Q<Label>("class-label").text = L10n.T("Karakter");
            Root.Q<Button>("single-button").text = L10n.T("Tek oyunculu");
            Root.Q<Button>("multi-page").text = L10n.T("Çok oyunculu");
            Root.Q<Button>("progress-page").text = L10n.T("Kalıcı gelişim");
            Root.Q<Button>("create-page").text = L10n.T("Maç oluştur");
            Root.Q<Button>("find-page").text = L10n.T("Maça gir");
            Root.Q<Toggle>("private").label = L10n.T("Özel oda (yalnızca kodla)");
            Root.Q<DropdownField>("region").label = L10n.T("Sunucu bölgesi");
            Root.Q<Button>("host-button").text = L10n.T("Lobiyi oluştur");
            Root.Q<Label>("join-label").text = L10n.T("Kodla gir");
            Root.Q<Button>("join-button").text = L10n.T("Katıl");
            Root.Q<Label>("rooms-label").text = L10n.T("Açık maçlar");
            Root.Q<Button>("refresh").text = L10n.T("Yenile");
            Root.Q<Label>("rooms-empty").text = L10n.T("Açık maç yok");
            Root.Q<Label>("members-label").text = L10n.T("Oyuncular");
            Root.Q<Label>("start-class-label").text = L10n.T("Başlangıç karakteri");
            Root.Q<Label>("match-options-label").text = L10n.T("Maç ayarları");
            Root.Q<Toggle>("friendly").label = L10n.T("Dost ateşi");
            Root.Q<Button>("lobby-progress").text = L10n.T("Kalıcı gelişim");
            Root.Q<Button>("leave").text = L10n.T("Lobiden ayrıl");
            Root.Q<Label>("bindings-label").text = L10n.T("Tuş ayarları");
            Root.Q<Label>("bindings-note").text = L10n.T("Değiştirmek için tuşa tıkla, sonra yeni tuşa bas. Ayarlar yalnız bu bilgisayarda saklanır.");
            Root.Q<Button>("reset-keys").text = L10n.T("Varsayılana dön");
            Root.Q<Label>("progress-note").text = L10n.T("Maç sonunda verdiğin hasar ve ayakta kaldığın süreden kalıcı XP kazanırsın. Bonuslar sonraki maçlarda uygulanır; yalnız bu bilgisayarda saklanır.");
            Root.Q<Button>("back").text = L10n.T("Geri");
            Root.Q<Button>("keys-page").tooltip = L10n.T("Ayarlar");
            Root.Q<TextField>("nickname").tooltip = L10n.T("Oyuncu adı");
        }

        void OnLanguageChanged(UnityEngine.Localization.Locale locale)
        {
            if (Root == null || settings == null) return;
            LocalizeLabels();
            LayoutPage(Root, page, Parent(page) != null);
            rosterKey = null;
            if (page != "keys") return;
            Status(null);
            settings.Build();
            keys.Build();
        }

        void Build(PanelRenderer renderer, VisualElement root, int version)
        {
            // In Edit Mode only draw the landing page. No session, input or profile callbacks.
            if (!Application.IsPlaying(gameObject))
            {
                MenuSkin.Init(root, watchForChanges: false);
                LayoutPage(root, "home", false);
                return;
            }
            if (Root == root) return;
            Root = root;
            LocalizeLabels();
            var nick = Get<TextField>("nickname");
            nick.SetValueWithoutNotify(PlayerProfile.Nickname);
            nick.RegisterValueChangedCallback(e => PlayerProfile.Nickname = e.newValue);
            Btn("play-page").clicked += () => { if (HasName()) Show("menu"); };
            Btn("game-modes").clicked += () => Show("play");
            Btn("multi-page").clicked += () => Show("multi");
            Btn("solo-pick").clicked += () => { PlayerPrefs.SetInt(SoloPickKey, (SoloPick + 1) % GameSession.Picks.Length); ShowSoloPick(); };
            Btn("create-page").clicked += () => { if (HasName()) { Show("create"); RefreshRegions(); } };
            Get<DropdownField>("region").RegisterValueChangedCallback(e =>
            {
                int i = Get<DropdownField>("region").index;
                if (i >= 0 && i < regionIds.Count) GameSession.RegionSetting = regionIds[i];
            });
            Btn("find-page").clicked += () => { if (HasName()) { Show("find"); RefreshRooms(); } };
            Btn("back").clicked += GoBack;
            Btn("menu-back").clicked += GoBack;
            Btn("progress-page").clicked += () => ShowProgress("play");
            Btn("lobby-progress").clicked += () => ShowProgress("lobby");
            keys = new KeyBindingsPage(Get<VisualElement>("bindings"), Status);
            settings = new SettingsPage(Get<VisualElement>("settings"));
            Btn("keys-page").clicked += () =>
            {
                settingsReturn = page;
                Show("keys");
                settings.Build();
                keys.Build();
            };
            codex = new CodexPage(root);
            Btn("codex-page").clicked += () => { Show("codex"); codex.Build(); };
            UISounds.Attach(root);
            MenuSkin.Init(root);
            Btn("reset-keys").clicked += () => keys.ResetAll();
            Btn("host-button").clicked += OnHostClicked;
            Btn("single-button").clicked += OnSingleClicked;
            Btn("join-button").clicked += OnJoinClicked;
            Btn("refresh").clicked += RefreshRooms;
            Btn("quit-button").clicked += Application.Quit;
            Btn("leave").clicked += async () => await Session.LeaveAsync();
            Btn("character").clicked += async () => await Session.SelectPickAsync((Session.LocalPick + 1) % GameSession.Picks.Length);
            Btn("ready").clicked += async () => await Session.ToggleReadyAsync();
            Btn("plus").clicked += async () => await Session.ConfigureAsync(Session.WaveInterval + 5, Session.FriendlyFire);
            Btn("minus").clicked += async () => await Session.ConfigureAsync(Session.WaveInterval - 5, Session.FriendlyFire);
            Get<Toggle>("friendly").RegisterValueChangedCallback(async e => await Session.ConfigureAsync(Session.WaveInterval, e.newValue));
            Btn("copy").clicked += () => GUIUtility.systemCopyBuffer = Session.SessionCode;
            Show(Session != null && Session.InLobby ? "lobby" : "home");
            Status(GameSession.PendingMenuMessage);
            GameSession.PendingMenuMessage = null;
        }

        void Show(string next)
        {
            if (page == "keys" && next != "keys")
            {
                keys?.Cancel();
                GameSettings.Flush();
            }
            page = next;
            LayoutPage(Root, page, Parent(page) != null);
            if (page == "play") ShowSoloPick();
            rosterKey = null;
            Status(null);
            MenuSkin.Apply(Root);
        }

        static void LayoutPage(VisualElement root, string page, bool canGoBack)
        {
            foreach (var name in Pages)
                root.Q(name).style.display = name == page ? DisplayStyle.Flex : DisplayStyle.None;
            bool landing = page == "home" || page == "menu";
            root.Q("back").style.display = !landing && canGoBack ? DisplayStyle.Flex : DisplayStyle.None;
            root.Q("keys-page").style.display = landing ? DisplayStyle.Flex : DisplayStyle.None;
            root.Q("menu-column").EnableInClassList("main-menu__column--landing", landing);
            root.Q("wordmark").style.display = landing ? DisplayStyle.Flex : DisplayStyle.None;
            var scroll = root.Q<ScrollView>("menu-panel");
            scroll.EnableInClassList("main-menu__panel--landing", landing);
            scroll.EnableInClassList("main-menu__panel--wide", page == "codex");
            scroll.scrollOffset = Vector2.zero;
            var title = root.Q<Label>("title");
            title.style.display = landing ? DisplayStyle.None : DisplayStyle.Flex;
            title.text = page switch
            {
                "play" => L10n.T("Oyna"), "multi" => L10n.T("Çok oyunculu"), "create" => L10n.T("Maç oluştur"), "find" => L10n.T("Maça gir"), "keys" => L10n.T("Ayarlar"),
                "codex" => L10n.T("Kodeks"), "progress" => L10n.T("Kalıcı gelişim"), "lobby" => L10n.T("Lobi"), _ => "",
            };
        }

        // The back buttons and Escape share the same return path.
        string Parent(string p) => p switch
        {
            "menu" => "home",
            "play" or "codex" => "menu",
            "keys" => settingsReturn,
            "multi" => "play",
            "create" or "find" => "multi",
            "progress" => progressReturn,
            _ => null,
        };

        void GoBack()
        {
            var parent = Parent(page);
            if (parent != null && !working) Show(parent);
        }

        // Character for "Tek oyunculu" (no lobby page in single player), remembered on this computer.
        int SoloPick => GameSession.NormalizePick(PlayerPrefs.GetInt(SoloPickKey, 0));
        void ShowSoloPick() => Btn("solo-pick").text = $"‹   {GameSession.Picks[SoloPick].Label}   ›";

        void ShowProgress(string from)
        {
            progressReturn = from;
            Show("progress");
            BuildProgress();
        }

        // Permanent upgrades (PersistentProgress). Locked while this player is ready in the lobby (GAME_DESIGN).
        void BuildProgress()
        {
            bool locked = Session != null && Session.InLobby && Session.LocalReady;
            Get<Label>("progress-xp").text = L10n.F("Kalıcı XP: {0}   ·   Toplam kazanılan: {1}", PersistentProgress.Xp, PersistentProgress.TotalEarned)
                + (locked ? L10n.T("   ·   Hazırken kilitli") : "");
            var list = Get<VisualElement>("upgrades");
            list.Clear();
            foreach (PrestigeUpgrade upgrade in Enum.GetValues(typeof(PrestigeUpgrade)))
            {
                int rank = PersistentProgress.Rank(upgrade), cost = PersistentProgress.NextCost(upgrade);
                var row = new VisualElement();
                row.AddToClassList("row");
                var label = new Label(L10n.F("{0}   +%{1}   ·   Kademe {2}/{3}", PersistentProgress.Name(upgrade), Mathf.RoundToInt(PersistentProgress.Bonus(upgrade, rank) * 100), rank, PersistentProgress.MaxRank));
                label.AddToClassList("slot");
                row.Add(label);
                var buy = new Button(() =>
                {
                    if (PersistentProgress.TryBuy(upgrade)) BuildProgress();
                }) { text = cost < 0 ? L10n.T("Tamamlandı") : L10n.F("Satın al ({0} XP)", cost) };
                buy.SetEnabled(!locked && cost >= 0 && PersistentProgress.Xp >= cost);
                row.Add(buy);
                list.Add(row);
            }
        }

        void Status(string text) => Get<Label>("status").text = text ?? "";
        bool HasName()
        {
            if (!string.IsNullOrWhiteSpace(PlayerProfile.Nickname)) return true;
            Status(L10n.T("Önce oyuncu adını gir."));
            Get<TextField>("nickname").Focus();
            return false;
        }

        public void OnSingleClicked() => Connect(() => Task.FromResult(Session.StartSinglePlayerMatch(SoloPick)), L10n.T("Maç yükleniyor…"));
        public void OnHostClicked() => Connect(() => Session.HostAsync(Get<Toggle>("private").value));
        public void OnJoinClicked() => Connect(() => Session.JoinAsync(Get<TextField>("join-code").value));

        // started: shown instead of the lobby page when the session starts the match by itself (single player).
        async void Connect(Func<Task<string>> start, string started = null)
        {
            if (working || !HasName()) return;
            working = true;
            Root.SetEnabled(false);
            Status(started ?? L10n.T("Lobiye bağlanılıyor…"));
            bool keepDisabled = false;
            try
            {
                var error = await start();
                if (this == null) return;
                if (error != null) Status(error);
                else if (started == null) Show("lobby");
                else keepDisabled = true; // the game scene loads next
            }
            catch (Exception ex) { Debug.LogException(ex); if (this != null) Status(SessionErrorMessages.ForLobby(ex, L10n.T("Bağlanılamadı"))); }
            finally { working = false; if (this != null && !keepDisabled) Root.SetEnabled(true); }
        }

        // Host region: Auto (default) / nearest Europe region to Turkey / every Relay region.
        readonly System.Collections.Generic.List<string> regionIds = new();
        int regionRequest;
        async void RefreshRegions()
        {
            var request = ++regionRequest;
            var field = Get<DropdownField>("region");
            var labels = new System.Collections.Generic.List<string> { L10n.T("Otomatik (en düşük ping)"), L10n.T("Türkiye'ye en yakın Avrupa") };
            regionIds.Clear();
            regionIds.Add(GameSession.AutoRegion);
            regionIds.Add(GameSession.NearestEuropeToTurkey);
            void Apply()
            {
                field.choices = new System.Collections.Generic.List<string>(labels);
                int i = regionIds.IndexOf(GameSession.RegionSetting);
                field.SetValueWithoutNotify(labels[i < 0 ? 0 : i]);
            }
            Apply();
            try
            {
                var regions = await GameSession.ListRelayRegionsAsync();
                if (this == null || page != "create" || request != regionRequest) return;
                var ids = new System.Collections.Generic.List<string>();
                foreach (var r in regions) ids.Add(r.Id);
                var nearest = GameSession.NearestEuropeRegion(ids);
                if (nearest != null) labels[1] += $" ({nearest})";
                Debug.Log("[Relay] Mevcut bölgeler: " + string.Join(", ", ids));
                foreach (var r in regions)
                {
                    regionIds.Add(r.Id);
                    labels.Add(string.IsNullOrEmpty(r.Description) ? r.Id : $"{r.Id} · {r.Description}");
                }
                Apply();
            }
            catch (Exception ex) { if (this != null && page == "create" && request == regionRequest) { Debug.LogWarning("[Relay] Bölge listesi alınamadı: " + ex.Message); Status(SessionErrorMessages.ForLobby(ex, L10n.T("Bölge listesi alınamadı"))); } }
        }

        // Maça gir: open (public) matches from the Lobby service; every request goes through GameSession's rate-limited queue.
        int queryVersion;
        async void RefreshRooms()
        {
            var version = ++queryVersion;
            var rooms = Get<VisualElement>("rooms");
            rooms.Clear();
            Get<Label>("rooms-empty").style.display = DisplayStyle.None;
            Btn("refresh").SetEnabled(false);
            Status(L10n.T("Açık maçlar aranıyor…"));
            try
            {
                var results = await GameSession.FindRoomsAsync();
                if (this == null || page != "find" || version != queryVersion || working) return;
                foreach (var room in results) rooms.Add(RoomRow(room));
                MenuSkin.Apply(rooms);
                Get<Label>("rooms-empty").style.display = results.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
                Status(null);
            }
            catch (Exception ex) { if (this != null && page == "find" && !working) { Debug.LogWarning("[Lobi] Oda listesi alınamadı: " + ex.Message); Status(SessionErrorMessages.ForLobby(ex, L10n.T("Oda listesi alınamadı"))); } }
            finally { if (this != null && version == queryVersion) Btn("refresh").SetEnabled(true); }
        }

        // Host name (session name is "<nickname> · Orman"), players x/4, Katıl.
        VisualElement RoomRow(Unity.Services.Multiplayer.ISessionInfo room)
        {
            var row = new VisualElement();
            row.AddToClassList("row");
            row.AddToClassList("room-row");
            string host = room.Name ?? "";
            int dot = host.IndexOf(" · ", StringComparison.Ordinal);
            if (dot > 0) host = host.Substring(0, dot);
            int players = room.MaxPlayers - room.AvailableSlots;
            var label = new Label($"{host}   ·   {players}/{room.MaxPlayers}" + (room.IsLocked ? L10n.T("   ·   Oynanıyor") : ""));
            label.AddToClassList("slot");
            row.Add(label);
            var join = new Button(() => Connect(() => Session.JoinAsync(room.Id, true))) { text = L10n.T("Katıl") };
            join.AddToClassList("button");
            join.AddToClassList("room-join");
            join.SetEnabled(!room.IsLocked && room.AvailableSlots > 0);
            row.Add(join);
            return row;
        }

        void Update()
        {
            if (!Application.IsPlaying(gameObject) || Root == null) return;
            // ESC goes back on every sub page (not while a key rebind is waiting: there ESC cancels the rebind).
            bool rebinding = keys != null && keys.Listening;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !rebinding && !rebindLastFrame) GoBack();
            rebindLastFrame = rebinding;
            if (page != "lobby" || Session == null) return;
            var s = Session;
            var code = Btn("copy");
            code.style.display = string.IsNullOrEmpty(s.SessionCode) ? DisplayStyle.None : DisplayStyle.Flex;
            code.text = L10n.T("Oda kodunu kopyala   ") + s.SessionCode;
            Btn("character").text = $"‹   {GameSession.Picks[s.LocalPick].Label}   ›";
            Btn("character").SetEnabled(s.InLobby && !s.LocalReady && !s.IsBusy);
            Btn("ready").text = s.LocalReady ? L10n.T("Hazır durumunu kaldır") : L10n.T("Hazırım");
            Btn("ready").SetEnabled(!s.IsBusy && s.InLobby);
            Btn("leave").SetEnabled(!s.IsBusy);
            Get<Label>("interval").text = L10n.F("Dalga arası   {0} sn", s.WaveInterval);
            Btn("plus").SetEnabled(s.CanEdit && s.WaveInterval < 120);
            Btn("minus").SetEnabled(s.CanEdit && s.WaveInterval > 10);
            var fire = Get<Toggle>("friendly");
            fire.SetValueWithoutNotify(s.FriendlyFire);
            fire.SetEnabled(s.CanEdit);
            Get<Label>("countdown").text = !s.InLobby ? L10n.T("Harita yükleniyor…") : s.Countdown > 0 ? L10n.F("Maç başlıyor   {0}", s.Countdown) : "";
            Status(s.LobbyError);
            string key = $"{s.LocalReady}/{s.IsBusy}";
            if (s.Members != null)
                foreach (var p in s.Members) key += $"/{p.Id}/{GameSession.MemberName(p)}/{GameSession.PickOf(p)}/{GameSession.Ready(p)}";
            if (rosterKey == key) return;
            rosterKey = key;
            var list = Get<VisualElement>("members");
            list.Clear();
            if (s.Members == null) AddMember(list, PlayerProfile.Nickname, s.LocalReady, null);
            else foreach (var p in s.Members)
                AddMember(list, GameSession.MemberName(p) + " · " + GameSession.Picks[GameSession.PickOf(p)].Label + (p.Id == s.HostId ? "  (Host)" : ""), GameSession.Ready(p),
                    s.CurrentMode == GameSession.Mode.Host && p.Id != s.HostId ? p.Id : null);
            for (int i = list.childCount; i < 4; i++) AddMember(list, L10n.T("Boş yer"), false, null, true);
        }

        void AddMember(VisualElement list, string name, bool ready, string kickId, bool empty = false)
        {
            var row = new VisualElement();
            row.AddToClassList("row");
            var label = new Label(empty ? name : name + (ready ? L10n.T("   ·   Hazır") : L10n.T("   ·   Hazırlanıyor")));
            label.AddToClassList("slot");
            row.Add(label);
            if (kickId != null) row.Add(new Button(async () => await Session.KickAsync(kickId)) { text = L10n.T("Çıkar") });
            list.Add(row);
        }
    }
}
