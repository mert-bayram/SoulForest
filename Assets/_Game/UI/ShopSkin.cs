using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using Walogamejam.Economy;

namespace Walogamejam.UI
{
    /// <summary>What an effect touches, for its small icon in the shop.</summary>
    internal enum EffectKind { None, Attack, Defense, Ability, Gold, Xp }

    /// <summary>
    /// Shared look of the shop (IMGUI) and the main menu Kodeks (UI Toolkit): wood panel, paper cards, effect icons,
    /// tier colours and the text colours. Every screen that shows an augment or an effect takes its colours and its
    /// rich text from here (EffectRich, DescriptionRich, TierRich), so a new screen gets them too.
    /// The drawings have wide transparent margins: each paper is cropped to its own alpha bounds (measured once per
    /// texture) and drawn 9-sliced, so the pin and the torn edges keep their size while the card grows with its text.
    /// </summary>
    internal static class ShopSkin
    {
        static readonly Rect WoodUV = new(.103f, .180f, .772f, .638f);
        static readonly Rect FallbackPaperUV = new(.281f, .277f, .434f, .456f); // until a paper is measured
        static readonly Rect SwordUV = new(.166f, .161f, .670f, .650f);
        static readonly Rect ShieldUV = new(.182f, .154f, .636f, .620f);
        static readonly Rect AbilityUV = new(.202f, .155f, .559f, .624f);
        static readonly Rect GoldUV = new(.162f, .239f, .647f, .425f);
        static readonly Rect XpUV = new(.121f, .138f, .743f, .710f);

        // 9-slice borders of a paper, as a share of its cropped content: the pin sits in the top band, the torn edges in the others.
        const float SliceLeft = .10f, SliceRight = .09f, SliceTop = .16f, SliceBottom = .08f;
        const float SliceScale = .45f; // on screen, a border is this share of its size in the PNG

        // ---------- Colours (one place) ----------

        public const string PlusHex = "#7CFF7C", MinusHex = "#FF7C7C", KeyHex = "#FFD24A", ValueHex = "#FFFFFF", BodyHex = "#EDE6D6";
        public static readonly Color PlusColor = new(.486f, 1f, .486f);
        public static readonly Color MinusColor = new(1f, .486f, .486f);
        public static readonly Color TeamText = new(1f, .86f, .45f, 1f);
        /// <summary>Dark backing under the text of every card (shop and Kodeks), same opacity everywhere.</summary>
        public static readonly Color TextBacking = new(.055f, .043f, .031f, .80f);
        static readonly Color NegativeIcon = new(1f, .35f, .3f, .9f);
        static readonly Color Shadow = new(0f, 0f, 0f, .9f);

        static readonly string[] TierHexes = { "#E0975A", "#D9DEE4", "#FFD34D" }; // Bronz, Gümüş, Altın
        public static string TierHex(int tier) => TierHexes[Mathf.Clamp(tier, 0, TierHexes.Length - 1)];
        public static Color TierColor(int tier) => ColorUtility.TryParseHtmlString(TierHex(tier), out var c) ? c : Color.white;
        public static string TierRich(int tier) => $"<color={TierHex(tier)}>{AugmentCatalog.Tiers[Mathf.Clamp(tier, 0, AugmentCatalog.Tiers.Length - 1)]}</color>";

        // Key labels ([LMB], [E], [T]) and numbers ("+%12", "−8", "2,5 m", "6 sn", "×0,6", "360°").
        // Rich text tags already in the text are matched first and kept as they are.
        static readonly Regex Tokens = new(@"(<[^>]+>)|(\[[^\]\n]{1,24}\])|([+\-−×]?%?\d+(?:[.,]\d+)?(?:\s?(?:sn|m)\b|°|%)?)", RegexOptions.Compiled);
        static readonly Regex ColorTags = new(@"</?color[^>]*>", RegexOptions.Compiled);

        static string Highlight(string text, bool whiteNumbers) => Tokens.Replace(text ?? "", m => m.Groups[1].Success ? m.Value
            : m.Groups[2].Success ? $"<b><color={KeyHex}>{m.Value}</color></b>"
            : whiteNumbers ? $"<b><color={ValueHex}>{m.Value}</color></b>" : $"<b>{m.Value}</b>");

        /// <summary>A benefit (green) or a cost (red) line: numbers bold in the same colour, key labels gold.</summary>
        public static string EffectRich(string text, bool negative) =>
            $"<color={(negative ? MinusHex : PlusHex)}>{Highlight(text, false)}</color>";

        /// <summary>Key labels and numbers highlighted, the rest keeps the label's own colour (notes, muted lines).</summary>
        public static string HighlightRich(string text) => Highlight(text, true);

        /// <summary>Plain description: light text, key labels gold and bold, numbers white and bold.</summary>
        public static string DescriptionRich(string text) => $"<color={BodyHex}>{Highlight(text, true)}</color>";

        // ---------- IMGUI ----------

        static GUIStyle cardTitle, cardText, richButton;
        public static GUIStyle CardTitle => cardTitle ??= new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, richText = true, normal = { textColor = Color.white }, wordWrap = false };
        public static GUIStyle CardText => cardText ??= new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true, normal = { textColor = Color.white }, wordWrap = false };
        public static GUIStyle RichButton => richButton ??= new GUIStyle(GUI.skin.button) { richText = true };

        public static void Panel(Rect rect)
        {
            var art = ShopArt.Get;
            if (art != null && art.wood != null) Draw(rect, art.wood, WoodUV, Color.white);
            else Draw(rect, Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Color(.07f, .13f, .14f, .97f));
        }

        public static Texture2D ItemPaper => ShopArt.Get != null ? ShopArt.Get.bronzePaper : null;

        // Bronz → bronze_paper, Gümüş → silver_paper, Altın → gold_paper.
        public static Texture2D AugmentPaper(int tier)
        {
            var art = ShopArt.Get;
            if (art == null) return null;
            return tier <= 0 ? art.bronzePaper : tier == 1 ? art.silverPaper : art.goldPaper;
        }

        /// <summary>Paper 9-sliced to the rect, with the dark text backing inside it.</summary>
        public static void Card(Rect rect, Texture2D paper)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (paper != null) NineSlice(rect, paper, PaperUV(paper));
            else Draw(rect, Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Color(0f, 0f, 0f, .35f));
            Draw(new Rect(rect.x + 14, rect.y + 11, rect.width - 28, rect.height - 18), Texture2D.whiteTexture, new Rect(0, 0, 1, 1), TextBacking);
        }

        /// <summary>Shop card row height: every card is at least this tall; extra effect lines and the team warning add to it.</summary>
        public const float CardBaseHeight = 68, CardLineHeight = 20;

        // A card is a horizontal layout group; its paper is drawn under the content at the rect the group had in the
        // last repaint (GUILayout only knows a group's rect after it is closed). Ids keep rows apart.
        static readonly Dictionary<int, Rect> cardRects = new();
        static GUIStyle cardGroup;

        public static void BeginCard(int id, Texture2D paper, float height)
        {
            if (cardRects.TryGetValue(id, out var rect)) Card(rect, paper);
            cardGroup ??= new GUIStyle { padding = new RectOffset(22, 22, 12, 8), margin = new RectOffset(0, 0, 2, 2) };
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

        /// <summary>Layout label with a dark outline and drop shadow (readable on wood and paper). Rich text is allowed.</summary>
        public static void Label(string text, GUIStyle style, params GUILayoutOption[] options)
        {
            var content = new GUIContent(text);
            var rect = GUILayoutUtility.GetRect(content, style, options);
            ShadowLabel(rect, content, style, style.normal.textColor);
        }

        static readonly Vector2[] OutlineOffsets = { new(-1, 0), new(1, 0), new(0, -1), new(0, 1), new(1.5f, 1.5f) };

        static void ShadowLabel(Rect rect, GUIContent content, GUIStyle style, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = style.normal.textColor;
            bool rich = style.richText;
            var shadow = rich ? new GUIContent(ColorTags.Replace(content.text, "")) : content; // tags would colour the shadow too
            style.normal.textColor = Shadow;
            foreach (var o in OutlineOffsets)
                style.Draw(new Rect(rect.x + o.x, rect.y + o.y, rect.width, rect.height), shadow, false, false, false, false);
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

        const float IconSize = 20, EffectGap = 12;

        static float EffectWidth((EffectKind kind, bool negative, string text) part) =>
            (part.kind != EffectKind.None ? IconSize : 0) + CardText.CalcSize(new GUIContent(EffectRich(part.text, part.negative))).x + EffectGap;

        /// <summary>Lines the effects take within maxWidth (an effect that would not fit starts a new line).</summary>
        public static int EffectLines(List<(EffectKind kind, bool negative, string text)> parts, float maxWidth)
        {
            int lines = parts.Count > 0 ? 1 : 0;
            float used = 0;
            foreach (var part in parts)
            {
                float w = EffectWidth(part);
                if (used > 0 && used + w > maxWidth) { lines++; used = 0; }
                used += w;
            }
            return lines;
        }

        /// <summary>Effects with their icons: benefits green, costs red (icon tinted red), wrapped to maxWidth.</summary>
        public static void Effects(List<(EffectKind kind, bool negative, string text)> parts, float maxWidth)
        {
            var style = CardText;
            GUILayout.BeginHorizontal();
            float used = 0;
            foreach (var part in parts)
            {
                float w = EffectWidth(part);
                if (used > 0 && used + w > maxWidth)
                {
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                    used = 0;
                }
                used += w;
                if (part.kind != EffectKind.None)
                {
                    var iconRect = GUILayoutUtility.GetRect(IconSize, IconSize, GUILayout.Width(IconSize), GUILayout.Height(IconSize));
                    Icon(iconRect, part.kind, part.negative);
                }
                var content = new GUIContent(EffectRich(part.text, part.negative));
                var rect = GUILayoutUtility.GetRect(content, style);
                ShadowLabel(rect, content, style, Color.white);
                GUILayout.Space(EffectGap);
            }
            GUILayout.FlexibleSpace();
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

        // ---------- Paper crop: each texture measured from its own alpha ----------

        static readonly Dictionary<Texture2D, Rect> paperUVs = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void MeasurePapers()
        {
            var art = ShopArt.Get;
            if (art == null) return;
            PaperUV(art.bronzePaper);
            PaperUV(art.silverPaper);
            PaperUV(art.goldPaper);
        }

        /// <summary>UV rect of the paper's opaque content (alpha &gt; 0.5). Measured once; inside OnGUI the fallback is used until then.</summary>
        public static Rect PaperUV(Texture2D tex)
        {
            if (tex == null) return FallbackPaperUV;
            if (paperUVs.TryGetValue(tex, out var uv)) return uv;
            if (Event.current != null) return FallbackPaperUV; // no GPU readback in the middle of a GUI pass
            uv = MeasureAlpha(tex);
            paperUVs[tex] = uv;
            return uv;
        }

        // The textures are not CPU-readable: blit a small copy and read it back.
        static Rect MeasureAlpha(Texture2D tex)
        {
            const int size = 256;
            var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var previous = RenderTexture.active;
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            var read = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            read.ReadPixels(new Rect(0, 0, size, size), 0, 0, false);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            var px = read.GetPixels32();
            if (Application.isPlaying) Object.Destroy(read); else Object.DestroyImmediate(read);
            int x0 = size, y0 = size, x1 = -1, y1 = -1;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    if (px[y * size + x].a > 128)
                    {
                        if (x < x0) x0 = x;
                        if (x > x1) x1 = x;
                        if (y < y0) y0 = y;
                        if (y > y1) y1 = y;
                    }
            if (x1 < 0) return FallbackPaperUV;
            return new Rect(x0 / (float)size, y0 / (float)size, (x1 - x0 + 1) / (float)size, (y1 - y0 + 1) / (float)size);
        }

        static void NineSlice(Rect rect, Texture tex, Rect uv)
        {
            float contentW = uv.width * tex.width, contentH = uv.height * tex.height;
            float l = Mathf.Min(SliceLeft * contentW * SliceScale, rect.width * .3f), r = Mathf.Min(SliceRight * contentW * SliceScale, rect.width * .3f);
            float t = Mathf.Min(SliceTop * contentH * SliceScale, rect.height * .45f), b = Mathf.Min(SliceBottom * contentH * SliceScale, rect.height * .3f);
            float[] dx = { rect.x, rect.x + l, rect.xMax - r, rect.xMax };
            float[] dy = { rect.y, rect.y + t, rect.yMax - b, rect.yMax };
            // UV v grows upward: the top band of the screen is the top of the uv rect.
            float[] ux = { uv.x, uv.x + uv.width * SliceLeft, uv.xMax - uv.width * SliceRight, uv.xMax };
            float[] vy = { uv.yMax, uv.yMax - uv.height * SliceTop, uv.y + uv.height * SliceBottom, uv.y };
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    var dst = Rect.MinMaxRect(dx[i], dy[j], dx[i + 1], dy[j + 1]);
                    if (dst.width <= 0 || dst.height <= 0) continue;
                    var src = Rect.MinMaxRect(ux[i], vy[j + 1], ux[i + 1], vy[j]);
                    GUI.DrawTextureWithTexCoords(dst, tex, src, true);
                }
        }

        // ---------- UI Toolkit (main menu Kodeks): the same drawings as sprites cropped to their content ----------

        static readonly Dictionary<(Texture2D, Rect), Sprite> sprites = new();

        static Sprite Cropped(Texture2D tex, Rect uv, Vector4 border = default)
        {
            if (tex == null) return null;
            if (sprites.TryGetValue((tex, uv), out var sprite) && sprite != null) return sprite;
            var px = new Rect(uv.x * tex.width, uv.y * tex.height, uv.width * tex.width, uv.height * tex.height);
            sprite = Sprite.Create(tex, px, new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, border);
            sprite.hideFlags = HideFlags.DontSave;
            sprites[(tex, uv)] = sprite;
            return sprite;
        }

        public static Sprite WoodSprite => ShopArt.Get != null ? Cropped(ShopArt.Get.wood, WoodUV) : null;

        /// <summary>Paper of a tier cropped to its own alpha, with 9-slice borders (UI Toolkit slices it; scale in USS).</summary>
        public static Sprite PaperSprite(int tier)
        {
            var tex = AugmentPaper(tier);
            if (tex == null) return null;
            var uv = PaperUV(tex);
            float w = uv.width * tex.width, h = uv.height * tex.height;
            return Cropped(tex, uv, new Vector4(SliceLeft * w, SliceBottom * h, SliceRight * w, SliceTop * h)); // left, bottom, right, top
        }

        public static Sprite IconSprite(EffectKind kind)
        {
            var art = ShopArt.Get;
            if (art == null) return null;
            return kind switch
            {
                EffectKind.Attack => Cropped(art.swordIcon, SwordUV),
                EffectKind.Defense => Cropped(art.shieldIcon, ShieldUV),
                EffectKind.Ability => Cropped(art.abilityIcon, AbilityUV),
                EffectKind.Gold => Cropped(art.goldIcon, GoldUV),
                EffectKind.Xp => Cropped(art.xpIcon, XpUV),
                _ => null,
            };
        }

        /// <summary>A card's category: the kind of its first benefit (sword / shield / ability; coin or orb for economy cards).</summary>
        public static EffectKind CategoryOf(Augment card)
        {
            foreach (var e in card.Effects)
                if (!e.Negative) return KindOf(e.Stat);
            return EffectKind.Ability;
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
