using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using Walogamejam.Economy;

namespace Walogamejam.UI
{
    /// <summary>What an effect touches, for its small icon in the shop.</summary>
    internal enum EffectKind { None, Attack, Defense, Ability, Gold, Xp, Health, Regen, Bank, Mana }

    /// <summary>
    /// Shared look of the shop (IMGUI) and the main menu Kodeks (UI Toolkit): wood board, paper and parchment cards,
    /// effect icons and the text colours. Every screen that shows an augment or an effect takes its colours, icons and
    /// rich text from here (EffectRich, DescriptionRich, KindOf, Icon/IconSprite), so a new screen gets them too.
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
        // UVs below: alpha (>0.5) bounds of the team's 1024² drawings, measured once from the PNGs (v grows upward).
        static readonly Rect XpUV = new(.197f, .110f, .722f, .817f);       // souls.png
        static readonly Rect HealthUV = new(.254f, .225f, .514f, .488f);   // heart.png
        static readonly Rect RegenUV = new(.254f, .225f, .514f, .488f);    // regen.png
        static readonly Rect BankUV = new(.227f, .215f, .555f, .586f);     // gold_pot.png
        internal static readonly Rect ManaUV = new(.221f, .195f, .521f, .515f);     // mana.png
        static readonly Rect ParchmentUV = new(.065f, .172f, .856f, .604f); // shopUI.png
        static readonly Rect ActionUV = new(.095f, .300f, .821f, .476f);   // button.png
        internal static readonly Rect MenuPanelUV = new(.136f, .048f, .692f, .900f);  // graveyard.png
        internal static readonly Rect StoneUV = new(.266f, .353f, .439f, .184f);      // namestone1.png
        internal static readonly Rect StoneHoverUV = new(.255f, .182f, .465f, .177f); // namestone2.png
        internal static readonly Rect GoldNameUV = new(.265f, .550f, .433f, .204f);   // goldname.png

        // 9-slice borders of a paper, as a share of its cropped content: the pin sits in the top band, the torn edges in the others.
        const float SliceLeft = .10f, SliceRight = .09f, SliceTop = .16f, SliceBottom = .08f;
        const float SliceScale = .45f; // on screen, a border is this share of its size in the PNG

        // ---------- Colours (one place) ----------

        public const string PlusHex = "#7CFF7C", MinusHex = "#FF7C7C", KeyHex = "#FFD24A", ValueHex = "#FFFFFF", BodyHex = "#EDE6D6";
        /// <summary>Dark backing under the text of every card (shop and Kodeks), same opacity everywhere.</summary>
        public static readonly Color TextBacking = new(.055f, .043f, .031f, .80f);
        static readonly Color NegativeIcon = new(1f, .35f, .3f, .9f);
        static readonly Color Shadow = new(0f, 0f, 0f, .9f);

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

        static GUIStyle cardTitle, richButton;
        public static GUIStyle CardTitle => cardTitle ??= new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, richText = true, normal = { textColor = Color.white }, wordWrap = false };
        public static GUIStyle RichButton => richButton ??= new GUIStyle(GUI.skin.button) { richText = true };

        /// <summary>Wood board (wood2.png), stretched over the rect. Flat dark fill if the drawing is missing.</summary>
        public static void Panel(Rect rect)
        {
            var art = ShopArt.Get;
            if (art != null && art.wood != null) Draw(rect, art.wood, WoodUV, Color.white);
            else Draw(rect, Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Color(.07f, .13f, .14f, .97f));
        }

        // shopUI.png borders, as a share of its cropped content: the roll on the left, the torn edges on the other sides.
        const float ParchLeft = .26f, ParchRight = .105f, ParchTop = .19f, ParchBottom = .22f;
        public const float ParchCardScale = .16f; // card size: a border is this share of its size in the PNG

        /// <summary>Screen size of the parchment borders at a scale (left roll, right, top, bottom): content goes inside them.</summary>
        public static Vector4 ParchmentBorders(float scale = ParchCardScale)
        {
            float w = ParchmentUV.width * 1024, h = ParchmentUV.height * 1024; // the drawing is 1024²
            return new Vector4(ParchLeft * w * scale, ParchRight * w * scale, ParchTop * h * scale, ParchBottom * h * scale);
        }

        /// <summary>shopUI parchment 9-sliced to the rect (roll and torn edges keep their size), dimmed by `tint`. Paper colour if missing.</summary>
        public static void Parchment(Rect rect, Color tint, float scale = ParchCardScale)
        {
            if (Event.current.type != EventType.Repaint) return;
            var art = ShopArt.Get;
            if (art == null || art.shopParchment == null) { Draw(rect, Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Color(.62f, .52f, .36f) * tint); return; }
            var old = GUI.color;
            GUI.color = tint;
            NineSlice(rect, art.shopParchment, ParchmentUV, new Vector4(ParchLeft, ParchRight, ParchTop, ParchBottom), scale);
            GUI.color = old;
        }

        /// <summary>Plain colour rect (frames, backings, reel windows).</summary>
        public static void Fill(Rect rect, Color color) => Draw(rect, Texture2D.whiteTexture, new Rect(0, 0, 1, 1), color);

        /// <summary>Rect outline of `width` pixels.</summary>
        public static void Frame(Rect r, Color color, float width)
        {
            Fill(new Rect(r.x, r.y, r.width, width), color);
            Fill(new Rect(r.x, r.yMax - width, r.width, width), color);
            Fill(new Rect(r.x, r.y + width, width, r.height - 2 * width), color);
            Fill(new Rect(r.xMax - width, r.y + width, width, r.height - 2 * width), color);
        }

        // ---------- Action button (button.png): the main buy/pick buttons of the shop ----------

        // Columns of the drawing (u, full texture): the left edge and the eyes block (with the right edge) keep their aspect,
        // the plain red strip between them stretches, so the eyes are never squashed.
        const float ActEdgeEnd = .19f, ActStripEnd = .27f;
        static GUIStyle actionText;
        static readonly Color ActionIdle = new(.9f, .9f, .9f, 1f), ActionOff = new(.42f, .38f, .38f, .85f);

        public static bool ActionButton(Rect rect, string text, int fontSize = 15)
        {
            actionText ??= new GUIStyle(GUI.skin.label)
            {
                richText = true, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false,
                padding = new RectOffset(10, 10, 4, 4), normal = { textColor = Color.white },
            };
            actionText.fontSize = fontSize;
            var content = new GUIContent(text);
            var art = ShopArt.Get;
            if (art == null || art.actionButton == null) return GUI.Button(rect, content, RichButton);
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (Event.current.type != EventType.Repaint) return clicked;
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            var tint = !GUI.enabled ? ActionOff : hover ? Color.white : ActionIdle;
            var uv = ActionUV;
            float k = rect.height / (uv.height * art.actionButton.height);
            float edge = (ActEdgeEnd - uv.x) * art.actionButton.width * k;
            float eyes = (uv.xMax - ActStripEnd) * art.actionButton.width * k;
            float fit = Mathf.Min(1f, rect.width / (edge + eyes + 4)); // a very narrow button scales the fixed parts down
            edge *= fit; eyes *= fit;
            float strip = rect.width - edge - eyes;
            Draw(new Rect(rect.x, rect.y, edge, rect.height), art.actionButton, Rect.MinMaxRect(uv.x, uv.y, ActEdgeEnd, uv.yMax), tint);
            Draw(new Rect(rect.x + edge, rect.y, strip, rect.height), art.actionButton, Rect.MinMaxRect(ActEdgeEnd, uv.y, ActStripEnd, uv.yMax), tint);
            Draw(new Rect(rect.xMax - eyes, rect.y, eyes, rect.height), art.actionButton, Rect.MinMaxRect(ActStripEnd, uv.y, uv.xMax, uv.yMax), tint);
            // Text on the plain red part: a long label shrinks (to 70%) to fit there; if it still does not fit it spans
            // the whole button (the outline keeps it readable on the eyes).
            var textRect = new Rect(rect.x, rect.y, edge + strip + eyes * .12f, rect.height);
            int minSize = Mathf.Max(10, Mathf.RoundToInt(fontSize * .7f));
            while (actionText.fontSize > minSize && actionText.CalcSize(content).x > textRect.width) actionText.fontSize--;
            if (actionText.CalcSize(content).x > textRect.width) textRect = rect;
            ShadowLabel(textRect, content, actionText, GUI.enabled ? Color.white : new Color(.85f, .82f, .8f));
            return clicked;
        }

        /// <summary>Paper of a rank (0 bronze, 1 silver, 2 gold_paper). Shop and Kodeks augment cards all use gold (2).</summary>
        public static Texture2D Paper(int rank)
        {
            var art = ShopArt.Get;
            if (art == null) return null;
            return rank <= 0 ? art.bronzePaper : rank == 1 ? art.silverPaper : art.goldPaper;
        }

        /// <summary>Paper 9-sliced to the rect, with the dark text backing inside it.</summary>
        public static void Card(Rect rect, Texture2D paper)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (paper != null) NineSlice(rect, paper, PaperUV(paper));
            else Draw(rect, Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Color(0f, 0f, 0f, .35f));
            Draw(new Rect(rect.x + 14, rect.y + 11, rect.width - 28, rect.height - 18), Texture2D.whiteTexture, new Rect(0, 0, 1, 1), TextBacking);
        }

        /// <summary>Label with a dark outline and drop shadow (readable on wood and paper). Rich text is allowed.</summary>
        public static void Label(Rect rect, string text, GUIStyle style) => ShadowLabel(rect, new GUIContent(text), style, style.normal.textColor);

        static readonly Vector2[] OutlineOffsets = { new(-1, 0), new(1, 0), new(0, -1), new(0, 1), new(1.5f, 1.5f) };

        internal static void ShadowLabel(Rect rect, GUIContent content, GUIStyle style, Color color)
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

        static GUIStyle effectWrap;
        const float EffectIcon = 18, EffectIconGap = 5, EffectSpacing = 4;

        /// <summary>
        /// Effects one under the other inside `area`, each with its category icon (costs tinted red), benefits green and
        /// costs red, wrapped to the width. Returns the height used. Shop Şeytanın Gözü cards; the Kodeks uses the same colours.
        /// </summary>
        public static float EffectColumn(Rect area, List<(EffectKind kind, bool negative, string text)> parts, int fontSize = 13)
        {
            effectWrap ??= new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true, normal = { textColor = Color.white }, padding = new RectOffset(0, 0, 0, 0) };
            effectWrap.fontSize = fontSize;
            float y = area.y, textW = area.width - EffectIcon - EffectIconGap;
            foreach (var part in parts)
            {
                var content = new GUIContent(EffectRich(part.text, part.negative));
                float h = Mathf.Max(EffectIcon, effectWrap.CalcHeight(content, textW));
                Icon(new Rect(area.x, y + 1, EffectIcon, EffectIcon), part.kind, part.negative);
                ShadowLabel(new Rect(area.x + EffectIcon + EffectIconGap, y, textW, h), content, effectWrap, Color.white);
                y += h + EffectSpacing;
            }
            return y - area.y;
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
                EffectKind.Health => (art.healthIcon, HealthUV),
                EffectKind.Regen => (art.regenIcon, RegenUV),
                EffectKind.Bank => (art.bankIcon, BankUV),
                EffectKind.Mana => (art.manaDrop, new Rect(0, 0, 1, 1)),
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

        // Icon by category: attack/damage/attack speed (and enemies, turrets) → sword; max health, lifesteal, health on hit → heart;
        // health per second → regen; armor/resistance/evasion → shield; max mana, mana regen, mana costs → mana;
        // spell/ability/cooldown (and movement) → ability;
        // gold → coin; gold for the whole team → bank pot; XP/level → souls.
        public static EffectKind KindOf(AugStat stat) => stat switch
        {
            AugStat.Attack or AugStat.Tempo or AugStat.Range or AugStat.Close or AugStat.Distant or AugStat.Desperate
                or AugStat.Damage or AugStat.Boss or AugStat.OnHit or AugStat.Miss or AugStat.Pierce or AugStat.ProjectileSpeed
                or AugStat.MeleeSize or AugStat.TurretRate or AugStat.TurretBlast or AugStat.EnemyHealth or AugStat.EnemyCount
                or AugStat.EliteExtra or AugStat.NextWaveHealth or AugStat.NextWaveCount or AugStat.Swap
                or AugStat.ArrowNova or AugStat.ArrowBlast or AugStat.ArrowBounce or AugStat.Multishot or AugStat.ArrowDamage => EffectKind.Attack,
            AugStat.Health or AugStat.HealthPct or AugStat.Siphon or AugStat.Lifesteal => EffectKind.Health,
            AugStat.Regen => EffectKind.Regen,
            AugStat.Ward or AugStat.Armor or AugStat.Evasion or AugStat.BloodRisk or AugStat.LightningSelf => EffectKind.Defense,
            AugStat.Mana or AugStat.ManaPct or AugStat.ManaRegen or AugStat.ManaBurn or AugStat.BloodMagic => EffectKind.Mana,
            AugStat.TeamGold => EffectKind.Bank,
            AugStat.Gold or AugStat.GoldNow or AugStat.GoldLoseAll or AugStat.TurretPrice
                or AugStat.ItemPrice or AugStat.RareDrop => EffectKind.Gold,
            AugStat.XP or AugStat.LevelNow => EffectKind.Xp,
            _ => EffectKind.Ability, // abilities (lightning, fireballs, star, tornado), cooldowns, movement, dash, jumps, stat shuffle
        };

        public static List<(EffectKind, bool, string)> AugmentEffects(Augment card)
        {
            var list = new List<(EffectKind, bool, string)>();
            foreach (var e in card.Effects) list.Add((KindOf(e.Stat), e.Negative, EffectText(e)));
            return list;
        }

        /// <summary>Effect text as every screen shows it: [T] for whole-team effects, (anlık) for one-time effects.</summary>
        public static string EffectText(AugEffect e) =>
            e.Text + (e.Team ? "  [T]" : "") + (e.Instant && !e.Text.Contains("anlık") ? "  (anlık)" : "");

        /// <summary>Category of a card for grouping (Kodeks) — Saldırı, Savunma, Yetenek or Ekonomi — from its first benefit.</summary>
        public static string GroupOf(Augment card) => CategoryOf(card) switch
        {
            EffectKind.Attack => "Saldırı",
            EffectKind.Defense or EffectKind.Health or EffectKind.Regen => "Savunma",
            EffectKind.Gold or EffectKind.Xp or EffectKind.Bank => "Ekonomi",
            _ => "Yetenek",
        };

        public static readonly string[] Groups = { "Saldırı", "Savunma", "Yetenek", "Ekonomi" };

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

        static void NineSlice(Rect rect, Texture tex, Rect uv) =>
            NineSlice(rect, tex, uv, new Vector4(SliceLeft, SliceRight, SliceTop, SliceBottom), SliceScale);

        // borders: left, right, top, bottom as a share of the cropped content; scale: screen size of a border vs. its PNG size.
        static void NineSlice(Rect rect, Texture tex, Rect uv, Vector4 borders, float scale)
        {
            float contentW = uv.width * tex.width, contentH = uv.height * tex.height;
            float l = Mathf.Min(borders.x * contentW * scale, rect.width * .3f), r = Mathf.Min(borders.y * contentW * scale, rect.width * .3f);
            float t = Mathf.Min(borders.z * contentH * scale, rect.height * .45f), b = Mathf.Min(borders.w * contentH * scale, rect.height * .3f);
            float[] dx = { rect.x, rect.x + l, rect.xMax - r, rect.xMax };
            float[] dy = { rect.y, rect.y + t, rect.yMax - b, rect.yMax };
            // UV v grows upward: the top band of the screen is the top of the uv rect.
            float[] ux = { uv.x, uv.x + uv.width * borders.x, uv.xMax - uv.width * borders.y, uv.xMax };
            float[] vy = { uv.yMax, uv.yMax - uv.height * borders.z, uv.y + uv.height * borders.w, uv.y };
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

        static readonly Dictionary<(Texture2D, Rect, Vector4), Sprite> sprites = new();

        internal static Sprite Cropped(Texture2D tex, Rect uv, Vector4 border = default)
        {
            if (tex == null) return null;
            var key = (tex, uv, border);
            if (sprites.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            var px = new Rect(uv.x * tex.width, uv.y * tex.height, uv.width * tex.width, uv.height * tex.height);
            sprite = Sprite.Create(tex, px, new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, border);
            sprite.hideFlags = HideFlags.DontSave;
            sprites[key] = sprite;
            return sprite;
        }

        public static Sprite WoodSprite => ShopArt.Get != null ? Cropped(ShopArt.Get.wood, WoodUV) : null;

        /// <summary>A texture cropped to uv, with 9-slice borders given as a share of the cropped size (left, right, top, bottom).</summary>
        public static Sprite SlicedSprite(Texture2D tex, Rect uv, float left, float right, float top, float bottom)
        {
            if (tex == null) return null;
            float w = uv.width * tex.width, h = uv.height * tex.height;
            return Cropped(tex, uv, new Vector4(left * w, bottom * h, right * w, top * h)); // Sprite border: left, bottom, right, top
        }

        /// <summary>Paper of a rank cropped to its own alpha, with 9-slice borders (UI Toolkit slices it; scale in USS).</summary>
        public static Sprite PaperSprite(int rank)
        {
            var tex = Paper(rank);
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
                EffectKind.Health => Cropped(art.healthIcon, HealthUV),
                EffectKind.Regen => Cropped(art.regenIcon, RegenUV),
                EffectKind.Bank => Cropped(art.bankIcon, BankUV),
                EffectKind.Mana => Cropped(art.manaDrop, new Rect(0, 0, 1, 1)),
                _ => null,
            };
        }

        /// <summary>A card's category: the kind of its first benefit (sword / heart / shield / ability; coin, pot or souls for economy cards).</summary>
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
