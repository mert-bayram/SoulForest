using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace SoulForest.UI
{
    /// <summary>
    /// "Ayarlar" controls built into a container (main menu settings page and the in-game settings panel):
    /// volumes, mouse sensitivity, FOV, window mode, resolution, quality level, VSync. Changes apply at once and are
    /// stored by GameSettings; the key bindings list (KeyBindingsPage) sits below it on the same page.
    /// </summary>
    public sealed class SettingsPage
    {
        readonly VisualElement root;
        readonly List<Vector2Int> resolutions = new();

        public SettingsPage(VisualElement container)
        {
            root = container;
        }

        public void Build()
        {
            root.Clear();
            root.AddToClassList("settings");

            int selected = L10n.Preference switch { "tr" => 1, "en" => 2, _ => 0 };
            var language = new DropdownField(L10n.T("Dil"),
                new List<string> { L10n.T("Sistem dili"), "Türkçe", "English" }, selected) { name = "language" };
            language.RegisterValueChangedCallback(_ =>
                L10n.Select(language.index switch { 1 => "tr", 2 => "en", _ => "" }));
            root.Add(language);

            Section(L10n.T("Ses"));
            Percent(L10n.T("Genel ses"), GameSettings.MasterVolume, GameSettings.SetMasterVolume);
            Percent(L10n.T("Müzik"), GameSettings.MusicVolume, GameSettings.SetMusicVolume);
            Percent(L10n.T("Efektler"), GameSettings.SfxVolume, GameSettings.SetSfxVolume);

            Section(L10n.T("Kontrol"));
            Number(L10n.T("Fare hassasiyeti"), GameSettings.MouseSensitivity, GameSettings.MinSensitivity, GameSettings.MaxSensitivity,
                v => v.ToString("0.00") + "×", GameSettings.SetMouseSensitivity);
            Number(L10n.T("Görüş alanı (FOV)"), GameSettings.Fov, GameSettings.MinFov, GameSettings.MaxFov,
                v => Mathf.RoundToInt(v) + "°", v => GameSettings.SetFov(Mathf.Round(v)));

            Section(L10n.T("Görüntü"));
            var fullscreen = new Toggle(L10n.T("Tam ekran")) { value = GameSettings.Fullscreen };
            fullscreen.RegisterValueChangedCallback(e => GameSettings.SetFullscreen(e.newValue));
            root.Add(fullscreen);

            resolutions.Clear();
            var labels = new List<string>();
            foreach (var r in Screen.resolutions)
            {
                var size = new Vector2Int(r.width, r.height);
                if (resolutions.Contains(size)) continue;
                resolutions.Add(size);
                labels.Add($"{r.width} × {r.height}");
            }
            if (resolutions.Count > 0)
            {
                var resolution = new DropdownField(L10n.T("Çözünürlük"), labels, CurrentResolutionIndex());
                resolution.RegisterValueChangedCallback(_ =>
                {
                    int i = resolution.index;
                    if (i >= 0 && i < resolutions.Count) GameSettings.SetResolution(resolutions[i].x, resolutions[i].y);
                });
                root.Add(resolution);
            }

            var quality = new DropdownField(L10n.T("Grafik kalitesi"), new List<string>(QualitySettings.names), QualitySettings.GetQualityLevel());
            quality.RegisterValueChangedCallback(_ => GameSettings.SetQuality(quality.index));
            root.Add(quality);

            var vsync = new Toggle("VSync") { value = GameSettings.VSync };
            vsync.RegisterValueChangedCallback(e => GameSettings.SetVSync(e.newValue));
            root.Add(vsync);

            if (Application.isEditor)
            {
                var note = new Label(L10n.T("Editörde pencere modu ve çözünürlük kaydedilir, build'de uygulanır."));
                note.AddToClassList("settings__note");
                root.Add(note);
            }
        }

        int CurrentResolutionIndex()
        {
            int width = GameSettings.ResolutionWidth > 0 ? GameSettings.ResolutionWidth : Screen.width;
            int height = GameSettings.ResolutionHeight > 0 ? GameSettings.ResolutionHeight : Screen.height;
            int best = resolutions.Count - 1;
            for (int i = 0; i < resolutions.Count; i++)
                if (resolutions[i].x == width && resolutions[i].y == height) return i;
            return best;
        }

        void Section(string text)
        {
            var label = new Label(text);
            label.AddToClassList("section");
            root.Add(label);
        }

        void Percent(string text, float value, Action<float> set) =>
            Number(text, value, 0f, 1f, v => L10n.F("%{0}", Mathf.RoundToInt(v * 100)), set);

        void Number(string text, float value, float min, float max, Func<float, string> format, Action<float> set)
        {
            var row = new VisualElement();
            row.AddToClassList("settings__row");
            var slider = new Slider(text, min, max) { value = value };
            slider.AddToClassList("settings__slider");
            var shown = new Label(format(value));
            shown.AddToClassList("settings__value");
            slider.RegisterValueChangedCallback(e =>
            {
                set(e.newValue);
                shown.text = format(e.newValue);
            });
            row.Add(slider);
            row.Add(shown);
            root.Add(row);
        }
    }
}
