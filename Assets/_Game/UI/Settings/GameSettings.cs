using System;
using UnityEngine;

namespace Walogamejam.UI
{
    /// <summary>
    /// Player options (Ayarlar): volumes, mouse sensitivity, FOV, window mode/resolution, quality level, VSync.
    /// Stored in PlayerPrefs ("settings.*") and applied when the game starts. Readers: AudioManager (volumes),
    /// PlayerLook / PlayerDownState (sensitivity), KnightCombat / PlayerDownState (FOV).
    /// </summary>
    public static class GameSettings
    {
        public const float MinSensitivity = .2f, MaxSensitivity = 3f, MinFov = 60f, MaxFov = 110f, DefaultFov = 75f;

        const string Prefix = "settings.";

        public static event Action Changed;

        public static float MasterVolume { get; private set; } = 1f;
        public static float MusicVolume { get; private set; } = .7f;
        public static float SfxVolume { get; private set; } = 1f;
        /// <summary>Multiplier on every look sensitivity (1 = the prefab value).</summary>
        public static float MouseSensitivity { get; private set; } = 1f;
        /// <summary>Vertical field of view of the player and ghost cameras.</summary>
        public static float Fov { get; private set; } = DefaultFov;
        public static bool Fullscreen { get; private set; } = true;
        public static int ResolutionWidth { get; private set; }
        public static int ResolutionHeight { get; private set; }
        public static int Quality { get; private set; } = -1;
        public static bool VSync { get; private set; } = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Load()
        {
            MasterVolume = PlayerPrefs.GetFloat(Prefix + "master", 1f);
            MusicVolume = PlayerPrefs.GetFloat(Prefix + "music", .7f);
            SfxVolume = PlayerPrefs.GetFloat(Prefix + "sfx", 1f);
            MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "sensitivity", 1f), MinSensitivity, MaxSensitivity);
            Fov = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "fov", DefaultFov), MinFov, MaxFov);
            Fullscreen = PlayerPrefs.GetInt(Prefix + "fullscreen", Screen.fullScreenMode == FullScreenMode.Windowed ? 0 : 1) == 1;
            ResolutionWidth = PlayerPrefs.GetInt(Prefix + "width", 0);
            ResolutionHeight = PlayerPrefs.GetInt(Prefix + "height", 0);
            Quality = PlayerPrefs.GetInt(Prefix + "quality", QualitySettings.GetQualityLevel());
            VSync = PlayerPrefs.GetInt(Prefix + "vsync", QualitySettings.vSyncCount > 0 ? 1 : 0) == 1;
            ApplyGraphics(true);
            ApplyVolume();
        }

        public static void SetMasterVolume(float value) { MasterVolume = Mathf.Clamp01(value); Save("master", MasterVolume); ApplyVolume(); }
        public static void SetMusicVolume(float value) { MusicVolume = Mathf.Clamp01(value); Save("music", MusicVolume); Notify(); }
        public static void SetSfxVolume(float value) { SfxVolume = Mathf.Clamp01(value); Save("sfx", SfxVolume); Notify(); }
        public static void SetMouseSensitivity(float value) { MouseSensitivity = Mathf.Clamp(value, MinSensitivity, MaxSensitivity); Save("sensitivity", MouseSensitivity); Notify(); }
        public static void SetFov(float value) { Fov = Mathf.Clamp(value, MinFov, MaxFov); Save("fov", Fov); Notify(); }

        public static void SetFullscreen(bool value)
        {
            Fullscreen = value;
            PlayerPrefs.SetInt(Prefix + "fullscreen", value ? 1 : 0);
            ApplyGraphics(false);
        }

        public static void SetResolution(int width, int height)
        {
            ResolutionWidth = width;
            ResolutionHeight = height;
            PlayerPrefs.SetInt(Prefix + "width", width);
            PlayerPrefs.SetInt(Prefix + "height", height);
            ApplyGraphics(false);
        }

        public static void SetQuality(int level)
        {
            Quality = Mathf.Clamp(level, 0, QualitySettings.names.Length - 1);
            PlayerPrefs.SetInt(Prefix + "quality", Quality);
            ApplyGraphics(false);
        }

        public static void SetVSync(bool value)
        {
            VSync = value;
            PlayerPrefs.SetInt(Prefix + "vsync", value ? 1 : 0);
            ApplyGraphics(false);
        }

        static void Save(string key, float value)
        {
            PlayerPrefs.SetFloat(Prefix + key, value);
        }

        static void ApplyVolume()
        {
            AudioListener.volume = MasterVolume;
            Notify();
        }

        // Window mode/resolution only in a player build: in the Editor they would resize the Game view.
        static void ApplyGraphics(bool startup)
        {
            if (Quality >= 0 && Quality < QualitySettings.names.Length && Quality != QualitySettings.GetQualityLevel())
                QualitySettings.SetQualityLevel(Quality, true);
            QualitySettings.vSyncCount = VSync ? 1 : 0; // after the quality level, which carries its own VSync value
            if (!Application.isEditor)
            {
                var mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
                int width = ResolutionWidth > 0 ? ResolutionWidth : Screen.currentResolution.width;
                int height = ResolutionHeight > 0 ? ResolutionHeight : Screen.currentResolution.height;
                if (!startup || ResolutionWidth > 0 || mode != Screen.fullScreenMode)
                    Screen.SetResolution(width, height, mode);
            }
            Notify();
        }

        static void Notify() => Changed?.Invoke();

        /// <summary>Writes PlayerPrefs to disk (settings page closes; Unity also saves on quit).</summary>
        public static void Flush() => PlayerPrefs.Save();
    }
}
