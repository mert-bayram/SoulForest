using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using Walogamejam.Network;

namespace Walogamejam.UI
{
    [RequireComponent(typeof(PanelRenderer))]
    public class MainMenuUI : MonoBehaviour
    {
        PanelRenderer panel;
        string page;
        bool working;
        string rosterKey;
        public VisualElement Root { get; private set; }
        GameSession Session => GameSession.Instance;
        T Get<T>(string name) where T : VisualElement => Root.Q<T>(name);
        Button Btn(string name) => Get<Button>(name);
        void Awake() => panel = GetComponent<PanelRenderer>();
        void OnEnable()
        {
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            panel.RegisterUIReloadCallback(Build);
        }
        void OnDisable() => panel.UnregisterUIReloadCallback(Build);

        void Build(PanelRenderer renderer, VisualElement root, int version)
        {
            if (Root == root) return;
            Root = root;
            var nick = Get<TextField>("nickname");
            nick.SetValueWithoutNotify(PlayerProfile.Nickname);
            nick.RegisterValueChangedCallback(e => PlayerProfile.Nickname = e.newValue);
            Btn("create-page").clicked += () => { if (HasName()) Show("create"); };
            Btn("find-page").clicked += () => { if (HasName()) { Show("find"); RefreshRooms(); } };
            Btn("back").clicked += () => Show("home");
            Btn("host-button").clicked += OnHostClicked;
            Btn("single-button").clicked += OnSingleClicked;
            Btn("join-button").clicked += OnJoinClicked;
            Btn("refresh").clicked += RefreshRooms;
            Btn("quit-button").clicked += Application.Quit;
            Btn("leave").clicked += async () => await Session.LeaveAsync();
            Btn("character").clicked += async () => await Session.SelectMageAsync(!Session.LocalMage);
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
            page = next;
            foreach (var name in new[] { "home", "create", "find", "lobby" })
                Get<VisualElement>(name).style.display = name == page ? DisplayStyle.Flex : DisplayStyle.None;
            Btn("back").style.display = page == "find" || page == "create" ? DisplayStyle.Flex : DisplayStyle.None;
            Get<Label>("title").text = page switch { "create" => "Maç oluştur", "find" => "Maç bul", "lobby" => "Lobi", _ => "Walogamejam" };
            rosterKey = null;
            Status(null);
        }

        void Status(string text) => Get<Label>("status").text = text ?? "";
        bool HasName()
        {
            if (!string.IsNullOrWhiteSpace(PlayerProfile.Nickname)) return true;
            Status("Önce oyuncu adını gir.");
            Get<TextField>("nickname").Focus();
            return false;
        }

        public void OnSingleClicked() => Connect(() => Task.FromResult(Session.StartSinglePlayer()));
        public void OnHostClicked() => Connect(() => Session.HostAsync(Get<Toggle>("private").value));
        public void OnJoinClicked() => Connect(() => Session.JoinAsync(Get<TextField>("join-code").value));

        async void Connect(Func<Task<string>> start)
        {
            if (working || !HasName()) return;
            working = true;
            Root.SetEnabled(false);
            Status("Lobiye bağlanılıyor…");
            try
            {
                var error = await start();
                if (this == null) return;
                if (error == null) Show("lobby"); else Status(error);
            }
            catch (Exception ex) { if (this != null) Status(ex.Message); }
            finally { working = false; if (this != null) Root.SetEnabled(true); }
        }

        int queryVersion;
        async void RefreshRooms()
        {
            var version = ++queryVersion;
            var rooms = Get<VisualElement>("rooms");
            rooms.Clear();
            Btn("refresh").SetEnabled(false);
            Status("Açık lobiler aranıyor…");
            try
            {
                var results = await GameSession.FindRoomsAsync();
                if (this == null || page != "find" || version != queryVersion || working) return;
                foreach (var room in results)
                {
                    var state = room.IsLocked ? "Oynanıyor" : "Lobide";
                    var row = new Button(() => Connect(() => Session.JoinAsync(room.Id, true)))
                        { text = $"{room.Name}   {room.MaxPlayers - room.AvailableSlots}/{room.MaxPlayers}   {state}" };
                    row.SetEnabled(!room.IsLocked && room.AvailableSlots > 0);
                    rooms.Add(row);
                }
                Status(results.Count == 0 ? "Açık lobi bulunamadı." : null);
            }
            catch (Exception ex) { if (this != null && page == "find" && !working) Status("Liste alınamadı: " + ex.Message); }
            finally { if (this != null && version == queryVersion) Btn("refresh").SetEnabled(true); }
        }

        void Update()
        {
            if (Root == null || page != "lobby" || Session == null) return;
            var s = Session;
            var code = Btn("copy");
            code.style.display = string.IsNullOrEmpty(s.SessionCode) ? DisplayStyle.None : DisplayStyle.Flex;
            code.text = "Oda kodunu kopyala   " + s.SessionCode;
            Btn("character").text = s.LocalMage ? "‹   Mage · Gandalf / Starwand   ›" : "‹   Knight · Garen / Broadsword   ›";
            Btn("character").SetEnabled(s.InLobby && !s.LocalReady && !s.IsBusy);
            Btn("ready").text = s.LocalReady ? "Hazır durumunu kaldır" : "Hazırım";
            Btn("ready").SetEnabled(!s.IsBusy && s.InLobby);
            Btn("leave").SetEnabled(!s.IsBusy);
            Get<Label>("interval").text = $"Dalga arası   {s.WaveInterval} sn";
            Btn("plus").SetEnabled(s.CanEdit && s.WaveInterval < 120);
            Btn("minus").SetEnabled(s.CanEdit && s.WaveInterval > 10);
            var fire = Get<Toggle>("friendly");
            fire.SetValueWithoutNotify(s.FriendlyFire);
            fire.SetEnabled(s.CanEdit);
            Get<Label>("countdown").text = !s.InLobby ? "Harita yükleniyor…" : s.Countdown > 0 ? $"Maç başlıyor   {s.Countdown}" : "";
            Status(s.LobbyError);
            string key = $"{s.LocalReady}/{s.IsBusy}";
            if (s.Members != null)
                foreach (var p in s.Members) key += $"/{p.Id}/{GameSession.MemberName(p)}/{GameSession.MageSelected(p)}/{GameSession.Ready(p)}";
            if (rosterKey == key) return;
            rosterKey = key;
            var list = Get<VisualElement>("members");
            list.Clear();
            if (s.Members == null) AddMember(list, PlayerProfile.Nickname, s.LocalReady, null);
            else foreach (var p in s.Members)
                AddMember(list, GameSession.MemberName(p) + (GameSession.MageSelected(p) ? " · Mage" : " · Knight") + (p.Id == s.HostId ? "  (Host)" : ""), GameSession.Ready(p),
                    s.CurrentMode == GameSession.Mode.Host && p.Id != s.HostId ? p.Id : null);
            for (int i = list.childCount; i < 4; i++) AddMember(list, "Boş yer", false, null, true);
        }

        void AddMember(VisualElement list, string name, bool ready, string kickId, bool empty = false)
        {
            var row = new VisualElement();
            row.AddToClassList("row");
            var label = new Label(empty ? name : name + (ready ? "   ·   Hazır" : "   ·   Hazırlanıyor"));
            label.AddToClassList("slot");
            row.Add(label);
            if (kickId != null) row.Add(new Button(async () => await Session.KickAsync(kickId)) { text = "Çıkar" });
            list.Add(row);
        }
    }
}
