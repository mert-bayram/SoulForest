using System.Collections;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Walogamejam.Enemies;
using static Walogamejam.Tests.Arena;

namespace Walogamejam.Tests
{
    // Boss waves (GAME_DESIGN "Wave ve düşmanlar"): every bossEvery-th wave brings only the boss; its death kills every
    // other enemy without loot, collects every orb on the ground at once and starts the preparation phase.
    // Play Mode in ForestArena (solo host, Arena helpers), like the augment tests. Editor only.
    public sealed class BossWaveTests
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
        }

        [UnityTest]
        public IEnumerator BossWaveIsBossOnlyAndBossDeathEndsIt()
        {
            int every = R.Get<int>(WD, "bossEvery");
            Assert.AreEqual(5, every, "Boss her 5 dalgada bir gelmeli.");
            Assert.AreEqual(EnemyCatalog.BossEvery, every, "Kodeks boss sıklığı sahneyle aynı değil.");

            // Waves 4 and 6 are normal; wave 5 brings only the boss (no normals, ranged or elites).
            R.Call(WD, "StartWave", 4);
            Assert.IsFalse(WD.IsBossWave);
            Assert.Greater(R.Get<int>(WD, "toSpawn"), 0, "Normal dalgada düşman yok.");
            Calm();
            R.Call(WD, "StartWave", every);
            Assert.IsTrue(WD.IsBossWave, "5. dalga boss dalgası değil.");
            Assert.AreEqual(0, R.Get<int>(WD, "toSpawn"), "Boss dalgasında normal düşman var.");
            Assert.AreEqual(0, R.Get<int>(WD, "eliteToSpawn"), "Boss dalgasında elite var.");
            Assert.AreEqual(1, WD.EnemiesRemaining, "Boss dalgasında yalnız boss sayılmalı.");

            float until = Time.realtimeSinceStartup + 5;
            while (WD.LiveEnemies.Count == 0 && Time.realtimeSinceStartup < until) yield return null;
            Assert.AreEqual(1, WD.LiveEnemies.Count, "Boss doğmadı.");
            var boss = WD.LiveEnemies[0];
            Assert.IsTrue(boss.IsBoss);
            for (int i = 0; i < 6; i++) yield return null;
            Assert.AreEqual(1, WD.LiveEnemies.Count, "Boss'tan sonra başka düşman geldi.");

            // Leftovers for the test: two extra enemies and orbs far from the player (out of magnet range).
            var prefab = R.Get<MeleeEnemy>(WD, "prefab");
            R.Call(WD, "SpawnEnemy", prefab, false);
            R.Call(WD, "SpawnEnemy", prefab, false);
            var extras = new System.Collections.Generic.List<EnemyBase>(WD.LiveEnemies);
            extras.Remove(boss);
            Assert.AreEqual(2, extras.Count, "Ek düşmanlar doğmadı.");
            var far = W.transform.position + new Vector3(30, 0, 0);
            WD.DropLoot(far, 100, 40, false, NetworkManager.Singleton.LocalClientId);
            Assert.Greater(R.Get<IDictionary>(WD, "orbs").Count, 0);
            int gold = W.Gold;
            float xp = W.Xp;
            int bossGold = R.Get<int>(WD, "bossGoldPerPlayer");

            boss.ReceiveKnightHit(1e9f, NetworkManager.Singleton.LocalClientId);
            yield return null;
            yield return null;

            Assert.AreEqual(WavePhase.Preparation, WD.Phase, "Boss ölünce dalga bitmedi.");
            Assert.AreEqual(0, WD.EnemiesRemaining);
            Assert.AreEqual(0, WD.LiveEnemies.Count, "Kalan düşmanlar ölmedi.");
            foreach (var e in extras) Assert.IsTrue(e == null || !e.IsSpawned, "Ek düşman sahnede kaldı.");
            Assert.AreEqual(0, R.Get<IDictionary>(WD, "orbs").Count, "Yerde ganimet kaldı.");
            Assert.GreaterOrEqual(W.Gold - gold, bossGold + 100 - 1, "Boss ve yerdeki altın toplanmadı.");
            Assert.Greater(W.Xp, xp + 39, "Yerdeki ruhlar toplanmadı.");
            Assert.Greater(WaveDirector.BossDefeatedUntil, Time.unscaledTime, "Boss yenildi bildirimi çıkmadı.");

            // The extra enemies died without loot: nothing drops or arrives afterwards.
            int after = W.Gold;
            yield return Wait(1f);
            Assert.AreEqual(0, R.Get<IDictionary>(WD, "orbs").Count, "Ek düşmanlar ganimet düşürdü.");
            Assert.AreEqual(after, W.Gold, "Dalga bittikten sonra altın geldi.");

            // The next wave is a normal one again.
            R.NV<double>(WD, "phaseEnd").Value = Now;
            yield return null;
            Assert.AreEqual(every + 1, WD.Wave);
            Assert.IsFalse(WD.IsBossWave);
            Calm();
        }
    }
}
