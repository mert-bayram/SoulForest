using UnityEngine;
using UnityEngine.InputSystem;

namespace Walogamejam.UI
{
    // Per-computer key overrides for the project-wide Player map (PlayerPrefs only, never synced).
    // Overrides are applied to InputSystem.actions, so every script that reads it picks them up.
    public static class KeyBindings
    {
        const string PrefsKey = "input.bindingOverrides";
        public const string KeyboardGroup = "Keyboard&Mouse";

        public static InputActionMap PlayerMap => InputSystem.actions != null ? InputSystem.actions.FindActionMap("Player") : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Load()
        {
            var actions = InputSystem.actions;
            if (actions == null) return;
            actions.RemoveAllBindingOverrides(); // Editor: no stale overrides from an earlier Play Mode
            string json = PlayerPrefs.GetString(PrefsKey, "");
            if (string.IsNullOrEmpty(json)) return;
            try { actions.LoadBindingOverridesFromJson(json); }
            catch (System.Exception ex) { Debug.LogWarning("Tuş ayarları okunamadı, varsayılanlar kullanılıyor: " + ex.Message); }
        }

        public static void Save()
        {
            PlayerPrefs.SetString(PrefsKey, InputSystem.actions.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }

        public static void ResetToDefaults()
        {
            InputSystem.actions.RemoveAllBindingOverrides();
            PlayerPrefs.DeleteKey(PrefsKey);
            PlayerPrefs.Save();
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
