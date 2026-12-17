using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using SoulForest.Combat;
using SoulForest.Economy;
using SoulForest.Enemies;
using SoulForest.Network;

namespace SoulForest.UI
{
    /// <summary>
    /// Main menu "Kodeks": the game's encyclopedia. Nothing is written here by hand: every tab is built from the code catalogs
    /// (AugmentCatalog.Cards, WeaponKind / CharacterClass with the Weapons texts, EnemyCatalog, the Player input actions),
    /// so new content shows up by itself. Built on each open, so key changes in Ayarlar are shown too.
    /// </summary>
    internal sealed class CodexPage
    {
        static readonly string[] TabNames = { "Sınıflar", "Silahlar", "Eklentiler", "Düşmanlar" };

        readonly VisualElement tabs, content;
        int tab;

        public CodexPage(VisualElement root)
        {
            tabs = root.Q<VisualElement>("codex-tabs");
            content = root.Q<VisualElement>("codex-content");
            var wood = ShopSkin.WoodSprite;
            if (wood != null) tabs.style.backgroundImage = new StyleBackground(wood);
            tabs.Clear();
            for (int i = 0; i < TabNames.Length; i++)
            {
                int index = i;
                var button = new Button(() => Select(index)) { text = L10n.T(TabNames[i]) };
                button.AddToClassList("codex-tab");
                tabs.Add(button);
            }
        }

        public void Build()
        {
            for (int i = 0; i < tabs.childCount; i++)
                ((Button)tabs[i]).text = L10n.T(TabNames[i]);
            Select(tab);
        }

        void Select(int index)
        {
            tab = index;
            for (int i = 0; i < tabs.childCount; i++) tabs[i].EnableInClassList("codex-tab--selected", i == tab);
            content.Clear();
            switch (tab)
            {
                case 0: BuildClasses(); break;
                case 1: BuildWeapons(); break;
                case 2: BuildAugments(); break;
                default: BuildEnemies(); break;
            }
            var scroll = content.GetFirstAncestorOfType<ScrollView>();
            if (scroll != null) scroll.scrollOffset = Vector2.zero;
        }

        // ---------- Tabs ----------

        void BuildClasses()
        {
            Note(L10n.F("Tuşlar: [{0}] normal saldırı · [{1}] nişan/ikincil · [{2}] sınıf yeteneği · [{3}] silah yeteneği · [{4}] dash. Yalnızca Mage saldırıları ile Mage ve Archer yetenekleri mana harcar.", Key("Attack"), Key("AltAttack"), Key("CharacterAbility"), Key("WeaponAbility"), Key("Dash")));
            var grid = Grid();
            foreach (CharacterClass c in Enum.GetValues(typeof(CharacterClass)))
            {
                var card = Card(grid, Weapons.ClassName(c), EffectKind.Defense, GoldPaper);
                Line(card, Text(Weapons.ClassRole(c)), null);
                Line(card, $"[{Key("CharacterAbility")}]  " + Text(Weapons.ClassAbility(c)), null);
                Line(card, L10n.F("Başlangıç silahı: {0}", Weapons.Name(Weapons.StarterOf(c))), null);
                string weapons = "";
                foreach (WeaponKind w in Enum.GetValues(typeof(WeaponKind)))
                    if (w != WeaponKind.None && Weapons.ClassOf(w) == c) weapons += (weapons.Length > 0 ? ", " : "") + Weapons.Name(w);
                Line(card, L10n.T("Silahlar: ") + weapons, null);
            }
        }

        void BuildWeapons()
        {
            Note(L10n.T("Silahı olmayan oyuncu normal saldırı ve E kullanamaz; Q her zaman çalışır. Başka sınıfın silahı yerden alınamaz."));
            var grid = Grid();
            foreach (WeaponKind w in Enum.GetValues(typeof(WeaponKind)))
            {
                if (w == WeaponKind.None) continue;
                var card = Card(grid, Weapons.Name(w), EffectKind.Attack, GoldPaper);
                Line(card, $"{Weapons.ClassName(Weapons.ClassOf(w))} · {Weapons.Source(w)}", null);
                int cost = Weapons.NormalManaCost(w);
                string mana = cost > 0 ? $" ({cost} mana)" : "";
                Line(card, $"[{Key("Attack")}]  " + Text(Weapons.Attack(w)) + mana, null);
                Line(card, L10n.T("Pasif · ") + Weapons.Passive(w), null);
                Line(card, $"[{Key("WeaponAbility")}]  " + Text(Weapons.Ability(w)), null);
            }
        }

        void BuildAugments()
        {
            Note(L10n.T("Şeytanın Gözü için altın öde, üç tekliften birini seç. Her teklifi bir kez ücretsiz yenileyebilirsin. Yeşil sayılar avantajları, kırmızı sayılar dezavantajları gösterir. [T] işaretli etkiler bütün takımı etkiler."));
            foreach (var key in ShopSkin.Groups)
            {
                var group = L10n.T(key);
                int count = 0;
                foreach (int id in AugmentCatalog.ActiveIds) if (ShopSkin.GroupOf(AugmentCatalog.Cards[id]) == group) count++;
                if (count == 0) continue;
                Section(L10n.F("{0}   ·   {1} kart", group, count), SectionColor);
                var grid = Grid();
                foreach (int id in AugmentCatalog.ActiveIds)
                {
                    var c = AugmentCatalog.Cards[id];
                    if (ShopSkin.GroupOf(c) != group) continue;
                    var card = Card(grid, L10n.T(c.Name), ShopSkin.CategoryOf(c), GoldPaper);
                    foreach (var line in ShopSkin.AugmentEffects(c))
                    {
                        var label = new Label(line.text);
                        label.AddToClassList("codex-line");
                        card.Add(label);
                    }
                }
            }
        }

        void BuildEnemies()
        {
            Note(L10n.T("Her dalgada düşman sayısı ve hızı artar (hız, oyuncunun koşusunu geçmez); her boss dalgasından sonra canları ve hasarları da artar."));
            var grid = Grid();
            foreach (var enemy in EnemyCatalog.Enemies)
            {
                // Paper by threat: normal enemies bronze, the elite silver, the boss gold.
                int paper = enemy.Tier;
                var card = Card(grid, L10n.T(enemy.Name), EffectKind.Attack, paper);
                Line(card, L10n.F("İlk göründüğü dalga: {0}   ·   {1}", enemy.FirstWave, L10n.F(enemy.Appears, EnemyCatalog.BossEvery)), "codex-muted");
                Line(card, L10n.T(enemy.Behaviour), null);
            }
        }

        // ---------- Building blocks ----------

        const int GoldPaper = 2;
        static readonly Color SectionColor = new(1f, .83f, .30f);

        static string Text(string s) => string.IsNullOrEmpty(s) ? L10n.T("Açıklama henüz yok.") : s;

        // Current key of a Player action (Ayarlar overrides included), e.g. "Q" or "Sol Tık".
        static string Key(string action)
        {
            var a = KeyBindings.PlayerMap?.FindAction(action);
            if (a == null) return "?";
            var text = a.GetBindingDisplayString(InputBinding.MaskByGroup(KeyBindings.KeyboardGroup));
            return string.IsNullOrEmpty(text) ? "?" : text;
        }

        void Note(string text)
        {
            var label = new Label(ShopSkin.DescriptionRich(text));
            label.AddToClassList("slot");
            label.AddToClassList("codex-note");
            content.Add(label);
        }

        void Section(string text, Color color)
        {
            var label = new Label(text);
            label.AddToClassList("codex-section");
            label.style.color = color;
            label.style.borderBottomColor = new Color(color.r, color.g, color.b, .55f);
            content.Add(label);
        }

        VisualElement Grid()
        {
            var grid = new VisualElement();
            grid.AddToClassList("codex-grid");
            content.Add(grid);
            return grid;
        }

        static VisualElement Card(VisualElement grid, string title, EffectKind kind, int paperRank)
        {
            var card = new VisualElement();
            card.AddToClassList("codex-card");
            var paper = ShopSkin.PaperSprite(paperRank);
            if (paper != null) card.style.backgroundImage = new StyleBackground(paper);
            var head = new VisualElement();
            head.AddToClassList("codex-card__head");
            var icon = new VisualElement();
            icon.AddToClassList("codex-icon");
            var sprite = ShopSkin.IconSprite(kind);
            if (sprite != null) icon.style.backgroundImage = new StyleBackground(sprite);
            head.Add(icon);
            var name = new Label(title);
            name.AddToClassList("codex-card__title");
            head.Add(name);
            card.Add(head);
            var body = new VisualElement(); // dark backing: text stays readable on every paper (same opacity as the shop)
            body.AddToClassList("codex-card__body");
            body.style.backgroundColor = ShopSkin.TextBacking;
            card.Add(body);
            grid.Add(card);
            return body;
        }

        // Description line: key labels gold and bold, numbers white and bold (ShopSkin.DescriptionRich); muted lines stay plain.
        static void Line(VisualElement card, string text, string cls)
        {
            var label = new Label(cls == null ? ShopSkin.DescriptionRich(text) : ShopSkin.HighlightRich(text));
            label.AddToClassList("codex-line");
            if (cls != null) label.AddToClassList(cls);
            card.Add(label);
        }
    }
}
