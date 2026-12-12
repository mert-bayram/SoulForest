using UnityEngine;
using Walogamejam.Economy;
using Walogamejam.Enemies;

namespace Walogamejam.UI
{
    internal static class AugmentShop
    {
        static Vector2 scroll;

        // Extra lines for a third effect and the team warning.
        static float CardHeight(Augment card, float baseHeight) =>
            baseHeight + (card.Effects.Length > 2 ? 20 : 0) + (card.Team ? 20 : 0);
        static readonly int[] shownChoices = new int[3];

        // Cards: Gümüş → silver_paper, Altın/Prizmatik → gold_paper (ShopSkin.AugmentPaper). Buttons queue their RPC
        // (PreparationShop.AfterPass); after a press the open card is closed and the pass returns.
        public static void Draw(PlayerWallet wallet, GUIStyle title, GUIStyle description)
        {
            int wave = WaveDirector.Instance.Wave;
            int version = wallet.DrawVersion;
            if (wallet.Choosing)
            {
                ShopSkin.Label("Bir eklenti seç", title);
                for (int slot = 0; slot < 3; slot++) shownChoices[slot] = wallet.Choice(slot);
                for (int slot = 0; slot < 3; slot++)
                {
                    int id = shownChoices[slot];
                    if (id < 0 || id >= AugmentCatalog.Cards.Length) continue;
                    var card = AugmentCatalog.Cards[id];
                    int pick = slot;
                    bool pressed = false;
                    ShopSkin.BeginCard(300 + slot, ShopSkin.AugmentPaper(AugmentCatalog.TierOf(id)), CardHeight(card, 70));
                    GUILayout.BeginVertical(GUILayout.Width(470));
                    ShopSkin.Label($"{card.Name}   ·   {AugmentCatalog.Tiers[AugmentCatalog.TierOf(id)]}{(card.Single ? "   ·   tek kopya" : "")}", ShopSkin.CardTitle);
                    ShopSkin.Effects(ShopSkin.AugmentEffects(card));
                    if (card.Team) ShopSkin.TeamWarning(ShopSkin.CardText);
                    GUILayout.EndVertical();
                    if (GUILayout.Button("Seç", GUILayout.Height(48)))
                    {
                        PreparationShop.AfterPass(() => wallet.PickAugmentRpc(pick, false, wave, version));
                        pressed = true;
                    }
                    GUI.enabled = !pressed && wallet.CanRedraw(slot);
                    if (GUILayout.Button(ShopSkin.Reroll("Ücretsiz"), GUILayout.Height(48), GUILayout.Width(120)))
                    {
                        PreparationShop.AfterPass(() => wallet.PickAugmentRpc(pick, true, wave, version));
                        pressed = true;
                    }
                    GUI.enabled = true;
                    ShopSkin.EndCard(300 + slot);
                    if (pressed) return;
                }
                ShopSkin.Label("Süre dolarsa üç seçenekten biri otomatik seçilir.", description);
                return;
            }
            GUILayout.BeginHorizontal();
            for (int tier = 0; tier < AugmentCatalog.Prices.Length; tier++)
            {
                int price = AugmentCatalog.Prices[tier];
                GUI.enabled = wallet.Spendable >= price;
                if (GUILayout.Button(PreparationShop.BuyLabel(wallet, AugmentCatalog.Tiers[tier], price), GUILayout.Height(38)))
                {
                    GUI.enabled = true;
                    int bought = tier;
                    PreparationShop.AfterPass(() => wallet.BuyAugmentRpc(bought, wave, version));
                    PreparationShop.Bought();
                    GUILayout.EndHorizontal();
                    return;
                }
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            ShopSkin.Label("Eklentilerim", title);
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(180));
            bool any = false;
            for (int i = 0; i < AugmentCatalog.Cards.Length; i++)
            {
                int copies = wallet.Copies(i);
                if (copies == 0) continue;
                any = true;
                var card = AugmentCatalog.Cards[i];
                int discard = i;
                bool pressed = false;
                ShopSkin.BeginCard(400 + i, ShopSkin.AugmentPaper(AugmentCatalog.TierOf(i)), CardHeight(card, 36));
                ShopSkin.Label($"{card.Name} ×{copies}", ShopSkin.CardText, GUILayout.Width(150));
                GUILayout.BeginVertical(GUILayout.Width(420));
                ShopSkin.Effects(ShopSkin.AugmentEffects(card));
                if (card.Team) ShopSkin.TeamWarning(ShopSkin.CardText);
                GUILayout.EndVertical();
                // Instant-only cards (gold, levels, next wave) have nothing left to remove.
                GUI.enabled = !card.OnlyInstant;
                if (GUILayout.Button(card.OnlyInstant ? "Anlık" : "× Birini yok et", GUILayout.Height(28), GUILayout.Width(120)))
                {
                    PreparationShop.AfterPass(() => wallet.DiscardAugmentRpc(discard, wave, version));
                    pressed = true;
                }
                GUI.enabled = true;
                ShopSkin.EndCard(400 + i);
                if (pressed) break;
            }
            if (!any) ShopSkin.Label("Henüz eklentin yok.", description);
            GUILayout.EndScrollView();
        }
    }
}
