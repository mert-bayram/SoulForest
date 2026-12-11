using UnityEngine;
using Walogamejam.Economy;
using Walogamejam.Enemies;

namespace Walogamejam.UI
{
    internal static class AugmentShop
    {
        static Vector2 scroll;

        public static void Draw(PlayerWallet wallet, GUIStyle title, GUIStyle description)
        {
            int wave = WaveDirector.Instance.Wave;
            int version = wallet.DrawVersion;
            if (wallet.Choosing)
            {
                GUILayout.Label("Bir eklenti seç", title);
                for (int slot = 0; slot < 3; slot++)
                {
                    var card = AugmentCatalog.Cards[wallet.Choice(slot)];
                    GUILayout.BeginHorizontal();
                    GUILayout.BeginVertical(GUILayout.Width(450));
                    GUILayout.Label(card.Name, title);
                    GUILayout.Label(card.Effect, description);
                    GUILayout.EndVertical();
                    if (GUILayout.Button("Seç", GUILayout.Height(45)))
                        wallet.PickAugmentRpc(slot, false, wave, version);
                    GUI.enabled = wallet.CanRedraw(slot);
                    if (GUILayout.Button("Yenile", GUILayout.Height(45)))
                        wallet.PickAugmentRpc(slot, true, wave, version);
                    GUI.enabled = true;
                    GUILayout.EndHorizontal();
                }
                GUILayout.Label("Süre dolarsa üç seçenekten biri otomatik seçilir.", description);
                return;
            }
            GUILayout.BeginHorizontal();
            for (int tier = 0; tier < AugmentCatalog.Prices.Length; tier++)
            {
                int price = AugmentCatalog.Prices[tier];
                GUI.enabled = wallet.Spendable >= price;
                if (GUILayout.Button(PreparationShop.BuyLabel(wallet, AugmentCatalog.Tiers[tier], price), GUILayout.Height(38)))
                    wallet.BuyAugmentRpc(tier, wave, version);
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Label("Eklentilerim", title);
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(180));
            bool any = false;
            for (int i = 0; i < AugmentCatalog.Cards.Length; i++)
            {
                int copies = wallet.Copies(i);
                if (copies == 0) continue;
                any = true;
                var card = AugmentCatalog.Cards[i];
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{card.Name} ×{copies}   ·   {card.Effect}", description, GUILayout.Width(615));
                if (GUILayout.Button("× Birini yok et")) wallet.DiscardAugmentRpc(i, wave, version);
                GUILayout.EndHorizontal();
            }
            if (!any) GUILayout.Label("Henüz eklentin yok.", description);
            GUILayout.EndScrollView();
        }
    }
}
