using UnityEngine;
using Walogamejam.Economy;

namespace Walogamejam.UI
{
    // Temporary IMGUI stat panel, drawn on the left of the Tab screen by PlayerListScreen.
    // Reads PlayerProgression.Local; "+" asks the host, which only accepts during preparation.
    public static class StatPanel
    {
        static readonly string[] Names = { "Max can", "Can yenileme", "Zırh", "Mana", "Güç", "Yetenek gücü" };
        // Same icons as the shop and the Kodeks (ShopSkin): heart, regen, shield, mana, sword, ability.
        static readonly EffectKind[] Icons = { EffectKind.Health, EffectKind.Regen, EffectKind.Defense, EffectKind.Mana, EffectKind.Attack, EffectKind.Ability };
        const float IconSize = 24;
        internal const float DrawerWidth = 276f;
        static readonly Color DrawerDivider = new(.25f, .14f, .06f, .26f);
        static GUIStyle cell, bold, drawerCell, drawerBold;

        static void EnsureStyles()
        {
            if (cell != null) return;
            cell = new GUIStyle(GUI.skin.label) { font = GameFont.Font ?? GUI.skin.font, fontSize = 17 };
            bold = new GUIStyle(cell) { fontStyle = FontStyle.Bold };
            drawerCell = new GUIStyle(cell)
            {
                fontSize = 15, padding = new RectOffset(), alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip, normal = { textColor = new Color(.16f, .095f, .055f) }
            };
            drawerBold = new GUIStyle(drawerCell) { fontStyle = FontStyle.Bold, fontSize = 17 };
        }

        internal static void DrawDrawer()
        {
            var p = PlayerProgression.Local;
            var wallet = PlayerWallet.Local;
            if (!p || !wallet) return;
            EnsureStyles();
            var panel = new Rect(0, 145, DrawerWidth, 546);
            ShopSkin.Parchment(panel, Color.white, mirrored: true);
            const float contentLeft = 18f, textLeft = 55f, buttonWidth = 41f;
            // The mirrored parchment puts the original left roll on the right.
            float contentRight = panel.xMax - ShopSkin.ParchmentBorders().x - 16f;
            float buttonLeft = contentRight - buttonWidth;
            float textWidth = buttonLeft - textLeft - 12f;
            float contentWidth = contentRight - contentLeft;
            int level = p.LevelFor(wallet.Xp, out int into, out int needed);
            GUI.Label(new Rect(contentLeft, 174, contentWidth, 22), $"Seviye {level}", drawerBold);
            GUI.Label(new Rect(contentLeft, 198, contentWidth, 20), $"{into}/{needed} XP", drawerCell);
            GUI.Label(new Rect(contentLeft, 221, contentWidth, 22), $"Gelişim puanı: {p.SkillPoints}", drawerBold);
            ShopSkin.Fill(new Rect(contentLeft, 251, contentWidth, 1), DrawerDivider);
            for (int i = 0; i < PlayerProgression.StatCount; i++)
            {
                float y = 261 + i * 63;
                var stat = (PlayerStat)i;
                int cost = p.Cost(stat);
                ShopSkin.Icon(new Rect(contentLeft, y + 10, 29, 29), Icons[i], false);
                GUI.Label(new Rect(textLeft, y + 3, textWidth, 21), Names[i], drawerCell);
                GUI.Label(new Rect(textLeft, y + 27, textWidth, 23), p.Describe(stat), drawerBold);
                if (PreparationShop.Button(new Rect(buttonLeft, y + 9, buttonWidth, 36), $"+{cost}", PlayerProgression.SpendingOpen && p.SkillPoints >= cost))
                    p.RequestUpgrade(stat);
            }
        }

        public static void Draw()
        {
            var p = PlayerProgression.Local;
            var wallet = PlayerWallet.Local;
            if (p == null || wallet == null) return;
            EnsureStyles();

            float w = 520, row = 34;
            var area = new Rect(40, 140, w, 120 + PlayerProgression.StatCount * row);
            GUI.Box(area, GUIContent.none);
            GUI.Box(area, GUIContent.none);
            int level = p.LevelFor(wallet.Xp, out int into, out int needed);
            ShopSkin.Icon(new Rect(area.x + 14, area.y + 9, IconSize, IconSize), EffectKind.Xp, false);
            GUI.Label(new Rect(area.x + 16 + IconSize + 4, area.y + 10, w - 36 - IconSize, 26), $"Level {level}   ·   XP {into}/{needed}   ·   Skill point: {p.SkillPoints}", bold);
            bool open = PlayerProgression.SpendingOpen;
            GUI.Label(new Rect(area.x + 16, area.y + 38, w - 32, 26),
                open ? "Dalga arası: puan harcayabilirsin." : "Puanlar yalnız dalga arasında harcanır.", cell);
            GUI.Label(new Rect(area.x + 16, area.y + 72, 170, 26), "Stat", bold);
            GUI.Label(new Rect(area.x + 186, area.y + 72, 170, 26), "Değer", bold);
            GUI.Label(new Rect(area.x + 356, area.y + 72, 80, 26), "Maliyet", bold);
            float y = area.y + 106;
            for (int i = 0; i < PlayerProgression.StatCount; i++)
            {
                var stat = (PlayerStat)i;
                int cost = p.Cost(stat);
                ShopSkin.Icon(new Rect(area.x + 14, y + 1, IconSize, IconSize), Icons[i], false);
                GUI.Label(new Rect(area.x + 16 + IconSize + 4, y, 170 - IconSize - 4, 26), $"{Names[i]} ({p.Rank(stat)})", cell);
                GUI.Label(new Rect(area.x + 186, y, 170, 26), p.Describe(stat), cell);
                GUI.Label(new Rect(area.x + 356, y, 80, 26), cost.ToString(), cell);
                GUI.enabled = open && p.SkillPoints >= cost;
                if (GUI.Button(new Rect(area.x + 450, y - 2, 50, 28), "+"))
                {
                    GUI.enabled = true;
                    p.RequestUpgrade(stat); // host: points and ranks change at once; stop drawing this pass
                    return;
                }
                GUI.enabled = true;
                y += row;
            }
        }
    }
}
