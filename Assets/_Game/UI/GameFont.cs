using UnityEngine;

namespace Walogamejam.UI
{
    /// <summary>
    /// MedievalSharp (Google Fonts, OFL; Assets/_Game/Fonts/MedievalSharp) for every IMGUI text: HUD, shop, Şeytanın Gözü, Tab list,
    /// votes, results, boss bar, notices and world text. Every OnGUI calls Apply first; styles without their own font
    /// (all of ours) then draw with it. Glyphs the font lacks (★ ✔ →) come from the OS fallback (fontNames on the import).
    /// UI Toolkit screens get the same font from GameTheme.tss (MedievalSharp-SDF.asset).
    /// </summary>
    public static class GameFont
    {
        public static Font Font => ShopArt.Get != null ? ShopArt.Get.font : null;

        public static void Apply()
        {
            var font = Font;
            if (font != null && GUI.skin.font != font) GUI.skin.font = font;
        }
    }
}
