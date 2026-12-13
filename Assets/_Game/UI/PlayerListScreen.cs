using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using Walogamejam.Combat;
using Walogamejam.Enemies;
using Walogamejam.Network;

namespace Walogamejam.UI
{
    // Temporary IMGUI: preparation "ready" (Ready, H), Tab player list (right side; left reserved for the stat panel)
    // and the vote-kick prompt (VoteYes / VoteNo, default Y / N). Prompts show the player's current bindings. State lives in WaveDirector; this only reads and sends requests.
    public sealed class PlayerListScreen : MonoBehaviour
    {
        InputAction shop, stats, ready, voteYes, voteNo;
        bool open, shopOpen, statsOpen, edgeCursor, wasPreparing;
        GUIStyle center, cell, bold;
        PlayerName[] players = Array.Empty<PlayerName>();
        float nextRefresh;

        // Read-only use of the project-wide Player map (C-PLAYER-INPUT).
        void Start()
        {
            var actions = InputSystem.actions;
            shop = actions.FindAction("Player/Shop", true);
            stats = actions.FindAction("Player/Stats", true);
            ready = actions.FindAction("Player/Ready", true);
            voteYes = actions.FindAction("Player/VoteYes", true);
            voteNo = actions.FindAction("Player/VoteNo", true);
        }

        void OnDisable() => UIPointer.PanelOpen = false;

        void Update()
        {
            var director = WaveDirector.Instance;
            if (director == null || !director.IsSpawned || stats == null)
            {
                shopOpen = false;
                SetOpen(false);
                return;
            }

            // Ready: only during preparation.
            if (ready.WasPressedThisFrame() && director.Phase == WavePhase.Preparation)
                director.RequestToggleReady();

            // Vote prompt for everyone except the target and those who already voted.
            ulong me = NetworkManager.Singleton.LocalClientId;
            if (director.KickActive && director.KickTarget != me && !director.HasVoted(me))
            {
                if (voteYes.WasPressedThisFrame()) director.RequestVote(true);
                else if (voteNo.WasPressedThisFrame()) director.RequestVote(false);
            }

            bool preparing = director.Phase == WavePhase.Preparation;
            if (!preparing || Walogamejam.Turrets.TurretPlacer.LocalBusy)
            {
                shopOpen = statsOpen = edgeCursor = false;
                PreparationShop.Close();
            }
            else
            {
                if (!wasPreparing) edgeCursor = true;
                if (shop.WasPressedThisFrame())
                {
                    shopOpen = !shopOpen;
                    edgeCursor = shopOpen;
                }
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                {
                    edgeCursor = !open;
                    shopOpen = statsOpen = false;
                }
                if (!shopOpen) PreparationShop.Close();
            }
            wasPreparing = preparing;
            SetOpen(stats.IsPressed() || shopOpen || statsOpen || edgeCursor);
            if (open)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + .5f;
                players = FindObjectsByType<PlayerName>(FindObjectsInactive.Exclude);
                Array.Sort(players, (a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));
            }
        }

        void SetOpen(bool value)
        {
            if (open == value) return;
            open = value;
            UIPointer.PanelOpen = value;
            nextRefresh = 0;
            if (!open && WaveDirector.Instance != null && WaveDirector.Instance.Phase != WavePhase.Defeat)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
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

            if (director.Phase == WavePhase.Preparation)
            {
                string key = KeyBindings.Display("Ready");
                string mine = director.IsReady(me) ? $"Hazırsın ({key}: iptal)" : $"{key}: Hazırım";
                GUI.Label(new Rect(0, 76, Screen.width, 30), $"Hazır: {director.ReadyCount}/{director.ReadyTotal}  ·  {mine}   ·   {KeyBindings.Display("Shop")}: Dükkân", center);
            }

            if (!open && director.Phase == WavePhase.Active && Event.current.type == EventType.Repaint)
                DrawTeamHealth(me);
            if (director.KickActive) DrawVote(director, me);
            if (stats.IsPressed())
            {
                StatPanel.Draw();
                DrawList(director, me);
            }
            else if (director.Phase == WavePhase.Preparation && !Walogamejam.Turrets.TurretPlacer.LocalBusy)
            {
                PreparationShop.Draw(ref shopOpen, ref statsOpen);
                if (edgeCursor && !shopOpen && !statsOpen && Event.current.type == EventType.MouseUp && GUIUtility.hotControl == 0)
                    edgeCursor = false;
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
            string text = $"Oylama: {target} atılsın mı?  ({Mathf.CeilToInt(director.KickRemaining)} sn)  Evet {director.KickYes} · Hayır {director.KickNo}";
            if (director.KickTarget == me) text = $"Seni atmak için oylama sürüyor ({Mathf.CeilToInt(director.KickRemaining)} sn)";
            else if (!director.HasVoted(me)) text += $"\n{KeyBindings.Display("VoteYes")}: Evet   {KeyBindings.Display("VoteNo")}: Hayır";
            GUI.Box(new Rect(Screen.width / 2f - 300, 112, 600, 64), GUIContent.none);
            GUI.Label(new Rect(Screen.width / 2f - 300, 118, 600, 60), text, center);
        }

        void DrawList(WaveDirector director, ulong me)
        {
            float w = 520, row = 34, h = 90 + players.Length * row;
            var area = new Rect(Screen.width - w - 40, 140, w, h);
            GUI.Box(area, GUIContent.none);
            GUI.Box(area, GUIContent.none);
            GUI.Label(new Rect(area.x + 16, area.y + 10, 200, 26), "Oyuncu", bold);
            GUI.Label(new Rect(area.x + 220, area.y + 10, 80, 26), "Ping", bold);
            GUI.Label(new Rect(area.x + 300, area.y + 10, 100, 26), "Durum", bold);
            float y = area.y + 44;
            foreach (var player in players)
            {
                if (player == null) continue;
                ulong id = player.OwnerClientId;
                var knight = player.GetComponent<KnightCombat>();
                bool host = id == NetworkManager.ServerClientId;
                GUI.Label(new Rect(area.x + 16, y, 200, 26), player.Value + (id == me ? " (sen)" : host ? " (host)" : ""), cell);
                GUI.Label(new Rect(area.x + 220, y, 80, 26), host ? "-" : $"{player.PingMs} ms", cell);
                GUI.Label(new Rect(area.x + 300, y, 100, 26), knight != null && knight.IsDown ? "Yerde" : "Ayakta", cell);
                GUI.enabled = !host && id != me && !director.KickActive;
                if (GUI.Button(new Rect(area.x + 400, y - 2, 104, 28), "Kick oyla"))
                {
                    GUI.enabled = true;
                    director.RequestStartKick(id); // host: the vote starts at once; stop drawing this pass
                    return;
                }
                GUI.enabled = true;
                y += row;
            }
            var region = GameSession.Instance != null ? GameSession.Instance.RelayRegion : null;
            GUI.Label(new Rect(area.x + 16, y + 4, w - 32, 26), "Sunucu bölgesi: " + (region ?? "bilinmiyor"), cell);
        }

        string NameOf(ulong clientId)
        {
            foreach (var player in players)
                if (player != null && player.OwnerClientId == clientId) return player.Value;
            return "Oyuncu " + (clientId + 1);
        }
    }
}
