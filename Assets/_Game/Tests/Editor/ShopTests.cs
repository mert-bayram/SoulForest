using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;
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

        [Test]
        public void EveryStatRankCostsOnePoint()
        {
            foreach (int rank in new[] { 0, 2, 3, 7, 99, 9999 })
                Assert.AreEqual(1, PlayerProgression.CostForRank(rank));
        }

        [UnityTest]
        public IEnumerator RecoveryRetainsPurchasesAndTransfersGoldOnlyOnce()
        {
            R.NV<int>(W, "gold").Value = 970;
            R.NV<int>(W, "xp").Value = 55;
            Give(6);
            R.NV<int>(Pr, "skillPoints").Value = 3;
            W.RollGambleRpc(WD.Wave);
            Assert.IsTrue(W.GambleRolled);
            int gold = W.Gold, first = W.GambleCard(0);
            object state = R.Call(W, "Capture", "member");
            var type = typeof(GameSession).Assembly.GetType("SoulForest.Network.RunCheckpoint");
            var snapshot = System.Activator.CreateInstance(type);
            R.Get<IList>(snapshot, "players").Add(state);
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
            var bytes = typeof(GameSession).GetMethod("Encode", flags).Invoke(null, new[] { snapshot });
            var copy = typeof(GameSession).GetMethod("Decode", flags).Invoke(null, new[] { bytes });
            var saved = R.Get<IList>(copy, "players")[0];
            Assert.AreEqual("member", R.Get<string>(saved, "key"));
            R.Call(WD, "Reserve", saved, W.OwnerClientId);
            ResetPlayer();
            R.Call(WD, "Rejoin", W, "member");
            Assert.AreEqual(gold, W.Gold);
            Assert.AreEqual(55, W.Xp);
            Assert.AreEqual(3, Pr.SkillPoints);
            Assert.AreEqual(1, W.Copies(6));
            Assert.AreEqual(first, W.GambleCard(0));
            Assert.IsTrue(W.GambleRolled);
            var bank = WD.Bank;
            saved = R.Call(W, "Capture", "member");
            R.Call(WD, "Reserve", saved, W.OwnerClientId);
            long due = R.Get<long>(saved, "transferAt");
            Assert.AreEqual(0, R.Call(saved, "TransferDue", due - 1));
            R.Set(saved, "transferAt", 1L);
            R.Call(WD, "TransferExpired");
            R.Call(WD, "TransferExpired");
            R.Call(WD, "Rejoin", W, "member");
            Assert.AreEqual(0, W.Gold);
            Assert.AreEqual(bank + gold, WD.Bank);
            WD.ServerBankWithdraw(gold);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ShopLanguageFollowsSystemAndPlayerOverride()
        {
            Assert.AreEqual("tr", L10n.Resolve("", SystemLanguage.Turkish));
            Assert.AreEqual("en", L10n.Resolve("", SystemLanguage.English));
            Assert.AreEqual("en", L10n.Resolve("", SystemLanguage.Japanese));
            Assert.AreEqual("tr", L10n.Resolve("tr", SystemLanguage.English));
            Assert.AreEqual("en", L10n.Resolve("en", SystemLanguage.Turkish));

            var screen = Object.FindAnyObjectByType<SoulForest.UI.PlayerListScreen>();
            var overlay = Object.FindAnyObjectByType<SoulForest.UI.SessionOverlayUI>();
            string previous = L10n.Preference;
            R.Call(screen, "SetShopOpen", true);
            yield return null;
            overlay.ToggleSettings();
            try
            {
                foreach (int index in new[] { 2, 1, 2, 0 })
                {
                    var panel = overlay.Root;
                    panel.Q<DropdownField>("language").index = index;
                    string expected = index == 2 ? "en" : index == 1 ? "tr" : "";
                    bool english = L10n.Resolve(expected, Application.systemLanguage) == "en";
                    string label = english ? "Language" : "Dil";
                    for (int frame = 0; frame < 120 && panel.Q<DropdownField>("language").label != label; frame++)
                        yield return null;
                    Assert.IsTrue(SoulForest.UI.UIPointer.SettingsOpen);
                    Assert.AreEqual(expected, L10n.Preference);
                    Assert.AreEqual(english, L10n.English);
                    Assert.AreEqual(label, panel.Q<DropdownField>("language").label);
                    Assert.AreEqual(english ? "Master volume" : "Genel ses", panel.Q<Slider>().label);
                    Assert.AreEqual(english ? "Back to shop" : "Mağazaya dön", panel.Q<Button>("settings-close").text);
                    Assert.AreEqual(english ? "Glass Cannon" : "Camdan Top", L10n.T(AugmentCatalog.Cards[21].Name));
                    Assert.AreEqual(english ? "−26% E cooldown" : "−%26 E bekleme süresi", AugmentCatalog.Cards[18].Effects[0].Text);
                }
            }
            finally
            {
                L10n.Select(previous);
                overlay.CloseSettings();
                R.Call(screen, "SetShopOpen", false);
            }
        }

        [UnityTest]
        public IEnumerator ShopOwnsGearAndReleasesCursorOnlyWhileOpen()
        {
            var screen = Object.FindAnyObjectByType<SoulForest.UI.PlayerListScreen>();
            var overlay = Object.FindAnyObjectByType<SoulForest.UI.SessionOverlayUI>();
            Assert.IsNotNull(screen);
            Assert.IsNotNull(overlay);
            Assert.IsFalse(SoulForest.UI.UIPointer.PanelOpen);
            Assert.IsFalse(Cursor.visible);
            overlay.ToggleSettings();
            Assert.IsFalse(SoulForest.UI.UIPointer.SettingsOpen);
            R.Call(screen, "SetShopOpen", true);
            yield return null;
            yield return null;
            var gear = R.Get<UnityEngine.UIElements.Button>(overlay, "gear");
            Assert.AreEqual(UnityEngine.UIElements.DisplayStyle.Flex, gear.resolvedStyle.display);
            var icon = gear.resolvedStyle.backgroundImage;
            Assert.IsTrue(icon.texture != null || icon.sprite != null);
            var scale = Screen.width / gear.panel.visualTree.worldBound.width;
            Assert.IsTrue((bool)R.Call(overlay, "GearContains", gear.worldBound.center * scale));
            Assert.IsFalse((bool)R.Call(overlay, "GearContains", new Vector2(Screen.width / 2, Screen.height / 2)));
            Assert.IsTrue(Cursor.visible);
            overlay.ToggleSettings();
            Assert.IsTrue(SoulForest.UI.UIPointer.SettingsOpen);
            overlay.CloseSettings();
            Assert.IsTrue(SoulForest.UI.UIPointer.PanelOpen);
            R.Call(screen, "SetShopOpen", false);
            Assert.IsFalse(Cursor.visible);
            R.Call(screen, "SetShopOpen", true);
            overlay.ToggleSettings();
            Fight();
            yield return null;
            Assert.IsFalse(SoulForest.UI.UIPointer.PanelOpen);
            Assert.IsFalse(Cursor.visible);
            Calm();
            yield return null;
            Assert.IsFalse(Cursor.visible);
            Assert.IsFalse(SoulForest.UI.UIPointer.PanelOpen);
        }

        [Test]
        public void WeaponRosterHasIconsAndPassives()
        {
            var kinds = System.Enum.GetValues(typeof(WeaponKind)).Cast<WeaponKind>().Where(w => w != WeaponKind.None).ToArray();
            Assert.AreEqual(9,kinds.Length);
            foreach (var w in kinds)
            {
                Assert.IsNotEmpty(Weapons.Passive(w));
                Assert.IsNotEmpty(Weapons.Ability(w));
                Assert.IsNotNull(Resources.Load<Texture2D>("WeaponIcons/" + Weapons.Name(w)), Weapons.Name(w));
            }
            Assert.IsNotNull(Resources.Load<Material>("VoidCore"));
        }

        static void EquipForTest(WeaponKind kind)
        {
            R.NV<CharacterClass>(K,"character").Value = Weapons.ClassOf(kind);
            R.NV<WeaponKind>(K,"weapon").Value = kind;
            R.NV<double>(K,"shieldEnd").Value = R.NV<double>(K,"slamReady").Value = 0;
            R.NV<double>(K,"spinEnd").Value = R.NV<double>(K,"chargeStarted").Value = -1;
            R.NV<double>(K,"lockEnd").Value = 0;
            R.Set(K,"swingReady",0d);
            Mana.Value = 100;
        }

        [Test]
        public void StatPanelAndDamageIncludeStackedAugments()
        {
            int Id(string name) => AugmentCatalog.ActiveIds.Single(i => AugmentCatalog.Cards[i].Name == name);
            R.NV<int>(Pr, "skillPoints").Value = 4;
            foreach (var stat in new[] { PlayerStat.Strength, PlayerStat.AbilityPower, PlayerStat.Armor, PlayerStat.HealthRegen })
                Pr.RequestUpgrade(stat);
            Give(Id("Küt Çelik"));
            Give(Id("Kuzgun Mührü"));
            Assert.AreEqual(L10n.English ? "122%" : "%122", Pr.Describe(PlayerStat.Strength));
            Assert.AreEqual(L10n.English ? "160%" : "%160", Pr.Describe(PlayerStat.AbilityPower));
            Assert.AreEqual(L10n.English ? "1/s" : "1/sn", Pr.Describe(PlayerStat.HealthRegen));
            Assert.AreEqual(1.22f, R.Get<float>(K, "strengthMultiplier"), .001f);
            Assert.AreEqual(1.60f, R.Get<float>(K, "abilityMultiplier"), .001f);
            Give(Id("Gök Mührü"));
            Give(Id("Kabuk Zırh"));
            Assert.AreEqual(L10n.English ? "46 (31%)" : "46 (%31)", Pr.Describe(PlayerStat.Armor));
            float before = K.Health;
            K.TakeDamage(30);
            Assert.AreEqual(30f * .72f / 1.05f, before - K.Health, .001f);
            Give(Id("Camdan Top"));
            Assert.AreEqual(L10n.English ? "5 (5%)" : "5 (%5)", Pr.Describe(PlayerStat.Armor));
            Give(Id("Ruh Emici"));
            before = K.Health;
            K.TakeDamage(30);
            Assert.AreEqual(30f * 1.1f / 1.05f, before - K.Health, .001f);
            Assert.AreEqual(L10n.English ? "-5 (−5%)" : "-5 (−%5)", Pr.Describe(PlayerStat.Armor));
        }

        [Test]
        public void AllNineWeaponsUseClassPowerOnce()
        {
            var original = K.Character;
            try
            {
                Fight();
                R.Set(K, "strengthMultiplier", 1.3f);
                R.Set(K, "abilityMultiplier", 1.8f);
                var shots = R.Get<IList>(K, "flying");
                foreach (var w in System.Enum.GetValues(typeof(WeaponKind)).Cast<WeaponKind>().Where(w => w != WeaponKind.None))
                {
                    EquipForTest(w);
                    float normal = Weapons.ClassOf(w) == CharacterClass.Mage ? 1.8f : 1.3f;
                    float skill = Weapons.ClassOf(w) == CharacterClass.Knight ? 1.3f : 1.8f;
                    Assert.AreEqual(normal, R.Get<float>(K, "NormalPower"), .001f, w.ToString());
                    Assert.AreEqual(skill, R.Get<float>(K, "SkillPower"), .001f, w.ToString());
                    if (w == WeaponKind.DeathScythe)
                    {
                        R.Call(K, "ThrowScythe", Vector3.forward, false);
                        Assert.AreEqual(R.Get<float>(K, "swingDamage") * 1.4f * skill, R.Get<float>(shots[0], "Damage"), .001f);
                    }
                    if (K.Character == CharacterClass.Archer)
                    {
                        float baseHit = 2 * R.Get<float>(K, "arrowDamage") * R.Get<float>(K, "WeaponBaseFactor");
                        void Shoot(float scale)
                        {
                            shots.Clear();
                            R.Set(K, "swingReady", 0d);
                            R.NV<Vector2>(K,"bowDraw").Value = new Vector2((float)Now - 2, 1);
                            R.Call(K, "ShootArrowRpc", R.Get<Camera>(K, "aimCamera").transform.forward, 1f);
                            Assert.AreEqual(baseHit * scale, R.Get<float>(shots[0], "Damage"), .001f, w.ToString());
                        }
                        Shoot(normal);
                        R.Call(K, "AttackRpc", true);
                        if (w == WeaponKind.IceBow)
                            Assert.AreEqual(baseHit * .5f * skill, R.Get<float>(R.Get<IList>(K, "impacts")[0], "Damage"), .001f);
                        else Shoot(skill);
                    }
                    shots.Clear();
                }
            }
            finally { R.NV<CharacterClass>(K,"character").Value = original; ResetPlayer(); }
        }

        [Test]
        public void CharacterBuffsUseTheirClassPower()
        {
            var original = K.Character;
            var ready = R.NV<double>(K, "shieldReady");
            double previous = ready.Value;
            try
            {
                Fight();
                R.Set(K, "strengthMultiplier", 1.3f);
                R.Set(K, "abilityMultiplier", 1.5f);
                foreach (var (weapon, seconds) in new[] { (WeaponKind.Greatsword, 10.4f), (WeaponKind.IceBow, 15f), (WeaponKind.Starwand, 12f) })
                {
                    EquipForTest(weapon);
                    ready.Value = 0;
                    R.Call(K, "UseShieldRpc");
                    Assert.AreEqual(seconds, R.NV<double>(K, "shieldEnd").Value - Now, .001f, weapon.ToString());
                }
            }
            finally
            {
                ready.Value = previous;
                R.NV<double>(K, "shieldEnd").Value = 0;
                R.NV<CharacterClass>(K, "character").Value = original;
                ResetPlayer();
            }
        }

        [Test]
        public void FlightSlowsOnlyUpwardAndLandsOnce()
        {
            var original = K.Character;
            var start = Mv.transform.position;
            try
            {
                Fight();
                EquipForTest(WeaponKind.MagicBook);
                R.Call(K, "AttackRpc", true);
                Assert.IsTrue(K.BookFlying);
                Assert.IsTrue(WD.TryGround(start, out var ground, 0f));
                Mv.Teleport(ground + Vector3.up * 5);
                void Move(float dy) => R.Call(Mv, "MovePlayer", Vector3.up * dy);
                float Height() => Mv.transform.position.y - ground.y;
                Move(1);
                Assert.AreEqual(5.75f, Height(), .01f);
                Move(-1);
                Assert.AreEqual(4.75f, Height(), .01f);
                for (int i = 0; i < 90; i++) Move(.5f);
                Assert.That(Height(), Is.InRange(9.95f, 10.0001f));
                Move(-1);
                Assert.That(Height(), Is.InRange(8.95f, 9.0001f));
                R.Call(K, "CancelPower");
                Move(-11);
                Assert.IsTrue(Mv.IsGrounded);
                var dust = GameObject.Find("Landing dust");
                Assert.IsNotNull(dust);
                Assert.Greater(dust.GetComponentInChildren<ParticleSystem>().particleCount, 0);
                Move(-.05f);
                Assert.AreEqual(1, Object.FindObjectsByType<ParticleSystem>()
                    .Count(ps => ps.transform.parent && ps.transform.parent.name == "Landing dust"));
            }
            finally { Mv.Teleport(start); R.NV<CharacterClass>(K, "character").Value = original; ResetPlayer(); }
        }

        [Test]
        public void ScytheKeepsItsFbxDimensionsAndCutsEdgeFirst()
        {
            var original = K.Character;
            try
            {
                EquipForTest(WeaponKind.DeathScythe);
                var sword = R.Get<BroadswordMotion>(K, "sword");
                var blade = R.Get<MeshRenderer>(K, "scytheBlade").transform;
                var model = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Weapons/Death Scythe.fbx");
                Assert.Less(Vector3.Distance(model.transform.localScale, blade.lossyScale), .002f);
                var camera = R.Get<Camera>(K, "aimCamera").transform;
                foreach (var cut in new[] { SwordStrike.LeftCut, SwordStrike.RightCut })
                {
                    for (int frame = 0; frame <= 54; frame++)
                    {
                        sword.SampleScythe(cut, frame * .01f);
                        var hand = camera.InverseTransformPoint(sword.transform.position);
                        Assert.Less(Mathf.Abs(hand.x), .4f);
                        Assert.That(hand.z, Is.InRange(.23f, .86f));
                        Assert.Less(Vector3.Distance(sword.transform.position, blade.TransformPoint(new Vector3(.0018f, 0, .0128f))), .002f);
                    }
                    Vector3 previous = default;
                    for (int step = -4; step <= 4; step++)
                    {
                        sword.SampleScythe(cut, BroadswordMotion.ScytheImpact + step * .01f);
                        var point = blade.TransformPoint(new Vector3(0, 0, .0182f));
                        if (step == 0)
                            Assert.Less(Vector3.Angle(camera.forward, point - camera.position), 1f);
                        if (step > -4)
                        {
                            var travel = (point - previous).normalized;
                            var cuttingSide = blade.TransformDirection(new Vector3(-.3f, 0, -.954f));
                            Assert.Greater(Vector3.Dot(travel, cuttingSide), .8f, cut.ToString());
                            Assert.Greater(Vector3.Dot(travel, camera.right) * (cut == SwordStrike.RightCut ? 1 : -1), .7f);
                        }
                        previous = point;
                    }
                }
            }
            finally { R.NV<CharacterClass>(K, "character").Value = original; ResetPlayer(); }
        }

        [Test]
        public void AbilityIconsCoverAllClassesAndWeapons()
        {
            var atlas = Resources.Load<Texture2D>("AbilityCrests");
            Assert.IsNotNull(atlas);
            Assert.AreEqual(atlas.width, atlas.height);
            var hud = K.GetComponent<SoulForest.UI.KnightHud>();
            var keys = new System.Collections.Generic.HashSet<int>();
            foreach (var role in new[] { CharacterClass.Knight, CharacterClass.Mage, CharacterClass.Archer })
                keys.Add((int)R.Call(hud, "CharacterCrest", role));
            foreach (var w in System.Enum.GetValues(typeof(WeaponKind)).Cast<WeaponKind>().Where(w => w != WeaponKind.None))
                keys.Add((int)R.Call(hud, "WeaponCrest", w));
            CollectionAssert.AreEquivalent(Enumerable.Range(0, 12), keys);
        }

        [Test]
        public void MeleeEffectsAndFirstPersonSpin()
        {
            var original = K.Character;
            try
            {
                Fight();
                var cam = R.Get<Camera>(K,"aimCamera").transform;
                var origin = K.transform.position + Vector3.up * .95f;
                Enemy(0).transform.position = origin + cam.forward * 1.6f;
                Enemy(1).transform.position = origin + cam.forward * 1.8f;
                Physics.SyncTransforms();
                EquipForTest(WeaponKind.Katana);
                Assert.AreEqual(10f, (float)R.Call(K,"Cooldown",12f,AugStat.QHaste), .001f);
                EquipForTest(WeaponKind.Greatsword);
                Assert.AreEqual(12f, (float)R.Call(K,"Cooldown",12f,AugStat.QHaste), .001f);
                R.Call(K,"ApplyHit",false);
                Assert.AreEqual(.2,R.Get<double>(Enemy(0),"rootedUntil")-Now,.001);
                var before = cam.localPosition;
                R.Call(K,"AttackRpc",true);
                R.Call(K,"LateUpdateSpin");
                Assert.IsTrue(K.Spinning);
                Assert.IsFalse(K.ThirdPersonActive);
                Assert.AreEqual(before,cam.localPosition);
                EquipForTest(WeaponKind.DeathScythe);
                Health.Value = 50;
                R.Call(K,"AttackRpc",true);
                Assert.AreEqual(5,K.PowerLeft,.001f);
                R.Call(K,"UpdateScytheGlow");
                var blade = R.Get<MeshRenderer>(K,"scytheBlade");
                Assert.IsTrue(blade.gameObject.activeInHierarchy && blade.HasPropertyBlock());
                R.Call(K,"AttackRpc",false);
                R.Set(K,"pendingImpact",false);
                R.Call(K,"ApplyHit",false);
                Assert.AreEqual(52,Health.Value);
                Assert.AreEqual(1,R.Get<IList>(K,"flying").Count);
                R.Call(K,"SimulateArrows",.18f);
                Assert.AreEqual(52,Health.Value);
            }
            finally { R.NV<double>(K,"spinEnd").Value=-1; R.NV<CharacterClass>(K,"character").Value=original; ResetPlayer(); }
        }

        [Test]
        public void BowPayloadsAndOneShotCharge()
        {
            var original = K.Character;
            var shots = R.Get<IList>(K,"flying");
            try
            {
                Fight();
                var cam = R.Get<Camera>(K,"aimCamera").transform;
                Enemy(0).transform.position=cam.position+cam.forward*4;
                Physics.SyncTransforms();
                foreach(var w in new[] { WeaponKind.IceBow, WeaponKind.InfernalBow, WeaponKind.VoidBow })
                {
                    EquipForTest(w);
                    R.Call(K,"AttackRpc",true);
                    if (w == WeaponKind.IceBow) Assert.AreEqual(3,R.Get<IList>(K,"impacts").Count);
                    if (w == WeaponKind.InfernalBow) Assert.AreEqual(5,K.PowerLeft,.001f);
                    if (w == WeaponKind.VoidBow)
                    {
                        R.Call(K,"BeginBowDrawRpc"); R.Call(K,"CancelBowDrawRpc");
                        Assert.IsTrue(K.VoidReady);
                    }
                    R.Call(K,"BeginBowDrawRpc");
                    R.NV<Vector2>(K,"bowDraw").Value = new Vector2((float)Now-2,1);
                    R.Call(K,"ShootArrowRpc",cam.forward,1f);
                    Assert.IsFalse(K.VoidReady);
                    Assert.AreEqual(1,shots.Count);
                    R.Call(K,"SimulateArrows",.15f);
                    if (w == WeaponKind.IceBow) Assert.Greater(R.Get<double>(Enemy(0),"chilledUntil"),Now);
                    if (w == WeaponKind.InfernalBow) Assert.IsNotEmpty(R.Get<IList>(K,"burns"));
                    if (w == WeaponKind.VoidBow)
                    {
                        var wells = R.Get<IList>(K,"wells");
                        Assert.IsTrue(R.Get<bool>(wells[0],"Big"));
                        R.Set(K,"swingReady",0d);
                        R.Call(K,"BeginBowDrawRpc");
                        R.NV<Vector2>(K,"bowDraw").Value = new Vector2((float)Now-2,1);
                        R.Call(K,"ShootArrowRpc",cam.forward,1f);
                        R.Call(K,"SimulateArrows",.15f);
                        Assert.IsFalse(R.Get<bool>(wells[1],"Big"));
                    }
                    shots.Clear();
                }
            }
            finally { R.NV<CharacterClass>(K,"character").Value=original; ResetPlayer(); }
        }

        [Test]
        public void MageFlightCycleBarrageMeteorsAndXp()
        {
            var original = K.Character;
            var cam = R.Get<Camera>(K,"aimCamera").transform;
            var rotation = cam.rotation;
            try
            {
                Fight();
                EquipForTest(WeaponKind.MagicBook);
                R.Call(K,"AttackRpc",true);
                Assert.AreEqual(10,K.PowerLeft,.001f);
                Assert.IsTrue(K.BookFlying && !K.SlamLocked);
                R.Set(K, "strengthMultiplier", 1.2f);
                R.Set(K, "abilityMultiplier", 1.6f);
                cam.rotation = Quaternion.LookRotation(Vector3.down,Vector3.forward);
                var stars = R.Get<IList>(K,"stars");
                foreach(int count in new[]{1,2,3,1})
                {
                    R.Set(K,"swingReady",0d);
                    R.Call(K,"AttackRpc",false);
                    Assert.AreEqual(count,stars.Count);
                    Assert.AreEqual(R.Get<float>(K,"starDamage") * 1.6f, R.Get<float>(stars[0],"Damage"), .001f);
                    stars.Clear();
                }
                EquipForTest(WeaponKind.BlazingWand);
                Assert.IsFalse(K.BookFlying);
                R.Call(K,"AttackRpc",true);
                R.Set(K,"nextMeteor",0d);
                R.Call(K,"TickWeaponPowers");
                Assert.IsTrue(K.BarrageActive);
                Assert.AreEqual(1,R.Get<IList>(K,"flying").Count);
                Assert.IsNotEmpty(R.Get<IList>(K,"impacts"));
                float bolt = R.Get<float>(K,"boltDamage") * 1.6f;
                Assert.AreEqual(bolt * 1.45f, R.Get<float>(R.Get<IList>(K,"flying")[0],"Damage"), .001f);
                Assert.AreEqual(bolt * 1.65f, R.Get<float>(R.Get<IList>(K,"impacts")[0],"Damage"), .001f);
                Assert.AreEqual(.45 * 1.3 / 6,R.Get<double>(K,"nextVolley")-Now,.001);
                EquipForTest(WeaponKind.Starwand);
                Assert.IsFalse(K.BarrageActive);
                R.Call(K, "LaunchSpell", true);
                Assert.AreEqual(bolt, R.Get<float>(R.Get<IList>(K,"flying")[1],"Damage"), .001f);
                int xp = W.Xp;
                W.ServerAdd(0,100);
                Assert.AreEqual(120,W.Xp-xp);
            }
            finally { cam.rotation=rotation; R.NV<CharacterClass>(K,"character").Value=original; ResetPlayer(); }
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
            CollectionAssert.AreEqual(new[] { "Greatsword", "Blazing Wand", "Ice Bow" },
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
                R.NV<double>(K, "shieldEnd").Value = R.NV<double>(K, "powerEnd").Value = 0;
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
                weapon.Value = WeaponKind.Greatsword;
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
                foreach (var (kind, cost) in new[] { (WeaponKind.BlazingWand, 5f), (WeaponKind.Starwand, 4f), (WeaponKind.MagicBook, 12f) })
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
                    if (kind == WeaponKind.BlazingWand)
                    {
                        Mana.Value = 10f;
                        R.Set(K, "fireAt", Now - .001);
                        R.Call(K, "TickSpells");
                        Assert.AreEqual(10f, Mana.Value);
                    }
                    Assert.AreEqual(1, kind == WeaponKind.MagicBook ? stars.Count : shots.Count);
                    shots.Clear();
                    stars.Clear();
                }
                weapon.Value = WeaponKind.BlazingWand;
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
                R.NV<WeaponKind>(K, "weapon").Value = WeaponKind.BlazingWand;
                R.Call(K, "CastWand", false);
                Assert.AreEqual(0, shots.Count);
                R.Set(K, "fireAt", Now - .001);
                R.Call(K, "TickSpells");
                Assert.AreEqual(1, shots.Count);
                R.Call(K, "SimulateArrows", .3f);
                Assert.AreEqual(29f, 5000-Hp(a).Value, .01f);
                Assert.AreEqual(11.6f, 5000-Hp(b).Value, .01f);
                Assert.AreEqual(K.MaxMana - 5, Mana.Value, .001f);

                R.NV<WeaponKind>(K, "weapon").Value = WeaponKind.Starwand;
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
                // A normal tap keeps the low draw tier with Multishot.
                Give(71); // İkiz Tüy
                R.Call(K, "HandleBowButton", true, false); // one-frame tap
                Assert.AreEqual(2, shots.Count);
                foreach (var shot in shots)
                {
                    Assert.AreEqual(10f, R.Get<float>(shot, "Remaining"), .001f);
                    Assert.AreEqual(16.2f, R.Get<float>(shot, "Speed"), .001f);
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
                R.NV<double>(K, "powerEnd").Value = 0;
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
                foreach (var kind in new[] { WeaponKind.IceBow, WeaponKind.InfernalBow, WeaponKind.VoidBow })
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
                    Assert.AreEqual(kind == WeaponKind.InfernalBow ? .96f : kind == WeaponKind.VoidBow ? .52f : .8f, draw.y, .001f);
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
            Assert.IsTrue(K.Owns(WeaponKind.Greatsword), "Başlangıç silahı Mevcut değil.");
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

            K.ShopWeaponRpc(WeaponKind.Greatsword); // owned: equip for free
            yield return null;
            Assert.AreEqual(WeaponKind.Greatsword, K.Weapon, "Sahip olunan silah kuşanılmadı.");
            Assert.IsTrue(K.Owns(WeaponKind.Katana), "Kuşanılmayan silah elden çıktı.");

            int up = K.UpgradePrice(WeaponKind.Greatsword);
            R.NV<int>(W, "gold").Value = up;
            K.UpgradeWeaponRpc(WeaponKind.Greatsword);
            yield return null;
            Assert.AreEqual(2, K.WeaponLevel(WeaponKind.Greatsword), "Yükseltme olmadı.");
            Assert.AreEqual(0, W.Gold);
            Assert.AreEqual(1, K.WeaponLevel(WeaponKind.Katana), "Seviye başka silaha geçti.");

            // Level 5 is the top: no price, no more upgrades.
            R.NV<int>(W, "gold").Value = 100000;
            for (int i = 0; i < 6; i++) { K.UpgradeWeaponRpc(WeaponKind.Greatsword); yield return null; }
            Assert.AreEqual(WeaponShop.MaxLevel, K.WeaponLevel(WeaponKind.Greatsword));
            Assert.AreEqual(-1, K.UpgradePrice(WeaponKind.Greatsword));
            Assert.AreEqual(WeaponKind.DeathScythe, WeaponShop.At(CharacterClass.Knight, 2));
            Assert.AreEqual(WeaponKind.InfernalBow, WeaponShop.At(CharacterClass.Archer, 1));
            Assert.AreEqual(WeaponKind.VoidBow, WeaponShop.At(CharacterClass.Archer, 2));
            Assert.AreEqual(WeaponKind.Starwand, WeaponShop.At(CharacterClass.Mage, 2));
        }
    }
}
