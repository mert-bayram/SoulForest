using UnityEngine;
using Walogamejam.Audio;
using Walogamejam.Combat;
using Walogamejam.Economy;
using Walogamejam.Enemies;
using Walogamejam.Turrets;

namespace Walogamejam.UI
{
    internal static class PreparationShop
    {
        static readonly Rect BankPanel = new(376, 235, 580, 330);
        static readonly Color Gold = new(1f, .82f, .4f);
        static readonly Color Ink = new(.12f, .068f, .04f, .95f);
        static readonly int[] previous = { -1, -1, -1 };
        static readonly int[] shown = { -1, -1, -1 };
        static readonly float[] changed = new float[3];
        static readonly Texture2D[] icons = new Texture2D[System.Enum.GetValues(typeof(WeaponKind)).Length];
        static GUIStyle body, small, smallLine, centered, heading;
        static Texture2D ring;
        static System.Action afterPass;
        static bool bankOpen;
        static float drawer;

        static void AfterPass(System.Action send) => afterPass ??= send;

        public static void Close()
        {
            bankOpen = false;
            System.Array.Fill(shown, -1);
        }

        static void Styles()
        {
            if (body != null && ring) return;
            body = new GUIStyle(GUI.skin.label) { fontSize = 17, richText = true, alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white } };
            small = new GUIStyle(body) { fontSize = 14, wordWrap = true };
            smallLine = new GUIStyle(small) { wordWrap = false };
            centered = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            heading = new GUIStyle(centered) { fontSize = 24 };
            ring = new Texture2D(64,64,TextureFormat.RGBA32,false) { hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f));
                    ring.SetPixel(x,y,d > 31 ? Color.clear : d > 28 ? Gold : Ink);
                }
            ring.Apply();
        }

        public static void Draw(ref bool shopOpen, ref bool statsOpen)
        {
            var wallet = PlayerWallet.Local;
            if (!wallet) return;
            Styles();
            var saved = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1440f, Screen.height / 810f);
            float width = Screen.width / scale;
            GUI.matrix = Matrix4x4.TRS(new Vector3(0, (Screen.height - 810 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
            if (Event.current.type == EventType.Repaint)
                drawer = Mathf.MoveTowards(drawer, statsOpen ? 1 : 0, Time.unscaledDeltaTime * 6);
            float left = Mathf.Lerp(4, 222, Mathf.SmoothStep(0, 1, drawer));
            var toggle = new Rect(left, 357, 44, 44);
            GUI.DrawTexture(toggle, ring);
            ShopSkin.Label(toggle, statsOpen ? "<" : ">", heading);
            if (GUI.Button(toggle, GUIContent.none, GUIStyle.none)) statsOpen = !statsOpen;
            if (Button(new Rect(statsOpen ? 225 : 0, 420, statsOpen ? 38 : 106, 42), (statsOpen ? "" : "Mağaza · ") + KeyBindings.Display("Shop"), true))
            {
                shopOpen = !shopOpen;
                Close();
            }
            if (drawer > 0)
            {
                var transform = GUI.matrix;
                GUI.matrix *= Matrix4x4.Translate(new Vector3(left - 222, 0, 0));
                StatPanel.DrawDrawer();
                GUI.matrix = transform;
            }
            if (shopOpen)
            {
                DrawInventory(wallet, width - 360);
                if (wallet.GambleRolled)
                {
                    bankOpen = false;
                    DrawDeals(wallet, width);
                }
                else
                {
                    System.Array.Fill(shown, -1);
                    if (bankOpen) DrawBank(wallet);
                }
            }
            GUI.matrix = saved;
            var send = afterPass;
            afterPass = null;
            send?.Invoke();
        }

        static bool Button(Rect rect, string label, bool enabled)
        {
            bool hover = enabled && rect.Contains(Event.current.mousePosition);
            ShopSkin.Fill(rect, hover ? new Color(.36f,.18f,.08f) : Ink);
            ShopSkin.Frame(rect, enabled ? Gold : new Color(.46f,.38f,.29f), 1);
            ShopSkin.Label(rect, enabled ? label : $"<color=#B9AB96>{label}</color>", centered);
            return enabled && GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        static void DrawInventory(PlayerWallet wallet, float x)
        {
            var combat = wallet.GetComponent<KnightCombat>();
            ShopSkin.Parchment(new Rect(x, 85, 364, 640), Color.white, .22f);
            x += 56;
            ShopSkin.Icon(new Rect(x, 122, 37, 37), EffectKind.Gold, false);
            ShopSkin.Label(new Rect(x + 42, 122, 100, 37), wallet.Gold.ToString(), heading);
            if (Button(new Rect(x + 144, 122, 132, 37), $"Banka · {PlayerWallet.BankGold}", !wallet.GambleRolled))
                bankOpen = !bankOpen;
            for (int i = 0; i < WeaponShop.Slots; i++)
            {
                var kind = WeaponShop.At(combat.Character, i);
                if (kind == WeaponKind.None) continue;
                float y = 175 + i * 108;
                var portrait = new Rect(x, y, 82, 82);
                if (!icons[(int)kind]) icons[(int)kind] = Resources.Load<Texture2D>("WeaponIcons/" + kind);
                if (icons[(int)kind]) GUI.DrawTexture(portrait, icons[(int)kind]);
                bool owned = combat.Owns(kind);
                bool equipped = combat.Weapon == kind;
                ShopSkin.Frame(portrait, equipped ? Gold : Ink, 2);
                ShopSkin.Label(new Rect(x+90,y,190,25), Weapons.Name(kind) + (owned ? $"  ·  Sv.{combat.WeaponLevel(kind)}" : ""), body);
                int price = combat.WeaponPrice(kind);
                string action = equipped ? "Kuşanıldı" : owned ? "Kuşan" : $"Satın al · {price}";
                if (Button(new Rect(x+90,y+28,186,31), action, !equipped && !combat.IsDown && (owned || wallet.Spendable >= price)))
                {
                    AfterPass(() => combat.ShopWeaponRpc(kind));
                    if (!owned) Bought();
                }
                int up = combat.UpgradePrice(kind);
                if (owned && Button(new Rect(x+90,y+62,186,30), up < 0 ? "Azami seviye" : $"Geliştir · {up}", up >= 0 && wallet.Spendable >= up))
                {
                    AfterPass(() => combat.UpgradeWeaponRpc(kind));
                    Bought();
                }
                ShopSkin.Fill(new Rect(x,y+99,276,1),Ink);
            }
            var placer = TurretPlacer.Local;
            if (placer && placer.Prefab && Button(new Rect(x,506,276,39), $"Taret satın al · {placer.Price}", !placer.Busy && wallet.Spendable >= placer.Price))
            {
                AfterPass(placer.BuyRpc);
                Bought();
            }
            if (wallet.Spendable > wallet.Gold)
                ShopSkin.Label(new Rect(x,549,280,36), "Eksik altın ortak bankadan alınır.", small);
            GUI.enabled = !wallet.GambleRolled && wallet.Spendable >= wallet.GamblePrice;
            if (ShopSkin.ActionButton(new Rect(x-7,590,291,78), $"Şeytanın Gözü · {wallet.GamblePrice}", 18))
            {
                int wave = WaveDirector.Instance.Wave;
                bankOpen = false;
                AfterPass(() => wallet.RollGambleRpc(wave));
            }
            GUI.enabled = true;
        }

        static void DrawDeals(PlayerWallet wallet, float width)
        {
            float x = (width - 360 - 788 + 268) / 2;
            ShopSkin.Panel(new Rect(x, 151, 788, 505));
            ShopSkin.Label(new Rect(x,187,788,40), "Bir anlaşma seç", heading);
            int wave = WaveDirector.Instance.Wave;
            int version = wallet.GambleVersion;
            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                int id = wallet.GambleCard(slot);
                if (id < 0 || id >= AugmentCatalog.Cards.Length) continue;
                if (shown[i] != id)
                {
                    previous[i] = shown[i];
                    shown[i] = id;
                    changed[i] = Time.unscaledTime;
                }
                float age = Time.unscaledTime - changed[i];
                bool falling = previous[i] >= 0 && age < .24f;
                float t = falling ? age / .24f : Mathf.Clamp01((age - (previous[i] >= 0 ? .24f : 0)) / .22f);
                float offset = falling ? 440 * t * t : -52 * (1-t) * (1-t);
                Rect card = new(x+34+i*242,231+offset,236,300);
                var oldColor = GUI.color;
                GUI.color = new Color(1,1,1,falling ? 1-t : t);
                var sheet = ShopSkin.Paper(2);
                GUI.DrawTextureWithTexCoords(card, sheet, ShopSkin.PaperUV(sheet));
                ShopSkin.Fill(new Rect(card.x+15,card.y+28,206,257), new Color(.13f,.075f,.035f,.78f));
                var deal = AugmentCatalog.Cards[falling ? previous[i] : id];
                ShopSkin.Label(new Rect(card.x+20,card.y+28,196,45),deal.Name,centered);
                ShopSkin.EffectColumn(new Rect(card.x+21,card.y+76,194,164),ShopSkin.AugmentEffects(deal),15);
                bool ready = !falling && t >= 1;
                if (ready && Button(new Rect(card.x+25,card.yMax-53,186,34),"Kabul et",true))
                {
                    AfterPass(() => wallet.TakeGambleRpc(slot,wave,version));
                    AudioManager.Play2D(SoundId.SlotTake);
                }
                GUI.color = oldColor;
                bool used = wallet.GambleRerolled(slot);
                if (RerollButton(new Rect(card.x+10,542,216,40),used ? "Hak kullanıldı" : "Ücretsiz yenile", ready && !used))
                {
                    AfterPass(() => wallet.RerollGambleRpc(slot,wave,version));
                    AudioManager.Play2D(SoundId.SlotReroll);
                }
            }
            ShopSkin.Label(new Rect(x,586,788,30),"Süre dolarsa bir anlaşma otomatik seçilir.", centered);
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

    }
}
