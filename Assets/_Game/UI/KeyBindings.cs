using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SoulForest.UI
{
    // Per-computer key overrides for the project-wide Player map (PlayerPrefs only, never synced).
    // Overrides are applied to InputSystem.actions, so every script that reads it picks them up.
    // The saved overrides carry a signature of the action asset layout (action and binding ids). When the asset
    // changes (e.g. a new action is added) the old overrides are dropped instead of being applied to a different
    // layout. Overrides are only applied while every action of the asset is disabled.
    public static class KeyBindings
    {
        const string PrefsKey = "input.bindingOverrides";
        const string SignatureKey = "input.bindingOverrides.layout";
        public const string KeyboardGroup = "Keyboard&Mouse";

        public static InputActionMap PlayerMap => InputSystem.actions != null ? InputSystem.actions.FindActionMap("Player") : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Load()
        {
            var actions = InputSystem.actions;
            if (actions == null) return;
            string json = PlayerPrefs.GetString(PrefsKey, "");
            string saved = PlayerPrefs.GetString(SignatureKey, "");
            string current = LayoutSignature(actions);
            // The former Drop removal and Ready / MoveTurret default swap keep the remaining binding IDs.
            bool migrate = current == "v1-71bc1ad4" && (saved == "v1-1968f34c" || saved == "v1-12e7939f");
            bool compatible = !string.IsNullOrEmpty(json) && (saved == current || migrate);
            if (!string.IsNullOrEmpty(json) && !compatible)
            {
                Debug.Log("Tuş ayarları eski bir tuş düzenine ait; varsayılan tuşlar kullanılıyor.");
                DeleteSaved();
            }

            WhileDisabled(actions, () =>
            {
                actions.RemoveAllBindingOverrides(); // Editor: no stale overrides from an earlier Play Mode
                if (!compatible) return;
                try
                {
                    actions.LoadBindingOverridesFromJson(json);
                    if (migrate) Save();
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("Tuş ayarları okunamadı, varsayılanlar kullanılıyor: " + ex.Message);
                    actions.RemoveAllBindingOverrides();
                    DeleteSaved();
                }
            });
        }

        public static void Save()
        {
            var actions = InputSystem.actions;
            PlayerPrefs.SetString(PrefsKey, actions.SaveBindingOverridesAsJson());
            PlayerPrefs.SetString(SignatureKey, LayoutSignature(actions));
            PlayerPrefs.Save();
        }

        public static void ResetToDefaults()
        {
            var actions = InputSystem.actions;
            WhileDisabled(actions, actions.RemoveAllBindingOverrides);
            DeleteSaved();
        }

        static void DeleteSaved()
        {
            PlayerPrefs.DeleteKey(PrefsKey);
            PlayerPrefs.DeleteKey(SignatureKey);
            PlayerPrefs.Save();
        }

        // Disables every map of the asset, runs the change, then re-enables the maps that were enabled before.
        // Changing bindings of enabled actions makes the Input System re-resolve live state; doing it on disabled
        // actions keeps the action state and its key monitors consistent.
        public static void WhileDisabled(InputActionAsset actions, Action change)
        {
            if (actions == null) return;
            var wasEnabled = new List<InputActionMap>();
            foreach (var map in actions.actionMaps)
                if (map.enabled) { wasEnabled.Add(map); map.Disable(); }
            try { change(); }
            finally
            {
                foreach (var map in wasEnabled) map.Enable();
            }
        }

        // Stable text built from map, action and binding ids/paths: any added, removed or moved action or binding
        // changes it.
        static string LayoutSignature(InputActionAsset actions)
        {
            unchecked
            {
                uint hash = 2166136261;
                void Mix(string s)
                {
                    foreach (char c in s ?? "") { hash ^= c; hash *= 16777619; }
                    hash ^= '|'; hash *= 16777619;
                }
                foreach (var map in actions.actionMaps)
                {
                    Mix(map.id.ToString());
                    foreach (var action in map.actions) Mix(action.id.ToString());
                    foreach (var binding in map.bindings) { Mix(binding.id.ToString()); Mix(binding.path); Mix(binding.action); }
                }
                return "v1-" + hash.ToString("x8");
            }
        }

        // Current keyboard/mouse key for a Player action, e.g. "Y". Used for on-screen prompts.
        public static string Display(string actionName)
        {
            var action = PlayerMap?.FindAction(actionName);
            if (action == null) return "?";
            string text = action.GetBindingDisplayString(InputBinding.MaskByGroup(KeyboardGroup));
            if (string.IsNullOrEmpty(text)) text = action.GetBindingDisplayString();
            return string.IsNullOrEmpty(text) ? "—" : text;
        }
    }
}
