using UnityEngine;

namespace Walogamejam.UI
{
    /// <summary>
    /// Team drawings and the game font used by the IMGUI shop, the HUD and the main menu (Assets/_Game/Art/UI, Assets/_Game/Fonts). Loaded from Resources so the textures ship in a build
    /// without a scene reference. Asset: Assets/_Game/UI/Resources/ShopArt.asset.
    /// </summary>
    public sealed class ShopArt : ScriptableObject
    {
        public const string ResourcePath = "ShopArt";

        [Header("Backgrounds")]
        public Texture2D wood;
        [Tooltip("gold_paper: shop and Kodeks cards. bronze/silver_paper: Kodeks enemy cards (by threat).")]
        public Texture2D bronzePaper, silverPaper, goldPaper;

        [Header("Icons")]
        public Texture2D swordIcon;
        public Texture2D shieldIcon, abilityIcon, reroll;
        [Tooltip("Assets/_Game/Art/Loot: gold and XP effect icons (XP: souls.png).")]
        public Texture2D goldIcon, xpIcon;
        [Tooltip("Health (heart.png), health regeneration (regen.png) and bank (gold_pot.png) icons.")]
        public Texture2D healthIcon, regenIcon, bankIcon;
        [Tooltip("Mana stats and mana augments (Art/UI/mana.png, hand drawn).")]
        public Texture2D manaIcon;

        [Header("Shop (B)")]
        [Tooltip("shopUI.png: parchment of the Şeytanın Gözü cards and the bank panel.")]
        public Texture2D shopParchment;
        [Tooltip("button.png: the Şeytanın Gözü button and the buy/upgrade buttons.")]
        public Texture2D actionButton;

        [Header("Main menu")]
        [Tooltip("graveyard.png: tombstone panel behind the menu.")]
        public Texture2D menuPanel;
        [Tooltip("namestone1.png (normal), namestone2.png (hover), goldname.png (primary / selected).")]
        public Texture2D stoneButton, stoneButtonHover, goldButton;

        [Header("Font (every text in the game)")]
        [Tooltip("Assets/_Game/Fonts/MedievalSharp/MedievalSharp-Regular.ttf: IMGUI text (GameFont.Apply sets it as GUI.skin.font). UI Toolkit uses MedievalSharp-SDF.asset through GameTheme.tss.")]
        public Font font;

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
