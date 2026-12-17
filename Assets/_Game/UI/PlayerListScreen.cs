using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using SoulForest.Combat;
using SoulForest.Enemies;
using SoulForest.Network;

namespace SoulForest.UI
{
    // Temporary IMGUI: preparation "ready" (Ready, R), Tab player list
    // and the vote-kick prompt (VoteYes / VoteNo, default Y / N). Prompts show the player's current bindings. State lives in WaveDirector; this only reads and sends requests.
    public sealed class PlayerListScreen : MonoBehaviour
    {
        InputAction shop, roster, ready, voteYes, voteNo;
        bool open, shopOpen, wasPreparing;
        GUIStyle center, cell, bold;
        PlayerName[] players = Array.Empty<PlayerName>();
        float nextRefresh;

        // Read-only use of the project-wide Player map (C-PLAYER-INPUT).
        void Start()
        {
            var actions = InputSystem.actions;
            shop = actions.FindAction("Player/Shop", true);
            roster = actions.FindAction("Player/Stats", true);
            ready = actions.FindAction("Player/Ready", true);
            voteYes = actions.FindAction("Player/VoteYes", true);
            voteNo = actions.FindAction("Player/VoteNo", true);
        }

        void OnDisable()
        {
            SetShopOpen(false);
            SetOpen(false);
            wasPreparing = false;
        }

        void Update()
        {
            var director = WaveDirector.Instance;
            if (director == null || !director.IsSpawned || roster == null)
            {
                SetShopOpen(false);
                SetOpen(false);
                return;
            }

            // Ready: only during preparation.
            if (!UIPointer.SettingsOpen && ready.WasPressedThisFrame() && director.Phase == WavePhase.Preparation)
                director.RequestToggleReady();

            // Vote prompt for everyone except the target and those who already voted.
            ulong me = NetworkManager.Singleton.LocalClientId;
            if (!UIPointer.SettingsOpen && director.KickActive && director.KickTarget != me && !director.HasVoted(me))
            {
                if (voteYes.WasPressedThisFrame()) director.RequestVote(true);
                else if (voteNo.WasPressedThisFrame()) director.RequestVote(false);
            }

            bool preparing = director.Phase == WavePhase.Preparation;
            bool escape = Keyboard.current?.escapeKey.wasPressedThisFrame == true;
            if (!preparing || SoulForest.Turrets.TurretPlacer.LocalBusy)
                SetShopOpen(false);
            else if (UIPointer.SettingsOpen)
            {
                if (escape) SessionOverlayUI.Instance?.BackToShop();
            }
            else if (escape)
                SetShopOpen(false);
            else if (shop.WasPressedThisFrame())
                SetShopOpen(!shopOpen);

            // During breaks Tab can show the roster, but only the shop releases the mouse.
            SetOpen(shopOpen || (!preparing && roster.IsPressed()));
            if (preparing && !open && (!wasPreparing || escape) && !UIPointer.PanelOpen)
                LockCursor();
            wasPreparing = preparing;

            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + .5f;
                players = FindObjectsByType<PlayerName>(FindObjectsInactive.Exclude);
                Array.Sort(players, (a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));
            }
        }

        void SetShopOpen(bool value)
        {
            if (shopOpen == value) return;
            shopOpen = value;
            if (!value) PreparationShop.Close();
            SessionOverlayUI.Instance?.SetShopVisible(value);
            SetOpen(value);
        }

        void SetOpen(bool value)
        {
            if (open == value) return;
            open = value;
            UIPointer.PanelOpen = value;
            nextRefresh = 0;
            if (open)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (WaveDirector.Instance != null && WaveDirector.Instance.Phase != WavePhase.Defeat)
                LockCursor();
        }

        static void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void OnGUI()
        {

            GameFont.Apply();
            var director = WaveDirector.Instance;
            if (director == null || !director.IsSpawned) return;
            center ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontSize = 20, fontStyle = FontStyle.Bold };
            cell ??= new GUIStyle(GUI.skin.label) { fontSize = 17 };
            bold ??= new GUIStyle(cell) { fontStyle = FontStyle.Bold };
            ulong me = NetworkManager.Singleton.LocalClientId;

            if (director.Phase == WavePhase.Preparation && !UIPointer.SettingsOpen)
            {
                string key = KeyBindings.Display("Ready");
                string mine = director.IsReady(me) ? L10n.F("Hazırsın ({0}: iptal)", key) : L10n.F("{0}: Hazırım", key);
                float readyY = 101f * WaveHud.Scale;
                GUI.Label(new Rect(0, readyY, Screen.width, 30), L10n.F("Hazır: {0}/{1}  ·  {2} ", director.ReadyCount, director.ReadyTotal, mine), center);
            }

            if (!open && director.Phase == WavePhase.Active && Event.current.type == EventType.Repaint)
                DrawTeamHealth(me);
            if (director.KickActive) DrawVote(director, me);
            if (UIPointer.SettingsOpen) return;
            if (roster.IsPressed())
            {
                DrawList(director, me);
            }
            else if (director.Phase == WavePhase.Preparation && !SoulForest.Turrets.TurretPlacer.LocalBusy)
            {
                bool show = shopOpen;
                PreparationShop.Draw(ref show);
                SetShopOpen(show);
            }
        }

        void DrawTeamHealth(ulong me)
        {
            float x = Screen.width - 190f;
            float y = Screen.height * .33f;
            var saved = GUI.color;
            foreach (var player in players)
            {
                if (player == null || !player.IsSpawned || player.OwnerClientId == me ||
                    !player.TryGetComponent<KnightCombat>(out var combat)) continue;
                GUI.color = combat.IsDown ? Color.gray : Color.white;
                GUI.Label(new Rect(x, y, 180, 24), player.Value, bold);
                GUI.color = Color.gray;
                GUI.DrawTexture(new Rect(x, y + 26, 160, 6), Texture2D.whiteTexture);
                GUI.color = new Color(.8f, .13f, .16f);
                if (!combat.IsDown)
                    GUI.DrawTexture(new Rect(x, y + 26, 160 * combat.HealthFraction, 6), Texture2D.whiteTexture);
                y += 44;
            }
            GUI.color = saved;
        }

        void DrawVote(WaveDirector director, ulong me)
        {
            string target = NameOf(director.KickTarget);
            string text = L10n.F("Oylama: {0} atılsın mı?  ({1} sn)  Evet {2} · Hayır {3}", target, Mathf.CeilToInt(director.KickRemaining), director.KickYes, director.KickNo);
            if (director.KickTarget == me) text = L10n.F("Seni atmak için oylama sürüyor ({0} sn)", Mathf.CeilToInt(director.KickRemaining));
            else if (!director.HasVoted(me)) text += L10n.F("\n{0}: Evet   {1}: Hayır", KeyBindings.Display("VoteYes"), KeyBindings.Display("VoteNo"));
            float voteY = director.Phase == WavePhase.Preparation ? 101f * WaveHud.Scale + 32f : 112f;
            GUI.Box(new Rect(Screen.width / 2f - 300, voteY, 600, 64), GUIContent.none);
            GUI.Label(new Rect(Screen.width / 2f - 300, voteY + 6, 600, 60), text, center);
        }

        void DrawList(WaveDirector director, ulong me)
        {
            float w = 520, row = 34, h = 90 + players.Length * row;
            var area = new Rect(Screen.width - w - 40, 140, w, h);
            GUI.Box(area, GUIContent.none);
            GUI.Box(area, GUIContent.none);
            GUI.Label(new Rect(area.x + 16, area.y + 10, 200, 26), L10n.T("Oyuncu"), bold);
            GUI.Label(new Rect(area.x + 220, area.y + 10, 80, 26), "Ping", bold);
            GUI.Label(new Rect(area.x + 300, area.y + 10, 100, 26), L10n.T("Durum"), bold);
            float y = area.y + 44;
            foreach (var player in players)
            {
                if (player == null) continue;
                ulong id = player.OwnerClientId;
                var knight = player.GetComponent<KnightCombat>();
                bool host = id == NetworkManager.ServerClientId;
                GUI.Label(new Rect(area.x + 16, y, 200, 26), player.Value + (id == me ? L10n.T(" (sen)") : host ? " (host)" : ""), cell);
                GUI.Label(new Rect(area.x + 220, y, 80, 26), host ? "-" : $"{player.PingMs} ms", cell);
                GUI.Label(new Rect(area.x + 300, y, 100, 26), knight != null && knight.IsDown ? L10n.T("Yerde") : L10n.T("Ayakta"), cell);
                GUI.enabled = open && !host && id != me && !director.KickActive;
                if (GUI.Button(new Rect(area.x + 400, y - 2, 104, 28), L10n.T("Kick oyla")))
                {
                    GUI.enabled = true;
                    director.RequestStartKick(id); // host: the vote starts at once; stop drawing this pass
                    return;
                }
                GUI.enabled = true;
                y += row;
            }
            var region = GameSession.Instance != null ? GameSession.Instance.RelayRegion : null;
            GUI.Label(new Rect(area.x + 16, y + 4, w - 32, 26), L10n.T("Sunucu bölgesi: ") + (region ?? L10n.T("bilinmiyor")), cell);
        }

        string NameOf(ulong clientId)
        {
            foreach (var player in players)
                if (player != null && player.OwnerClientId == clientId) return player.Value;
            return L10n.T("Oyuncu ") + (clientId + 1);
        }
    }
}
