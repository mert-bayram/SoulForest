using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Walogamejam.Combat;
using Walogamejam.Economy;
using Walogamejam.Enemies;
using Walogamejam.Network;
using static Walogamejam.Tests.Arena;

namespace Walogamejam.Tests
{
    // Shop tests (CONTRACTS "Dükkân"): Şeytanın Gözü slots and the weapon shop, through the same host RPCs the shop buttons send.
    // Play Mode in ForestArena (solo host, Arena helpers), like the augment tests. Editor only.
    public sealed class ShopTests
    {
        string sceneBefore;

        [OneTimeSetUp]
        public void Remember() => sceneBefore = EditorSceneManager.GetActiveScene().path;

        [UnityOneTimeTearDown]
        public IEnumerator Close()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
            if (!string.IsNullOrEmpty(sceneBefore) && EditorSceneManager.GetActiveScene().path != sceneBefore) EditorSceneManager.OpenScene(sceneBefore);
        }

        [UnitySetUp]
        public IEnumerator Fresh()
        {
            if (!Application.isPlaying)
            {
                EditorSceneManager.OpenScene(Scene);
                yield return new EnterPlayMode();
            }
            yield return Open();
            ResetPlayer();
            yield return null;
            Assert.AreEqual(WavePhase.Preparation, WD.Phase, "Test hazırlık evresinde başlamalı.");
        }

        static int[] Cards => Enumerable.Range(0, PlayerWallet.GambleSlots).Select(W.GambleCard).ToArray();

        [UnityTest]
        public IEnumerator GambleSlotsRerollTakeAndWaveReset()
        {
            int wave = WD.Wave;
            Assert.IsFalse(W.GambleRolled, "Şeytanın Gözü açılmadan dönmüş.");

            // Paid: price grows 50 gold a wave from 150; without enough gold the reels do not spin.
            Assert.AreEqual(150, W.GamblePriceFor(1), "1. dalga Şeytanın Gözü fiyatı");
            Assert.AreEqual(200, W.GamblePriceFor(2));
            Assert.AreEqual(250, W.GamblePriceFor(3));
            Assert.AreEqual(350, W.GamblePriceFor(5));
            int price = W.GamblePrice;
            Assert.AreEqual(W.GamblePriceFor(wave), price);
            R.NV<int>(W, "gold").Value = price - 1;
            W.RollGambleRpc(wave);
            yield return null;
            Assert.IsFalse(W.GambleRolled, "Altın yetmeden Şeytanın Gözü döndü.");
            Assert.AreEqual(price - 1, W.Gold, "Reddedilen Şeytanın Gözü'nde altın gitti.");
            R.NV<int>(W, "gold").Value = price + 50;
            W.RollGambleRpc(wave);
            yield return null;
            Assert.AreEqual(50, W.Gold, "Şeytanın Gözü ücreti alınmadı.");

            // 3 slots, all filled, all different, no reroll used.
            Assert.IsTrue(W.GambleRolled, "Şeytanın Gözü dönmedi.");
            var first = Cards;
            Assert.That(first, Has.All.InRange(0, AugmentCatalog.Cards.Length - 1), "Boş slot var.");
            Assert.AreEqual(3, first.Distinct().Count(), "Aynı kart iki slotta.");
            for (int i = 0; i < 3; i++) Assert.IsFalse(W.GambleRerolled(i) || W.GambleTaken(i), $"Slot {i} baştan kullanılmış.");

            // A second roll in the same preparation phase changes nothing and costs nothing (results kept for the phase).
            W.RollGambleRpc(wave);
            yield return null;
            CollectionAssert.AreEqual(first, Cards, "Aynı dalgada tekrar döndü.");
            Assert.AreEqual(50, W.Gold, "Aynı dalgada ikinci kez ücret alındı.");

            // Reroll: free, one per slot, only that slot changes.
            W.RerollGambleRpc(0, wave, W.GambleVersion);
            yield return null;
            Assert.IsTrue(W.GambleRerolled(0), "Yenileme hakkı kullanılmadı.");
            Assert.AreEqual(50, W.Gold, "Yenileme ücretli olmamalı.");
            Assert.AreNotEqual(first[0], W.GambleCard(0), "Yenileme aynı kartı verdi.");
            Assert.AreEqual(first[1], W.GambleCard(1));
            Assert.AreEqual(first[2], W.GambleCard(2));
            int rerolled = W.GambleCard(0);
            W.RerollGambleRpc(0, wave, W.GambleVersion);
            yield return null;
            Assert.AreEqual(rerolled, W.GambleCard(0), "İkinci yenileme kabul edildi (hak 1 olmalı).");

            // Take: the card is applied, the slot is locked (no second take, no reroll).
            int id = W.GambleCard(1);
            int copies = W.Copies(id);
            W.TakeGambleRpc(1, wave, W.GambleVersion);
            yield return null;
            Assert.AreEqual(copies + 1, W.Copies(id), "Alınan eklenti uygulanmadı.");
            Assert.IsTrue(W.GambleTaken(1));
            W.TakeGambleRpc(1, wave, W.GambleVersion);
            W.RerollGambleRpc(1, wave, W.GambleVersion);
            yield return null;
            Assert.AreEqual(copies + 1, W.Copies(id), "Alınmış slot ikinci kez alındı.");
            Assert.AreEqual(id, W.GambleCard(1), "Alınmış slot yenilendi.");
            Assert.IsFalse(W.GambleRerolled(1));

            // A request with an old version (a stale click) does nothing.
            int stale = W.GambleVersion - 1, card2 = W.GambleCard(2);
            W.RerollGambleRpc(2, wave, stale);
            yield return null;
            Assert.AreEqual(card2, W.GambleCard(2), "Eski sürümle gelen istek uygulandı.");

            Assert.IsFalse(W.GambleRolled);
            int other = W.Copies(card2);
            W.TakeGambleRpc(2, wave, W.GambleVersion);
            yield return null;
            Assert.AreEqual(other, W.Copies(card2));
            R.NV<int>(W, "gold").Value = price;
            W.RollGambleRpc(wave);
            yield return null;
            Assert.AreEqual(0, W.Gold);
            Assert.IsTrue(W.GambleRolled);
            Assert.IsFalse(W.GambleRerolled(0));
            int total = Enumerable.Range(0, AugmentCatalog.Cards.Length).Sum(W.Copies);
            R.Call(WD, "StartWave", wave + 1);
            yield return null;
            Assert.IsFalse(W.GambleRolled, "Dalga başında sonuçlar silinmedi.");
            Assert.AreEqual(-1, W.GambleCard(0));
            Assert.AreEqual(total + 1, Enumerable.Range(0, AugmentCatalog.Cards.Length).Sum(W.Copies));
            W.RollGambleRpc(WD.Wave);
            yield return null;
            Assert.IsFalse(W.GambleRolled, "Dalga sürerken Şeytanın Gözü döndü.");
            Calm(); // ends the wave: next preparation phase
            yield return null;
            int next = W.GamblePrice;
            Assert.AreEqual(W.GamblePriceFor(WD.Wave), next);
            Assert.Greater(next, price, "Şeytanın Gözü fiyatı dalgayla artmadı.");
            R.NV<int>(W, "gold").Value = next;
            W.RollGambleRpc(WD.Wave);
            yield return null;
            Assert.IsTrue(W.GambleRolled, "Sonraki hazırlık evresinde dönmedi.");
            Assert.AreEqual(0, W.Gold, "Yeni dalgada Şeytanın Gözü yeniden ücret almadı.");
            for (int i = 0; i < 3; i++) Assert.IsFalse(W.GambleRerolled(i) || W.GambleTaken(i), $"Slot {i}: haklar yenilenmedi.");
        }

        [UnityTest]
        public IEnumerator GambleDrawsFitClassAndSkipOwnedSingles()
        {
            var single = System.Array.FindIndex(AugmentCatalog.Cards, c => c.Single);
            Give(single);
            for (int round = 0; round < 40; round++)
            {
                R.NV<int>(W, "gambleRolledFor").Value = 0;
                R.NV<int>(W, "gold").Value = 100000;
                W.RollGambleRpc(WD.Wave);
                yield return null;
                foreach (int id in Cards)
                {
                    var card = AugmentCatalog.Cards[id];
                    Assert.IsTrue(card.FitsClass(AugClass.Knight), $"Knight için uygun olmayan kart: {card.Name}");
                    Assert.AreNotEqual(single, id, "Sahip olunan tek kopyalık kart yeniden düştü.");
                }
            }
        }

        [Test]
        public void ThreeClassesHaveMatchingStarters()
        {
            CollectionAssert.AreEqual(new[] { "Knight", "Mage", "Archer" }, GameSession.Picks.Select(p => p.Label));
            CollectionAssert.AreEqual(new[] { "Doublesword", "Frieren Asası", "Icebow" },
                GameSession.Picks.Select(p => Weapons.Name(p.Weapon)));
            foreach (var pick in GameSession.Picks)
            {
                Assert.AreEqual(WeaponShop.At(pick.Class, 0), pick.Weapon);
                Assert.AreEqual(0, K.WeaponBasePrice(pick.Weapon));
            }
            foreach (int index in new[] { 3, 4 })
                Assert.AreEqual(1, typeof(GameSession).GetMethod("NormalizePick", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { index }));
        }

        [Test]
        public void MageProjectilesSplashBounceAndSalvo()
        {
            var character = R.NV<CharacterClass>(K, "character");
            var original = character.Value;
            try
            {
                character.Value = CharacterClass.Mage;
                Fight();
                var cam = R.Get<Camera>(K, "aimCamera").transform;
                var a = Enemy(0);
                var b = Enemy(1);
                a.transform.position = cam.position + cam.forward * 6;
                b.transform.position = a.transform.position + cam.right * 1.6f;
                Physics.SyncTransforms();
                var shots = R.Get<IList>(K, "flying");
                R.NV<WeaponKind>(K, "weapon").Value = WeaponKind.Staff;
                R.Call(K, "CastWand", false);
                Assert.AreEqual(0, shots.Count);
                R.Set(K, "fireAt", Now - .001);
                R.Call(K, "TickSpells");
                Assert.AreEqual(1, shots.Count);
                R.Call(K, "SimulateArrows", .3f);
                Assert.AreEqual(29f, 5000-Hp(a).Value, .01f);
                Assert.AreEqual(11.6f, 5000-Hp(b).Value, .01f);

                R.NV<WeaponKind>(K, "weapon").Value = WeaponKind.Wand;
                Hp(a).Value = Hp(b).Value = 5000;
                R.Call(K, "CastWand", false);
                R.Call(K, "SimulateArrows", .2f);
                Assert.AreEqual(20f, 5000-Hp(a).Value, .01f);
                Assert.AreEqual(5000, Hp(b).Value);
                R.Call(K, "SimulateArrows", .1f);
                Assert.AreEqual(12f, 5000-Hp(b).Value, .01f);
                Mana.Value = K.MaxMana * .8f;
                R.Call(K, "CastWand", true);
                Assert.AreEqual(K.MaxMana, Mana.Value);
                Assert.IsTrue(K.SlamLocked);
                R.Set(K, "salvoAt", Now - 1);
                R.Call(K, "TickSpells");
                Assert.AreEqual(3, shots.Count);
                R.Call(K, "TickSpells");
                Assert.AreEqual(3, shots.Count);
            }
            finally
            {
                character.Value = original;
                R.NV<double>(K, "lockEnd").Value = 0;
                R.NV<double>(K, "slamReady").Value = 0;
                R.Set(K, "swingReady", 0d);
                ResetPlayer();
            }
        }

        [UnityTest]
        public IEnumerator ArcherBowsEquipAndFire()
        {
            var character = R.NV<CharacterClass>(K, "character");
            var original = character.Value;
            try
            {
                character.Value = CharacterClass.Archer;
                K.ServerResetWeaponShop();
                R.NV<int>(W, "gold").Value = 5000;
                foreach (var kind in new[] { WeaponKind.Shortbow, WeaponKind.Longbow, WeaponKind.Swiftbow })
                {
                    K.ShopWeaponRpc(kind);
                    yield return null;
                    Assert.AreEqual(kind, K.Weapon);
                    var bow = K.HeldWeapon.GetComponentsInChildren<BowVisual>().Single();
                    Assert.AreEqual(kind, R.Get<WeaponKind>(bow, "kind"));
                    R.Set(K, "swingReady", 0d);
                    R.Call(K, "ShootArrowRpc", Vector3.forward);
                    yield return null;
                    Assert.Less(Now - R.Get<double>(K, "bowShot"), 1);
                    Assert.IsTrue(bow.GetComponentInChildren<SkinnedMeshRenderer>().enabled);
                }
            }
            finally
            {
                character.Value = original;
                ResetPlayer();
            }
        }

        [UnityTest]
        public IEnumerator WeaponShopBuyEquipUpgrade()
        {
            Assert.AreEqual(CharacterClass.Knight, K.Character, "Test Knight ile çalışır.");
            Assert.IsTrue(K.Owns(WeaponKind.Broadsword), "Başlangıç silahı Mevcut değil.");
            Assert.IsFalse(K.Owns(WeaponKind.Katana));
            int price = K.WeaponPrice(WeaponKind.Katana);
            Assert.AreEqual(400, price, "2. silah varsayılan fiyatı");

            R.NV<int>(W, "gold").Value = price - 1;
            K.ShopWeaponRpc(WeaponKind.Katana);
            yield return null;
            Assert.IsFalse(K.Owns(WeaponKind.Katana), "Altın yetmeden satın alındı.");

            R.NV<int>(W, "gold").Value = price;
            K.ShopWeaponRpc(WeaponKind.Katana);
            yield return null;
            Assert.IsTrue(K.Owns(WeaponKind.Katana), "Katana alınmadı.");
            Assert.AreEqual(WeaponKind.Katana, K.Weapon, "Alınan silah kuşanılmadı.");
            Assert.AreEqual(0, W.Gold);
            Assert.AreEqual(1, K.WeaponLevel(WeaponKind.Katana));

            K.ShopWeaponRpc(WeaponKind.Broadsword); // owned: equip for free
            yield return null;
            Assert.AreEqual(WeaponKind.Broadsword, K.Weapon, "Sahip olunan silah kuşanılmadı.");
            Assert.IsTrue(K.Owns(WeaponKind.Katana), "Kuşanılmayan silah elden çıktı.");

            int up = K.UpgradePrice(WeaponKind.Broadsword);
            R.NV<int>(W, "gold").Value = up;
            K.UpgradeWeaponRpc(WeaponKind.Broadsword);
            yield return null;
            Assert.AreEqual(2, K.WeaponLevel(WeaponKind.Broadsword), "Yükseltme olmadı.");
            Assert.AreEqual(0, W.Gold);
            Assert.AreEqual(1, K.WeaponLevel(WeaponKind.Katana), "Seviye başka silaha geçti.");

            // Level 5 is the top: no price, no more upgrades.
            R.NV<int>(W, "gold").Value = 100000;
            for (int i = 0; i < 6; i++) { K.UpgradeWeaponRpc(WeaponKind.Broadsword); yield return null; }
            Assert.AreEqual(WeaponShop.MaxLevel, K.WeaponLevel(WeaponKind.Broadsword));
            Assert.AreEqual(-1, K.UpgradePrice(WeaponKind.Broadsword));
            Assert.AreEqual(WeaponKind.HeavyBlade, WeaponShop.At(CharacterClass.Knight, 2));
            Assert.AreEqual(WeaponKind.Longbow, WeaponShop.At(CharacterClass.Archer, 1));
            Assert.AreEqual(WeaponKind.Swiftbow, WeaponShop.At(CharacterClass.Archer, 2));
            Assert.AreEqual(WeaponKind.Wand, WeaponShop.At(CharacterClass.Mage, 2));
        }
    }
}
