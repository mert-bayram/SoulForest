using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using SoulForest.Combat;
using SoulForest.Economy;
using SoulForest.Enemies;
using SoulForest.Network;
using static SoulForest.Tests.Arena;

namespace SoulForest.Tests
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
        public IEnumerator GambleDrawsActiveCardsAndAirJumpsStack()
        {
            Give(AugmentCatalog.AirJumpId, 3);
            Assert.AreEqual(3, R.Get<int>(Mv, "AirJumps"));
            CollectionAssert.Contains((System.Collections.IList)R.Call(W, "Pool", -1), AugmentCatalog.AirJumpId);
            for (int round = 0; round < 40; round++)
            {
                R.NV<int>(W, "gambleRolledFor").Value = 0;
                R.NV<int>(W, "gold").Value = 100000;
                W.RollGambleRpc(WD.Wave);
                yield return null;
                CollectionAssert.AllItemsAreUnique(Cards);
                Assert.IsTrue(Cards.All(AugmentCatalog.IsActive));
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
        public void ManaWarningOnlyForRejectedCastsAndKnightIsFree()
        {
            var character = R.NV<CharacterClass>(K, "character");
            var original = character.Value;
            var weapon = R.NV<WeaponKind>(K, "weapon");
            var qReady = R.NV<double>(K, "shieldReady");
            var eReady = R.NV<double>(K, "slamReady");
            void ResetAbilities()
            {
                qReady.Value = eReady.Value = 0;
                R.NV<double>(K, "shieldEnd").Value = R.NV<double>(K, "quickShotEnd").Value = 0;
                R.NV<double>(K, "spinEnd").Value = R.NV<double>(K, "chargeStarted").Value = -1;
                R.NV<double>(K, "lockEnd").Value = 0;
                R.Set(K, "swingReady", 0d);
                R.Set(K, "manaFlashUntil", 0f);
            }
            try
            {
                foreach (var role in new[] { CharacterClass.Archer, CharacterClass.Mage })
                {
                    ResetAbilities();
                    character.Value = role;
                    weapon.Value = Weapons.StarterOf(role);
                    Mana.Value = 0;
                    R.Call(K, "UseShieldRpc");
                    Assert.AreEqual(0d, qReady.Value);
                    Assert.Greater(R.Get<float>(K, "ManaFlash"), .9f);
                    R.Set(K, "manaFlashUntil", 0f);
                    R.Call(K, "AttackRpc", true);
                    Assert.AreEqual(0d, eReady.Value);
                    Assert.Greater(R.Get<float>(K, "ManaFlash"), .9f);
                    R.Set(K, "manaFlashUntil", 0f);
                    Mana.Value = R.Get<float>(K, "shieldCost");
                    R.Call(K, "UseShieldRpc");
                    Assert.Greater(qReady.Value, Now);
                    Assert.AreEqual(0f, Mana.Value);
                    R.Call(K, "UseShieldRpc"); // Cooldown, not a mana rejection.
                    Assert.AreEqual(0f, R.Get<float>(K, "ManaFlash"));
                }
                ResetAbilities();
                character.Value = CharacterClass.Knight;
                weapon.Value = WeaponKind.Broadsword;
                Mana.Value = 0;
                R.Call(K, "UseShieldRpc");
                Assert.IsTrue(K.ShieldActive);
                R.Call(K, "AttackRpc", true);
                Assert.IsTrue(K.Spinning);
                Assert.AreEqual(0f, R.Get<float>(K, "ManaFlash"));
                ResetAbilities();
                weapon.Value = WeaponKind.Katana;
                R.Call(K, "ChargeKatanaRpc");
                Assert.IsTrue(K.KatanaCharging);
                R.Call(K, "ReleaseKatanaRpc", true);
                Assert.Greater(eReady.Value, Now);
                Assert.AreEqual(0f, Mana.Value);
                Assert.AreEqual(0f, R.Get<float>(K, "ManaFlash"));
            }
            finally
            {
                ResetAbilities();
                R.Set(K, "pendingImpact", false);
                R.Set(K, "pendingSlam", false);
                character.Value = original;
                ResetPlayer();
            }
        }

        [Test]
        public void MageBasicsRequireManaAndChargeOnce()
        {
            var character = R.NV<CharacterClass>(K, "character");
            var original = character.Value;
            var weapon = R.NV<WeaponKind>(K, "weapon");
            var empoweredUntil = R.NV<double>(K, "shieldEnd");
            var cam = R.Get<Camera>(K, "aimCamera").transform;
            var rotation = cam.rotation;
            var stars = R.Get<IList>(K, "stars");
            var shots = R.Get<IList>(K, "flying");
            try
            {
                character.Value = CharacterClass.Mage;
                cam.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                Physics.SyncTransforms();
                empoweredUntil.Value = 0;
                foreach (var (kind, cost) in new[] { (WeaponKind.Staff, 5f), (WeaponKind.Wand, 4f), (WeaponKind.Grimoire, 12f) })
                {
                    weapon.Value = kind;
                    Mana.Value = cost - 1;
                    R.Set(K, "swingReady", 0d);
                    R.Set(K, "manaFlashUntil", 0f);
                    R.Call(K, "CastWand", false);
                    Assert.Greater(R.Get<float>(K, "ManaFlash"), .9f);
                    Assert.AreEqual(cost - 1, Mana.Value);
                    Assert.AreEqual(0d, R.Get<double>(K, "swingReady"));
                    Assert.AreEqual(0d, R.Get<double>(K, "fireAt"));
                    Assert.IsEmpty(shots);
                    Assert.IsEmpty(stars);

                    Mana.Value = cost;
                    R.Set(K, "manaFlashUntil", 0f);
                    R.Call(K, "CastWand", false);
                    Assert.AreEqual(0f, R.Get<float>(K, "ManaFlash"));
                    Assert.AreEqual(0f, Mana.Value, kind.ToString());
                    Assert.Greater(R.Get<double>(K, "swingReady"), Now);
                    if (kind == WeaponKind.Staff)
                    {
                        Mana.Value = 10f;
                        R.Set(K, "fireAt", Now - .001);
                        R.Call(K, "TickSpells");
                        Assert.AreEqual(10f, Mana.Value);
                    }
                    Assert.AreEqual(1, kind == WeaponKind.Grimoire ? stars.Count : shots.Count);
                    shots.Clear();
                    stars.Clear();
                }
                weapon.Value = WeaponKind.Staff;
                empoweredUntil.Value = Now + 8;
                Mana.Value = 10;
                R.Call(K, "CastWand", false);
                Assert.AreEqual(3.5f, Mana.Value, .001f);
            }
            finally
            {
                cam.rotation = rotation;
                stars.Clear();
                shots.Clear();
                character.Value = original;
                empoweredUntil.Value = 0;
                R.Set(K, "swingReady", 0d);
                ResetPlayer();
            }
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
                Assert.AreEqual(K.MaxMana - 5, Mana.Value, .001f);

                R.NV<WeaponKind>(K, "weapon").Value = WeaponKind.Wand;
                Hp(a).Value = Hp(b).Value = 5000;
                R.Call(K, "CastWand", false);
                R.Call(K, "SimulateArrows", .2f);
                Assert.AreEqual(20f, 5000-Hp(a).Value, .01f);
                Assert.AreEqual(5000, Hp(b).Value);
                R.Call(K, "SimulateArrows", .1f);
                Assert.AreEqual(12f, 5000-Hp(b).Value, .01f);
                Assert.AreEqual(K.MaxMana - 9, Mana.Value, .001f);
                Mana.Value = K.MaxMana * .8f;
                R.Call(K, "CastWand", true);
                Assert.AreEqual(K.MaxMana, Mana.Value);
                Assert.IsTrue(K.SlamLocked);
                R.Set(K, "salvoAt", Now - 1);
                R.Call(K, "TickSpells");
                Assert.AreEqual(3, shots.Count);
                Assert.AreEqual(K.MaxMana, Mana.Value);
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

        [Test]
        public void BowDrawTiersChangeDamageAndLandingDistance()
        {
            var character = R.NV<CharacterClass>(K, "character");
            var original = character.Value;
            var cam = R.Get<Camera>(K, "aimCamera").transform;
            var position = cam.position;
            var rotation = cam.rotation;
            var floor = new GameObject("Bow flight test floor");
            try
            {
                character.Value = CharacterClass.Archer;
                ResetPlayer();
                Mana.Value = 0;
                var origin = position + Vector3.up * 80;
                cam.SetPositionAndRotation(origin, Quaternion.identity);
                floor.transform.position = origin + new Vector3(0, -2.1f, 32);
                floor.AddComponent<BoxCollider>().size = new Vector3(10, 1, 68);
                Physics.SyncTransforms();
                var shots = R.Get<IList>(K, "flying");
                var views = R.Get<IDictionary>(K, "arrowViews");
                var draw = R.NV<Vector2>(K, "bowDraw");
                R.Call(K, "BeginBowDrawRpc");
                R.Call(K, "CancelBowDrawRpc");
                R.Call(K, "ShootArrowRpc", Vector3.forward, 1f);
                Assert.IsEmpty(shots);
                foreach (var (charge, damage, distance) in new[] { (0f, 9.9f, 7.5f), (.5f, 22f, 22.5f), (1f, 44f, 45f) })
                {
                    R.Set(K, "swingReady", 0d);
                    R.Call(K, "HandleBowButton", true, true);
                    Assert.IsTrue(K.DrawingBow);
                    Assert.IsEmpty(shots);
                    Assert.Greater(draw.Value.y, 0);
                    draw.Value = new Vector2((float)Now - charge * draw.Value.y, draw.Value.y);
                    R.Set(K, "localDrawStart", Now - charge * draw.Value.y);
                    Assert.AreEqual(charge, K.BowPull, .001f);
                    R.Call(K, "HandleBowButton", false, false);
                    Assert.IsFalse(K.DrawingBow);
                    Assert.AreEqual(1, shots.Count);
                    Assert.AreEqual(damage, R.Get<float>(shots[0], "Damage"), .01f);
                    var view = views[R.Get<int>(shots[0], "Id")];
                    R.Call(K, "SimulateArrows", .1f);
                    R.Call(K, "MoveArrowViews", .1f);
                    Assert.AreEqual(R.Get<Vector3>(shots[0], "Position").y, R.Get<Vector3>(view, "Position").y, .001f);
                    R.Call(K, "SimulateArrows", 2f);
                    Assert.IsEmpty(shots);
                    Assert.AreEqual(0f, R.Get<float>(view, "Speed"));
                    var body = R.Get<Transform>(view, "Body");
                    float landing = (body.position + body.forward * .25f - origin).z;
                    Assert.AreEqual(distance, landing, 1.2f);
                    Debug.Log($"Bow pull {charge:P0}: {damage} damage, landed at {landing:F1} m");
                }
                R.Set(K, "swingReady", 0d);
                R.NV<double>(K, "quickShotEnd").Value = Now + 4;
                Give(71); // İkiz Tüy
                R.Call(K, "HandleBowButton", true, false); // one-frame tap
                Assert.AreEqual(2, shots.Count);
                foreach (var shot in shots)
                {
                    Assert.AreEqual(5f, R.Get<float>(shot, "Remaining"), .001f);
                    Assert.AreEqual(81f, R.Get<float>(shot, "Speed"), .001f);
                    Assert.AreEqual(7.92f, R.Get<float>(shot, "Damage"), .001f);
                    Assert.Greater(R.Get<float>(shot, "Curvature"), 0f);
                }
                shots.Clear();
                R.Call(K, "FireNova", AugmentFx.Get, 1);
                Assert.Greater(shots.Count, 2);
                foreach (var shot in shots) Assert.AreEqual(0f, R.Get<float>(shot, "Curvature"));
            }
            finally
            {
                R.NV<double>(K, "quickShotEnd").Value = 0;
                Object.DestroyImmediate(floor);
                cam.SetPositionAndRotation(position, rotation);
                character.Value = original;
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
                    var bone = bow.GetComponentsInChildren<Transform>(true).First(t => t.name == "oe");
                    bow.Pose(0f);
                    var resting = bone.localRotation;
                    bow.Pose(.5f);
                    var half = bone.localRotation;
                    bow.Pose(1f);
                    Assert.Greater(Quaternion.Angle(resting, half), 5f);
                    Assert.Greater(Quaternion.Angle(half, bone.localRotation), 5f);
                    bow.Release(.5f, 0f);
                    Assert.Less(Quaternion.Angle(half, bone.localRotation), 2f);
                    bow.Release(1f, .13f);
                    Assert.Less(Quaternion.Angle(resting, bone.localRotation), 2f);
                    R.Call(K, "HandleBowButton", true, true);
                    var draw = R.NV<Vector2>(K, "bowDraw").Value;
                    Assert.AreEqual(kind == WeaponKind.Longbow ? .96f : kind == WeaponKind.Swiftbow ? .52f : .8f, draw.y, .001f);
                    R.Call(K, "HandleBowButton", false, false);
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
