using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using SoulForest.Economy;

namespace SoulForest.UI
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
        static readonly Rect ManaDropUV = new(.262f, .166f, .46f, .658f); // mana_icon.png
        static readonly Rect ParchmentUV = new(.065f, .172f, .856f, .604f); // shopUI.png
        static readonly Rect EyeUV = new(.925f, .275f, -.83f, .52f); // Mirror the eyes toward the arena from the right-hand shop.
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
        static readonly Regex Tokens = new(@"(<[^>]+>)|(\[[^\]\n]{1,24}\])|([+\-−×]?%?\d+(?:[.,]\d+)?(?:\s?(?:sn|s|m)\b|°|%)?)", RegexOptions.Compiled);
        static readonly Regex ColorTags = new(@"</?color[^>]*>", RegexOptions.Compiled);

        static string Highlight(string text) => Tokens.Replace(text ?? "", m => m.Groups[1].Success ? m.Value
            : m.Groups[2].Success ? $"<b><color={KeyHex}>{m.Value}</color></b>"
            : $"<b><color={ValueHex}>{m.Value}</color></b>");

        const string HealthHex = "#81E995", ManaHex = "#74BEFF", PowerHex = "#D5A1FF",
            AttackHex = "#FFB17D", SpeedHex = "#72E6E1";

        // The sign describes the stat change, while Negative describes its cost to the player.
        static readonly Regex Amount = new(@"[+−-]?%?\d+(?:[.,]\d+)?[°%]?", RegexOptions.Compiled);
        static readonly Regex SpecialTerms = new(
            @"\b(?:(?<health>HP/s|health|HP|can/sn|canı|candan|Candan|can|düşman canı)|(?<mana>Mana)|(?<gold>gold|altının|altın)|" +
            @"(?<speed>air jumps|jump|dash charges|attack interval|speed|hava zıplaması|zıpla|dash hakkı|Saldırı aralığı|hız)|" +
            @"(?<power>Q and E|levels?|lightning|fireballs|stars|tornadoes|Q ve E|Q/E|level|stat|Yıldırımlar|dönen ateş topu|yıldız|kasırga)|" +
            @"elites?|enemies|turret shots|arrows?|projectile pierce|düşman sayısı|Turret mermileri|ok yağmuru|Oklar|Ok|ok|mermi delme)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        static string StatColor(AugStat stat) => stat switch
        {
            AugStat.Health or AugStat.HealthPct or AugStat.Regen or AugStat.Siphon or AugStat.Lifesteal
                or AugStat.EnemyHealth => HealthHex,
            AugStat.Mana or AugStat.ManaPct or AugStat.ManaRegen => ManaHex,
            AugStat.Armor or AugStat.Gold or AugStat.TurretPrice or AugStat.ItemPrice
                or AugStat.RareDrop => KeyHex,
            AugStat.Tempo or AugStat.ProjectileSpeed or AugStat.MoveSpeed or AugStat.DashDistance
                or AugStat.Evasion or AugStat.TurretRate => SpeedHex,
            AugStat.AbilityPower or AugStat.Haste or AugStat.QHaste or AugStat.EHaste or AugStat.Cooldown
                or AugStat.DashCooldown or AugStat.XP => PowerHex,
            _ => AttackHex
        };

        static string Tint(string term, string hex) => $"<color={hex}>{term}</color>";

        static string SpecialTerm(Match match) => Tint(match.Value,
            match.Groups["health"].Success ? HealthHex :
            match.Groups["mana"].Success ? ManaHex :
            match.Groups["gold"].Success ? KeyHex :
            match.Groups["speed"].Success ? SpeedHex :
            match.Groups["power"].Success ? PowerHex : AttackHex);

        public static string EffectRich(AugEffect effect)
        {
            string text = effect.Text;
            string numberColor = effect.Negative ? MinusHex : PlusHex;
            string Number(string value) => $"<b>{Tint(value, numberColor)}</b>";

            // Standard stat lines start with a signed percentage or a flat bonus.
            if (text.StartsWith("+%") || text.StartsWith("−%") ||
                (L10n.English && (text.StartsWith("+") || text.StartsWith("−")) && text.Split(' ')[0].EndsWith("%")) ||
                effect.Stat is AugStat.Armor or AugStat.Health or AugStat.Mana or AugStat.Regen or AugStat.Siphon or AugStat.OnHit)
            {
                int split = text.IndexOf(' ');
                string name = text.Substring(split + 1);
                int condition = name.IndexOf(" (", System.StringComparison.Ordinal);
                string suffix = condition < 0 ? "" : name.Substring(condition);
                if (condition >= 0) name = name.Substring(0, condition);
                if (effect.Stat == AugStat.Desperate && !L10n.English)
                {
                    int start = name.LastIndexOf(' ');
                    suffix = " (" + SpecialTerms.Replace(name.Substring(0, start), SpecialTerm) + ")";
                    name = name.Substring(start + 1);
                }
                if (effect.Stat == AugStat.Siphon)
                {
                    name = L10n.T("can");
                    suffix = L10n.T(" (isabet başına)");
                }
                string direction = L10n.T(text[0] == '+' ? "artışı" : "düşüşü");
                text = $"{Number(text.Substring(0, split).TrimStart('+'))} {Tint(name, StatColor(effect.Stat))} {direction}{suffix}";
            }
            else
            {
                text = Amount.Replace(text, m => Number(m.Value));
                text = SpecialTerms.Replace(text, SpecialTerm);
            }
            return text + (effect.Team ? "  [T]" : "") + (effect.Instant && !text.Contains(L10n.T("anlık")) ? "  (" + L10n.T("anlık") + ")" : "");
        }

        /// <summary>Key labels and numbers highlighted, the rest keeps the label's own colour (notes, muted lines).</summary>
        public static string HighlightRich(string text) => Highlight(text);

        /// <summary>Plain description: light text, key labels gold and bold, numbers white and bold.</summary>
        public static string DescriptionRich(string text) => $"<color={BodyHex}>{Highlight(text)}</color>";

        // ---------- IMGUI ----------

        static GUIStyle cardTitle;
        public static GUIStyle CardTitle => cardTitle ??= new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, richText = true, normal = { textColor = Color.white }, wordWrap = false };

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
        public static void Parchment(Rect rect, Color tint, float scale = ParchCardScale, bool mirrored = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            var art = ShopArt.Get;
            if (art == null || art.shopParchment == null) { Draw(rect, Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Color(.62f, .52f, .36f) * tint); return; }
            var old = GUI.color;
            GUI.color = tint;
            NineSlice(rect, art.shopParchment, ParchmentUV, new Vector4(ParchLeft, ParchRight, ParchTop, ParchBottom), scale, mirrored);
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

        internal static void SmallButtonFace(Rect rect, bool enabled)
        {
            if (Event.current.type != EventType.Repaint) return;
            bool hover = enabled && GUI.enabled && rect.Contains(Event.current.mousePosition);
            var fill = !enabled ? new Color(.17f, .17f, .14f, .94f)
                : hover ? new Color(.30f, .33f, .23f) : new Color(.20f, .23f, .17f);
            var border = enabled ? new Color(.64f, .60f, .43f) : new Color(.39f, .38f, .30f);
            var corners = Vector4.one * 6f;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, fill, Vector4.zero, corners);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, border, Vector4.one, corners);
        }

        internal static bool EyeButton(Rect rect, bool enabled)
        {
            var image = ShopArt.Get != null ? ShopArt.Get.actionButton : null;
            if (Event.current.type == EventType.Repaint)
            {
                if (image != null)
                    Draw(rect, image, EyeUV, enabled && rect.Contains(Event.current.mousePosition)
                        ? Color.white : enabled ? new Color(.9f, .9f, .9f) : new Color(.65f, .55f, .55f, .85f));
                else
                    Label(rect, "◉", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 28 });
            }

            var saved = GUI.enabled;
            GUI.enabled = saved && enabled;
            bool clicked = GUI.Button(rect, new GUIContent("", L10n.T("Şeytanın Gözü")), GUIStyle.none);
            GUI.enabled = saved;
            return clicked;
        }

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
        const float EffectIcon = 18, EffectIconGap = 5, EffectSpacing = 3;

        // The catalog is immutable. Format each card once for both the shop and the Kodeks.
        static readonly Dictionary<AugEffect[], List<(EffectKind kind, string text)>> lines = new();

        public static IReadOnlyList<(EffectKind kind, string text)> AugmentEffects(Augment card, PlayerProgression buyer = null)
        {
            bool preview = buyer != null && System.Array.Exists(card.Effects, e => e.Stat == AugStat.Armor);
            if (!preview && lines.TryGetValue(card.Effects, out var cached)) return cached;
            var result = new List<(EffectKind, string)>();
            void Section(bool negative, string title)
            {
                bool first = true;
                foreach (var e in card.Effects)
                {
                    if (e.Negative != negative) continue;
                    if (first) result.Add((EffectKind.None, title));
                    first = false;
                    var shown = preview && e.Stat == AugStat.Armor
                        ? new AugEffect(e.Stat, buyer.ArmorChange(e.ArmorRate), e.Negative) : e;
                    result.Add((KindOf(e.Stat), EffectRich(shown)));
                }
            }
            Section(false, L10n.T("<b>Etki:</b>"));
            Section(true, L10n.T("<b>Yan etki:</b>"));
            if (!preview) lines.Add(card.Effects, result);
            return result;
        }

        public static float EffectColumn(Rect area, Augment card, int fontSize = 15)
        {
            if (Event.current.type != EventType.Repaint) return 0;
            effectWrap ??= new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true, padding = new RectOffset() };
            var parts = AugmentEffects(card, PlayerProgression.Local);
            float Layout(bool draw)
            {
                float y = area.y;
                foreach (var part in parts)
                {
                    bool header = part.kind == EffectKind.None;
                    if (header && y > area.y) y += 5;
                    float indent = header ? 0 : EffectIcon + EffectIconGap;
                    var content = new GUIContent(part.text);
                    float h = Mathf.Max(EffectIcon, effectWrap.CalcHeight(content, area.width - indent));
                    if (draw)
                    {
                        if (!header) Icon(new Rect(area.x, y, EffectIcon, EffectIcon), part.kind, false);
                        ShadowLabel(new Rect(area.x + indent, y, area.width - indent, h), content, effectWrap, Color.white);
                    }
                    y += h + EffectSpacing;
                }
                return y - area.y - EffectSpacing;
            }
            effectWrap.fontSize = fontSize;
            while (effectWrap.fontSize > 12 && Layout(false) > area.height) effectWrap.fontSize--;
            return Layout(true);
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
                EffectKind.Mana => (art.manaDrop, ManaDropUV),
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
            AugStat.Armor or AugStat.Evasion or AugStat.BloodRisk or AugStat.LightningSelf => EffectKind.Defense,
            AugStat.Mana or AugStat.ManaPct or AugStat.ManaRegen or AugStat.ManaBurn or AugStat.BloodMagic => EffectKind.Mana,
            AugStat.TeamGold => EffectKind.Bank,
            AugStat.Gold or AugStat.GoldNow or AugStat.GoldLoseAll or AugStat.TurretPrice
                or AugStat.ItemPrice or AugStat.RareDrop => EffectKind.Gold,
            AugStat.XP or AugStat.LevelNow => EffectKind.Xp,
            _ => EffectKind.Ability, // abilities (lightning, fireballs, star, tornado), cooldowns, movement, dash, jumps, stat shuffle
        };

        /// <summary>Category of a card for grouping (Kodeks) — Saldırı, Savunma, Yetenek or Ekonomi — from its first benefit.</summary>
        public static string GroupOf(Augment card) => CategoryOf(card) switch
        {
            EffectKind.Attack => L10n.T("Saldırı"),
            EffectKind.Defense or EffectKind.Health or EffectKind.Regen => L10n.T("Savunma"),
            EffectKind.Gold or EffectKind.Xp or EffectKind.Bank => L10n.T("Ekonomi"),
            _ => L10n.T("Yetenek"),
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
        static void NineSlice(Rect rect, Texture tex, Rect uv, Vector4 borders, float scale, bool mirrored = false)
        {
            float contentW = uv.width * tex.width, contentH = uv.height * tex.height;
            float l = Mathf.Min(borders.x * contentW * scale, rect.width * .3f), r = Mathf.Min(borders.y * contentW * scale, rect.width * .3f);
            float t = Mathf.Min(borders.z * contentH * scale, rect.height * .45f), b = Mathf.Min(borders.w * contentH * scale, rect.height * .3f);
            if (mirrored) (l, r) = (r, l);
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
                    int column = mirrored ? 2 - i : i;
                    var src = mirrored
                        ? new Rect(ux[column + 1], vy[j + 1], ux[column] - ux[column + 1], vy[j] - vy[j + 1])
                        : Rect.MinMaxRect(ux[column], vy[j + 1], ux[column + 1], vy[j]);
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
                EffectKind.Mana => Cropped(art.manaDrop, ManaDropUV),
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
