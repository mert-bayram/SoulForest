using UnityEngine;
using Walogamejam.Economy;
using Walogamejam.Enemies;

namespace Walogamejam.UI
{
    internal static class AugmentShop
    {
        static Vector2 scroll;

        const float ChoiceEffectsWidth = 450, OwnedEffectsWidth = 390;

        // Height a card needs: title line, its wrapped effect lines and the team warning. Cards of one list all take the
        // height of the tallest, so a row never differs from its neighbours and text never leaves the paper.
        static float CardHeight(Augment card, float effectsWidth, bool titleLine)
        {
            int lines = ShopSkin.EffectLines(ShopSkin.AugmentEffects(card), effectsWidth);
            float h = (titleLine ? 26 : 4) + lines * ShopSkin.CardLineHeight + (card.Team ? ShopSkin.CardLineHeight : 0) + 22; // + card padding
            return Mathf.Max(ShopSkin.CardBaseHeight, h);
        }
        static readonly int[] shownChoices = new int[3];

        // Cards: Bronz → bronze_paper, Gümüş → silver_paper, Altın → gold_paper (ShopSkin.AugmentPaper). Buttons queue their RPC
        // (PreparationShop.AfterPass); after a press the open card is closed and the pass returns.
        public static void Draw(PlayerWallet wallet, GUIStyle title, GUIStyle description)
        {
            int wave = WaveDirector.Instance.Wave;
            int version = wallet.DrawVersion;
            if (wallet.Choosing)
            {
                ShopSkin.Label("Bir eklenti seç", title);
                float height = ShopSkin.CardBaseHeight;
                for (int slot = 0; slot < 3; slot++)
                {
                    shownChoices[slot] = wallet.Choice(slot);
                    int shown = shownChoices[slot];
                    if (shown >= 0 && shown < AugmentCatalog.Cards.Length)
                        height = Mathf.Max(height, CardHeight(AugmentCatalog.Cards[shown], ChoiceEffectsWidth, true));
                }
                for (int slot = 0; slot < 3; slot++)
                {
                    int id = shownChoices[slot];
                    if (id < 0 || id >= AugmentCatalog.Cards.Length) continue;
                    var card = AugmentCatalog.Cards[id];
                    int pick = slot;
                    bool pressed = false;
                    ShopSkin.BeginCard(300 + slot, ShopSkin.AugmentPaper(AugmentCatalog.TierOf(id)), height);
                    GUILayout.BeginVertical(GUILayout.Width(ChoiceEffectsWidth));
                    ShopSkin.Label($"{card.Name}   ·   {ShopSkin.TierRich(AugmentCatalog.TierOf(id))}{(card.Single ? "   ·   tek kopya" : "")}", ShopSkin.CardTitle);
                    ShopSkin.Effects(ShopSkin.AugmentEffects(card), ChoiceEffectsWidth);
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
                if (GUILayout.Button(PreparationShop.BuyLabel(wallet, ShopSkin.TierRich(tier), price), ShopSkin.RichButton, GUILayout.Height(38)))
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
            scroll = GUILayout.BeginScrollView(scroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, GUILayout.ExpandHeight(true));
            float ownedHeight = ShopSkin.CardBaseHeight;
            for (int i = 0; i < AugmentCatalog.Cards.Length; i++)
                if (wallet.Copies(i) > 0) ownedHeight = Mathf.Max(ownedHeight, CardHeight(AugmentCatalog.Cards[i], OwnedEffectsWidth, false));
            bool any = false;
            for (int i = 0; i < AugmentCatalog.Cards.Length; i++)
            {
                int copies = wallet.Copies(i);
                if (copies == 0) continue;
                any = true;
                var card = AugmentCatalog.Cards[i];
                int discard = i;
                bool pressed = false;
                ShopSkin.BeginCard(400 + i, ShopSkin.AugmentPaper(AugmentCatalog.TierOf(i)), ownedHeight);
                GUILayout.BeginVertical(GUILayout.Width(150));
                ShopSkin.Label($"<b>{card.Name}</b> ×{copies}", ShopSkin.CardText);
                ShopSkin.Label(ShopSkin.TierRich(AugmentCatalog.TierOf(i)), ShopSkin.CardText);
                GUILayout.EndVertical();
                GUILayout.BeginVertical(GUILayout.Width(OwnedEffectsWidth));
                ShopSkin.Effects(ShopSkin.AugmentEffects(card), OwnedEffectsWidth);
                if (card.Team) ShopSkin.TeamWarning(ShopSkin.CardText);
                GUILayout.EndVertical();
                // Instant-only cards (gold, levels, next wave) have nothing left to remove.
                GUI.enabled = !card.OnlyInstant;
                if (GUILayout.Button(card.OnlyInstant ? "Anlık" : "× Birini yok et", GUILayout.Height(28), GUILayout.Width(110)))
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
