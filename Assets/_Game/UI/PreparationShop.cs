using UnityEngine;
using SoulForest.Audio;
using SoulForest.Combat;
using SoulForest.Economy;
using SoulForest.Enemies;
using SoulForest.Turrets;

namespace SoulForest.UI
{
    internal static class PreparationShop
    {
        static readonly Color Gold = new(1f, .82f, .4f);
        static readonly Color Ink = new(.12f, .068f, .04f, .95f);
        static readonly int[] previous = { -1, -1, -1 };
        static readonly int[] shown = { -1, -1, -1 };
        static readonly float[] changed = new float[3];
        static readonly Texture2D[] icons = new Texture2D[System.Enum.GetValues(typeof(WeaponKind)).Length];
        static GUIStyle body, centered, heading, footerAmount, pointNotice, plusStyle;
        static Texture2D ring;
        static System.Action afterPass;

        static void AfterPass(System.Action send) => afterPass ??= send;

        public static void Close() => System.Array.Fill(shown, -1);

        static void Styles()
        {
            if (body != null && ring) return;
            body = new GUIStyle(GUI.skin.label) { font = GameFont.Font ?? GUI.skin.font, fontSize = 17, richText = true, alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white } };
            centered = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            pointNotice = new GUIStyle(centered) { fontSize = 19, padding = new RectOffset(), normal = { textColor = Gold } };
            plusStyle = new GUIStyle(centered) { fontSize = 26, padding = new RectOffset() };
            heading = new GUIStyle(centered) { fontSize = 24 };
            footerAmount = new GUIStyle(heading) { fontSize = 22 };
            ring = new Texture2D(64,64,TextureFormat.RGBA32,false) { hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f));
                    ring.SetPixel(x,y,d > 31 ? Color.clear : d > 28 ? Gold : Ink);
                }
            ring.Apply();
        }

        public static void Draw(ref bool shopOpen)
        {
            var wallet = PlayerWallet.Local;
            if (!wallet) return;
            Styles();
            var saved = GUI.matrix;
            var screenPointer = Event.current.mousePosition;
            float scale = Mathf.Min(Screen.width / 1440f, Screen.height / 810f);
            float width = Screen.width / scale;
            GUI.matrix = Matrix4x4.TRS(new Vector3(0, (Screen.height - 810 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
            var inventory = new Rect(width - 360, 85, 364, 640);
            var board = new Rect((inventory.x - 788 + 268) / 2, 151, 788, 505);
            var evt = Event.current;
            if (shopOpen && evt.type == EventType.MouseDown && evt.button == 0 &&
                SessionOverlayUI.Instance?.GearContains(screenPointer) != true &&
                !StatPanel.Bounds.Contains(evt.mousePosition) && !inventory.Contains(evt.mousePosition) &&
                !(wallet.GambleRolled && board.Contains(evt.mousePosition)))
            {
                shopOpen = false;
                Close();
                evt.Use();
            }

            var progression = PlayerProgression.Local;
            int points = progression ? progression.SkillPoints : 0;
            var shopButton = shopOpen ? new Rect(18, 640, 202, 34) : new Rect(0, 420, 106, 42);
            if (shopOpen) StatPanel.Draw();
            else if (points > 0 && evt.type == EventType.Repaint)
            {
                const float size = 40f;
                var notice = new Rect(shopButton.center.x - size / 2, shopButton.yMax + 5, size, size);
                GUI.DrawTexture(notice, ring);
                pointNotice.fontSize = points < 100 ? 19 : points < 1000 ? 15 : 12;
                ShopSkin.Label(notice, points.ToString(), pointNotice);
            }
            if (Button(shopButton, (shopOpen ? L10n.T("Kapat · ") : L10n.T("Mağaza · ")) + KeyBindings.Display("Shop"), true))
            {
                shopOpen = !shopOpen;
                Close();
            }
            if (shopOpen)
            {
                DrawInventory(wallet, inventory);
                if (wallet.GambleRolled) DrawDeals(wallet, board);
                else Close();
            }
            GUI.matrix = saved;
            var send = afterPass;
            afterPass = null;
            send?.Invoke();
        }

        static bool Button(Rect rect, string label, bool enabled)
        {
            ShopSkin.SmallButtonFace(rect, enabled);
            ShopSkin.Label(rect, enabled ? label : $"<color=#B8B5A4>{label}</color>", centered);
            return Click(rect, enabled);
        }

        static readonly GUIContent Plus = new("+");

        internal static bool UpgradeButton(Rect rect, bool enabled, float pulse)
        {
            ShopSkin.SmallButtonFace(rect, enabled);
            if (Event.current.type == EventType.Repaint)
            {
                var savedMatrix = GUI.matrix;
                var tint = new Color(.67f, .63f, .56f);
                if (enabled)
                {
                    var light = new Color(Gold.r, Gold.g, Gold.b, .11f * pulse);
                    GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, light, 0, 6);
                    tint = Color.Lerp(Color.white, Gold, pulse);
                    GUIUtility.ScaleAroundPivot(Vector2.one * (1f + .1f * pulse), rect.center);
                }
                ShopSkin.ShadowLabel(rect, Plus, plusStyle, tint);
                GUI.matrix = savedMatrix;
            }
            return Click(rect, enabled);
        }

        static bool Click(Rect rect, bool enabled)
        {
            var saved = GUI.enabled;
            GUI.enabled = saved && enabled;
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            GUI.enabled = saved;
            return clicked;
        }

        static void DrawInventory(PlayerWallet wallet, Rect inventory)
        {
            var combat = wallet.GetComponent<KnightCombat>();
            ShopSkin.Parchment(inventory, Color.white, .22f);
            float x = inventory.x + 56;
            ShopSkin.Icon(new Rect(x, 122, 37, 37), EffectKind.Gold, false);
            ShopSkin.Label(new Rect(x + 42, 122, 100, 37), wallet.Gold.ToString(), heading);
            int spendable = wallet.Spendable;
            string Price(int cost) => spendable >= cost ? cost.ToString() : $"<color=#FF6059>{cost}</color>";
            for (int i = 0; i < WeaponShop.Slots; i++)
            {
                var kind = WeaponShop.At(combat.Character, i);
                if (kind == WeaponKind.None) continue;
                float y = 175 + i * 108;
                var portrait = new Rect(x, y, 82, 82);
                if (!icons[(int)kind]) icons[(int)kind] = Resources.Load<Texture2D>("WeaponIcons/" + Weapons.Name(kind));
                ShopSkin.Fill(portrait, new Color32(23, 17, 13, 255));
                if (icons[(int)kind]) GUI.DrawTexture(portrait, icons[(int)kind]);
                bool owned = combat.Owns(kind);
                bool equipped = combat.Weapon == kind;
                ShopSkin.Frame(portrait, equipped ? Gold : Ink, 2);
                ShopSkin.Label(new Rect(x+90,y,190,25), Weapons.Name(kind) + (owned ? L10n.F("  ·  Sv.{0}", combat.WeaponLevel(kind)) : ""), body);
                int price = combat.WeaponPrice(kind);
                string action = equipped ? L10n.T("Kuşanıldı") : owned ? L10n.T("Kuşan") : L10n.F("Satın al · {0}", Price(price));
                if (Button(new Rect(x+90,y+28,186,31), action, !equipped && !combat.IsDown && (owned || spendable >= price)))
                {
                    AfterPass(() => combat.ShopWeaponRpc(kind));
                }
                int up = combat.UpgradePrice(kind);
                if (owned && Button(new Rect(x+90,y+62,186,30), up < 0 ? L10n.T("Azami seviye") : L10n.F("Geliştir · {0}", Price(up)), up >= 0 && spendable >= up))
                {
                    AfterPass(() => combat.UpgradeWeaponRpc(kind));
                }
                ShopSkin.Fill(new Rect(x,y+99,276,1),Ink);
            }
            var placer = TurretPlacer.Local;
            if (placer && placer.Prefab && Button(new Rect(x,506,276,39), L10n.F("Taret satın al · {0}", Price(placer.Price)), !placer.Busy && spendable >= placer.Price))
            {
                AfterPass(placer.BuyRpc);
            }
            ShopSkin.Fill(new Rect(x, 573, 276, 1), Ink);
            var eye = new Rect(x - 8, 589, 106, 66);
            int gamblePrice = wallet.GamblePrice;
            ShopSkin.Label(new Rect(eye.x, 656, eye.width, 30), Price(gamblePrice), footerAmount);
            if (ShopSkin.EyeButton(eye, !wallet.GambleRolled && spendable >= gamblePrice))
            {
                int wave = WaveDirector.Instance.Wave;
                AfterPass(() => wallet.RollGambleRpc(wave));
            }

            ShopSkin.Fill(new Rect(x + 101, 586, 1, 99), Ink);
            DrawBank(wallet, x + 109);
        }

        static void DrawBank(PlayerWallet wallet, float x)
        {
            int balance = PlayerWallet.BankGold;
            ShopSkin.Icon(new Rect(x, 588, 64, 66), EffectKind.Bank, false);
            ShopSkin.Label(new Rect(x - 6, 656, 76, 30), balance.ToString(), footerAmount);
            int deposit = Mathf.Min(100, wallet.Gold);
            int withdraw = Mathf.Min(100, balance);
            if (Button(new Rect(x + 68, 591, 99, 38), L10n.F("Yatır {0}", deposit), PlayerWallet.BankOpen && deposit > 0))
                AfterPass(() => wallet.DepositRpc(deposit));
            if (Button(new Rect(x + 68, 637, 99, 38), L10n.F("Çek {0}", withdraw), PlayerWallet.BankOpen && withdraw > 0))
                AfterPass(() => wallet.WithdrawRpc(withdraw));
        }

        static void DrawDeals(PlayerWallet wallet, Rect board)
        {
            float x = board.x;
            ShopSkin.Panel(board);
            ShopSkin.Label(new Rect(x,187,788,40), L10n.T("Bir anlaşma seç"), heading);
            int wave = WaveDirector.Instance.Wave;
            int version = wallet.GambleVersion;
            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                int id = wallet.GambleCard(slot);
                if (!AugmentCatalog.IsActive(id)) continue;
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
                var deal = AugmentCatalog.Cards[falling ? previous[i] : id];
                ShopSkin.Label(new Rect(card.x+20,card.y+28,196,45),L10n.T(deal.Name),centered);
                var details = new Rect(card.x + 34, card.y + 83, 178, 184);
                GUI.DrawTexture(new Rect(details.x - 7, details.y - 5, details.width + 14, details.height + 8),
                    Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, ShopSkin.TextBacking, 0f, 6f);
                ShopSkin.EffectColumn(details, deal, 16);
                bool ready = !falling && t >= 1;
                if (ready && card.Contains(Event.current.mousePosition))
                    GUI.DrawTexture(card, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
                        Gold, Vector4.one * 3f, Vector4.one * 10f);
                if (ready && GUI.Button(card, GUIContent.none, GUIStyle.none))
                {
                    AfterPass(() => wallet.TakeGambleRpc(slot,wave,version));
                    AudioManager.Play2D(SoundId.SlotTake);
                }
                GUI.color = oldColor;
                bool used = wallet.GambleRerolled(slot);
                const float diameter = 62f;
                if (RerollButton(new Rect(card.center.x - diameter / 2, 533, diameter, diameter), ready && !used))
                {
                    AfterPass(() => wallet.RerollGambleRpc(slot,wave,version));
                    AudioManager.Play2D(SoundId.SlotReroll);
                }
            }
        }

        static bool RerollButton(Rect r, bool enabled)
        {
            var icon = ShopArt.Get != null ? ShopArt.Get.reroll : null;
            bool over = (Event.current.mousePosition - r.center).sqrMagnitude <= r.width * r.width * .25f;
            if (Event.current.type == EventType.Repaint)
            {
                var old = GUI.color;
                GUI.color = enabled ? old : old * new Color(.6f, .6f, .6f, .65f);
                var face = enabled && over ? new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4) : r;
                GUI.DrawTexture(face, icon != null ? icon : ring, ScaleMode.ScaleToFit);
                if (icon == null) ShopSkin.Label(face, "↻", heading);
                GUI.color = old;
            }
            var saved = GUI.enabled;
            GUI.enabled = saved && enabled;
            bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
            GUI.enabled = saved;
            return clicked && over;
        }
    }
}
