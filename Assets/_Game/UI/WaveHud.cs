using UnityEngine;
using SoulForest.Enemies;

namespace SoulForest.UI
{
    public sealed class WaveHud : MonoBehaviour
    {
        GUIStyle style, timer;
        int styledPx;

        static Color Srgb(float r, float g, float b, float a = 1f)
        {
            var c = new Color(r, g, b, a);
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
        }

        internal static float Scale => Mathf.Clamp(Mathf.Min(Screen.width / 1280f, Screen.height / 720f), .7f, 2.2f);

        void EnsureStyles(float s)
        {
            int px = Mathf.Max(11, Mathf.RoundToInt(16f * s));
            if (style != null && styledPx == px) return;
            styledPx = px;
            style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = px, fontStyle = FontStyle.Bold };
            timer = new GUIStyle(style) { padding = new RectOffset() };
        }

        void OnGUI()
        {

            GameFont.Apply();
            if (Event.current.type != EventType.Repaint) return;
            var director = WaveDirector.Instance;
            if (director == null || !director.IsSpawned || director.Wave == 0) return;
            float w = Screen.width, s = Scale;
            EnsureStyles(s);

            string text = director.Phase switch
            {
                WavePhase.Active => L10n.F("DALGA {0}{1}", director.Wave, (director.IsBossWave ? "  ·  BOSS" : "")),
                WavePhase.Defeat => L10n.F("YENİLGİ  ·  Herkes yerde  ·  Ulaşılan dalga: {0}", director.Wave),
                _ => L10n.F("DALGA {0}", director.Wave),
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
            if (director.Phase == WavePhase.Preparation) DrawTimer(rect, director.PrepRemaining, s);
            GUI.color = saved;
        }

        void DrawTimer(Rect title, float remaining, float scale)
        {
            int seconds = Mathf.CeilToInt(remaining);
            if (seconds <= 0) return;

            bool final = seconds <= 5;
            float pulse = 1f - Mathf.Clamp01((seconds - remaining) * 3f);
            timer.fontSize = Mathf.RoundToInt((final ? 38f + 7f * pulse : 22f) * scale);
            var color = seconds <= 2 ? Srgb(1f, .41f, .29f)
                : final ? Srgb(1f, .82f, .36f) : Color.white;
            var area = new Rect(title.x, title.yMax, title.width, 52f * scale);
            DrawShadow(area, final ? seconds.ToString() : L10n.F("{0} sn", seconds), timer, color);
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
