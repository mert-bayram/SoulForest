using UnityEngine;
using SoulForest.Combat;
using SoulForest.Network;
using SoulForest.Player;

namespace SoulForest.UI
{
    public class KnightHud : MonoBehaviour
    {
        KnightCombat knight;
        PlayerMovement movement;

        Texture2D soulMask, abilityCrests;
        Texture2D disc, gradH, sheen, edgeFadeTop, edgeFadeBottom, edgeFadeLeft, edgeFadeRight;
        GUIStyle styleBold, styleSmall, styleKey, styleWeapon, styleCooldown, styleBadge;
        int styledScalePx;

        float previousHealth = -1f, hurtUntil;
        float healthTrail = 1f, smoothMana = 1f;

        // Defined in sRGB, converted via .linear when painted in Linear URP so dark glass stays genuinely deep and rich.
        static Color Srgb(float r, float g, float b, float a = 1f)
        {
            var c = new Color(r, g, b, a);
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
        }

        static Color PanelBg => Srgb(0.055f, 0.075f, 0.105f, 0.86f);
        static Color PanelBorder => Srgb(0.76f, 0.63f, 0.40f, 0.42f);
        static Color SlotBg => Srgb(0.025f, 0.036f, 0.052f, 0.92f);
        static Color GoldText => Srgb(0.96f, 0.86f, 0.62f, 1f);
        static Color MutedText => Srgb(0.66f, 0.72f, 0.80f, 0.90f);
        static Color HpLeft => Srgb(0.62f, 0.09f, 0.14f, 1f);
        static Color HpRight => Srgb(0.90f, 0.21f, 0.27f, 1f);
        static Color ManaDeep => Srgb(0.07f, 0.28f, 0.72f, 1f);
        static Color ManaBright => Srgb(0.18f, 0.66f, 0.96f, 1f);

        void Awake()
        {
            knight = GetComponent<KnightCombat>();
            movement = GetComponent<PlayerMovement>();
        }

        void Update()
        {
            if (!knight.IsSpawned || !knight.IsOwner) return;
            float hp = knight.HealthFraction;
            if (previousHealth > hp && SoulForest.Enemies.WaveDirector.Instance?.Phase == SoulForest.Enemies.WavePhase.Active)
                hurtUntil = Time.unscaledTime + .38f;
            previousHealth = hp;

            if (healthTrail < hp) healthTrail = hp;
            else healthTrail = Mathf.Lerp(healthTrail, hp, 1f - Mathf.Exp(-4.5f * Time.unscaledDeltaTime));
            smoothMana = Mathf.Lerp(smoothMana, knight.ManaFraction, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
        }

        void OnDestroy()
        {
            DestroyTex(soulMask);
            DestroyTex(disc); DestroyTex(gradH); DestroyTex(sheen);
            DestroyTex(edgeFadeTop); DestroyTex(edgeFadeBottom); DestroyTex(edgeFadeLeft); DestroyTex(edgeFadeRight);
        }

        static void DestroyTex(Texture2D t) { if (t != null) Destroy(t); }

        void EnsureResources(float s)
        {
            if (disc == null)
            {
                abilityCrests = Resources.Load<Texture2D>("AbilityCrests");
                disc = MakeDisc(128);
                gradH = MakeGradient(64, 1);
                sheen = MakeSheen(1, 32);
                edgeFadeTop = MakeEdgeFade(1, 64, 0);
                edgeFadeBottom = MakeEdgeFade(1, 64, 1);
                edgeFadeLeft = MakeEdgeFade(64, 1, 2);
                edgeFadeRight = MakeEdgeFade(64, 1, 3);
            }

            int px = Mathf.Max(10, Mathf.RoundToInt(15f * s));
            if (styleBold != null && styledScalePx == px) return;
            styledScalePx = px;

            styleBold = MakeStyle(Mathf.RoundToInt(14 * s), FontStyle.Bold, TextAnchor.MiddleCenter);
            styleSmall = MakeStyle(Mathf.RoundToInt(10.5f * s), FontStyle.Bold, TextAnchor.MiddleCenter);
            styleKey = MakeStyle(Mathf.RoundToInt(14 * s), FontStyle.Bold, TextAnchor.MiddleCenter);
            styleWeapon = MakeStyle(Mathf.RoundToInt(13f * s), FontStyle.Bold, TextAnchor.MiddleCenter);
            styleCooldown = MakeStyle(Mathf.RoundToInt(22 * s), FontStyle.Bold, TextAnchor.MiddleCenter);
            styleBadge = MakeStyle(Mathf.RoundToInt(17 * s), FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        static GUIStyle MakeStyle(int size, FontStyle fontStyle, TextAnchor align)
        {
            var st = new GUIStyle(GUI.skin.label)
            {
                alignment = align,
                fontStyle = fontStyle,
                fontSize = Mathf.Max(9, size),
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
            };
            st.normal.textColor = Color.white;
            return st;
        }

        void OnGUI()
        {

            GameFont.Apply();
            if (!knight.IsSpawned || !knight.IsOwner || Event.current.type != EventType.Repaint) return;
            float w = Screen.width, h = Screen.height;
            float s = Mathf.Clamp(Mathf.Min(w / 1280f, h / 720f), 0.7f, 2.2f);
            EnsureResources(s);

            var savedColor = GUI.color;
            DrawSoulShadow(w, h);
            DrawHurtVignette(w, h, s);
            if (!UIPointer.PanelOpen) DrawCrosshairAndPrompts(w, h, s);
            DrawVitalsDock(w, h, s);
            DrawManaOrb(w, h, s);
            DrawAbilityDock(w, h, s);
            GUI.color = savedColor;
        }

        void DrawSoulShadow(float w, float h)
        {
            int stacks = knight.SoulStacks;
            if (stacks == 0) return;
            if (!soulMask)
            {
                const int side = 128;
                soulMask = new Texture2D(side, side, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[side * side];
                for (int i = 0; i < pixels.Length; i++)
                {
                    float x = 2f * (i % side) / (side - 1) - 1;
                    float y = 2f * (i / side) / (side - 1) - 1;
                    float radial = Mathf.Sqrt(x*x + y*y);
                    float shade = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.24f, 1.04f, radial));
                    pixels[i] = new Color32(0, 0, 0, (byte)(shade * 255));
                }
                soulMask.SetPixels32(pixels);
                soulMask.Apply(false, true);
            }
            var saved = GUI.color;
            GUI.color = new Color(1, 1, 1, 1 - Mathf.Pow(.64f, stacks));
            GUI.DrawTexture(new Rect(0, 0, w, h), soulMask);
            GUI.color = saved;
        }

        void DrawHurtVignette(float w, float h, float s)
        {
            float hurt = Mathf.Clamp01((hurtUntil - Time.unscaledTime) / .38f);
            if (hurt <= 0f) return;
            float band = 95f * s;
            var red = Srgb(0.80f, 0.07f, 0.10f, 0.55f * hurt * hurt);
            Paint(new Rect(0, 0, w, band), red, edgeFadeTop);
            Paint(new Rect(0, h - band, w, band), red, edgeFadeBottom);
            Paint(new Rect(0, 0, band, h), red, edgeFadeLeft);
            Paint(new Rect(w - band, 0, band, h), red, edgeFadeRight);
        }

        void DrawCrosshairAndPrompts(float w, float h, float s)
        {
            float mid = w * 0.5f, aimY = h * 0.5f;

            // Crisp modern center dot with subtle dark halo.
            float halo = 6f * s, dot = 3f * s;
            RoundedBox(new Rect(mid - halo * .5f, aimY - halo * .5f, halo, halo), Srgb(0, 0, 0, 0.6f), halo * .5f);
            RoundedBox(new Rect(mid - dot * .5f, aimY - dot * .5f, dot, dot), Color.white, dot * .5f);

            if (knight.HitConfirmed)
            {
                var hitCol = Srgb(1f, 0.84f, 0.44f, 0.96f);
                float gap = 6f * s, len = 7f * s, thick = 2f * s;
                RoundedBox(new Rect(mid - gap - len, aimY - thick * .5f, len, thick), hitCol, thick * .5f);
                RoundedBox(new Rect(mid + gap, aimY - thick * .5f, len, thick), hitCol, thick * .5f);
                RoundedBox(new Rect(mid - thick * .5f, aimY - gap - len, thick, len), hitCol, thick * .5f);
                RoundedBox(new Rect(mid - thick * .5f, aimY + gap, thick, len), hitCol, thick * .5f);
            }

            if (knight.VoidReady)
            {
                var purple = Srgb(.79f,.46f,1);
                float radius = (12 + Mathf.Sin(Time.time*5)) * s;
                for (int i=0; i<6; i++)
                {
                    float angle = i * Mathf.PI / 3 + Time.time;
                    RoundedBox(new Rect(mid + radius * Mathf.Cos(angle) - 1.5f*s,
                        aimY + radius * Mathf.Sin(angle) - 1.5f*s, 3*s, 3*s), purple, 1.5f*s);
                }
            }
            if (knight.DrawingBow)
            {
                float pull = knight.BowPull;
                float width = 15f * s, gap = 3f * s, height = 4f * s;
                var color = pull >= 1f ? Srgb(1f, .83f, .33f) : Srgb(.53f, .90f, 1f);
                for (int i = 0; i < 3; i++)
                {
                    float x = mid - 1.5f * width - gap + i * (width + gap);
                    float fill = i == 0 ? 1f : Mathf.Clamp01(2f * pull - (i - 1));
                    var pip = new Rect(x, aimY + 19f * s, width, height);
                    RoundedBox(new Rect(x - s, pip.y - s, width + 2*s, height + 2*s), SlotBg, 2*s);
                    RoundedBox(pip, Srgb(.31f, .38f, .46f, .85f), s);
                    if (fill <= 0f) continue;
                    pip.width *= fill;
                    RoundedBox(pip, fill >= 1f ? color : Srgb(.35f, .66f, .83f), s);
                }
            }

            if (knight.KatanaCharging)
            {
                float charge = knight.KatanaCharge;
                float bw = 136f * s, bh = 7f * s;
                var rect = new Rect(mid - bw * .5f, aimY + 52f * s, bw, bh);
                DrawModernBar(rect, charge, charge,
                    Srgb(0.16f, 0.62f, 0.96f, 0.98f),
                    charge >= 1f ? Srgb(0.92f, 0.99f, 1f, 1f) : Srgb(0.42f, 0.86f, 1f, 0.98f),
                    Color.clear, s);
            }

            var pickup = knight.LookedAtPickup;
            if (pickup != null && pickup.IsSpawned)
            {
                var owner = Weapons.ClassOf(pickup.Kind);
                bool canTake = owner == knight.Character;
                string prompt = canTake
                    ? L10n.F("[{0}]  Al: {1}", KeyBindings.Display("Interact"), Weapons.Name(pickup.Kind))
                    : L10n.F("{0}  ·  yalnız {1}", Weapons.Name(pickup.Kind), Weapons.ClassName(owner));
                float pw = 280f * s, ph = 32f * s;
                var box = new Rect(mid - pw * .5f, aimY + 28f * s, pw, ph);
                DrawGlassCard(box, PanelBg, canTake ? PanelBorder : Srgb(0.85f, 0.30f, 0.30f, 0.55f), 8f * s, s);
                ShadowLabel(box, prompt, styleBold, canTake ? GoldText : Srgb(0.96f, 0.72f, 0.72f));
            }
        }

        void DrawVitalsDock(float w, float h, float s)
        {
            float mid = w * 0.5f;
            float dockW = 408f * s, dockH = 66f * s;
            float dockX = mid - dockW * 0.5f;
            float dockY = h - dockH - 20f * s;

            // Status pill floats cleanly ABOVE the dash pips with zero overlap.
            DrawStatusPills(mid, dockY - 46f * s, s);

            // Dash charge pills.
            int maxDash = movement.MaxDashCharges;
            float pipW = 44f * s, pipH = 6f * s, pipGap = 8f * s;
            float totalPipW = maxDash * pipW + (maxDash - 1) * pipGap;
            float pipX = mid - totalPipW * 0.5f;
            float pipY = dockY - 14f * s;
            for (int i = 0; i < maxDash; i++)
            {
                bool ready = i < movement.DashCharges;
                float fill = ready ? 1f : i == movement.DashCharges ? movement.DashRechargeProgress : 0f;
                var r = new Rect(pipX + i * (pipW + pipGap), pipY, pipW, pipH);
                DrawModernBar(r, fill, fill,
                    ready ? Srgb(0.68f, 0.88f, 1f, 0.96f) : Srgb(0.32f, 0.44f, 0.56f, 0.75f),
                    ready ? Srgb(0.95f, 0.99f, 1f, 1f) : Srgb(0.45f, 0.58f, 0.72f, 0.85f),
                    Color.clear, s);
            }

            // Frosted dark obsidian dock with crisp thin gold rim.
            var dock = new Rect(dockX, dockY, dockW, dockH);
            DrawGlassCard(dock, PanelBg, PanelBorder, 10f * s, s);

            // Level badge.
            var progress = SoulForest.Economy.PlayerProgression.Local;
            var wallet = SoulForest.Economy.PlayerWallet.Local;
            float pad = 10f * s;
            float badgeSize = dockH - pad * 2f;
            var badge = new Rect(dockX + pad, dockY + pad, badgeSize, badgeSize);
            DrawGlassCard(badge, SlotBg, Srgb(0.84f, 0.68f, 0.38f, 0.52f), 7f * s, s);

            int level = 1;
            float xpFrac = 0f;
            if (progress != null && wallet != null)
            {
                level = progress.LevelFor(wallet.Xp, out int earned, out int needed);
                xpFrac = earned / (float)Mathf.Max(1, needed);
            }
            ShadowLabel(new Rect(badge.x, badge.y + 4f * s, badge.width, 13f * s), L10n.T("SV"), styleSmall, MutedText);
            ShadowLabel(new Rect(badge.x, badge.y + 15f * s, badge.width, badge.height - 15f * s), level.ToString(), styleBadge, GoldText);

            // Health bar + numeric HP + XP bar.
            float barX = badge.xMax + 11f * s;
            float barW = dock.xMax - pad - barX;
            float hpH = 22f * s;
            var hpRect = new Rect(barX, dockY + pad + 4f * s, barW, hpH);

            float hpFrac = knight.HealthFraction;
            bool lowHp = hpFrac > 0f && hpFrac < 0.30f;
            float pulse = lowHp ? 0.80f + 0.20f * Mathf.Sin(Time.unscaledTime * 8f) : 1f;
            DrawModernBar(hpRect, hpFrac, healthTrail, HpLeft * pulse, HpRight * pulse, Srgb(1f, 0.88f, 0.68f, 0.85f), s);

            int curHp = Mathf.CeilToInt(knight.Health);
            int maxHp = Mathf.RoundToInt(knight.MaxHealth);
            ShadowLabel(hpRect, $"{curHp} / {maxHp}", styleBold, Color.white);

            // Slim gold XP bar directly beneath HP.
            // Souls icon (XP, same drawing as the loot) at its left.
            float soul = 18f * s;
            float xpY = hpRect.yMax + 8f * s;
            ShopSkin.Icon(new Rect(barX - 2f * s, xpY + 3f * s - soul / 2f, soul, soul), EffectKind.Xp, false);
            var xpRect = new Rect(barX + soul + 2f * s, xpY, barW - soul - 2f * s, 6f * s);
            DrawModernBar(xpRect, xpFrac, xpFrac, Srgb(0.62f, 0.45f, 0.16f, 0.95f), Srgb(0.95f, 0.78f, 0.38f, 1f), Color.clear, s);
        }

        void DrawStatusPills(float mid, float y, float s)
        {
            string text = null;
            Color accent = GoldText;
            if (knight.ShieldActive) { text = L10n.T("KALKAN AKTİF"); accent = Srgb(0.55f, 0.84f, 1f); }
            else if (knight.Empowered) { text = L10n.T("GÜÇLENDİRİLDİ  +%50"); accent = Srgb(0.84f, 0.62f, 1f); }
            else
            {
                string archer = knight.ArcherHasted ? L10n.T("HIZ +%50") : knight.ArcherSlowed ? L10n.T("YAVAŞ −%50") : null;
                if (archer != null) { text = archer; accent = knight.ArcherSlowed ? Srgb(0.95f, 0.55f, 0.50f) : Srgb(0.55f, 0.94f, 0.72f); }
            }
            string power = knight.VoidReady ? L10n.T("KARA DELİK HAZIR") :
                knight.ScytheActive ? L10n.T("HASAT") : knight.InfernalActive ? L10n.T("ALEV") :
                knight.BookFlying ? L10n.T("UÇUŞ") : knight.BarrageActive ? L10n.T("YAYLIM") : null;
            if (power != null)
            {
                if (!knight.VoidReady) power += L10n.F(" {0} sn", Mathf.CeilToInt(knight.PowerLeft));
                text = text == null ? power : text + " · " + power;
                accent = knight.VoidReady || knight.BookFlying ? Srgb(.82f,.62f,1) : Srgb(1,.56f,.38f);
            }
            if (text == null) return;
            float pw = Mathf.Max(166f*s, styleSmall.CalcSize(new GUIContent(text)).x + 22*s), ph = 24f * s;
            var r = new Rect(mid - pw * 0.5f, y, pw, ph);
            DrawGlassCard(r, PanelBg, new Color(accent.r, accent.g, accent.b, 0.65f), ph * 0.5f, s);
            ShadowLabel(r, text, styleSmall, accent);
        }

        void DrawManaOrb(float w, float h, float s)
        {
            float size = 70f * s;
            var orb = new Rect(26f * s, h - size - 20f * s, size, size);

            // The warning stays visible even when there is no liquid left.
            float flash = knight.ManaFlash;
            if (flash > 0f)
            {
                float glow = 10f * s;
                RoundedBox(new Rect(orb.x - glow, orb.y - glow, size + 2 * glow, size + 2 * glow),
                    Srgb(1f, .04f, .03f, .32f * flash), size * .5f + glow);
            }
            RoundedBox(new Rect(orb.x - 3f * s, orb.y - 3f * s, orb.width + 6f * s, orb.height + 6f * s), Srgb(0.08f, 0.42f, 0.92f, 0.22f), (size + 6f * s) * .5f);
            RoundedBox(orb, SlotBg, size * 0.5f);

            // Clipped rising mana liquid inside the circular inner cavity.
            float inset = 3f * s;
            var inner = new Rect(orb.x + inset, orb.y + inset, orb.width - inset * 2f, orb.height - inset * 2f);
            float fillH = inner.height * Mathf.Clamp01(smoothMana);
            if (fillH > 1f)
            {
                GUI.BeginGroup(new Rect(inner.x, inner.yMax - fillH, inner.width, fillH));
                var localOrb = new Rect(0, fillH - inner.height, inner.width, inner.height);
                Paint(localOrb, ManaDeep, disc);
                Paint(new Rect(localOrb.x, localOrb.y, localOrb.width, localOrb.height * 0.72f),
                    new Color(ManaBright.r, ManaBright.g, ManaBright.b, 0.65f), disc);
                GUI.EndGroup();
            }

            if (flash > 0f)
                Paint(orb, Srgb(1f, .035f, .02f, .82f * flash), disc);

            // Glass specular arc + crisp circular rim.
            Paint(new Rect(orb.x + orb.width * .20f, orb.y + orb.height * .12f, orb.width * .60f, orb.height * .28f),
                Srgb(1f, 1f, 1f, 0.16f), disc);
            RoundedBorder(orb, Color.Lerp(Srgb(.48f, .76f, 1f, .68f), Srgb(1f, .26f, .18f), flash),
                size * .5f, Mathf.Max(1.5f, 1.8f * s));

            var art = ShopArt.Get;
            if (art && art.manaIcon)
                GUI.DrawTextureWithTexCoords(new Rect(orb.x - 3*s, orb.y - 3*s, size + 6*s, size + 6*s), art.manaIcon, ShopSkin.ManaUV);

            int curMana = Mathf.RoundToInt(knight.ManaFraction * knight.MaxMana);
            ShadowLabel(new Rect(orb.x, orb.y + orb.height * .26f, orb.width, orb.height * .46f), curMana.ToString(), styleBadge, Color.white);
            ShadowLabel(new Rect(orb.x, orb.y + orb.height * .59f, orb.width, orb.height * .26f), "MANA", styleSmall, Srgb(0.74f, 0.90f, 1f, 0.90f));
        }

        // Cells in the 4x4 AbilityCrests atlas, counted from the top left.
        enum Crest { Shield, Empower, Haste, Spin, Slash, Harvest, Rain, Flame, Vortex, Stars, Flight, Barrage, Rim, Key }

        static Crest CharacterCrest(CharacterClass role) => role switch
        {
            CharacterClass.Mage => Crest.Empower,
            CharacterClass.Archer => Crest.Haste,
            _ => Crest.Shield,
        };

        static Crest WeaponCrest(WeaponKind weapon) => weapon switch
        {
            WeaponKind.Greatsword => Crest.Spin,
            WeaponKind.Katana => Crest.Slash,
            WeaponKind.DeathScythe => Crest.Harvest,
            WeaponKind.IceBow => Crest.Rain,
            WeaponKind.InfernalBow => Crest.Flame,
            WeaponKind.VoidBow => Crest.Vortex,
            WeaponKind.Starwand => Crest.Stars,
            WeaponKind.MagicBook => Crest.Flight,
            WeaponKind.BlazingWand => Crest.Barrage,
            _ => Crest.Rim,
        };

        void DrawAbilityDock(float w, float h, float s)
        {
            float size = 74f * s, gap = 12f * s;
            float left = w - 24f * s - 2 * size - gap;
            float y = h - size - 30f * s;
            if (knight.HasWeapon)
            {
                string label = L10n.F("{0} Sv.{1}", Weapons.Name(knight.Weapon), knight.WeaponLevel(knight.Weapon));
                ShadowLabel(new Rect(left, y - 23f * s, 2 * size + gap, 19f * s), label, styleWeapon, GoldText);
            }
            DrawAbilityTile(new Rect(left, y, size, size), ShortKey(KeyBindings.Display("CharacterAbility"), "Q"),
                CharacterCrest(knight.Character), knight.ShieldWait, true, s);
            DrawAbilityTile(new Rect(left + size + gap, y, size, size), ShortKey(KeyBindings.Display("WeaponAbility"), "E"),
                WeaponCrest(knight.Weapon), knight.SlamWait, knight.HasWeapon, s);
        }

        void DrawCrest(Rect rect, Crest crest, float alpha)
        {
            if (!abilityCrests) return;
            int id = (int)crest;
            var uv = new Rect((id % 4) * .25f, (3 - id / 4) * .25f, .25f, .25f);
            var previous = GUI.color;
            GUI.color = new Color(1, 1, 1, alpha);
            GUI.DrawTextureWithTexCoords(rect, abilityCrests, uv, true);
            GUI.color = previous;
        }

        void DrawAbilityTile(Rect rect, string key, Crest crest, float wait, bool available, float s)
        {
            bool cooling = available && wait > .05f;
            Paint(rect, Srgb(.045f, .055f, .095f, cooling ? .64f : .46f), disc);
            DrawCrest(rect, Crest.Rim, available && !cooling ? .92f : .44f);
            float inset = rect.width * .17f;
            var face = new Rect(rect.x + inset, rect.y + inset - 2*s, rect.width - 2*inset, rect.height - 2*inset);
            if (available) DrawCrest(face, crest, cooling ? .24f : 1f);
            if (cooling || !available)
                ShadowLabel(face, cooling ? Mathf.CeilToInt(wait).ToString() : "—", styleCooldown, Color.white);

            float diameter = (key.Length > 1 ? 31f : 24f) * s;
            var cap = new Rect(rect.center.x - diameter * .5f, rect.yMax - diameter * .64f, diameter, diameter);
            Paint(cap, Srgb(.045f, .055f, .095f, .78f), disc);
            DrawCrest(cap, Crest.Key, .86f);
            ShadowLabel(cap, key, styleKey, Color.white);
        }

        static string ShortKey(string raw, string fallback)
        {
            if (string.IsNullOrEmpty(raw)) return fallback;
            return raw.Length <= 3 ? raw.ToUpperInvariant() : raw.Substring(0, 2).ToUpperInvariant();
        }

        static void DrawGlassCard(Rect rect, Color fill, Color border, float radius, float s)
        {
            float bw = Mathf.Max(1.2f, 1.4f * s);
            RoundedBox(new Rect(rect.x, rect.y + 2f * s, rect.width, rect.height), Srgb(0, 0, 0, 0.42f), radius);
            RoundedBox(rect, fill, radius);
            if (border.a > 0.01f) RoundedBorder(rect, border, radius, bw);
        }

        void DrawModernBar(Rect rect, float fillFrac, float trailFrac, Color leftCol, Color rightCol, Color trailCol, float s)
        {
            float r = rect.height * 0.5f;
            float bw = Mathf.Max(1f, 1.2f * s);
            RoundedBox(rect, SlotBg, r);

            float inset = Mathf.Max(1.5f, 1.6f * s);
            var inner = new Rect(rect.x + inset, rect.y + inset, rect.width - inset * 2f, rect.height - inset * 2f);
            float ir = inner.height * 0.5f;

            float trail = Mathf.Clamp01(trailFrac);
            if (trailCol.a > 0.01f && trail > fillFrac + 0.005f)
            {
                float tw = Mathf.Max(inner.height, inner.width * trail);
                RoundedBox(new Rect(inner.x, inner.y, Mathf.Min(inner.width, tw), inner.height), trailCol, ir);
            }

            float f = Mathf.Clamp01(fillFrac);
            if (f > 0.003f)
            {
                float fw = Mathf.Min(inner.width, Mathf.Max(inner.height * 0.7f, inner.width * f));
                var fillRect = new Rect(inner.x, inner.y, fw, inner.height);
                RoundedBox(fillRect, leftCol, ir);
                GUI.DrawTexture(fillRect, gradH, ScaleMode.StretchToFill, true, 0f,
                    new Color(rightCol.r, rightCol.g, rightCol.b, rightCol.a * 0.85f), Vector4.zero, Vector4.one * ir);
                GUI.DrawTexture(new Rect(fillRect.x, fillRect.y, fillRect.width, fillRect.height * 0.52f),
                    sheen, ScaleMode.StretchToFill, true, 0f, Srgb(1f, 1f, 1f, 0.24f), Vector4.zero, new Vector4(ir, ir, 0, 0));
            }

            RoundedBorder(rect, Srgb(0.82f, 0.86f, 0.94f, 0.22f), r, bw);
        }

        static void RoundedBox(Rect rect, Color color, float radius) =>
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, Vector4.zero, Vector4.one * radius);

        static void RoundedBorder(Rect rect, Color color, float radius, float width) =>
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, Vector4.one * width, Vector4.one * radius);

        static void ShadowLabel(Rect rect, string text, GUIStyle style, Color color)
        {
            var prev = style.normal.textColor;
            style.normal.textColor = new Color(0, 0, 0, 0.80f);
            GUI.Label(new Rect(rect.x + 1f, rect.y + 1.2f, rect.width, rect.height), text, style);
            style.normal.textColor = color;
            GUI.Label(rect, text, style);
            style.normal.textColor = prev;
        }

        static void Paint(Rect rect, Color color, Texture texture)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, texture);
            GUI.color = Color.white;
        }

        static Texture2D MakeDisc(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float half = (size - 1) * 0.5f, outer = half - 1.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((outer - Vector2.Distance(new Vector2(x, y), new Vector2(half, half))) * 0.9f)));
            tex.Apply();
            return tex;
        }

        static Texture2D MakeGradient(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, 0, new Color(1, 1, 1, x / (float)Mathf.Max(1, w - 1)));
            tex.Apply();
            return tex;
        }

        static Texture2D MakeSheen(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)Mathf.Max(1, h - 1);
                tex.SetPixel(0, y, new Color(1, 1, 1, t * t));
            }
            tex.Apply();
            return tex;
        }

        // dir: 0=top, 1=bottom, 2=left, 3=right
        static Texture2D MakeEdgeFade(int w, int h, int dir)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float t = dir switch
                    {
                        0 => y / (float)(h - 1),
                        1 => 1f - y / (float)(h - 1),
                        2 => 1f - x / (float)(w - 1),
                        _ => x / (float)(w - 1),
                    };
                    tex.SetPixel(x, y, new Color(1, 1, 1, t * t));
                }
            tex.Apply();
            return tex;
        }
    }
}
