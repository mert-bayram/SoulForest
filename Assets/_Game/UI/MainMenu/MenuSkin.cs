using UnityEngine;
using UnityEngine.UIElements;

namespace SoulForest.UI
{
    internal static class MenuSkin
    {
        static Sprite panel, stone, stoneHover, nameplate, slicedStone, slicedHover;
        static readonly Color Idle = new(.93f, .93f, .93f, 1f);

        public static void Init(VisualElement root, bool watchForChanges = true)
        {
            var art = ShopArt.Get;
            if (art == null) return;

            panel ??= ShopSkin.SlicedSprite(art.menuPanel, ShopSkin.MenuPanelUV, .12f, .12f, .17f, .14f);
            stone ??= ShopSkin.Cropped(art.stoneButton, ShopSkin.StoneUV);
            stoneHover ??= ShopSkin.Cropped(art.stoneButtonHover, ShopSkin.StoneHoverUV);
            nameplate ??= ShopSkin.Cropped(art.goldButton, ShopSkin.GoldNameUV);
            slicedStone ??= ShopSkin.SlicedSprite(art.stoneButton, ShopSkin.StoneUV, .08f, .08f, .25f, .3f);
            slicedHover ??= ShopSkin.SlicedSprite(art.stoneButtonHover, ShopSkin.StoneHoverUV, .08f, .08f, .25f, .3f);

            var scroll = root.Q<ScrollView>("menu-panel");
            StyleScrollbar(scroll);
            if (panel != null)
            {
                scroll.style.backgroundImage = new StyleBackground(panel);
                scroll.AddToClassList("main-menu__panel--stone");
            }

            if (nameplate != null)
            {
                var nickname = root.Q<TextField>("nickname");
                nickname.style.backgroundImage = new StyleBackground(nameplate);
                nickname.AddToClassList("main-menu__nameplate--art");
            }

            Apply(root);
            if (watchForChanges)
                root.schedule.Execute(() => Apply(root)).Every(200);
        }

        internal static void StyleScrollbar(ScrollView scroll)
        {
            var art = ShopArt.Get;
            if (scroll == null || !art || !art.goldButton) return;
            var bar = scroll.verticalScroller;
            var handle = bar.slider.Q("unity-dragger");
            if (handle == null) return;
            bar.AddToClassList("forest-scrollbar");
            bar.lowButton.style.display = DisplayStyle.None;
            bar.highButton.style.display = DisplayStyle.None;
            handle.style.backgroundImage = new StyleBackground(
                ShopSkin.SlicedSprite(art.goldButton, ShopSkin.GoldNameUV, .16f, .16f, .24f, .24f));
        }

        public static void Apply(VisualElement scope)
        {
            if (stone == null) return;
            scope.Query<Button>().ForEach(Skin);
        }

        static void Skin(Button button)
        {
            if (button.name == "keys-page") return;
            bool landing = button.ClassListContains("menu-slab");
            string skinClass = landing ? "menu-slab--art" : "stone-button";
            if (button.ClassListContains(skinClass)) return;
            var normal = new StyleBackground(landing ? stone : slicedStone);
            var hoverArt = landing ? stoneHover : slicedHover;
            var hover = hoverArt != null ? new StyleBackground(hoverArt) : normal;
            button.AddToClassList(skinClass);
            button.style.backgroundImage = normal;
            button.RegisterCallback<PointerEnterEvent>(_ =>
            {
                button.style.backgroundImage = hover;
                button.style.unityBackgroundImageTintColor = Color.white;
            });
            button.RegisterCallback<PointerLeaveEvent>(_ =>
            {
                button.style.backgroundImage = normal;
                button.style.unityBackgroundImageTintColor = Idle;
            });
            button.style.unityBackgroundImageTintColor = Idle;
        }
    }
}
