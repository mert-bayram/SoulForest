using UnityEngine;
using Walogamejam.Audio;
using Walogamejam.Combat;
using Walogamejam.Economy;
using Walogamejam.Enemies;
using Walogamejam.Network;
using Walogamejam.Turrets;

namespace Walogamejam.UI
{
    /// <summary>
    /// Preparation shop (B between waves; PlayerListScreen opens it). IMGUI on a 1280×720 canvas scaled to the screen:
    /// one wood2 board with three fixed buttons — Silahlar (top left, the default tab), Banka (bottom left: a panel over
    /// the board) and Şeytanın Gözü (bottom right, button.png). Silahlar and Şeytanın Gözü are never open together; Banka can be open
    /// over either. Şeytanın Gözü's reels cost gold once per wave (the slanted price tag under the button). Every action is a host
    /// RPC (KnightCombat weapons, PlayerWallet Şeytanın Gözü/bank, TurretPlacer).
    /// </summary>
    internal static class PreparationShop
    {
        const float CanvasW = 1280, CanvasH = 720;
        // Below the wave banner (top centre) and clear of the session panel (top right) for most of its height.
        static readonly Rect Board = new(40, 58, 1200, 652);
        static readonly Rect Content = new(230, 150, 970, 460);
        static readonly Rect WeaponsButton = new(66, 78, 170, 60);
        static readonly Rect BankButton = new(66, 626, 170, 60);
        static readonly Rect GambleButton = new(966, 586, 248, 64);
        static readonly Rect PriceTag = new(1010, 656, 160, 38);
        static readonly Rect BankPanel = new(350, 215, 580, 330);

        static readonly Color Gold = new(1f, .82f, .29f);
        static readonly Color ReelRed = new(.40f, .04f, .06f), ReelDark = new(.06f, .015f, .02f), WindowGreen = new(.30f, 1f, .42f);

        enum Tab { None, Weapons, Gamble }
        static Tab tab = Tab.Weapons;
        static bool bankOpen, blocked;
        static int lastFrame = -10;
        static System.Action afterPass;
        static GUIStyle heading, body, small, smallCenter, smallLine, corner, center, stamp, question, tag;

        // A host runs its own RPCs at once, so a button that sent one would change what this same OnGUI pass is still
        // drawing. Buttons queue the RPC here; it is sent after the pass, and the caller returns so nothing else is pressed.
        static void AfterPass(System.Action send) => afterPass ??= send;

        public static void Draw()
        {
            var wallet = PlayerWallet.Local;
            if (wallet == null || WaveDirector.Instance == null) return;
            if (Time.frameCount - lastFrame > 2) { tab = Tab.Weapons; bankOpen = false; } // just opened: Silahlar, bank closed
            lastFrame = Time.frameCount;
            Styles();
            var saved = GUI.matrix;
            float scale = Mathf.Min(Screen.width / CanvasW, Screen.height / CanvasH);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - CanvasW * scale) / 2, (Screen.height - CanvasH * scale) / 2, 0),
                Quaternion.identity, new Vector3(scale, scale, 1));
            // The bank panel lies over the tab: a click inside it must not reach the cards drawn under it first.
            blocked = bankOpen && Event.current.isMouse && BankPanel.Contains(Event.current.mousePosition);

            ShopSkin.Panel(Board);
            DrawHeader(wallet);
            DrawCorners(wallet);
            if (tab == Tab.Weapons) DrawWeapons(wallet);
            else if (tab == Tab.Gamble) DrawGamble(wallet);
            else ShopSkin.Label(Content, "Silahlar veya Şeytanın Gözü'nü aç.", smallCenter);
            blocked = false;
            if (bankOpen) DrawBank(wallet);

            GUI.matrix = saved;
            if (afterPass != null)
            {
                var send = afterPass;
                afterPass = null;
                send();
            }
        }

        static void Styles()
        {
            if (heading != null) return;
            heading = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            body = new GUIStyle(GUI.skin.label) { fontSize = 17, richText = true, alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white } };
            small = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, wordWrap = true, normal = { textColor = Color.white } };
            smallCenter = new GUIStyle(small) { fontSize = 14, alignment = TextAnchor.MiddleCenter };
            smallLine = new GUIStyle(small) { fontSize = 14, alignment = TextAnchor.MiddleLeft, wordWrap = false };
            corner = new GUIStyle(GUI.skin.label) { fontSize = 21, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white } };
            center = new GUIStyle(body) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
            stamp = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = true, normal = { textColor = Color.white } };
            question = new GUIStyle(stamp) { fontSize = 54 };
            tag = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, richText = true, clipping = TextClipping.Overflow };
        }

        // ---------- Frame: header and the three corner buttons ----------

        static void DrawHeader(PlayerWallet wallet)
        {
            ShopSkin.Label(new Rect(Board.x, Board.y + 12, Board.width, 40), "Orman dükkânı", heading);
            string gold = $"{wallet.Gold} altın", bank = $"Banka: {PlayerWallet.BankGold}";
            float gw = body.CalcSize(new GUIContent(gold)).x, bw = body.CalcSize(new GUIContent(bank)).x;
            float x = Board.center.x - (26 + gw + 34 + 26 + bw) / 2, y = Board.y + 52;
            ShopSkin.Icon(new Rect(x, y + 1, 22, 22), EffectKind.Gold, false);
            ShopSkin.Label(new Rect(x + 26, y, gw, 24), gold, body);
            x += 26 + gw + 34;
            ShopSkin.Icon(new Rect(x, y + 1, 22, 22), EffectKind.Bank, false);
            ShopSkin.Label(new Rect(x + 26, y, bw, 24), bank, body);
            ShopSkin.Label(new Rect(Board.center.x - 150, Board.yMax - 52, 300, 30), KeyBindings.Display("Shop") + " · Kapat", center);
        }

        static void DrawCorners(PlayerWallet wallet)
        {
            if (CornerButton(WeaponsButton, "Silahlar", EffectKind.Attack, tab == Tab.Weapons))
                tab = tab == Tab.Weapons ? Tab.None : Tab.Weapons;
            if (CornerButton(BankButton, "Banka", EffectKind.Bank, bankOpen)) bankOpen = !bankOpen;

            // Şeytanın Gözü: the first press of a wave pays and spins; later presses only show the results. Open: closes.
            bool gamble = tab == Tab.Gamble, paid = wallet.GambleRolled || rollPending;
            int price = wallet.GamblePrice;
            bool canPay = wallet.Spendable >= price;
            if (gamble) ShopSkin.Frame(new Rect(GambleButton.x - 4, GambleButton.y - 4, GambleButton.width + 8, GambleButton.height + 8), Gold, 3);
            GUI.enabled = gamble || paid || canPay;
            bool pressed = ShopSkin.ActionButton(GambleButton, gamble ? "Şeytanın Gözü\nKapat" : "Şeytanın Gözü", 21); // two lines when open: the name stays readable
            GUI.enabled = true;
            DrawPriceTag(price, paid, canPay);
            if (!pressed) return;
            if (gamble) { tab = Tab.Weapons; return; }
            tab = Tab.Gamble;
            if (paid) return;
            int wave = WaveDirector.Instance.Wave;
            rollPending = true;
            pendingSince = Time.unscaledTime;
            AfterPass(() => wallet.RollGambleRpc(wave));
            Bought();
        }

        // Gold tag slanted about -12° under the Şeytanın Gözü button: coin and price; "Ödendi" (faded) once paid, red price when short.
        static void DrawPriceTag(int price, bool paid, bool canPay)
        {
            var r = PriceTag;
            var saved = GUI.matrix;
            var pivot = new Vector3(r.center.x, r.center.y, 0);
            GUI.matrix = saved * Matrix4x4.TRS(pivot, Quaternion.Euler(0, 0, -12), Vector3.one) * Matrix4x4.TRS(-pivot, Quaternion.identity, Vector3.one);
            float a = paid ? .5f : 1f;
            ShopSkin.Fill(new Rect(r.x + 3, r.y + 4, r.width, r.height), new Color(0, 0, 0, .45f * a));
            ShopSkin.Fill(r, new Color(.93f, .74f, .30f, a));
            ShopSkin.Fill(new Rect(r.x, r.y, r.width, r.height * .4f), new Color(1f, .9f, .55f, .35f * a));
            ShopSkin.Frame(r, new Color(.42f, .27f, .06f, a), 2);
            ShopSkin.Fill(new Rect(r.x + 10, r.center.y - 3, 6, 6), new Color(.35f, .22f, .05f, a)); // the tag's string hole
            string text = paid ? "Ödendi" : canPay ? price.ToString() : $"<color=#B3151B>{price}</color>";
            var color = new Color(.22f, .12f, .02f, a);
            tag.normal.textColor = color;
            float iw = paid ? 0 : 28, tw = tag.CalcSize(new GUIContent(text)).x, x = r.x + 20 + (r.width - 20 - (iw + tw)) / 2;
            if (!paid) ShopSkin.Icon(new Rect(x, r.center.y - 12, 24, 24), EffectKind.Gold, false);
            GUI.Label(new Rect(x + iw, r.y, tw + 4, r.height), text, tag);
            GUI.matrix = saved;
        }

        static bool CornerButton(Rect r, string text, EffectKind icon, bool on)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            ShopSkin.Fill(r, on ? new Color(.30f, .19f, .07f, .94f) : hover ? new Color(.17f, .11f, .06f, .92f) : new Color(.08f, .055f, .035f, .88f));
            ShopSkin.Frame(r, on ? Gold : new Color(.56f, .42f, .24f, .85f), on ? 3 : 2);
            ShopSkin.Icon(new Rect(r.x + 10, r.y + (r.height - 42) / 2, 42, 42), icon, false);
            ShopSkin.Label(new Rect(r.x + 60, r.y, r.width - 64, r.height), text, corner);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        // ---------- Silahlar: the class's 3 weapon cards, their upgrades, the turret ----------

        const float WeaponCardW = 300, WeaponGap = 20, WeaponTopH = 150, WeaponCardH = 282;

        static void DrawWeapons(PlayerWallet wallet)
        {
            var combat = wallet.GetComponent<KnightCombat>();
            if (combat == null) return;
            float rowW = WeaponShop.Slots * WeaponCardW + (WeaponShop.Slots - 1) * WeaponGap;
            float x0 = Content.x + (Content.width - rowW) / 2;
            for (int slot = 0; slot < WeaponShop.Slots; slot++)
            {
                var rect = new Rect(x0 + slot * (WeaponCardW + WeaponGap), Content.y, WeaponCardW, WeaponCardH);
                if (WeaponCard(wallet, combat, WeaponShop.At(combat.Character, slot), rect)) return;
            }
            DrawTurret(wallet, new Rect(x0, Content.y + WeaponCardH + 16, rowW, 104));
        }

        // True when a press queued an RPC (the pass draws nothing more).
        static bool WeaponCard(PlayerWallet wallet, KnightCombat combat, WeaponKind kind, Rect r)
        {
            ShopSkin.Card(r, ShopSkin.Paper(2));
            if (kind == WeaponKind.None)
            {
                ShopSkin.Fill(new Rect(r.x + 14, r.y + 11, r.width - 28, r.height - 18), new Color(0, 0, 0, .45f));
                ShopSkin.Label(r, "Yakında", stamp);
                return false;
            }
            var top = new Rect(r.x, r.y, r.width, WeaponTopH);
            bool owned = combat.Owns(kind), equipped = combat.HasWeapon && combat.Weapon == kind;
            int price = combat.WeaponPrice(kind);
            bool clickable = !equipped && !combat.IsDown && (owned || wallet.Spendable >= price);
            if (equipped) ShopSkin.Frame(new Rect(r.x + 8, r.y + 6, r.width - 16, r.height - 12), Gold, 4);
            else if (clickable && top.Contains(Event.current.mousePosition)) ShopSkin.Frame(new Rect(r.x + 10, r.y + 8, r.width - 20, WeaponTopH - 8), new Color(1, 1, 1, .55f), 2);

            var icon = Weapons.ClassOf(kind) == CharacterClass.Mage ? EffectKind.Ability : EffectKind.Attack;
            ShopSkin.Icon(new Rect(r.x + 28, r.y + 24, 42, 42), icon, false);
            ShopSkin.Label(new Rect(r.x + 80, r.y + 20, r.width - 104, 28), Weapons.Name(kind), ShopSkin.CardTitle);
            ShopSkin.Label(new Rect(r.x + 80, r.y + 46, r.width - 104, 22), owned ? $"Sv.{combat.WeaponLevel(kind)}" : "Yeni silah", smallLine);
            string status = equipped ? $"<b><color={ShopSkin.KeyHex}>Kuşanıldı</color></b>"
                : owned ? $"<b><color={ShopSkin.PlusHex}>Mevcut</color></b>\nKuşanmak için tıkla"
                : PriceText(wallet, price) + "\nSatın almak için tıkla";
            ShopSkin.Label(new Rect(r.x + 22, r.y + 78, r.width - 44, 56), status, smallCenter);
            if (!blocked && clickable && GUI.Button(top, GUIContent.none, GUIStyle.none))
            {
                AfterPass(() => combat.ShopWeaponRpc(kind));
                if (!owned) Bought();
                return true;
            }

            // Upgrade section of an owned weapon: level pips, next level's effect and price.
            var up = new Rect(r.x + 24, r.y + WeaponTopH, r.width - 48, r.height - WeaponTopH - 16);
            ShopSkin.Fill(new Rect(up.x, up.y - 2, up.width, 1), new Color(1, 1, 1, .25f));
            if (!owned)
            {
                ShopSkin.Label(up, $"Satın alınca Sv.{WeaponShop.MaxLevel}'e kadar geliştirilebilir.", smallCenter);
                return false;
            }
            int level = combat.WeaponLevel(kind);
            for (int i = 0; i < WeaponShop.MaxLevel; i++)
                ShopSkin.Fill(new Rect(up.x + i * 24, up.y + 12, 19, 10), i < level ? Gold : new Color(1, 1, 1, .2f));
            ShopSkin.Label(new Rect(up.x + 128, up.y + 4, up.width - 128, 26), $"Sv.{level}/{WeaponShop.MaxLevel}", body);
            int upPrice = combat.UpgradePrice(kind);
            if (upPrice < 0)
            {
                ShopSkin.Label(new Rect(up.x, up.y + 34, up.width, 60), $"<color={ShopSkin.KeyHex}>Azami seviye</color>", smallCenter);
                return false;
            }
            ShopSkin.Label(new Rect(up.x, up.y + 32, up.width, 40), ShopSkin.DescriptionRich($"Sv.{level + 1}: {combat.UpgradeEffect(kind)}"), small);
            GUI.enabled = !blocked && wallet.Spendable >= upPrice && !combat.IsDown;
            bool pressed = ShopSkin.ActionButton(new Rect(up.x - 6, up.yMax - 42, up.width + 12, 42), BuyLabel(wallet, "Geliştir", upPrice), 14);
            GUI.enabled = true;
            if (!pressed) return false;
            AfterPass(() => combat.UpgradeWeaponRpc(kind));
            Bought();
            return true;
        }

        static string PriceText(PlayerWallet wallet, int price)
        {
            if (wallet.Gold >= price) return $"<b>{price} altın</b>";
            int fromBank = price - wallet.Gold;
            if (PlayerWallet.BankGold >= fromBank) return $"<b>{price} altın</b> (bankadan {fromBank})";
            return $"<b>{price} altın</b> · <color={ShopSkin.MinusHex}>{fromBank - PlayerWallet.BankGold} eksik</color>";
        }

        // Fixed product, unlimited purchases: buying opens the placement preview (Turrets.TurretPlacer).
        static void DrawTurret(PlayerWallet wallet, Rect r)
        {
            var placer = TurretPlacer.Local;
            if (placer == null || placer.Prefab == null) return;
            int mine = 0;
            foreach (var t in Turret.All) if (t != null && t.IsSpawned && t.Buyer == wallet.OwnerClientId) mine++;
            ShopSkin.Card(r, ShopSkin.Paper(2));
            ShopSkin.Icon(new Rect(r.x + 30, r.y + (r.height - 42) / 2, 42, 42), EffectKind.Attack, false);
            ShopSkin.Label(new Rect(r.x + 84, r.y + 18, 500, 28), $"Taret   ×{mine}", ShopSkin.CardTitle);
            ShopSkin.Label(new Rect(r.x + 84, r.y + 48, 540, 40), ShopSkin.DescriptionRich("Sınıftan bağımsız. Menzildeki en yakın düşmana ateş eder. Kırılırsa [F] ile tamir, [R] ile taşı."), small);
            int price = placer.Price;
            GUI.enabled = !blocked && wallet.Spendable >= price && !placer.Busy;
            bool pressed = ShopSkin.ActionButton(new Rect(r.xMax - 300, r.y + (r.height - 46) / 2, 270, 46), BuyLabel(wallet, "Al", price));
            GUI.enabled = true;
            if (!pressed) return;
            AfterPass(placer.BuyRpc);
            Bought();
        }

        // ---------- Şeytanın Gözü: 3 reels, each with its card on the left and its reroll under it ----------

        const float SlotW = 310, SlotGap = 20, CardW = 222, ReelW = 78, SlotH = 300, CellH = 72, ReelIcon = 46;
        static readonly EffectKind[] ReelKinds =
            { EffectKind.Attack, EffectKind.Defense, EffectKind.Health, EffectKind.Ability, EffectKind.Gold, EffectKind.Mana, EffectKind.Regen, EffectKind.Xp };

        // Reel animation (this peer only): a reel scrolls the category icons downwards and slows to a stop on its card's
        // icon. Results come from the host; the reels start once they arrive and stop left to right (about 2 s in all).
        static readonly int[] shownCard = { -1, -1, -1 };
        static readonly float[] reelStart = new float[3], reelTime = new float[3];
        static readonly bool[] reelStopped = { true, true, true };
        static bool rollPending;
        static float pendingSince;

        static void DrawGamble(PlayerWallet wallet)
        {
            int wave = WaveDirector.Instance.Wave, version = wallet.GambleVersion;
            float now = Time.unscaledTime;
            bool rolled = wallet.GambleRolled;
            if (!rolled)
            {
                // Not paid this wave (the Şeytanın Gözü button pays), or the host refused the payment: back to Silahlar.
                if (!rollPending || now - pendingSince > 3f) { rollPending = false; tab = Tab.Weapons; return; }
            }
            else if (rollPending)
            {
                rollPending = false;
                for (int i = 0; i < PlayerWallet.GambleSlots; i++) StartReel(i, wallet.GambleCard(i), now, 1.0f + .45f * i);
                AudioManager.Play2D(SoundId.SlotSpin);
            }
            else
                for (int i = 0; i < PlayerWallet.GambleSlots; i++)
                {
                    int card = wallet.GambleCard(i);
                    if (card == shownCard[i]) continue;
                    if (shownCard[i] < 0) { shownCard[i] = card; reelStopped[i] = true; reelTime[i] = 0; } // seen for the first time: no spin
                    else StartReel(i, card, now, 1.1f); // rerolled
                }

            ShopSkin.Label(new Rect(Content.x, Content.y - 4, Content.width, 30),
                ShopSkin.DescriptionRich("İstediğin slotun kartına tıklayıp al (en çok 3). Her slotun bu dalga 1 bedava yenileme hakkı var; alınmayanlar dalga başında silinir."), smallCenter);
            float x0 = Content.x + (Content.width - (3 * SlotW + 2 * SlotGap)) / 2, y = Content.y + 40;
            for (int i = 0; i < PlayerWallet.GambleSlots; i++)
            {
                float x = x0 + i * (SlotW + SlotGap);
                bool spinning = !rolled || !reelStopped[i];
                float t = now - reelStart[i];
                if (rolled && !reelStopped[i] && t >= reelTime[i])
                {
                    reelStopped[i] = true;
                    spinning = false;
                    AudioManager.Play2D(SoundId.SlotStop);
                }
                DrawReel(new Rect(x + CardW + 10, y, ReelW, SlotH), i, rolled ? wallet.GambleCard(i) : -1, spinning, t, now);
                if (GambleSlot(wallet, i, new Rect(x, y, CardW, SlotH), new Rect(x, y + SlotH + 10, SlotW, 40), wave, version, rolled && !spinning)) return;
            }
        }

        static void StartReel(int slot, int card, float now, float seconds)
        {
            shownCard[slot] = card;
            reelStart[slot] = now;
            reelTime[slot] = seconds;
            reelStopped[slot] = false;
        }

        static EffectKind Filler(int n, int slot) => ReelKinds[((n * 3 + slot * 2 + 1) % ReelKinds.Length + ReelKinds.Length) % ReelKinds.Length];

        // Dark red frame, the icon strip, the green result window in the middle.
        static void DrawReel(Rect r, int slot, int card, bool spinning, float t, float now)
        {
            ShopSkin.Fill(r, ReelRed);
            ShopSkin.Frame(r, new Color(.18f, .01f, .02f), 3);
            var inner = new Rect(r.x + 7, r.y + 7, r.width - 14, r.height - 14);
            ShopSkin.Fill(inner, ReelDark);
            var target = card >= 0 && card < AugmentCatalog.Cards.Length ? ShopSkin.CategoryOf(AugmentCatalog.Cards[card]) : EffectKind.None;
            // Position in cells: waiting → constant speed; stopping → linear slow-down that ends exactly on cell `end`.
            const float speed = 14f;
            float p, duration = reelTime[slot];
            int end = int.MinValue;
            if (card < 0) p = now * speed;
            else if (!spinning || duration <= 0) { end = 0; p = 0; }
            else
            {
                end = Mathf.Max(4, Mathf.RoundToInt(speed * duration / 2));
                float v = 2f * end / duration, k = Mathf.Min(t, duration);
                p = v * (k - k * k / (2f * duration));
            }
            if (Event.current.type == EventType.Repaint)
            {
                GUI.BeginGroup(inner);
                float cy = inner.height / 2;
                int baseN = Mathf.FloorToInt(p);
                for (int j = -3; j <= 3; j++)
                {
                    int n = baseN + j;
                    float yc = cy + (p - n) * CellH;
                    var kind = n == end ? target : Filler(n, slot);
                    ShopSkin.Icon(new Rect((inner.width - ReelIcon) / 2, yc - ReelIcon / 2, ReelIcon, ReelIcon), kind, false);
                }
                GUI.EndGroup();
            }
            ShopSkin.Frame(new Rect(r.x + 2, r.center.y - CellH / 2, r.width - 4, CellH), WindowGreen, 3);
        }

        // Parchment card of a slot and its reroll button. True when a press queued an RPC.
        static bool GambleSlot(PlayerWallet wallet, int slot, Rect card, Rect rerollRect, int wave, int version, bool ready)
        {
            int id = wallet.GambleCard(slot);
            ready &= id >= 0 && id < AugmentCatalog.Cards.Length;
            bool taken = ready && wallet.GambleTaken(slot);
            bool hover = ready && !taken && card.Contains(Event.current.mousePosition);
            ShopSkin.Parchment(card, taken ? new Color(.55f, .55f, .55f) : hover ? Color.white : new Color(.9f, .9f, .9f));
            var b = ShopSkin.ParchmentBorders();
            var inner = new Rect(card.x + b.x, card.y + b.z, card.width - b.x - b.y, card.height - b.z - b.w);
            ShopSkin.Fill(inner, ShopSkin.TextBacking);
            if (hover) ShopSkin.Frame(inner, Gold, 2);
            if (!ready)
            {
                ShopSkin.Label(inner, "?", question);
                RerollButton(rerollRect, "Yenile", false);
                return false;
            }
            var c = AugmentCatalog.Cards[id];
            ShopSkin.Label(new Rect(inner.x + 8, inner.y + 6, inner.width - 14, 26), c.Name, ShopSkin.CardTitle);
            float y = inner.y + 38;
            y += ShopSkin.EffectColumn(new Rect(inner.x + 8, y, inner.width - 14, inner.yMax - y), ShopSkin.AugmentEffects(c), 15);
            string note = (c.Classes != AugClass.Any ? "Sınıfına özel" : "") + (c.Single ? (c.Classes != AugClass.Any ? " · " : "") + "Tek kopya" : "");
            if (note.Length > 0) ShopSkin.Label(new Rect(inner.x + 8, y, inner.width - 14, 20), $"<color=#BFB7A6>{note}</color>", small);
            ShopSkin.Label(new Rect(inner.x, inner.yMax - 30, inner.width, 26),
                taken ? $"<color={ShopSkin.PlusHex}>✔ Alındı</color>" : $"<color={ShopSkin.KeyHex}>Almak için tıkla</color>", smallCenter);
            if (!taken && !blocked && GUI.Button(card, GUIContent.none, GUIStyle.none))
            {
                AfterPass(() => wallet.TakeGambleRpc(slot, wave, version));
                AudioManager.Play2D(SoundId.SlotTake);
                return true;
            }

            bool used = wallet.GambleRerolled(slot);
            string label = taken ? "Alındı" : used ? "Yenileme kullanıldı" : "Yenile (1 hak)";
            if (!RerollButton(rerollRect, label, !blocked && !taken && !used)) return false;
            AfterPass(() => wallet.RerollGambleRpc(slot, wave, version));
            AudioManager.Play2D(SoundId.SlotReroll);
            return true;
        }

        // reroll.png icon and text on a dark plate.
        static bool RerollButton(Rect r, string text, bool enabled)
        {
            bool hover = enabled && r.Contains(Event.current.mousePosition);
            ShopSkin.Fill(r, !enabled ? new Color(.06f, .05f, .04f, .7f) : hover ? new Color(.22f, .15f, .08f, .95f) : new Color(.10f, .07f, .045f, .92f));
            ShopSkin.Frame(r, enabled ? new Color(.62f, .47f, .26f) : new Color(.3f, .26f, .2f), 2);
            var icon = ShopArt.Get != null ? ShopArt.Get.reroll : null;
            float tw = smallLine.CalcSize(new GUIContent(text)).x, iw = icon != null ? 30 : 0;
            float x = r.center.x - (iw + tw) / 2;
            if (icon != null && Event.current.type == EventType.Repaint)
            {
                var old = GUI.color;
                GUI.color = enabled ? Color.white : new Color(1, 1, 1, .4f);
                GUI.DrawTexture(new Rect(x, r.y + 5, 26, r.height - 10), icon, ScaleMode.ScaleToFit);
                GUI.color = old;
            }
            ShopSkin.Label(new Rect(x + iw, r.y, tw + 4, r.height), enabled ? text : $"<color=#9A9184>{text}</color>", smallLine);
            var saved = GUI.enabled;
            GUI.enabled = enabled;
            bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
            GUI.enabled = saved;
            return clicked;
        }

        // ---------- Banka: panel over the board (deposit / withdraw, PlayerWallet.Bank) ----------

        static readonly int[] Steps = { 50, 100, 500 };

        static void DrawBank(PlayerWallet wallet)
        {
            var r = BankPanel;
            ShopSkin.Fill(new Rect(r.x - 8, r.y - 6, r.width + 16, r.height + 12), new Color(0, 0, 0, .35f));
            const float scale = .2f;
            ShopSkin.Parchment(r, Color.white, scale);
            var b = ShopSkin.ParchmentBorders(scale);
            var inner = new Rect(r.x + b.x, r.y + b.z, r.width - b.x - b.y, r.height - b.z - b.w);
            ShopSkin.Fill(inner, ShopSkin.TextBacking);
            float x = inner.x + 14, y = inner.y + 10, w = inner.width - 28;
            ShopSkin.Icon(new Rect(x, y, 36, 36), EffectKind.Bank, false);
            ShopSkin.Label(new Rect(x + 44, y, w - 44, 36), $"<b>Bankadaki toplam altın: {PlayerWallet.BankGold}</b>", body);
            y += 42;
            ShopSkin.Label(new Rect(x, y, w, 24), $"Kendi altının: {wallet.Gold}", body);
            y += 26;
            ShopSkin.Label(new Rect(x, y, w, 40), "Ortak banka: herkes yatırabilir ve çekebilir, yalnız dalga arasında. Eksik kalan alımlarda fark önce bankadan çekilir.", small);
            y += 50;
            bool open = PlayerWallet.BankOpen;
            if (BankRow(new Rect(x, y, w, 38), "Yatır", open, wallet.Gold, wallet.DepositRpc)) return;
            if (BankRow(new Rect(x, y + 46, w, 38), "Çek", open, PlayerWallet.BankGold, wallet.WithdrawRpc)) return;
            if (!open) ShopSkin.Label(new Rect(x, y + 90, w, 24), "Dalga sürerken banka kapalı.", small);
            GUI.Button(r, GUIContent.none, GUIStyle.none); // the rest of the panel swallows its clicks
        }

        static bool BankRow(Rect r, string verb, bool open, int available, System.Action<int> move)
        {
            ShopSkin.Label(new Rect(r.x, r.y, 60, r.height), verb, body);
            float bw = (r.width - 66 - 3 * 6) / 4, x = r.x + 66;
            bool pressed = false;
            foreach (int step in Steps)
            {
                GUI.enabled = open && available >= step;
                if (GUI.Button(new Rect(x, r.y, bw, r.height), $"+{step}")) { int amount = step; AfterPass(() => move(amount)); pressed = true; }
                x += bw + 6;
            }
            GUI.enabled = open && available > 0;
            if (GUI.Button(new Rect(x, r.y, bw, r.height), $"Tümü ({available})")) { AfterPass(() => move(PlayerWallet.BankAll)); pressed = true; }
            GUI.enabled = true;
            return pressed;
        }

        // ---------- Shared ----------

        // Shop purchase sound on this peer (the button is only enabled when affordable).
        static void Bought() => AudioManager.Play2D(SoundId.ShopBuy);

        // Buy button text: personal gold covers it / the bank covers the rest / still short.
        static string BuyLabel(PlayerWallet wallet, string verb, int price)
        {
            if (wallet.Gold >= price) return $"{verb} · {price} altın";
            int fromBank = price - wallet.Gold;
            if (PlayerWallet.BankGold >= fromBank) return $"{verb} · {price} (bankadan {fromBank})";
            return $"{verb} · {price} altın · {fromBank - PlayerWallet.BankGold} eksik";
        }
    }
}
