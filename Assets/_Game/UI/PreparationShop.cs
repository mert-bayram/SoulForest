using UnityEngine;
using Walogamejam.Economy;

namespace Walogamejam.UI
{
    internal static class PreparationShop
    {
        enum Page { Items, Weapons, Augments, Bank }
        static Page page;
        static GUIStyle title, description;
        static System.Action afterPass;

        // A host runs its own RPCs at once, so a button that sent one would change the lists (offers, augment choices)
        // this same OnGUI pass is still drawing. Buttons queue the RPC here; it is sent once the pass has finished
        // (layout groups closed), and the button's caller returns so nothing else is pressed in the same pass.
        internal static void AfterPass(System.Action send) => afterPass ??= send;
        public static void Draw()
        {
            var wallet = PlayerWallet.Local;
            if (wallet == null) return;
            var saved = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 930f, Screen.height / 640f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            var area = new Rect((Screen.width / scale - 800) / 2, (Screen.height / scale - 425) / 2, 800, 425);
            var bg = GUI.color;
            GUI.color = new Color(.07f,.13f,.14f,.97f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = bg;
            GUILayout.BeginArea(new Rect(area.x+20,area.y+16,760,393));
            title ??= new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            description ??= new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            GUILayout.Label($"Orman dükkânı     ·     {wallet.Gold} altın · Banka: {PlayerWallet.BankGold}", title);
            if (wallet.Choosing) page = Page.Augments;
            else
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Toggle(page == Page.Items, "Eşyalar", GUI.skin.button)) page = Page.Items;
                if (GUILayout.Toggle(page == Page.Weapons, "Silahlar", GUI.skin.button)) page = Page.Weapons;
                if (GUILayout.Toggle(page == Page.Augments, "Eklentiler", GUI.skin.button)) page = Page.Augments;
                if (GUILayout.Toggle(page == Page.Bank, "Banka", GUI.skin.button)) page = Page.Bank;
                GUILayout.EndHorizontal();
            }
            if (page == Page.Augments) AugmentShop.Draw(wallet, title, description);
            else if (page == Page.Weapons) DrawWeapons(wallet);
            else if (page == Page.Bank) DrawBank(wallet);
            else for (int i=0; i<wallet.OfferCount; i++)
            {
                var o=wallet.Offer(i);
                GUILayout.BeginHorizontal(GUILayout.Height(55));
                if (o.Item < 0) GUILayout.Label("Satıldı", description);
                else
                {
                    GUILayout.BeginVertical(GUILayout.Width(316));
                    GUILayout.Label(PlayerWallet.ItemNames[o.Item] + $"   ×{wallet.Stacks(o.Item)}", description);
                    GUILayout.Label(PlayerWallet.Effects[o.Item], description);
                    GUILayout.EndVertical();
                    int price=PlayerWallet.Price(o.Item);
                    GUI.enabled=wallet.Spendable>=price;
                    if (GUILayout.Button(BuyLabel(wallet, "Al", price), GUILayout.Height(38), GUILayout.Width(190))) { int slot=i; var rev=o.Revision; AfterPass(() => wallet.ChangeOfferRpc(slot,rev,OfferAction.Buy)); Bought(); GUI.enabled=true; GUILayout.EndHorizontal(); break; }
                    GUI.enabled=true;
                    if (GUILayout.Button(o.Locked?"Kilidi aç":"Kilitle",GUILayout.Height(38))) { int slot=i; var rev=o.Revision; AfterPass(() => wallet.ChangeOfferRpc(slot,rev,OfferAction.Lock)); GUI.enabled=true; GUILayout.EndHorizontal(); break; }
                    GUI.enabled=!o.Locked && (!o.Rerolled || wallet.Gold>=wallet.RollPrice);
                    if (GUILayout.Button(o.Rerolled?$"Yenile · {wallet.RollPrice}":"Ücretsiz yenile",GUILayout.Height(38))) { int slot=i; var rev=o.Revision; AfterPass(() => wallet.ChangeOfferRpc(slot,rev,OfferAction.Reroll)); GUI.enabled=true; GUILayout.EndHorizontal(); break; }
                    GUI.enabled=true;
                }
                GUILayout.EndHorizontal();
            }
            if (page == Page.Items && !wallet.Choosing) DrawTurret(wallet);
            if (!wallet.Choosing) GUILayout.Label(KeyBindings.Display("Shop")+" · Kapat",description);
            GUILayout.EndArea();
            GUI.matrix=saved;
            if (afterPass != null)
            {
                var send = afterPass;
                afterPass = null;
                send();
            }
        }

        static void DrawWeapons(PlayerWallet wallet)
        {
            var combat = wallet.GetComponent<Walogamejam.Combat.KnightCombat>();
            if (combat == null) return;
            GUILayout.Space(8);
            string heldName = combat.HasWeapon
                ? (combat.HoldingKatana ? $"Katana (Sv. {combat.KatanaLevel}/{Walogamejam.Combat.KnightCombat.MaxKatanaLevel})" : Walogamejam.Combat.Weapons.Name(combat.Weapon))
                : "Silah yok";
            GUILayout.Label($"Eldeki silah: {heldName}", description);
            GUILayout.Space(6);

            if (combat.Character != Walogamejam.Network.CharacterClass.Knight)
            {
                GUILayout.Label("Bu sınıf için dükkân silahları yakında eklenecek.", description);
                return;
            }

            bool holding = combat.HoldingKatana;
            int lvl = combat.KatanaLevel;
            int maxLvl = Walogamejam.Combat.KnightCombat.MaxKatanaLevel;

            GUILayout.BeginHorizontal(GUILayout.Height(95));
            GUILayout.BeginVertical(GUILayout.Width(470));
            if (!holding)
            {
                string heading = lvl > 0 ? $"Katana · Seviye {lvl}/{maxLvl}" : "Katana (Knight silahı)";
                GUILayout.Label(heading, title);
                GUILayout.Label("E: sağa yatık şarjlı darbe + geniş kesik dalgası. Alınınca doğrudan ele geçer, önceki silah yere düşer.", description);
            }
            else
            {
                GUILayout.Label($"Katana · Seviye {lvl}/{maxLvl}", title);
                int curDmg = (lvl - 1) * 20, curWave = (lvl - 1) * 25;
                float curRange = combat.KatanaWaveRange, curWidth = combat.KatanaWaveHalfWidth * 2f;
                string cur = $"Mevcut: +%{curDmg} yakın hasar, +%{curWave} dalga hasarı · {curRange:0.0} m menzil, {curWidth:0.0} m genişlik";
                string next = lvl < maxLvl ? "\nSonraki seviye: +%20 yakın, +%25 dalga hasarı, +0.8 m menzil, +0.5 m genişlik" : "\nAzami seviyeye ulaşıldı.";
                GUILayout.Label(cur + next, description);
            }
            GUILayout.EndVertical();

            GUILayout.BeginVertical();
            GUILayout.Space(12);
            if (!holding)
            {
                int price = Walogamejam.Combat.KnightCombat.KatanaBuyPrice;
                GUI.enabled = wallet.Spendable >= price && !combat.IsDown;
                if (GUILayout.Button(BuyLabel(wallet, "Al", price), GUILayout.Height(46), GUILayout.Width(240)))
                    { AfterPass(combat.BuyOrUpgradeKatanaRpc); Bought(); }
                GUI.enabled = true;
            }
            else
            {
                int price = combat.NextKatanaUpgradePrice;
                if (price < 0)
                {
                    GUI.enabled = false;
                    GUILayout.Button($"Azami seviye ({maxLvl}/{maxLvl})", GUILayout.Height(46), GUILayout.Width(240));
                    GUI.enabled = true;
                }
                else
                {
                    GUI.enabled = wallet.Spendable >= price && !combat.IsDown;
                    if (GUILayout.Button(BuyLabel(wallet, $"Geliştir (Sv.{lvl + 1})", price), GUILayout.Height(46), GUILayout.Width(240)))
                        { AfterPass(combat.BuyOrUpgradeKatanaRpc); Bought(); }
                    GUI.enabled = true;
                }
            }
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
        }

        // Fixed product, unlimited purchases: buying opens the placement preview (Turrets.TurretPlacer).
        static void DrawTurret(PlayerWallet wallet)
        {
            var placer = Walogamejam.Turrets.TurretPlacer.Local;
            if (placer == null || placer.Prefab == null) return;
            int mine = 0;
            foreach (var t in Walogamejam.Turrets.Turret.All) if (t != null && t.IsSpawned && t.Buyer == wallet.OwnerClientId) mine++;
            GUILayout.BeginHorizontal(GUILayout.Height(55));
            GUILayout.BeginVertical(GUILayout.Width(316));
            GUILayout.Label($"Taret (sabit ürün)   ×{mine}", description);
            GUILayout.Label("Menzildeki en yakın düşmana ateş eder. Kırılırsa F ile tamir, R ile taşı.", description);
            GUILayout.EndVertical();
            int price = placer.Price;
            GUI.enabled = wallet.Spendable >= price && !placer.Busy;
            if (GUILayout.Button(BuyLabel(wallet, "Al", price), GUILayout.Height(38), GUILayout.Width(190))) { AfterPass(placer.BuyRpc); Bought(); }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        // Buy button text: personal gold covers it / the bank covers the rest / still short.
        // Shop purchase sound on this peer (the button is only enabled when affordable).
        internal static void Bought() => Walogamejam.Audio.AudioManager.Play2D(Walogamejam.Audio.SoundId.ShopBuy);

        internal static string BuyLabel(PlayerWallet wallet, string verb, int price)
        {
            if (wallet.Gold >= price) return $"{verb} · {price} altın";
            string name = verb == "Al" ? "" : verb + " · "; // augment tier name stays visible
            int fromBank = price - wallet.Gold;
            if (PlayerWallet.BankGold >= fromBank) return $"{name}Banka ile al · {price} (bankadan {fromBank})";
            return $"{name}{price} altın · {fromBank - PlayerWallet.BankGold} eksik";
        }

        static readonly int[] Steps = { 50, 100, 500 };

        static void DrawBank(PlayerWallet wallet)
        {
            GUILayout.Space(8);
            GUILayout.Label($"Bankadaki toplam altın: {PlayerWallet.BankGold}", title);
            GUILayout.Label($"Kendi altının: {wallet.Gold}", description);
            GUILayout.Label("Ortak banka: herkes yatırabilir ve çekebilir. Yalnız wave arasında. Eksik kalan alımlarda fark önce bankadan çekilir.", description);
            GUI.enabled = PlayerWallet.BankOpen;
            BankRow("Yatır", wallet.Gold, wallet.DepositRpc);
            BankRow("Çek", PlayerWallet.BankGold, wallet.WithdrawRpc);
            GUI.enabled = true;
            if (!PlayerWallet.BankOpen) GUILayout.Label("Wave sürerken banka kapalı.", description);
        }

        static void BankRow(string verb, int available, System.Action<int> move)
        {
            bool open = GUI.enabled;
            GUILayout.BeginHorizontal();
            GUILayout.Label(verb, description, GUILayout.Width(70), GUILayout.Height(38));
            foreach (int step in Steps)
            {
                GUI.enabled = open && available >= step;
                if (GUILayout.Button($"+{step}", GUILayout.Height(38))) { int amount = step; AfterPass(() => move(amount)); }
            }
            GUI.enabled = open && available > 0;
            if (GUILayout.Button($"Tümü ({available})", GUILayout.Height(38))) { AfterPass(() => move(PlayerWallet.BankAll)); }
            GUI.enabled = open;
            GUILayout.EndHorizontal();
        }
    }
}
