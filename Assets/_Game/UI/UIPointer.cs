using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Walogamejam.UI
{
    /// <summary>
    /// Tells gameplay whether the mouse is over an interactive UI Toolkit panel,
    /// so a click on UI (e.g. a button) does not also re-lock the cursor.
    /// Call <see cref="Track"/> once for each panel element that should block gameplay clicks.
    /// </summary>
    public static class UIPointer
    {
        static readonly HashSet<VisualElement> Hovered = new();

        /// <summary>Set by an IMGUI panel (e.g. Tab player list) while it wants the free cursor.</summary>
        public static bool PanelOpen { get; set; }

        public static bool IsOverUI
        {
            get
            {
                if (PanelOpen) return true;
                Hovered.RemoveWhere(e => e.panel == null);
                foreach (var e in Hovered)
                    if (e.resolvedStyle.display != DisplayStyle.None && e.resolvedStyle.visibility == Visibility.Visible)
                        return true;
                return false;
            }
        }

        public static void Track(VisualElement element)
        {
            element.RegisterCallback<PointerEnterEvent>(_ => Hovered.Add(element));
            element.RegisterCallback<PointerLeaveEvent>(_ => Hovered.Remove(element));
            element.RegisterCallback<DetachFromPanelEvent>(_ => Hovered.Remove(element));
        }
    }
}
