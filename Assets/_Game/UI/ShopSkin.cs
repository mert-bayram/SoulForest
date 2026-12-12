using System.Collections.Generic;
using UnityEngine;
using Walogamejam.Economy;

namespace Walogamejam.UI
{
    /// <summary>What an effect touches, for its small icon in the shop.</summary>
    internal enum EffectKind { None, Attack, Defense, Ability, Gold, Xp }

    /// <summary>
    /// IMGUI drawing helpers for the shop: wood panel, paper cards, effect icons and shadowed white text.
    /// The drawings have wide transparent margins, so each is drawn through the UV rect of its content
    /// (measured from the PNGs' alpha) and stretched to the target rect.
    /// </summary>
    internal static class ShopSkin
    {
        static readonly Rect WoodUV = new(.103f, .180f, .772f, .638f);
        static readonly Rect PaperUV = new(.281f, .277f, .434f, .456f);
        static readonly Rect SwordUV = new(.166f, .161f, .670f, .650f);
        static readonly Rect ShieldUV = new(.182f, .154f, .636f, .620f);
        static readonly Rect AbilityUV = new(.202f, .155f, .559f, .624f);
        static readonly Rect GoldUV = new(.162f, .239f, .647f, .425f);
        static readonly Rect XpUV = new(.121f, .138f, .743f, .710f);

        static readonly Color NegativeIcon = new(1f, .35f, .3f, .8f);
        static readonly Color NegativeText = new(1f, .62f, .58f, 1f);
        static readonly Color PositiveText = new(.72f, 1f, .66f, 1f);
        static readonly Color TeamText = new(1f, .86f, .45f, 1f);
        static readonly Color Shadow = new(0f, 0f, 0f, .85f);

        static GUIStyle cardTitle, cardText;
        public static GUIStyle CardTitle => cardTitle ??= new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, normal = { textColor = Color.white }, wordWrap = false };
        public static GUIStyle CardText => cardText ??= new GUIStyle(GUI.skin.label) { fontSize = 14, normal = { textColor = Color.white }, wordWrap = false };

        public static void Panel(Rect rect)
        {
            var art = ShopArt.Get;
            if (art != null && art.wood != null) Draw(rect, art.wood, WoodUV, Color.white);
            else Draw(rect, Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Color(.07f, .13f, .14f, .97f));
        }

        public static Texture2D ItemPaper => ShopArt.Get != null ? ShopArt.Get.bronzePaper : null;

        // Gümüş → silver, Altın and Prizmatik → gold.
        public static Texture2D AugmentPaper(int tier) => ShopArt.Get == null ? null : tier == 0 ? ShopArt.Get.silverPaper : ShopArt.Get.goldPaper;

        public static void Card(Rect rect, Texture2D paper)
        {
            if (paper != null) Draw(rect, paper, PaperUV, Color.white);
            else Draw(rect, Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Color(0f, 0f, 0f, .35f));
        }

        // A card is a horizontal layout group; its paper is drawn under the content at the rect the group had in the
        // last repaint (GUILayout only knows a group's rect after it is closed). Ids keep rows apart.
        static readonly Dictionary<int, Rect> cardRects = new();
        static GUIStyle cardGroup;

        public static void BeginCard(int id, Texture2D paper, float height)
        {
            if (cardRects.TryGetValue(id, out var rect)) Card(rect, paper);
            cardGroup ??= new GUIStyle { padding = new RectOffset(16, 16, 4, 4), margin = new RectOffset(0, 0, 1, 1) };
            GUILayout.BeginHorizontal(cardGroup, GUILayout.Height(height));
        }

        public static void EndCard(int id)
        {
            GUILayout.EndHorizontal();
            if (Event.current.type == EventType.Repaint) cardRects[id] = GUILayoutUtility.GetLastRect();
        }

        public static GUIContent Reroll(string text)
        {
            var icon = ShopArt.Get != null ? ShopArt.Get.reroll : null;
            return icon != null ? new GUIContent(" " + text, icon) : new GUIContent("Yenile · " + text);
        }

        /// <summary>Layout label in white with a dark drop shadow (readable on wood and paper).</summary>
        public static void Label(string text, GUIStyle style, params GUILayoutOption[] options)
        {
            var content = new GUIContent(text);
            var rect = GUILayoutUtility.GetRect(content, style, options);
            ShadowLabel(rect, content, style, style.normal.textColor);
        }

        static void ShadowLabel(Rect rect, GUIContent content, GUIStyle style, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = style.normal.textColor;
            style.normal.textColor = Shadow;
            style.Draw(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), content, false, false, false, false);
            style.normal.textColor = color;
            style.Draw(rect, content, false, false, false, false);
            style.normal.textColor = old;
        }

        /// <summary>Small "affects the whole team" warning under a [T] augment.</summary>
        public static void TeamWarning(GUIStyle style)
        {
            var content = new GUIContent("⚠ Takımı etkiler: bütün oyuncuların dalgası");
            var rect = GUILayoutUtility.GetRect(content, style);
            ShadowLabel(rect, content, style, TeamText);
        }

        /// <summary>One line of effects: each part with its icon (a cost's icon is tinted red, its text red; a benefit's text green).</summary>
        public static void Effects(List<(EffectKind kind, bool negative, string text)> parts)
        {
            var style = CardText;
            GUILayout.BeginHorizontal();
            int shown = 0;
            foreach (var (kind, negative, text) in parts)
            {
                if (shown++ == 2) // at most two effects per line
                {
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                }
                if (kind != EffectKind.None)
                {
                    var iconRect = GUILayoutUtility.GetRect(20, 20, GUILayout.Width(20), GUILayout.Height(20));
                    Icon(iconRect, kind, negative);
                }
                var content = new GUIContent(text);
                var rect = GUILayoutUtility.GetRect(content, style);
                ShadowLabel(rect, content, style, negative ? NegativeText : PositiveText);
                GUILayout.Space(12);
            }
            GUILayout.EndHorizontal();
        }

        public static void Icon(Rect rect, EffectKind kind, bool negative)
        {
            var art = ShopArt.Get;
            if (art == null) return;
            var (tex, uv) = kind switch
            {
                EffectKind.Attack => (art.swordIcon, SwordUV),
                EffectKind.Defense => (art.shieldIcon, ShieldUV),
                EffectKind.Ability => (art.abilityIcon, AbilityUV),
                EffectKind.Gold => (art.goldIcon, GoldUV),
                EffectKind.Xp => (art.xpIcon, XpUV),
                _ => (null, default(Rect)),
            };
            if (tex == null) return;
            // Keep the drawing's aspect inside the square.
            float aspect = uv.width / uv.height;
            var fit = aspect >= 1
                ? new Rect(rect.x, rect.y + rect.height * (1 - 1 / aspect) / 2, rect.width, rect.height / aspect)
                : new Rect(rect.x + rect.width * (1 - aspect) / 2, rect.y, rect.width * aspect, rect.height);
            Draw(fit, tex, uv, negative ? NegativeIcon : Color.white);
        }

        // Icon by category: attack/damage/attack speed (and enemies, turrets) → sword; health/armor/evasion/lifesteal → shield;
        // mana/spell/ability/cooldown (and movement) → ability; gold → coin; XP/level → orb.
        public static EffectKind KindOf(AugStat stat) => stat switch
        {
            AugStat.Attack or AugStat.Tempo or AugStat.Range or AugStat.Close or AugStat.Distant or AugStat.Desperate
                or AugStat.Damage or AugStat.Boss or AugStat.OnHit or AugStat.Miss or AugStat.Pierce or AugStat.ProjectileSpeed
                or AugStat.MeleeSize or AugStat.TurretRate or AugStat.TurretBlast or AugStat.EnemyHealth or AugStat.EnemyCount
                or AugStat.EliteExtra or AugStat.NextWaveHealth or AugStat.NextWaveCount or AugStat.Swap
                or AugStat.ArrowNova or AugStat.ArrowBlast or AugStat.ArrowBounce or AugStat.Multishot or AugStat.ArrowDamage => EffectKind.Attack,
            AugStat.Health or AugStat.Siphon or AugStat.Regen or AugStat.Ward or AugStat.HealthPct or AugStat.Armor
                or AugStat.Lifesteal or AugStat.Evasion or AugStat.ManaBurn or AugStat.BloodRisk or AugStat.LightningSelf => EffectKind.Defense,
            AugStat.Gold or AugStat.GoldNow or AugStat.GoldLoseAll or AugStat.TeamGold or AugStat.TurretPrice
                or AugStat.ItemPrice or AugStat.RareDrop => EffectKind.Gold,
            AugStat.XP or AugStat.LevelNow => EffectKind.Xp,
            _ => EffectKind.Ability, // mana, abilities (lightning, fireballs, star, tornado), cooldowns, movement, dash, jumps, stat shuffle
        };

        // Shop item effect text ("+%15 normal saldırı, −5 azami mana"): one part per comma, kind from its words.
        public static EffectKind KindOf(string part)
        {
            string p = part.ToLowerInvariant();
            if (p.Contains("altın") || p.Contains("fiyat")) return EffectKind.Gold;
            if (p.Contains("xp") || p.Contains("level")) return EffectKind.Xp;
            if (p.Contains("saldırı") || p.Contains("hasar")) return EffectKind.Attack;
            if (p.Contains("mana") || p.Contains("yetenek")) return EffectKind.Ability;
            if (p.Contains(" can") || p.Contains("zırh") || p.Contains("direnç") || p.Contains("kalkan")) return EffectKind.Defense;
            return EffectKind.None;
        }

        public static List<(EffectKind, bool, string)> ItemEffects(string effects)
        {
            var list = new List<(EffectKind, bool, string)>();
            foreach (var raw in effects.Split(','))
            {
                var part = raw.Trim();
                if (part.Length == 0) continue;
                list.Add((KindOf(" " + part), part.StartsWith("−") || part.StartsWith("-"), part));
            }
            return list;
        }

        public static List<(EffectKind, bool, string)> AugmentEffects(Augment card)
        {
            var list = new List<(EffectKind, bool, string)>();
            foreach (var e in card.Effects) list.Add((KindOf(e.Stat), e.Negative, e.Text));
            return list;
        }

        static void Draw(Rect rect, Texture texture, Rect uv, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTextureWithTexCoords(rect, texture, uv, true);
            GUI.color = old;
        }
    }
}
