using UnityEditor;

namespace Walogamejam.UI.EditorTools
{
    // The project has Enter Play Mode Options with domain reload disabled. When the project-wide .inputactions file
    // is reimported (git pull/merge, editing the asset) the Input System keeps the key monitors of the old action
    // state alive; every key press then throws "Map/Binding/Control index out of range" until the next domain
    // reload. Requesting a script reload after such an import clears that stale state.
    sealed class InputActionsReloadGuard : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var path in imported)
            {
                if (!path.EndsWith(".inputactions")) continue;
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    // Reloading in Play Mode would stop the game; reload once Play Mode ends.
                    EditorApplication.playModeStateChanged -= ReloadAfterPlay;
                    EditorApplication.playModeStateChanged += ReloadAfterPlay;
                }
                else
                    EditorUtility.RequestScriptReload();
                return;
            }
        }

        static void ReloadAfterPlay(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.playModeStateChanged -= ReloadAfterPlay;
            EditorUtility.RequestScriptReload();
        }
    }
}
