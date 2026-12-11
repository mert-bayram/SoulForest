using UnityEngine;
using Walogamejam.Economy;

namespace Walogamejam.UI
{
    internal static class PreparationShop
    {
        static bool augmentPage;
        static GUIStyle title, description;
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
            GUILayout.Label($"Orman dükkânı     ·     {wallet.Gold} altın", title);
            if (wallet.Choosing) augmentPage = true;
            else
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Toggle(!augmentPage, "Eşyalar", GUI.skin.button)) augmentPage = false;
                if (GUILayout.Toggle(augmentPage, "Eklentiler", GUI.skin.button)) augmentPage = true;
                GUILayout.EndHorizontal();
            }
            if (augmentPage) AugmentShop.Draw(wallet, title, description);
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
                    GUI.enabled=wallet.Gold>=price;
                    if (GUILayout.Button($"Al · {price} altın", GUILayout.Height(38))) wallet.ChangeOfferRpc(i,o.Revision,OfferAction.Buy);
                    GUI.enabled=true;
                    if (GUILayout.Button(o.Locked?"Kilidi aç":"Kilitle",GUILayout.Height(38))) wallet.ChangeOfferRpc(i,o.Revision,OfferAction.Lock);
                    GUI.enabled=!o.Locked && (!o.Rerolled || wallet.Gold>=wallet.RollPrice);
                    if (GUILayout.Button(o.Rerolled?$"Yenile · {wallet.RollPrice}":"Ücretsiz yenile",GUILayout.Height(38))) wallet.ChangeOfferRpc(i,o.Revision,OfferAction.Reroll);
                    GUI.enabled=true;
                }
                GUILayout.EndHorizontal();
            }
            if (!wallet.Choosing) GUILayout.Label(KeyBindings.Display("Shop")+" · Kapat",description);
            GUILayout.EndArea();
            GUI.matrix=saved;
        }
    }
}
