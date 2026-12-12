using UnityEngine;

namespace Walogamejam.UI
{
    /// <summary>
    /// Team drawings used by the IMGUI shop (Assets/_Game/Art/UI). Loaded from Resources so the textures ship in a build
    /// without a scene reference. Asset: Assets/_Game/UI/Resources/ShopArt.asset.
    /// </summary>
    public sealed class ShopArt : ScriptableObject
    {
        public const string ResourcePath = "ShopArt";

        [Header("Backgrounds")]
        public Texture2D wood;
        public Texture2D bronzePaper, silverPaper, goldPaper;

        [Header("Icons")]
        public Texture2D swordIcon;
        public Texture2D shieldIcon, abilityIcon, reroll;
        [Tooltip("Assets/_Game/Art/Loot: gold and XP effect icons.")]
        public Texture2D goldIcon, xpIcon;

        static ShopArt cached;
        static bool loaded;

        public static ShopArt Get
        {
            get
            {
                if (!loaded || cached == null) { cached = Resources.Load<ShopArt>(ResourcePath); loaded = true; }
                return cached;
            }
        }
    }
}
