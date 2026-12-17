using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using SoulForest.Economy;
using SoulForest.Network;
using static SoulForest.Tests.Arena;

namespace SoulForest.Tests
{
    // Augment tests (CONTRACTS "Eklenti testleri"). Editor only (Editor folder: never in a build). They enter Play Mode once in
    // ForestArena (solo host), then for every card: the plus and minus readings move as the card says, a short wave runs
    // without errors; 3 stacked copies run without errors; all classes share one draw pool.
    // Unity Test Framework fails a test on any unexpected error log or exception. Report: Temp/AugmentTestReport.tsv.
    public sealed class AugmentTests
    {
        static readonly string ReportPath = Path.Combine(Application.dataPath, "..", "Temp", "AugmentTestReport.tsv");
        string sceneBefore;

        static IEnumerable<int> CardIds => AugmentCatalog.ActiveIds;

        [OneTimeSetUp]
        public void StartReport()
        {
            sceneBefore = EditorSceneManager.GetActiveScene().path;
            File.WriteAllText(ReportPath, "id\tkart\työn\tstat\tönce\tsonra\tsonuç\tnot\n");
        }

        [UnityOneTimeTearDown]
        public IEnumerator CloseArena()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
            if (!string.IsNullOrEmpty(sceneBefore) && EditorSceneManager.GetActiveScene().path != sceneBefore) EditorSceneManager.OpenScene(sceneBefore);
        }

        // The runner leaves Play Mode after every test, so each test gets its own fresh solo session.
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
        }

        [UnityTest]
        public IEnumerator Effects([ValueSource(nameof(CardIds))] int id)
        {
            var card = AugmentCatalog.Cards[id];
            var effects = card.Effects;
            var before = new float[effects.Length];
            var after = new float[effects.Length];
            foreach (var e in effects) AugmentProbes.Prepare(e);
            for (int i = 0; i < effects.Length; i++)
                yield return Probe(effects[i]).Measure(v => before[i] = v);

            Give(id);
            yield return null;
            for (int i = 0; i < effects.Length; i++)
                yield return Probe(effects[i]).Measure(v => after[i] = v);

            var failures = new List<string>();
            for (int i = 0; i < effects.Length; i++)
            {
                var e = effects[i];
                var probe = Probe(e);
                int expected = AugmentProbes.Expected(e, probe);
                int seen = Math.Sign(Mathf.Round((after[i] - before[i]) * 1000f));
                bool ok = seen == expected;
                File.AppendAllText(ReportPath, $"{id}\t{card.Name}\t{(e.Negative ? "eksi" : "artı")}\t{e.Stat} {e.Value}\t{before[i]:0.###}\t{after[i]:0.###}\t{(ok ? "OK" : "HATA")}\t{probe.Note}\n");
                if (!ok) failures.Add($"{(e.Negative ? "eksi" : "artı")} {e.Stat} {e.Value}: {before[i]:0.###} -> {after[i]:0.###} (beklenen yön {expected})");
            }

            yield return SimulateWave();
            Assert.IsEmpty(failures, $"{card.Name}: " + string.Join("; ", failures));
        }

        [UnityTest]
        public IEnumerator StackThree([ValueSource(nameof(CardIds))] int id)
        {
            var card = AugmentCatalog.Cards[id];
            foreach (var e in card.Effects) AugmentProbes.Prepare(e);
            Give(id, 3);
            yield return null;
            Assert.AreEqual(3, W.Copies(id), card.Name);
            foreach (var stat in card.Effects.Where(e => !e.Instant).Select(e => e.Stat).Distinct())
            {
                int total = 3 * card.Effects.Where(e => e.Stat == stat).Sum(e => e.Value);
                if (stat == AugStat.Armor)
                {
                    int rate = 3 * card.Effects.Where(e => e.Stat == stat).Sum(e => e.ArmorRate);
                    total = Mathf.RoundToInt(AugmentCatalog.ArmorBonus(rate));
                }
                Assert.AreEqual(total, W.Bonus(stat), $"{card.Name}: {stat} 3 kopya toplamı");
            }
            yield return SimulateWave(2f);
        }

        [UnityTest]
        public IEnumerator DrawsUseSharedPool([Values(CharacterClass.Knight, CharacterClass.Archer, CharacterClass.Mage)] CharacterClass character)
        {
            var nv = R.NV<CharacterClass>(K, "character");
            var original = nv.Value;
            try
            {
                nv.Value = character;
                yield return null;
                var pool = (List<int>)R.Call(W, "Pool", -1);
                CollectionAssert.AreEquivalent(AugmentCatalog.ActiveIds, pool, character.ToString());
                Assert.AreEqual(63, pool.Count);
            }
            finally { nv.Value = original; }
        }

        [Test]
        public void SizeChangesReachAndProjectilesWithoutExtendingFlight()
        {
            float range = K.KatanaWaveRange;
            float halfWidth = K.KatanaWaveHalfWidth;
            Give(2);  // Ufuk Çentiği
            Give(58); // Dev Kesici
            Assert.AreEqual(1.65f, R.Get<float>(K, "MeleeScale"), .001f);
            Assert.AreEqual(range, K.KatanaWaveRange);
            Assert.AreEqual(halfWidth * 1.65f, K.KatanaWaveHalfWidth, .001f);
            var start = W.transform.position + Vector3.up * 30;
            R.Call(K, "ServerSpawnArrow", start, Vector3.forward, 30f, 5f, 10f, true);
            var shots = R.Get<IList>(K, "flying");
            var shot = shots[shots.Count - 1];
            Assert.AreEqual(.05f * 1.65f, R.Get<float>(shot, "Radius"), .001f);
            Assert.AreEqual(5f, R.Get<float>(shot, "Remaining"));
            var view = R.Get<IDictionary>(K, "arrowViews")[R.Get<int>(shot, "Id")];
            var original = ((GameObject)R.Get(K, "arrowPrefab")).transform.localScale;
            Assert.AreEqual(original.x * 1.65f, R.Get<Transform>(view, "Body").localScale.x, .001f);
            // A small obstacle just outside the normal arrow's path must stop this one.
            var obstacle = new GameObject("Arrow test");
            try
            {
                obstacle.transform.position = start + Vector3.forward * 2f + Vector3.right * .08f;
                obstacle.AddComponent<SphereCollider>().radius = .01f;
                Physics.SyncTransforms();
                R.Call(K, "SimulateArrows", .1f);
                Assert.IsEmpty(shots);
            }
            finally { UnityEngine.Object.DestroyImmediate(obstacle); }
        }

        static Probe Probe(AugEffect e) => AugmentProbes.All[AugmentProbes.KeyOf(e)];
    }

    // Catalog checks that need no Play Mode.
    public sealed class AugmentCatalogTests
    {
        [Test]
        public void ReviewedCardsKeepTheirIdsAndCooldownMath()
        {
            int[] removed = { 2, 4, 10, 12, 16, 27, 28, 30, 39, 49, 58, 60, 74 };
            CollectionAssert.AreEqual(Enumerable.Range(0, 76).Where(i => !removed.Contains(i + 1)), AugmentCatalog.ActiveIds);
            foreach (int id in AugmentCatalog.ActiveIds)
            {
                var c = AugmentCatalog.Cards[id];
                Assert.AreEqual(AugClass.Any, c.Classes, c.Name);
                Assert.IsFalse(c.Single, c.Name);
                Assert.IsFalse(c.Effects.Any(e => e.Stat == AugStat.Range), c.Name);
            }
            Assert.AreEqual("Camdan Top", AugmentCatalog.Cards[21].Name);
            Assert.AreEqual(20, AugmentCatalog.Cards[34].Effects[0].Value);
            CollectionAssert.AreEqual(new[] { 50, -20 }, AugmentCatalog.Cards[16].Effects.Select(e => e.Value));
            Assert.AreEqual(L10n.English ? "−26% E cooldown" : "−%26 E bekleme süresi", AugmentCatalog.Cards[18].Effects[0].Text);
            Assert.AreEqual(L10n.English ? "+18% Q cooldown" : "+%18 Q bekleme süresi", AugmentCatalog.Cards[18].Effects[1].Text);
            Assert.AreEqual(10f / 1.57f, 10f * AugmentCatalog.CooldownFactor(35 + 22), .0001f);
        }

        [Test]
        public void ArmorCardsShowRoundedPointsAndPreserveDamage()
        {
            foreach (var (name, points, rate) in new[]
            {
                ("Gök Mührü", 9, 8), ("Kabuk Zırh", 25, 20), ("Ruh Emici", -9, -10),
                ("Vampir Sarmaşığı", -9, -10), ("Camdan Top", -22, -28), ("Altın Yarığı", -15, -18)
            })
            {
                var armor = AugmentCatalog.Cards.Single(c => c.Name == name).Effects.Single(e => e.Stat == AugStat.Armor);
                Assert.AreEqual(points, armor.Value, name);
                Assert.AreEqual(rate, armor.ArmorRate, name);
                StringAssert.DoesNotContain("%", armor.Text);
                foreach (int trained in new[] { 0, 5, 100, 900 })
                {
                    float total = trained + AugmentCatalog.ArmorBonus(rate, trained);
                    Assert.AreEqual((100f - rate) / (100f + trained), 100f / (100f + total), .00001f, name);
                }
            }
            Assert.AreEqual(900, AugmentCatalog.ArmorBonus(120));
        }

        [Test]
        public void NamesAreUnique()
        {
            var dupes = AugmentCatalog.ActiveIds.Select(i => AugmentCatalog.Cards[i]).GroupBy(c => c.Name.Trim().ToLowerInvariant()).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Assert.IsEmpty(dupes, "Aynı isimli kartlar: " + string.Join(", ", dupes));
        }

        [Test]
        public void AugmentColorsSeparateStatsFromBenefitsAndCosts()
        {
            var skin = typeof(AugmentCatalog).Assembly.GetType("SoulForest.UI.ShopSkin");
            var rich = skin.GetMethod("EffectRich");
            string Format(AugStat stat, int value, bool negative) =>
                (string)rich.Invoke(null, new object[] { new AugEffect(stat, value, negative) });

            var armor = Format(AugStat.Armor, 18, false);
            StringAssert.Contains("<color=#7CFF7C>18</color>", armor);
            StringAssert.Contains(L10n.English ? "<color=#FFD24A>armor</color> increase" : "<color=#FFD24A>zırh</color> artışı", armor);
            var health = Format(AugStat.HealthPct, -18, true);
            StringAssert.Contains(L10n.English ? "<color=#FF7C7C>−18%</color>" : "<color=#FF7C7C>−%18</color>", health);
            StringAssert.Contains(L10n.English ? "<color=#81E995>max health</color> decrease" : "<color=#81E995>azami can</color> düşüşü", health);
            StringAssert.Contains(L10n.English ? "<color=#74BEFF>max mana</color>" : "<color=#74BEFF>azami mana</color>", Format(AugStat.Mana, -8, true));
            StringAssert.Contains(L10n.English ? "<color=#7CFF7C>−20%</color>" : "<color=#7CFF7C>−%20</color>", Format(AugStat.Cooldown, -20, false));
            StringAssert.Contains(L10n.English ? "<color=#FF7C7C>20%</color>" : "<color=#FF7C7C>%20</color>", Format(AugStat.EnemyHealth, 20, true));
        }

        [Test]
        public void EveryEffectHasIconAndText()
        {
            var skin = typeof(AugmentCatalog).Assembly.GetType("SoulForest.UI.ShopSkin");
            var kindOf = skin.GetMethod("KindOf", new[] { typeof(AugStat) });
            var art = SoulForest.UI.ShopArt.Get;
            Assert.IsNotNull(art, "ShopArt asset yüklenmedi.");
            foreach (var card in AugmentCatalog.ActiveIds.Select(i => AugmentCatalog.Cards[i]))
            {
                Assert.IsNotEmpty(card.Effects, card.Name);
                foreach (var e in card.Effects)
                {
                    Assert.IsNotEmpty(e.Text, $"{card.Name}: {e.Stat} açıklaması boş");
                    string kind = kindOf.Invoke(null, new object[] { e.Stat }).ToString();
                    Texture2D icon = kind switch
                    {
                        "Attack" => art.swordIcon,
                        "Defense" => art.shieldIcon,
                        "Ability" => art.abilityIcon,
                        "Gold" => art.goldIcon,
                        "Xp" => art.xpIcon,
                        "Health" => art.healthIcon,
                        "Regen" => art.regenIcon,
                        "Bank" => art.bankIcon,
                        "Mana" => art.manaIcon,
                        _ => null,
                    };
                    Assert.IsNotNull(icon, $"{card.Name}: {e.Stat} için ikon yok ({kind})");
                }
            }
        }

        [Test]
        public void EveryStatHasProbe()
        {
            var missing = Enum.GetValues(typeof(AugStat)).Cast<AugStat>().Where(s => !AugmentProbes.All.ContainsKey(s.ToString())).ToList();
            Assert.IsEmpty(missing, "Testte ölçümü olmayan AugStat (AugmentProbes.All'a ekle): " + string.Join(", ", missing));
        }
    }
}
