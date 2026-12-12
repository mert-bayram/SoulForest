using UnityEngine.UIElements;
using Walogamejam.Audio;

namespace Walogamejam.UI
{
    /// <summary>UI click sound for every Button / Toggle under a UI Toolkit root (call once per root).</summary>
    public static class UISounds
    {
        public static void Attach(VisualElement root)
        {
            root.RegisterCallback<ClickEvent>(e =>
            {
                if (e.target is not VisualElement target) return;
                if (target is Button || target is Toggle || target.GetFirstAncestorOfType<Button>() != null
                    || target.GetFirstAncestorOfType<Toggle>() != null)
                    AudioManager.Play2D(SoundId.UiClick);
            }, TrickleDown.TrickleDown);
        }
    }
}
