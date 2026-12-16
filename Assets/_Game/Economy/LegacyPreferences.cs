#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace SoulForest.Economy
{
    // Changing the company changes Unity's Windows PlayerPrefs key. Read only game
    // settings from the old location, leaving the old profile and cloud credentials alone.
    static class LegacyPreferences
    {
        const string Migrated = "SoulForest.profileImported";
#if UNITY_EDITOR
        const string Source = @"Software\Unity\UnityEditor\DefaultCompany\SoulForest";
#else
        const string Source = @"Software\DefaultCompany\SoulForest";
#endif
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int RegGetValueW(IntPtr key, string subKey, string name, uint flags,
            out uint type, [Out] byte[] data, ref uint size);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Import()
        {
            if (PlayerPrefs.HasKey(Migrated)) return;
            var buffer = new byte[65536];
            foreach (string name in new[] { "SoulForest.Nickname", "SoulForest.prestige.v1",
                "input.bindingOverrides", "input.bindingOverrides.layout", "RelayRegion", "menu.soloPick",
                "settings.master", "settings.music", "settings.sfx", "settings.sensitivity", "settings.fov",
                "settings.fullscreen", "settings.width", "settings.height", "settings.quality", "settings.vsync" })
            {
                if (PlayerPrefs.HasKey(name)) continue;
                uint hash = 5381;
                foreach (char c in name) hash = unchecked(hash * 33 ^ c);
                uint size = (uint)buffer.Length;
                if (RegGetValueW(new IntPtr(unchecked((int)0x80000001)), Source, name + "_h" + hash,
                    0xffff, out uint type, buffer, ref size) != 0 || size == 0) continue;
                if (type == 4 && size == 4) PlayerPrefs.SetInt(name, BitConverter.ToInt32(buffer, 0));
                else if (type == 3 && name.StartsWith("settings.") && size == 4)
                {
                    float value = BitConverter.ToSingle(buffer, 0);
                    if (float.IsFinite(value)) PlayerPrefs.SetFloat(name, value);
                }
                else if (type == 3 || type == 1)
                    PlayerPrefs.SetString(name, (type == 1 ? Encoding.Unicode : Encoding.UTF8)
                        .GetString(buffer, 0, (int)size).TrimEnd('\0'));
            }
            PlayerPrefs.SetInt(Migrated, 1);
            PlayerPrefs.Save();
        }
    }
}
#endif
