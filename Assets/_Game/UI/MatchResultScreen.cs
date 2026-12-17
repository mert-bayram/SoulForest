using Unity.Netcode;
using UnityEngine;
using SoulForest.Combat;
using SoulForest.Economy;
using SoulForest.Enemies;
using SoulForest.Network;

namespace SoulForest.UI
{
    // Temporary end-of-match panel (IMGUI) until the UI art lands. Reads MatchResults.Last.
    public sealed class MatchResultScreen : MonoBehaviour
    {
        GUIStyle title, cell, bold;
        bool requested;

        void Update()
        {
            if (Shown) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }

        static bool Shown => WaveDirector.Instance != null && WaveDirector.Instance.Phase == WavePhase.Defeat && MatchResults.Last != null;

        void OnGUI()
        {

            GameFont.Apply();
            if (!Shown) return;
            var result = MatchResults.Last;
            title ??= new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            cell ??= new GUIStyle(GUI.skin.label) { fontSize = 18 };
            bold ??= new GUIStyle(cell) { fontStyle = FontStyle.Bold };

            float w = Mathf.Min(760, Screen.width - 16), h = 370 + result.Players.Length * 30;
            var area = new Rect((Screen.width - w) / 2, (Screen.height - h) / 2, w, h);
            GUI.Box(area, GUIContent.none);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 20, area.y + 15, w - 40, h - 30));
            GUILayout.Label(L10n.T("Maç bitti"), title);
            GUILayout.Label(L10n.F("Ulaşılan dalga: {0}", result.WaveReached), bold);
            GUILayout.Space(8);
            Row(L10n.T("Oyuncu"), L10n.T("Hasar"), L10n.T("Ayakta (sn)"), L10n.T("Dost ateşi"), bold);
            foreach (var p in result.Players)
                Row((p.Mvp ? "★ MVP  " : "") + p.Name, Mathf.RoundToInt(p.Damage).ToString(),
                    Mathf.RoundToInt(p.StandingSeconds).ToString(), Mathf.RoundToInt(p.FriendlyDamage).ToString(), p.Mvp ? bold : cell);
            GUILayout.Space(8);
            GUILayout.Label(L10n.F("Kalıcı XP: +{0}  (toplam {1})  ·  Altın, XP, level ve statlar sıfırlanır; kalıcı gelişim korunur.", PersistentProgress.LastAward, PersistentProgress.Xp), cell);
            GUILayout.FlexibleSpace();
            var session = GameSession.Instance;
            var nm = NetworkManager.Singleton;
            if (session == null) GUILayout.Label(L10n.T("Menüsüz test sahnesi: lobi yok."), cell);
            else if (nm != null && nm.IsServer)
            {
                if (!string.IsNullOrEmpty(session.LobbyError)) GUILayout.Label(session.LobbyError, cell);
                GUI.enabled = !requested;
                if (GUILayout.Button(requested ? L10n.T("Lobiye dönülüyor…") : L10n.T("Lobiye dön"), GUILayout.Height(40))) Return(session);
                GUI.enabled = true;
            }
            else GUILayout.Label(L10n.T("Host lobiye dönmeyi bekliyor…"), cell);
            if (session != null && GUILayout.Button(L10n.T("Ana menüye dön"), GUILayout.Height(36))) _ = session.LeaveAsync();
            GUILayout.EndArea();
        }

        async void Return(GameSession session)
        {
            requested = true;
            try { await session.ReturnToLobbyAsync(); }
            finally { requested = false; }
        }

        static void Row(string a, string b, string c, string d, GUIStyle style)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(a, style, GUILayout.Width(250));
            GUILayout.Label(b, style, GUILayout.Width(100));
            GUILayout.Label(c, style, GUILayout.Width(120));
            GUILayout.Label(d, style, GUILayout.Width(100));
            GUILayout.EndHorizontal();
        }
    }
}
