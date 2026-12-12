using UnityEngine;
using UnityEngine.UIElements;

namespace Walogamejam.UI
{
    /// <summary>
    /// Main menu look from the team's drawings (ShopArt): the panel is the graveyard.png tombstone, every button a stone slab
    /// (namestone1.png, namestone2.png on hover) and the primary / selected button the gold plate (goldname.png).
    /// The PNGs have wide transparent margins, so each is cropped to its alpha bounds (ShopSkin UVs) and 9-sliced.
    /// Buttons made later by code (lobby, Kalıcı gelişim, Ayarlar, Kodeks) are skinned by a short repeating pass.
    /// </summary>
    internal static class MenuSkin
    {
        const string StoneClass = "stone-button";
        static Sprite panel, stone, stoneHover, gold;
        static Button hovered;
        static readonly Color Idle = new(.93f, .93f, .93f, 1f);
        static readonly TextShadow Shadow = new() { offset = new Vector2(1.5f, 1.5f), blurRadius = 2f, color = new Color(0f, 0f, 0f, .95f) };

        static bool Load()
        {
            if (stone != null) return true;
            var art = ShopArt.Get;
            if (art == null || art.stoneButton == null) return false;
            // Borders as a share of the cropped drawing: tombstone frame and arched top; slab and plate outlines.
            panel = ShopSkin.SlicedSprite(art.menuPanel, ShopSkin.MenuPanelUV, .12f, .12f, .17f, .14f);
            stone = ShopSkin.SlicedSprite(art.stoneButton, ShopSkin.StoneUV, .08f, .08f, .25f, .3f);
            stoneHover = ShopSkin.SlicedSprite(art.stoneButtonHover, ShopSkin.StoneHoverUV, .08f, .08f, .25f, .3f) ?? stone;
            gold = ShopSkin.SlicedSprite(art.goldButton, ShopSkin.GoldNameUV, .1f, .1f, .25f, .3f) ?? stone;
            return true;
        }

        public static void Init(VisualElement root)
        {
            if (!Load()) return;
            var scroll = root.Q<ScrollView>(className: "main-menu__panel");
            if (scroll != null && panel != null)
            {
                scroll.style.backgroundImage = new StyleBackground(panel);
                scroll.AddToClassList("main-menu__panel--stone");
            }
            Apply(root);
            root.schedule.Execute(() => Apply(root)).Every(200);
        }

        /// <summary>Skins every button under scope (idempotent; call after building buttons to avoid a frame of the old look).</summary>
        public static void Apply(VisualElement scope)
        {
            if (scope == null || !Load()) return;
            scope.Query<Button>().ForEach(Skin);
        }

        static void Skin(Button b)
        {
            if (!b.ClassListContains(StoneClass))
            {
                b.AddToClassList(StoneClass);
                b.style.backgroundColor = Color.clear;
                b.style.borderTopWidth = b.style.borderBottomWidth = b.style.borderLeftWidth = b.style.borderRightWidth = 0;
                b.style.color = Color.white;
                b.style.textShadow = Shadow;
                b.style.unityFontStyleAndWeight = FontStyle.Bold;
                b.style.unityTextAlign = TextAnchor.MiddleCenter;
                b.RegisterCallback<PointerEnterEvent>(_ => { hovered = b; Refresh(b); });
                b.RegisterCallback<PointerLeaveEvent>(_ => { if (hovered == b) hovered = null; Refresh(b); });
            }
            Refresh(b);
        }

        static void Refresh(Button b)
        {
            bool primary = b.ClassListContains("primary") || b.ClassListContains("codex-tab--selected");
            bool hover = hovered == b && b.enabledInHierarchy;
            var sprite = primary ? gold : hover ? stoneHover : stone;
            if (b.style.backgroundImage.value.sprite != sprite) b.style.backgroundImage = new StyleBackground(sprite);
            var tint = hover || primary ? Color.white : Idle;
            if (b.style.unityBackgroundImageTintColor.value != tint) b.style.unityBackgroundImageTintColor = tint;
        }
    }
}
