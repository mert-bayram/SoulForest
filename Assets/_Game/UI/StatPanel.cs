using UnityEngine;
using SoulForest.Economy;

namespace SoulForest.UI
{
    // Stat upgrades occupy the left parchment of the preparation shop.
    // Reads PlayerProgression.Local; "+" asks the host, which only accepts during preparation.
    public static class StatPanel
    {
        static readonly string[] Names = { "Max can", "Can yenileme", "Zırh", "Mana", "Saldırı gücü", "Yetenek gücü" };
        // Same icons as the shop and the Kodeks (ShopSkin): heart, regen, shield, mana, sword, ability.
        static readonly EffectKind[] Icons = { EffectKind.Health, EffectKind.Regen, EffectKind.Defense, EffectKind.Mana, EffectKind.Attack, EffectKind.Ability };
        internal static readonly Rect Bounds = new(0, 145, 276, 546);
        static readonly Color DrawerDivider = new(.25f, .14f, .06f, .26f);
        static GUIStyle drawerCell, drawerBold;

        static void EnsureStyles()
        {
            if (drawerCell != null) return;
            drawerCell = new GUIStyle(GUI.skin.label)
            {
                font = GameFont.Font ?? GUI.skin.font,
                fontSize = 15, padding = new RectOffset(), alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip, normal = { textColor = new Color(.16f, .095f, .055f) }
            };
            drawerBold = new GUIStyle(drawerCell) { fontStyle = FontStyle.Bold, fontSize = 17 };
        }

        public static void Draw()
        {
            var p = PlayerProgression.Local;
            if (!p) return;
            EnsureStyles();
            ShopSkin.Parchment(Bounds, Color.white, mirrored: true);
            const float contentLeft = 18f, textLeft = 55f, buttonWidth = 41f;
            // The mirrored parchment puts the original left roll on the right.
            float contentRight = Bounds.xMax - ShopSkin.ParchmentBorders().x - 16f;
            float buttonLeft = contentRight - buttonWidth;
            float textWidth = buttonLeft - textLeft - 12f;
            float contentWidth = contentRight - contentLeft;
            GUI.Label(new Rect(contentLeft, 176, contentWidth, 22), L10n.F("Yetenek puanı: {0}", p.SkillPoints), drawerBold);
            ShopSkin.Fill(new Rect(contentLeft, 206, contentWidth, 1), DrawerDivider);
            const float pulseSeconds = 2f;
            float glow = .5f - .5f * Mathf.Cos(Time.unscaledTime * (2f * Mathf.PI / pulseSeconds));
            for (int i = 0; i < PlayerProgression.StatCount; i++)
            {
                float y = 218 + i * 71;
                var stat = (PlayerStat)i;
                int cost = p.Cost(stat);
                ShopSkin.Icon(new Rect(contentLeft, y + 10, 29, 29), Icons[i], false);
                GUI.Label(new Rect(textLeft, y + 3, textWidth, 21), L10n.T(Names[i]), drawerCell);
                GUI.Label(new Rect(textLeft, y + 27, textWidth, 23), p.Describe(stat), drawerBold);
                if (PreparationShop.UpgradeButton(new Rect(buttonLeft, y + 9, buttonWidth, 36), PlayerProgression.SpendingOpen && p.SkillPoints >= cost, glow))
                    p.RequestUpgrade(stat);
            }
        }
    }
}
