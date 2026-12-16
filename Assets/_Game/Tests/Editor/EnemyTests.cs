using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using SoulForest.Combat;
using SoulForest.Economy;
using SoulForest.Enemies;
using SoulForest.Turrets;
using static SoulForest.Tests.Arena;

namespace SoulForest.Tests
{
    // Wave scaling (count and speed per wave, speed cap), Uçan Göz and Süvari Hayalet (GAME_DESIGN "Düşmanlar").
    // Play Mode in ForestArena (solo host, Arena helpers), like the augment tests. Editor only.
    public sealed class EnemyTests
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

        [UnityTearDown]
        public IEnumerator After()
        {
            Calm();
            ResetPlayer();
            yield return null;
        }

        [UnityTest]
        public IEnumerator WitchRingHitsThenMissesAfterEscape()
        {
            var origin = W.transform.position;
            float speed = Mv.BaseRunSpeed, hp = K.Health;
            var witch = SpawnFar<RangedEnemy>("rangedPrefab", Vector3.forward * 9);
            yield return Wait(.25f);
            var cast = R.NV<double>(witch, "cast");
            Assert.Less(cast.Value, 0, "Expected a ring cast");
            double first = -cast.Value;
            Assert.AreEqual(hp, K.Health);
            yield return Wait(1.1f);
            Assert.Less(K.Health, hp);
            Assert.AreEqual(speed * .6f, Mv.BaseRunSpeed, .001f);
            hp = K.Health;
            yield return Wait(1.35f);
            Assert.Greater(-cast.Value, first);
            Vector3 center = R.NV<Vector3>(witch, "center").Value;
            Mv.Teleport(origin + Vector3.right * 5);
            yield return Wait(1.1f);
            Assert.AreEqual(center, R.NV<Vector3>(witch, "center").Value);
            Assert.AreEqual(hp, K.Health);
            Assert.AreEqual(speed, Mv.BaseRunSpeed, .001f);
            Mv.Teleport(origin);
        }

        [UnityTest]
        public IEnumerator SoulHitsExpireIndependently()
        {
            K.TakeEnemyDamage(1);
            R.Call(K, "TakeSoulHit", 0f);
            Assert.AreEqual(0, R.Get<int>(K, "SoulStacks"));
            R.Call(K, "TakeSoulHit", 1f);
            double first = Now;
            Assert.AreEqual(1, R.Get<int>(K, "SoulStacks"));
            while (Now < first + 1.2) yield return null;
            R.Call(K, "TakeSoulHit", 1f);
            double second = Now;
            Assert.AreEqual(2, R.Get<int>(K, "SoulStacks"));
            while (Now < first + 4.7) yield return null;
            Assert.AreEqual(2, R.Get<int>(K, "SoulStacks"));
            while (Now < first + 5.3) yield return null;
            Assert.AreEqual(1, R.Get<int>(K, "SoulStacks"));
            while (Now < second + 5.3) yield return null;
            Assert.AreEqual(0, R.Get<int>(K, "SoulStacks"));
        }

        [Test]
        public void BossDefersCountPenaltyAndEliteSharesBudget()
        {
            R.Set(WD, "nextWaveCountPct", 100);
            R.Call(WD, "StartWave", 5);
            Assert.AreEqual(0, R.Get<int>(WD, "toSpawn"));
            Assert.AreEqual(1800, R.Get<int>(WD, "bossGoldPerPlayer"));
            Calm();
            R.Call(WD, "StartWave", 6);
            Assert.AreEqual(24, R.Get<int>(WD, "toSpawn")); // 21 base + 3 extra eyes
            Assert.AreEqual(0, R.Get<int>(WD, "nextWaveCountPct"));
            int total = R.Get<int>(WD, "toSpawn") + R.Get<int>(WD, "eliteToSpawn");
            Assert.AreEqual(2000, total * R.Get<int>(WD, "goldPerNormal") + R.Get<int>(WD, "extraGoldDrops"));
        }

        [Test]
        public void WaveCountAndSpeedGrowWithCap()
        {
            Assert.AreEqual(EnemyCatalog.FlyingEyeFromWave, R.Get<int>(WD, "flyingEyeFromWave"), "Kodeks Uçan Göz dalgası sahneyle aynı değil.");
            Assert.AreEqual(EnemyCatalog.RangedFromWave, R.Get<int>(WD, "rangedFromWave"), "Kodeks menzilli dalgası sahneyle aynı değil.");
            Assert.AreEqual(EnemyCatalog.EliteFromWave, R.Get<int>(WD, "eliteFromWave"), "Kodeks elite dalgası sahneyle aynı değil.");
            Assert.AreEqual(4, EnemyCatalog.EliteFromWave, "Süvari Hayalet 4. dalgadan itibaren gelmeli.");
            Assert.IsNotNull(R.Get<FlyingEye>(WD, "flyingEyePrefab"), "WaveDirector'da Uçan Göz prefab'ı yok.");

            // Count: linear, capped at 6x base (one player); speed: x 1.04^(wave-1), capped at 95% of the player's run speed.
            int baseCount = R.Get<int>(WD, "baseEnemies");
            float growth = R.Get<float>(WD, "countGrowthPerWave");
            Assert.AreEqual(.15f, growth, 1e-4f);
            Assert.AreEqual(.04f, R.Get<float>(WD, "speedGrowthPerWave"), 1e-4f);
            int last = 0;
            foreach (int wave in new[] { 1, 2, 3, 4, 6, 9, 39 })
            {
                R.Call(WD, "StartWave", wave);
                int count = R.Get<int>(WD, "toSpawn");
                int original = Mathf.RoundToInt(baseCount * Mathf.Min(6f, 1 + growth * (wave - 1)));
                int originalEyes = Mathf.Max(1, Mathf.RoundToInt(original * Mathf.Min(.3f, .08f + .03f * (wave - 1))));
                int ranged = wave < 2 ? 0 : Mathf.RoundToInt(original * .35f);
                int eyes = R.Get<int>(WD, "eyeToSpawn");
                Assert.AreEqual(ranged, R.Get<int>(WD, "rangedToSpawn"));
                Assert.AreEqual(original - ranged - originalEyes, count - ranged - eyes, $"{wave}. dalga Soul Stealer sayısı");
                Assert.Greater(count, original);
                Assert.GreaterOrEqual(count, last, "Düşman sayısı azaldı.");
                last = count;
                Assert.AreEqual(Mathf.Pow(1.04f, wave - 1), R.Get<float>(WD, "waveSpeedMul"), 1e-3f, $"{wave}. dalga hız çarpanı");
                int expectedEyes = Mathf.RoundToInt(original * Mathf.Min(.40f, .30f + .02f * (wave - 1)));
                Assert.AreEqual(expectedEyes, eyes, $"{wave}. dalga Uçan Göz sayısı");
                Assert.AreEqual(wave >= 4 ? 1 : 0, R.Get<int>(WD, "eliteToSpawn"), $"{wave}. dalga elite sayısı");
                Calm();
            }

            float cap = .95f * Mv.DefaultRunSpeed;
            R.Call(WD, "StartWave", 14);
            Assert.AreEqual(cap, WD.WaveSpeedCap, 1e-3f, "Hız tavanı oyuncu koşusunun %95'i değil.");
            ZeroQueue();
            R.Call(WD, "SpawnEnemy", R.Get<MeleeEnemy>(WD, "prefab"), false);
            R.Call(WD, "SpawnEnemy", R.Get<FlyingEye>(WD, "flyingEyePrefab"), false);
            R.Call(WD, "SpawnEnemy", R.Get<EliteEnemy>(WD, "elitePrefab"), false);
            foreach (var e in WD.LiveEnemies)
            {
                Assert.LessOrEqual(e.MoveSpeed, cap + 1e-3f, $"{e.name} oyuncudan hızlı.");
                Assert.Greater(e.MoveSpeed, cap * .9f, $"{e.name} 14. dalgada hızlanmadı.");
            }
            Calm();
        }

        [UnityTest]
        public IEnumerator FlyingEyeHoversLocksOnAndRushes()
        {
            var eye = SpawnFar<FlyingEye>("flyingEyePrefab", new Vector3(6, 0, 0));
            Assert.AreEqual(20f, Hp(eye).Value, "4. dalgada Uçan Göz taban canı");
            yield return Wait(.3f);
            float ground = GroundY(eye.transform.position);
            Assert.Greater(eye.transform.position.y - ground, 2.5f, "Uçan Göz yerden yüksekte değil.");
            Assert.Less(eye.transform.position.y - ground, 4.8f, "Uçan Göz çok yüksekte.");

            // Lock on now: shake + indicator (thin red line and the ground circle), then the rush hits the player.
            R.Set(eye, "nextRush", 0f);
            float until = Time.realtimeSinceStartup + 3;
            while (!eye.LockedOn && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsTrue(eye.LockedOn, "Uçan Göz hedefe kilitlenmedi.");
            Assert.IsTrue(eye.PreparingStrike, "Kilitlenme uyarısı (kırmızı parlama) yok.");
            yield return null;
            Assert.IsTrue(R.Get<LineRenderer>(eye, "aimLine").enabled, "Hedef çizgisi görünmüyor.");
            Assert.IsTrue(R.Get<LineRenderer>(eye, "groundCircle").enabled, "Yerdeki kırmızı daire görünmüyor.");
            Assert.Less(Flat(eye.RushPoint - W.transform.position), .5f, "Dalış noktası oyuncu değil.");

            float health = Health.Value;
            bool rushed = false;
            until = Time.realtimeSinceStartup + 4;
            while (Time.realtimeSinceStartup < until && Health.Value >= health)
            {
                rushed |= eye.Rushing;
                yield return null;
            }
            Assert.IsTrue(rushed, "Uçan Göz dalış yapmadı.");
            Assert.Less(Health.Value, health, "Dalış oyuncuya vurmadı.");
            yield return null;
            Assert.IsFalse(R.Get<LineRenderer>(eye, "aimLine").enabled, "Dalışta hedef çizgisi kalmadı mı? (kapanmalı)");

            // The rush goes past the point, slows down and hovers again.
            until = Time.realtimeSinceStartup + 4;
            while (eye.Rushing && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsFalse(eye.Rushing, "Dalış bitmedi.");
            Assert.Greater(Flat(eye.transform.position - eye.RushPoint), 1f, "Dalış hedef noktasında durdu, ileri gitmedi.");
            Health.Value = K.MaxHealth;
        }

        [UnityTest]
        public IEnumerator FlyingEyeSpriteFollowsViewer()
        {
            var eye = SpawnFar<FlyingEye>("flyingEyePrefab", new Vector3(6, 0, 0));
            Assert.AreEqual(20f, Hp(eye).Value, "4. dalgada Uçan Göz taban canı");
            yield return Wait(.3f);
            var front = R.Get<Transform>(eye, "front");
            var side = R.Get<Transform>(eye, "side");
            var back = R.Get<Transform>(eye, "back");
            Assert.IsTrue(front && side && back, "Sprite quad'ları bağlı değil.");
            Assert.AreEqual(1, (front.gameObject.activeSelf ? 1 : 0) + (side.gameObject.activeSelf ? 1 : 0) + (back.gameObject.activeSelf ? 1 : 0),
                "Aynı anda tek sprite görünmeli.");
            // The local player's camera is the target's eye: the eye faces it → front.
            var cam = Camera.main;
            if (cam != null && Vector3.Angle(cam.transform.position - eye.transform.position, eye.transform.forward) < 40)
                Assert.IsTrue(front.gameObject.activeSelf, "Hedefe bakan göz önden görünmüyor.");
            foreach (var r in eye.GetComponentsInChildren<MeshRenderer>(true))
                Assert.IsNotNull(r.sharedMaterial, $"{r.name} materyali yok.");
        }

        [UnityTest]
        public IEnumerator WraithCanChargeAFollowerAndStillBeDodged()
        {
            var origin = W.transform.position;
            var rider = SpawnFar<EliteEnemy>("elitePrefab", Vector3.forward * 2);
            var tick = new WaitForFixedUpdate();
            try
            {
                // Stay on its tail both on the initial ride and on the return from a missed charge.
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    float gap = attempt == 0 ? 2f : 5f;
                    double until = Now + 2.5;
                    while (!rider.Warning && Now < until)
                    {
                        var behind = rider.transform.position - rider.transform.forward * gap;
                        Assert.IsTrue(WD.TryGround(behind, out var ground, 0));
                        Mv.Teleport(ground);
                        yield return tick;
                    }
                    Assert.IsTrue(rider.Warning, $"Wraith never turned on its follower (attempt {attempt}).");
                    Vector3 line = rider.LineEnd;
                    Vector3 dir = (line - rider.transform.position).normalized;
                    Assert.Greater(Vector3.Dot(dir, Vector3.ProjectOnPlane(W.transform.position - rider.transform.position, Vector3.up).normalized), .98f);
                    float hp = Health.Value;
                    if (attempt == 0)
                    {
                        Assert.IsTrue(WD.TryGround(W.transform.position + Vector3.right * 4, out var safe, 0));
                        Mv.Teleport(safe);
                    }
                    double warningStart = Now;
                    while (rider.Warning && Now < warningStart + 2)
                    {
                        Assert.AreEqual(line, rider.LineEnd, "The warning followed a dodging player.");
                        yield return tick;
                    }
                    Assert.IsTrue(rider.Charging);
                    Assert.GreaterOrEqual(Now - warningStart, .7);
                    Assert.AreEqual(hp, Health.Value);
                    until = Now + 2;
                    while (rider.Charging && Now < until) yield return tick;
                    Assert.IsTrue(rider.Turning);
                    if (attempt == 0) Assert.AreEqual(hp, Health.Value, "Dodged charge hit.");
                    else Assert.Less(Health.Value, hp, "Follower on the marked line took no damage.");
                }
            }
            finally { Mv.Teleport(origin); }
        }

        [UnityTest]
        public IEnumerator SpectralRiderWarnsChargesAndTurns()
        {
            var rider = SpawnFar<EliteEnemy>("elitePrefab", new Vector3(0, 0, 10));
            var face = W.transform.position - rider.transform.position;
            face.y = 0;
            rider.transform.rotation = Quaternion.LookRotation(face);
            R.Set(rider, "heading", rider.transform.eulerAngles.y);
            var line = R.Get<LineRenderer>(rider, "chargeLine");

            float until = Time.realtimeSinceStartup + 4;
            while (!rider.Warning && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsTrue(rider.Warning, "Süvari Hayalet kilitlenmedi.");
            Assert.AreEqual(rider.ChargeDistance, Flat(rider.LineEnd - rider.transform.position), 1.5f, "Çizgi hücum menzili kadar değil.");
            // Blinks (on/off), then stays on, thick and white.
            bool sawOn = false, sawOff = false;
            float width = 0;
            Color color = Color.red;
            while (rider.Warning && Time.realtimeSinceStartup < until)
            {
                if (line.enabled) { sawOn = true; width = line.startWidth; color = line.startColor; }
                else sawOff = true;
                yield return null;
            }
            Assert.IsTrue(sawOn && sawOff, "Çizgi yanıp sönmedi.");
            Assert.Greater(width, R.Get<float>(rider, "lineThin") * 2, "Çizgi kalınlaşmadı.");
            Assert.Greater(color.g, .6f, "Çizgi beyaza dönmedi.");

            float health = Health.Value;
            var knock = typeof(SoulForest.Player.PlayerMovement).GetField("knock", BindingFlags.Instance | BindingFlags.NonPublic);
            bool charged = false, knocked = false;
            float closest = 99, chargeFrom = -1, chargeTo = -1;
            var start = rider.transform.position;
            until = Time.realtimeSinceStartup + 3;
            while (Time.realtimeSinceStartup < until && !rider.Turning)
            {
                if (rider.Charging)
                {
                    if (chargeFrom < 0) chargeFrom = Flat(rider.transform.position - W.transform.position);
                    chargeTo = Flat(rider.transform.position - W.transform.position);
                    closest = Mathf.Min(closest, chargeTo);
                }
                charged |= rider.Charging;
                knocked |= ((Vector3)knock.GetValue(Mv)).sqrMagnitude > 1;
                yield return null;
            }
            Assert.IsTrue(charged, "Hücum etmedi.");
            Assert.Less(Health.Value, health, $"Hücum yolundaki oyuncuya vurmadı (başlangıç {Flat(start - W.transform.position):0.0} m, hücum {chargeFrom:0.0} → {chargeTo:0.0} m, en yakın {closest:0.00} m, y farkı {rider.transform.position.y - W.transform.position.y:0.00}).");
            Assert.IsTrue(knocked, "Oyuncu itilmedi.");
            Assert.IsTrue(rider.Turning, "Hücum sonunda U dönüşüne geçmedi.");
            Health.Value = K.MaxHealth;

            // U-turn: no sharp turn, the heading changes along the circle.
            float yaw = rider.transform.eulerAngles.y;
            yield return Wait(.2f);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(yaw, rider.transform.eulerAngles.y)), 60, "Ani dönüş yaptı.");
        }

        [UnityTest]
        public IEnumerator NewEnemiesLootResultsLifestealAndWeaponDrop()
        {
            int lifesteal = System.Array.FindIndex(AugmentCatalog.Cards, c => System.Array.Exists(c.Effects, e => e.Stat == AugStat.Lifesteal && !e.Negative));
            Assert.GreaterOrEqual(lifesteal, 0, "Can çalma kartı yok.");
            Give(lifesteal);
            var me = NetworkManager.Singleton.LocalClientId;
            var weak = SpawnFar<EnemyBase>("flyingEyePrefab", new Vector3(13, 0, 0));
            Hp(weak).Value = 1;
            Health.Value = 30;
            R.Call(K, "DealHit", weak, 100f, 3f);
            Assert.AreEqual(30.1f, Health.Value, .001f, "Overkill must not contribute to lifesteal.");
            foreach (var field in new[] { "flyingEyePrefab", "elitePrefab" })
            {
                var e = SpawnFar<EnemyBase>(field, new Vector3(14, 0, 0)); // out of magnet range: the orbs stay on the ground
                // A second enemy keeps the wave going: the last kill ends the wave and collects every orb at once.
                for (int i = 0; i < 20 && Spawned() < 2; i++) R.Call(WD, "SpawnEnemy", R.Get<MeleeEnemy>(WD, "prefab"), false);
                R.NV<int>(WD, "remaining").Value = 10;
                yield return null;
                float dealt = Tally(me);
                Health.Value = K.MaxHealth * .5f;
                float before = Health.Value;
                R.Call(K, "DealHit", e, 10f, 3f);
                Assert.Greater(Health.Value, before, $"{e.name}: can çalma çalışmadı.");
                Assert.Greater(Tally(me), dealt, $"{e.name}: MatchResults hasarı yazılmadı.");

                Assert.AreEqual(WavePhase.Active, WD.Phase, "Dalga aktif değil.");
                int orbs = R.Get<IDictionary>(WD, "orbs").Count;
                int pickups = Object.FindObjectsByType<WeaponPickup>().Length;
                e.ReceiveKnightHit(1e9f, me);
                yield return null;
                Assert.IsFalse(e != null && e.IsSpawned, $"{field} ölmedi.");
                Assert.Greater(R.Get<IDictionary>(WD, "orbs").Count, orbs, $"{field} ganimet düşürmedi (faz {WD.Phase}, kalan {WD.EnemiesRemaining}).");
                if (field == "elitePrefab")
                    Assert.Greater(Object.FindObjectsByType<WeaponPickup>().Length, pickups, "Elite silah düşürmedi.");
            }
            Health.Value = K.MaxHealth;
        }

        [UnityTest]
        public IEnumerator FlyingEyeSeparationAndTurretTarget()
        {
            var eye = SpawnFar<FlyingEye>("flyingEyePrefab", new Vector3(4, 0, 0));
            R.Call(WD, "SpawnEnemy", R.Get<MeleeEnemy>(WD, "prefab"), false);
            yield return Wait(.3f);
            EnemyBase melee = null;
            foreach (var e in WD.LiveEnemies) if (e is MeleeEnemy) melee = e;
            Assert.IsNotNull(melee);
            // Directly under the flying eye: no separation push between them.
            var under = eye.transform.position;
            under.y = melee.transform.position.y;
            melee.transform.position = under;
            Assert.AreEqual(Vector3.zero, (Vector3)R.Call(melee, "Separation", under), "Yerdeki düşman havadaki gözle ayrışıyor.");
            Hp(melee).Value = 5000;
            melee.NetworkObject.Despawn();

            // A turret next to the player shoots the eye.
            var placer = W.GetComponent<TurretPlacer>();
            var at = W.transform.position + Vector3.forward * 2;
            var turret = Object.Instantiate(placer.Prefab, at, Quaternion.identity);
            turret.SetBuyer(W.OwnerClientId);
            turret.NetworkObject.Spawn(true);
            float hp = 5000;
            Hp(eye).Value = hp;
            float until = Time.realtimeSinceStartup + 4;
            while (Hp(eye).Value >= hp && Time.realtimeSinceStartup < until)
            {
                R.Set(eye, "nextRush", 1e9f); // keeps hovering near the turret
                yield return null;
            }
            turret.NetworkObject.Despawn();
            Assert.Less(Hp(eye).Value, hp, "Turret Uçan Göz'e ateş etmedi.");
        }

        // ---------- Helpers ----------

        static T SpawnFar<T>(string prefabField, Vector3 offset) where T : EnemyBase
        {
            R.Call(WD, "StartWave", 4);
            ZeroQueue();
            foreach (var e in new List<EnemyBase>(WD.LiveEnemies)) if (e != null && e.IsSpawned) e.NetworkObject.Despawn();
            T spawned = null;
            for (int i = 0; i < 20 && spawned == null; i++) // a random spawn point can be blocked: try again
            {
                R.Call(WD, "SpawnEnemy", (EnemyBase)R.Get(WD, prefabField), false);
                foreach (var e in WD.LiveEnemies) if (e is T t) spawned = t;
            }
            Assert.IsNotNull(spawned, prefabField + " doğmadı.");
            var p = W.transform.position + offset;
            p.y = spawned.transform.position.y;
            if (WD.TryGround(p, out var g, spawned.HalfHeight)) p.y = g.y;
            if (spawned is FlyingEye) p.y += 3.5f;
            spawned.transform.position = p;
            return spawned;
        }

        static void ZeroQueue()
        {
            foreach (var f in new[] { "toSpawn", "eliteToSpawn", "rangedToSpawn", "eyeToSpawn" }) R.Set(WD, f, 0);
            R.Set(WD, "bossPending", false);
            R.NV<double>(WD, "phaseEnd").Value = Now + 100000;
        }

        static int Spawned()
        {
            int n = 0;
            foreach (var e in WD.LiveEnemies) if (e != null && e.IsSpawned) n++;
            return n;
        }

        static float GroundY(Vector3 at) => WD.TryGround(at, out var g, 0f) ? g.y : 0;
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        static float Tally(ulong id)
        {
            var tally = (IDictionary)typeof(MatchResults).GetField("Tally", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            return tally.Contains(id) ? ((PlayerMatchResult)tally[id]).Damage : 0;
        }
    }
}
