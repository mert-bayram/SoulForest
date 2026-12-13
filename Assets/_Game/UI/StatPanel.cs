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
        static GUIStyle cell, bold;

        internal static void DrawDrawer()
        {
            var p = PlayerProgression.Local;
            var wallet = PlayerWallet.Local;
            if (!p || !wallet) return;
            cell ??= new GUIStyle(GUI.skin.label) { fontSize = 17 };
            bold ??= new GUIStyle(cell) { fontStyle = FontStyle.Bold };
            var panel = new Rect(0, 145, 222, 516);
            ShopSkin.Fill(panel, new Color(.075f,.055f,.04f,.96f));
            ShopSkin.Frame(panel, new Color(.8f,.61f,.32f),2);
            int level = p.LevelFor(wallet.Xp, out int into, out int needed);
            ShopSkin.Label(new Rect(12,159,206,30), $"Seviye {level}   ·   {into}/{needed} XP", bold);
            ShopSkin.Label(new Rect(12,190,206,28), $"Gelişim puanı  {p.SkillPoints}", bold);
            for (int i = 0; i < PlayerProgression.StatCount; i++)
            {
                float y = 230 + i * 70;
                var stat = (PlayerStat)i;
                int cost = p.Cost(stat);
                ShopSkin.Icon(new Rect(11,y+10,34,34),Icons[i],false);
                ShopSkin.Label(new Rect(50,y,122,26),Names[i],cell);
                ShopSkin.Label(new Rect(50,y+26,125,27),p.Describe(stat),bold);
                GUI.enabled = PlayerProgression.SpendingOpen && p.SkillPoints >= cost;
                bool clicked = GUI.Button(new Rect(166,y+8,46,39), $"+ {cost}");
                GUI.enabled = true;
                if (clicked) p.RequestUpgrade(stat);
            }
        }

        public static void Draw()
        {
            var p = PlayerProgression.Local;
            var wallet = PlayerWallet.Local;
            if (p == null || wallet == null) return;
            cell ??= new GUIStyle(GUI.skin.label) { fontSize = 17 };
            bold ??= new GUIStyle(cell) { fontStyle = FontStyle.Bold };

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
