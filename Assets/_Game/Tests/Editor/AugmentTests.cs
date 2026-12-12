using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Walogamejam.Economy;
using Walogamejam.Network;
using static Walogamejam.Tests.Arena;

namespace Walogamejam.Tests
{
    // Augment tests (CONTRACTS "Eklenti testleri"). Editor only (Editor folder: never in a build). They enter Play Mode once in
    // ForestArena (solo host), then for every card: the plus and minus readings move as the card says, a short wave runs
    // without errors; 3 stacked copies run without errors; 500 draws per class stay in the class filter.
    // Unity Test Framework fails a test on any unexpected error log or exception. Report: Temp/AugmentTestReport.tsv.
    public sealed class AugmentTests
    {
        static readonly string ReportPath = Path.Combine(Application.dataPath, "..", "Temp", "AugmentTestReport.tsv");
        string sceneBefore;

        static IEnumerable<int> CardIds => Enumerable.Range(0, AugmentCatalog.Cards.Length);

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
                Assert.AreEqual(3 * card.Effects.Where(e => e.Stat == stat).Sum(e => e.Value), W.Bonus(stat), $"{card.Name}: {stat} 3 kopya toplamı");
            yield return SimulateWave(2f);
        }

        [UnityTest]
        public IEnumerator DrawsFitClass([Values(CharacterClass.Knight, CharacterClass.Archer, CharacterClass.Mage)] CharacterClass character)
        {
            var nv = R.NV<CharacterClass>(K, "character");
            var original = nv.Value;
            try
            {
                nv.Value = character;
                yield return null;
                var allowed = character switch
                {
                    CharacterClass.Archer => AugClass.Archer | AugClass.ArrowUser,
                    CharacterClass.Mage => AugClass.Mage,
                    _ => AugClass.Knight,
                };
                var seen = new HashSet<int>();
                for (int i = 0; i < 500; i++)
                {
                    int id = (int)R.Call(W, "RandomUnused", -1);
                    Assert.That(id, Is.InRange(0, AugmentCatalog.Cards.Length - 1), $"{character}: çekiliş boş döndü");
                    var card = AugmentCatalog.Cards[id];
                    Assert.IsTrue(card.Classes == AugClass.Any || (card.Classes & allowed) != 0, $"{character} için uygun olmayan kart: {card.Name} ({card.Classes})");
                    seen.Add(id);
                }
                bool arrowCard = seen.Any(id => (AugmentCatalog.Cards[id].Classes & AugClass.ArrowUser) != 0);
                Assert.AreEqual(character == CharacterClass.Archer, arrowCard, $"{character}: ok kartı görünürlüğü");
                File.AppendAllText(ReportPath, $"-\tÇekiliş {character}\t-\t500 çekiliş\t-\t{seen.Count} farklı kart\tOK\t\n");
            }
            finally { nv.Value = original; }
        }

        // Knight with Ok Fırtınası gets the arrow cards too.
        [UnityTest]
        public IEnumerator ArrowCardsWithNova()
        {
            Give(Array.FindIndex(AugmentCatalog.Cards, c => c.Effects.Any(e => e.Stat == AugStat.ArrowNova)));
            yield return null;
            bool arrowCard = false;
            for (int i = 0; i < 500; i++)
                arrowCard |= (AugmentCatalog.Cards[(int)R.Call(W, "RandomUnused", -1)].Classes & AugClass.ArrowUser) != 0;
            Assert.IsTrue(arrowCard, "Ok Fırtınası olan Knight ok kartı çekemedi.");
        }

        static Probe Probe(AugEffect e) => AugmentProbes.All[AugmentProbes.KeyOf(e)];
    }

    // Catalog checks that need no Play Mode.
    public sealed class AugmentCatalogTests
    {
        [Test]
        public void NamesAreUnique()
        {
            var dupes = AugmentCatalog.Cards.GroupBy(c => c.Name.Trim().ToLowerInvariant()).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Assert.IsEmpty(dupes, "Aynı isimli kartlar: " + string.Join(", ", dupes));
        }

        [Test]
        public void EveryEffectHasIconAndText()
        {
            var skin = typeof(AugmentCatalog).Assembly.GetType("Walogamejam.UI.ShopSkin");
            var kindOf = skin.GetMethod("KindOf", new[] { typeof(AugStat) });
            var art = Walogamejam.UI.ShopArt.Get;
            Assert.IsNotNull(art, "ShopArt asset yüklenmedi.");
            foreach (var card in AugmentCatalog.Cards)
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
