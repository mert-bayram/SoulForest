using UnityEngine;
using Walogamejam.Economy;
using Walogamejam.Enemies;

namespace Walogamejam.UI
{
    // Modern top wave pill and level-up banner matching KnightHud's deep obsidian & gold aesthetic.
    public sealed class WaveHud : MonoBehaviour
    {
        GUIStyle style, banner;
        int styledPx;

        static Color Srgb(float r, float g, float b, float a = 1f)
        {
            var c = new Color(r, g, b, a);
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
        }

        void EnsureStyles(float s)
        {
            int px = Mathf.Max(11, Mathf.RoundToInt(16f * s));
            if (style != null && styledPx == px) return;
            styledPx = px;
            style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = px, fontStyle = FontStyle.Bold };
            banner = new GUIStyle(style) { fontSize = Mathf.Max(22, Mathf.RoundToInt(38f * s)) };
        }

        void OnGUI()
        {

            GameFont.Apply();
            if (Event.current.type != EventType.Repaint) return;
            var director = WaveDirector.Instance;
            if (director == null || !director.IsSpawned || director.Wave == 0) return;
            float w = Screen.width, h = Screen.height;
            float s = Mathf.Clamp(Mathf.Min(w / 1280f, h / 720f), 0.7f, 2.2f);
            EnsureStyles(s);

            string text = director.Phase switch
            {
                WavePhase.Active => $"DALGA {director.Wave}{(director.IsBossWave ? "  ·  BOSS" : "")}",
                WavePhase.Defeat => $"YENİLGİ  ·  Herkes yerde  ·  Ulaşılan dalga: {director.Wave}",
                _ => $"DALGA {director.Wave} TAMAMLANDI  ·  Sonraki dalga: {Mathf.CeilToInt(director.PrepRemaining)} sn",
            };
            Color borderCol = director.Phase == WavePhase.Defeat ? Srgb(0.92f, 0.24f, 0.28f, 0.75f)
                : director.IsBossWave ? Srgb(0.82f, 0.42f, 0.96f, 0.75f)
                : Srgb(0.78f, 0.65f, 0.42f, 0.48f);
            Color textCol = director.Phase == WavePhase.Defeat ? Srgb(1f, 0.76f, 0.76f)
                : Srgb(0.97f, 0.91f, 0.76f);

            float contentW = style.CalcSize(new GUIContent(text)).x + 48f * s;
            float pw = Mathf.Clamp(contentW, 166f * s, w - 40f * s);
            float ph = 34f * s;
            var rect = new Rect((w - pw) * 0.5f, 14f * s, pw, ph);
            float r = ph * 0.5f;
            float bw = Mathf.Max(1.2f, 1.4f * s);

            var saved = GUI.color;
            GUI.DrawTexture(new Rect(rect.x, rect.y + 2f * s, rect.width, rect.height), Texture2D.whiteTexture,
                ScaleMode.StretchToFill, true, 0f, Srgb(0, 0, 0, 0.42f), Vector4.zero, Vector4.one * r);
            GUI.DrawTexture(rect, Texture2D.whiteTexture,
                ScaleMode.StretchToFill, true, 0f, Srgb(0.055f, 0.075f, 0.105f, 0.86f), Vector4.zero, Vector4.one * r);
            GUI.DrawTexture(rect, Texture2D.whiteTexture,
                ScaleMode.StretchToFill, true, 0f, borderCol, Vector4.one * bw, Vector4.one * r);

            DrawShadow(rect, text, style, textCol);

            if (Time.unscaledTime < PlayerProgression.LevelUpUntil)
            {
                var banRect = new Rect(0, h * .24f, w, 64f * s);
                DrawShadow(banRect, "SEVİYE ATLADIN", banner, Srgb(1f, 0.85f, 0.34f));
            }
            if (Time.unscaledTime < WaveDirector.BossDefeatedUntil)
            {
                var bossRect = new Rect(0, h * .33f, w, 64f * s);
                DrawShadow(bossRect, "BOSS YENİLDİ", banner, Srgb(0.86f, 0.56f, 1f));
            }
            GUI.color = saved;
        }

        static void DrawShadow(Rect r, string text, GUIStyle st, Color col)
        {
            st.normal.textColor = new Color(0, 0, 0, 0.80f);
            GUI.Label(new Rect(r.x + 1f, r.y + 1.5f, r.width, r.height), text, st);
            st.normal.textColor = col;
            GUI.Label(r, text, st);
        }
    }
}
