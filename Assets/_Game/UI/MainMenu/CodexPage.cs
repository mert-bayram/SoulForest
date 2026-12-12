using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Walogamejam.Combat;
using Walogamejam.Economy;
using Walogamejam.Enemies;
using Walogamejam.Network;

namespace Walogamejam.UI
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
                var button = new Button(() => Select(index)) { text = TabNames[i] };
                button.AddToClassList("codex-tab");
                tabs.Add(button);
            }
        }

        public void Build() => Select(tab);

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
            MenuSkin.Apply(tabs); // the selected tab gets the gold plate
            var scroll = content.GetFirstAncestorOfType<ScrollView>();
            if (scroll != null) scroll.scrollOffset = Vector2.zero;
        }

        // ---------- Tabs ----------

        void BuildClasses()
        {
            Note($"Tuşlar: [{Key("Attack")}] normal saldırı · [{Key("AltAttack")}] nişan/ikincil · [{Key("CharacterAbility")}] sınıf yeteneği · [{Key("WeaponAbility")}] silah yeteneği · [{Key("Dash")}] dash. Q ve E mana harcar, normal saldırı ücretsizdir.");
            var grid = Grid();
            foreach (CharacterClass c in Enum.GetValues(typeof(CharacterClass)))
            {
                var card = Card(grid, Weapons.ClassName(c), EffectKind.Defense, GoldPaper);
                Line(card, Text(Weapons.ClassRole(c)), null);
                Line(card, $"[{Key("CharacterAbility")}]  " + Text(Weapons.ClassAbility(c)), null);
                Line(card, $"Başlangıç silahı: {Weapons.Name(Weapons.StarterOf(c))}", null);
                string weapons = "";
                foreach (WeaponKind w in Enum.GetValues(typeof(WeaponKind)))
                    if (w != WeaponKind.None && Weapons.ClassOf(w) == c) weapons += (weapons.Length > 0 ? ", " : "") + Weapons.Name(w);
                Line(card, "Silahlar: " + weapons, null);
            }
        }

        void BuildWeapons()
        {
            Note("Silahı olmayan oyuncu normal saldırı ve E kullanamaz; Q her zaman çalışır. Başka sınıfın silahı yerden alınamaz.");
            var grid = Grid();
            foreach (WeaponKind w in Enum.GetValues(typeof(WeaponKind)))
            {
                if (w == WeaponKind.None) continue;
                var card = Card(grid, Weapons.Name(w), EffectKind.Attack, GoldPaper);
                Line(card, $"{Weapons.ClassName(Weapons.ClassOf(w))} · {Weapons.Source(w)}", null);
                Line(card, $"[{Key("Attack")}]  " + Text(Weapons.Attack(w)), null);
                Line(card, $"[{Key("WeaponAbility")}]  " + Text(Weapons.Ability(w)), null);
            }
        }

        void BuildAugments()
        {
            Note($"Eklentiler dükkânın Kumar sekmesinde bedava düşer: her biri bir artı ({ShopSkin.EffectRich("yeşil", false)}) ve bir eksi ({ShopSkin.EffectRich("kırmızı", true)}) çiftidir. [T] işaretli etkiler bütün takımın dalgasını etkiler.");
            foreach (var group in ShopSkin.Groups)
            {
                int count = 0;
                foreach (var c in AugmentCatalog.Cards) if (ShopSkin.GroupOf(c) == group) count++;
                if (count == 0) continue;
                Section($"{group}   ·   {count} kart", SectionColor);
                var grid = Grid();
                foreach (var c in AugmentCatalog.Cards)
                {
                    if (ShopSkin.GroupOf(c) != group) continue;
                    var card = Card(grid, c.Name, ShopSkin.CategoryOf(c), GoldPaper);
                    foreach (var e in c.Effects) Effect(card, ShopSkin.EffectText(e), e.Negative);
                    string notes = ClassNote(c.Classes) + (c.Single ? (c.Classes != AugClass.Any ? " · " : "") + "Tek kopya" : "");
                    if (notes.Length > 0) Line(card, notes, "codex-muted");
                }
            }
        }

        void BuildEnemies()
        {
            Note("Düşmanlar dalga ilerledikçe hızlanır; her boss dalgasından sonra canları ve hasarları artar.");
            var grid = Grid();
            foreach (var enemy in EnemyCatalog.Enemies)
            {
                // Paper by threat: normal enemies bronze, the elite silver, the boss gold.
                int paper = enemy.FirstWave >= EnemyCatalog.BossEvery ? 2 : enemy.FirstWave >= EnemyCatalog.EliteFromWave ? 1 : 0;
                var card = Card(grid, enemy.Name, EffectKind.Attack, paper);
                Line(card, $"İlk göründüğü dalga: {enemy.FirstWave}   ·   {enemy.Appears}", "codex-muted");
                Line(card, enemy.Behaviour, null);
            }
        }

        // ---------- Building blocks ----------

        const int GoldPaper = 2;
        static readonly Color SectionColor = new(1f, .83f, .30f);

        static string Text(string s) => string.IsNullOrEmpty(s) ? "Açıklama henüz yok." : s;

        static string ClassNote(AugClass classes)
        {
            if (classes == AugClass.Any) return "";
            string s = "";
            void Add(string name) => s += (s.Length > 0 ? ", " : "") + name;
            if ((classes & AugClass.Knight) != 0) Add("Knight");
            if ((classes & AugClass.Archer) != 0) Add("Archer");
            if ((classes & AugClass.Mage) != 0) Add("Mage");
            if ((classes & AugClass.ArrowUser) != 0) Add("Ok Fırtınası sahibi");
            return "Yalnız: " + s;
        }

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

        // Benefit (green) or cost (red) line, from the shared ShopSkin colours.
        static void Effect(VisualElement card, string text, bool negative)
        {
            var label = new Label(ShopSkin.EffectRich(text, negative));
            label.AddToClassList("codex-line");
            label.AddToClassList(negative ? "codex-minus" : "codex-plus");
            card.Add(label);
        }
    }
}
