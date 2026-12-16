using System.Collections;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using SoulForest.Enemies;
using SoulForest.Combat;
using static SoulForest.Tests.Arena;

namespace SoulForest.Tests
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

        [Test]
        public void WaveTransitionsRestoreHealthAndGrantDoubleGold()
        {
            R.Call(WD, "StartWave", 1);
            W.GoldMultiplier = 1f;
            W.XpMultiplier = 1f;
            int count = R.Get<int>(WD, "toSpawn") + R.Get<int>(WD, "eliteToSpawn");
            for (int i = 0; i < count; i++)
                R.Call(WD, "DropEnemyLoot", W.transform.position, 10f, false, W.OwnerClientId);
            Health.Value = 5;
            R.Call(WD, "EndWave");
            Assert.AreEqual(K.MaxHealth, K.Health);
            Assert.AreEqual(1000, W.Gold);
            Assert.AreEqual(count * 10, W.Xp);
            Assert.Greater(Pr.Level, 1);
            Assert.AreEqual(Pr.Level - 1, Pr.SkillPoints);

            Give(6); // Zihinden Bedene increases maximum health.
            Health.Value = 1;
            R.Call(WD, "StartWave", 2);
            Assert.AreEqual(K.MaxHealth, K.Health);
            var state = K.GetComponent<PlayerDownState>();
            Health.Value = 0;
            state.ServerRevive();
            Assert.AreEqual(K.MaxHealth * .5f, K.Health, .01f);
            Health.Value = 0;
            R.NV<float>(state, "reviveProgress").Value = .5f;
            R.Call(WD, "EndWave");
            Assert.AreEqual(K.MaxHealth, K.Health);
            Assert.AreEqual(0, state.ReviveProgress);
            Assert.IsFalse(K.IsDown);
            Assert.IsNull(SoulForest.UI.KeyBindings.PlayerMap.FindAction("Drop"));
            Assert.IsNotNull(SoulForest.UI.KeyBindings.PlayerMap.FindAction("Interact"));
        }

        MeleeEnemy SpawnBossAt(float distance)
        {
            R.Call(WD, "StartWave", 5);
            R.Set(WD, "bossPending", false);
            // The director retries when a random edge position is blocked.
            for (int i = 0; i < 12 && WD.LiveEnemies.Count == 0; i++)
                R.Call(WD, "SpawnOne", true);
            Assert.AreEqual(1, WD.LiveEnemies.Count, "No valid spawn point for the boss.");
            var boss = (MeleeEnemy)WD.LiveEnemies[0];
            PlaceBoss(boss, distance);
            return boss;
        }

        static void PlaceBoss(MeleeEnemy boss, float distance)
        {
            Assert.IsTrue(WD.TryGround(K.transform.position + Vector3.forward * distance, out var pos, boss.HalfHeight));
            boss.transform.position = pos;
        }

        [Test]
        public void SweepHitsAllTargetsInFrontAndInteractionSelectsOnlyOne()
        {
            var boss = SpawnBossAt(2);
            boss.transform.forward = Vector3.back;
            var prefab = K.GetComponent<SoulForest.Turrets.TurretPlacer>().Prefab;
            var front = Object.Instantiate(prefab, K.transform.position + Vector3.right, Quaternion.identity);
            var rear = Object.Instantiate(prefab, K.transform.position + Vector3.forward * 4, Quaternion.identity);
            front.NetworkObject.Spawn(true);
            rear.NetworkObject.Spawn(true);
            R.Set(boss, "strikeTarget", rear);
            R.Call(boss, "StrikeArea", boss.transform.position);
            Assert.Less(K.Health, K.MaxHealth);
            Assert.Less(front.Health, front.MaxHealth);
            Assert.AreEqual(rear.MaxHealth, rear.Health);
            rear.transform.position = K.transform.position + Vector3.left * 2;
            front.TakeEnemyDamage(9999);
            rear.TakeEnemyDamage(9999);
            var helper = K.GetComponent<PlayerDownState>();
            Assert.AreSame(front, R.Call(helper, "InteractionTarget"));
            R.NV<ulong>(helper, "interaction").Value = front.NetworkObjectId;
            R.Call(front, "TickRepair", .5f);
            R.Call(rear, "TickRepair", .5f);
            Assert.Greater(front.RepairProgress, 0);
            Assert.AreEqual(0, rear.RepairProgress);
            R.NV<ulong>(helper, "interaction").Value = ulong.MaxValue;
            front.NetworkObject.Despawn();
            rear.NetworkObject.Despawn();
        }

        [UnityTest]
        public IEnumerator BossStopsComboAndClosesDistanceAfterFirstSwing()
        {
            // Synthetic hit timestamps must stay above the session clock origin.
            if (Now < 1.5) yield return Wait(1.5f);
            var boss = SpawnBossAt(2);
            Assert.AreEqual(35f, R.Get<float>(boss, "bossDamage"));
            float windup = R.Get<float>(boss, "BossWindup");
            Assert.AreEqual(.48f, windup, .0001f);
            var eyes = Resources.Load<Material>("Boss/BossSurface1");
            Assert.IsTrue(eyes.IsKeywordEnabled("_EMISSION"));
            Assert.IsNotNull(eyes.GetTexture("_EmissionMap"));
            Assert.AreSame(eyes.GetTexture("_BaseMap"), eyes.GetTexture("_EmissionMap"));
            var tint = eyes.GetColor("_EmissionColor");
            Assert.Greater(tint.r, Mathf.Max(1, tint.g, tint.b));
            void Tick() => R.Call(boss, "Think", boss.transform.position, Vector3.zero);
            Tick();
            Assert.IsTrue(boss.PreparingStrike);
            Assert.AreEqual(.48, R.NV<double>(boss, "strikeAt").Value - Now, .001);
            Assert.AreEqual(3.84f, R.Get<float>(boss, "nextAttack") - Time.time, .002f);
            R.Call(boss, "UpdateStrikeMarker");
            var marker = R.Get<GameObject>(R.Get(boss, "marker"), "root");
            Assert.IsTrue(marker.activeSelf);
            Assert.IsNotNull(marker.GetComponent<MeshRenderer>().sharedMaterial);
            var start = R.NV<double>(boss, "comboStart");
            start.Value = Now - windup - .01;
            Tick();
            Assert.AreEqual(1, R.Get<int>(boss, "comboHit"));
            Assert.Less(K.Health, K.MaxHealth);
            PlaceBoss(boss, 8);
            var before = boss.transform.position;
            start.Value = Now - 2 * windup - .01;
            Tick();
            R.Call(boss, "UpdateStrikeMarker");
            Assert.Less(start.Value, 0);
            Assert.IsFalse(boss.PreparingStrike);
            Assert.IsFalse(marker.activeSelf);
            Assert.Less(boss.transform.position.z, before.z);
        }

        [UnityTest]
        public IEnumerator BossFollowUpStillHitsWhenPlayerStays()
        {
            var boss = SpawnBossAt(2);
            float timeout = Time.realtimeSinceStartup + 4;
            while (Time.realtimeSinceStartup < timeout && R.Get<int>(boss, "comboHit") < 1)
                yield return null;
            Assert.AreEqual(1, R.Get<int>(boss, "comboHit"));
            float afterFirst = K.Health;
            bool warned = false;
            while (Time.realtimeSinceStartup < timeout && R.Get<int>(boss, "comboHit") < 2)
            {
                warned |= boss.PreparingStrike;
                yield return null;
            }
            Assert.IsTrue(warned, "The second strike must be telegraphed.");
            Assert.AreEqual(2, R.Get<int>(boss, "comboHit"));
            Assert.Less(K.Health, afterFirst);
        }

        [UnityTest]
        public IEnumerator MissedSwingTracksMovingTargetBetweenAttacksButLocksDuringWarning()
        {
            if (Now < 2) yield return Wait(2f);
            var boss = SpawnBossAt(4);
            void Tick() => R.Call(boss, "Think", boss.transform.position, Vector3.zero);
            Tick();
            Assert.IsTrue(boss.PreparingStrike);
            R.Call(boss, "UpdateStrikeMarker");
            var marker = R.Get<GameObject>(R.Get(boss, "marker"), "root");
            var mesh = marker.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(9, mesh.bounds.size.x, .01f);
            foreach (var c in mesh.colors32)
                Assert.IsTrue(c.r == 255 && c.g == 0 && c.b == 0);

            // Simulate a sidestep past the first swing and beyond its damage radius.
            var start = R.NV<double>(boss, "comboStart");
            float windup = R.Get<float>(boss, "BossWindup");
            PlaceBoss(boss, -5.5f);
            start.Value = Now - (windup + .01);
            Tick();
            Assert.AreEqual(K.MaxHealth, K.Health);
            start.Value = Now - (1.5 * windup);
            var before = boss.transform.position;
            Tick();
            Assert.Greater(boss.transform.position.z, before.z);
            Assert.Greater(boss.transform.forward.z, .99f);
            Assert.IsFalse(boss.PreparingStrike);

            PlaceBoss(boss, -4);
            start.Value = Now - (2 * windup + .01);
            Tick();
            Assert.IsTrue(boss.PreparingStrike);
            var facing = boss.transform.forward;
            PlaceBoss(boss, 4);
            start.Value = Now - (2.5 * windup);
            Tick();
            Assert.AreEqual(facing, boss.transform.forward);
            Assert.IsTrue(boss.PreparingStrike);
            PlaceBoss(boss, -4);
            start.Value = Now - (3 * windup + .01);
            Tick();
            Assert.AreEqual(2, R.Get<int>(boss, "comboHit"));
            Assert.Less(K.Health, K.MaxHealth);
        }

        [Test]
        public void TeleportLocksDestinationWithoutGroundMarker()
        {
            var boss = SpawnBossAt(15);
            var pos = boss.transform.position;
            R.Call(boss, "Think", pos, Vector3.zero);
            Assert.GreaterOrEqual(R.NV<double>(boss, "specialStart").Value, 0);
            var charge = R.Get<AnimationClip>(boss, "chargeClip");
            var swing = R.Get<AnimationClip>(boss, "specialClip");
            double contact = R.NV<double>(boss, "strikeAt").Value - R.NV<double>(boss, "specialStart").Value;
            Assert.AreEqual((charge.length + swing.length * .5f) / 1.5625f, contact, .001);
            var aim = R.NV<Vector3>(boss, "teleportPoint");
            aim.Value += Vector3.right * 4;
            var destination = aim.Value;
            var deadline = R.NV<double>(boss, "strikeAt");
            deadline.Value = Now + .3;
            R.Call(boss, "Think", pos, Vector3.zero);
            R.Call(boss, "UpdateStrikeMarker");
            Assert.AreEqual(destination, aim.Value);
            Assert.IsNull(R.Get(boss, "marker"));
            deadline.Value = Now - .01;
            R.Call(boss, "Think", pos, Vector3.zero);
            Assert.IsFalse(boss.PreparingStrike);
            Assert.Less(Vector3.Distance(boss.transform.position, destination), 3);
            Assert.AreEqual(K.MaxHealth, K.Health);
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
            // Individual random spawn points can be blocked. The wave director retries too.
            for (int i = 0; i < 20 && WD.LiveEnemies.Count < 3; i++)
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

            Assert.AreEqual(1800, bossGold);
            Health.Value = 10;
            boss.ReceiveKnightHit(1e9f, NetworkManager.Singleton.LocalClientId);
            yield return null;
            yield return null;

            Assert.AreEqual(WavePhase.Preparation, WD.Phase, "Boss ölünce dalga bitmedi.");
            Assert.AreEqual(K.MaxHealth, K.Health);
            Assert.AreEqual(0, WD.EnemiesRemaining);
            Assert.AreEqual(0, WD.LiveEnemies.Count, "Kalan düşmanlar ölmedi.");
            foreach (var e in extras) Assert.IsTrue(e == null || !e.IsSpawned, "Ek düşman sahnede kaldı.");
            Assert.AreEqual(0, R.Get<IDictionary>(WD, "orbs").Count, "Yerde ganimet kaldı.");
            Assert.GreaterOrEqual(W.Gold - gold, bossGold + 100 - 1, "Boss ve yerdeki altın toplanmadı.");
            Assert.Greater(W.Xp, xp + 39, "Yerdeki ruhlar toplanmadı.");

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
