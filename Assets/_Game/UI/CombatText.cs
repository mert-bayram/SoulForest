using System.Collections.Generic;
using UnityEngine;

namespace Walogamejam.Combat
{
    // Local floating combat words ("ISKA", "KAÇINDI") and a short owner banner. IMGUI, created on first use, not networked.
    public sealed class CombatText : MonoBehaviour
    {
        struct Popup { public string Text; public Vector3 At; public Color Color; public float Born; }

        const float Life = .9f, BannerLife = 3.5f;
        static CombatText instance;
        readonly List<Popup> popups = new();
        string banner;
        float bannerBorn;
        GUIStyle style, bannerStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null; // domain reload is off

        static CombatText Get()
        {
            if (instance != null) return instance;
            var go = new GameObject("Combat text") { hideFlags = HideFlags.DontSave };
            DontDestroyOnLoad(go);
            return instance = go.AddComponent<CombatText>();
        }

        public static void Show(string text, Vector3 at, Color color) =>
            Get().popups.Add(new Popup { Text = text, At = at, Color = color, Born = Time.time });

        public static void Banner(string text)
        {
            var t = Get();
            t.banner = text;
            t.bannerBorn = Time.time;
        }

        void OnGUI()
        {

            Walogamejam.UI.GameFont.Apply();
            if (Event.current.type != EventType.Repaint) return;
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            bannerStyle ??= new GUIStyle(style) { fontSize = 24 };
            var cam = Camera.main;
            if (cam == null) foreach (var c in Camera.allCameras) if (c.isActiveAndEnabled) { cam = c; break; }
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var p = popups[i];
                float age = Time.time - p.Born;
                if (age > Life) { popups.RemoveAt(i); continue; }
                if (cam == null) continue;
                var screen = cam.WorldToScreenPoint(p.At + Vector3.up * age * .8f);
                if (screen.z <= 0) continue;
                var rect = new Rect(screen.x - 80, Screen.height - screen.y - 16, 160, 32);
                Draw(rect, p.Text, style, p.Color, 1 - age / Life);
            }
            if (!string.IsNullOrEmpty(banner))
            {
                float age = Time.time - bannerBorn;
                if (age > BannerLife) banner = null;
                else Draw(new Rect(0, Screen.height * .28f, Screen.width, 40), banner, bannerStyle, new Color(1f, .9f, .55f), Mathf.Clamp01((BannerLife - age) * 2));
            }
        }

        static void Draw(Rect rect, string text, GUIStyle s, Color color, float alpha)
        {
            s.normal.textColor = new Color(0, 0, 0, .85f * alpha);
            GUI.Label(new Rect(rect.x + 2, rect.y + 2, rect.width, rect.height), text, s);
            color.a = alpha;
            s.normal.textColor = color;
            GUI.Label(rect, text, s);
        }
    }
}
