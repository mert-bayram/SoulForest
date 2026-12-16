using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SoulForest.Combat;
using SoulForest.Economy;
using SoulForest.Enemies;
using SoulForest.Turrets;
using Object = UnityEngine.Object;
using static SoulForest.Tests.Arena;

namespace SoulForest.Tests
{
    // One probe per AugStat: reads the value the game itself uses (stat, price, interval, damage dealt, enemies queued...).
    // Dir: +1 when a positive card value makes the reading go up, -1 when it goes down.
    // A new AugStat without a probe fails AugmentTests.EveryStatHasProbe (CONTRACTS "Eklenti testleri").
    internal sealed class Probe
    {
        public Func<float> Read;                          // synchronous reading
        public Func<Action<float>, IEnumerator> ReadOverTime; // reading that needs frames
        public int Dir = 1;
        public string Note = "";

        public static Probe Of(Func<float> read, int dir = 1, string note = "") => new() { Read = read, Dir = dir, Note = note };
        public static Probe Timed(Func<Action<float>, IEnumerator> read, int dir = 1, string note = "") => new() { ReadOverTime = read, Dir = dir, Note = note };

        public IEnumerator Measure(Action<float> done)
        {
            if (Read != null) { done(Read()); yield break; }
            yield return ReadOverTime(done);
        }
    }

    internal static class AugmentProbes
    {
        // Damage one DealHit of 10 does to a 5000 hp enemy (distance < 1.5 is "yakın").
        static float Hit(float distance, bool boss = false, float healthFraction = 1f)
        {
            Fight();
            var e = Enemy(0);
            var bossFlag = R.NV<bool>(e, "boss");
            bool wasBoss = bossFlag.Value;
            bossFlag.Value = boss;
            float health = Health.Value;
            Health.Value = K.MaxHealth * healthFraction;
            Hp(e).Value = 5000;
            R.Call(K, "DealHit", e, 10f, distance);
            float dealt = 5000 - Hp(e).Value;
            Hp(e).Value = 5000;
            bossFlag.Value = wasBoss;
            Health.Value = health;
            return dealt;
        }

        static float Misses()
        {
            Fight();
            int missed = 0;
            for (int i = 0; i < 300; i++)
            {
                Hp(Enemy(0)).Value = 5000;
                R.Call(K, "DealHit", Enemy(0), 10f, 3f);
                if (Hp(Enemy(0)).Value >= 5000) missed++;
            }
            Hp(Enemy(0)).Value = 5000;
            return missed;
        }

        // Health gained by one DealHit of 100 at half health.
        static float HealOnHit()
        {
            Fight();
            Health.Value = K.MaxHealth * .5f;
            float before = Health.Value;
            R.Call(K, "DealHit", Enemy(0), 100f, 3f);
            float gain = Health.Value - before;
            Health.Value = K.MaxHealth;
            Hp(Enemy(0)).Value = 5000;
            return gain;
        }

        static float DamageTaken()
        {
            Health.Value = K.MaxHealth;
            K.TakeDamage(20f);
            float taken = K.MaxHealth - Health.Value;
            Health.Value = K.MaxHealth;
            return taken;
        }

        static float Evades()
        {
            int evaded = 0;
            for (int i = 0; i < 300; i++)
            {
                Health.Value = K.MaxHealth;
                K.TakeDamage(1f);
                if (Health.Value >= K.MaxHealth) evaded++;
            }
            Health.Value = K.MaxHealth;
            return evaded;
        }

        static IEnumerator ManaGained(Action<float> done)
        {
            Calm();
            Mana.Value = 0;
            yield return Wait(1f);
            done(Mana.Value);
            Mana.Value = K.MaxMana;
        }

        static IEnumerator HealthBurned(Action<float> done)
        {
            Fight();
            foreach (var enemy in WD.LiveEnemies) enemy.enabled = false;
            Health.Value = 60;
            Mana.Value = K.MaxMana;
            yield return Wait(1f);
            done(60 - Health.Value);
            Calm();
            Health.Value = K.MaxHealth;
        }

        static float BloodCost()
        {
            Mana.Value = 0;
            Health.Value = 60;
            R.Call(K, "Pay", 30f);
            float lost = 60 - Health.Value;
            Health.Value = K.MaxHealth;
            Mana.Value = K.MaxMana;
            return lost;
        }

        static float CanPayWithoutMana()
        {
            Mana.Value = 0;
            Health.Value = K.MaxHealth;
            bool can = (bool)R.Call(K, "CanPay", 1000f);
            Mana.Value = K.MaxMana;
            return can ? 1 : 0;
        }

        // Wave 2 started from scratch; returns a WaveDirector field (enemy health multiplier, queued normals/elites).
        static float WaveField(string field)
        {
            R.Call(WD, "StartWave", 2);
            float value = Convert.ToSingle(R.Get(WD, field));
            Fight();
            return value;
        }

        // Değişken Ay: every rank set to 1, a wave started; up = ranks gained, down = stats that lost a rank.
        static float Shuffle(bool up)
        {
            var ranks = R.Get(Pr, "ranks"); // NetworkList<int>
            void SetAll(int v) { for (int i = 0; i < PlayerProgression.StatCount; i++) R.Call(ranks, "set_Item", i, v); }
            SetAll(1);
            R.Call(WD, "StartWave", 2);
            float result = 0;
            for (int i = 0; i < PlayerProgression.StatCount; i++)
            {
                int rank = Pr.Rank((PlayerStat)i);
                result += up ? Mathf.Max(0, rank - 1) : rank < 1 ? 1 : 0;
            }
            SetAll(0);
            R.Call(Pr, "ServerApply");
            Fight();
            return result;
        }

        static float GoldFromAward()
        {
            int before = W.Gold;
            W.ServerAdd(100, 0);
            return W.Gold - before;
        }

        static float RareDrops()
        {
            var before = new HashSet<WeaponPickup>(Object.FindObjectsByType<WeaponPickup>());
            for (int i = 0; i < 400; i++) R.Call(K, "ServerRollRareDrop", W.transform.position + Vector3.forward * 4);
            int dropped = 0;
            foreach (var p in Object.FindObjectsByType<WeaponPickup>())
                if (!before.Contains(p)) { dropped++; if (p.IsSpawned) p.NetworkObject.Despawn(); }
            return dropped;
        }

        // Turret owned by the player next to two enemies: first shot interval (tur) or enemies hit by the first shot (blast).
        static IEnumerator TurretShot(bool blast, Action<float> done)
        {
            Fight();
            var placer = W.GetComponent<TurretPlacer>();
            var at = W.transform.position + Vector3.forward * 2;
            var turret = Object.Instantiate(placer.Prefab, at, Quaternion.identity);
            turret.SetBuyer(W.OwnerClientId);
            turret.NetworkObject.Spawn(true);
            var a = Enemy(0); var b = Enemy(1);
            float shotAt = -1, interval = -1;
            float until = Time.realtimeSinceStartup + 4;
            while (Time.realtimeSinceStartup < until)
            {
                a.transform.position = at + new Vector3(4, 0, 0);
                b.transform.position = at + new Vector3(4, 0, .8f);
                float next = R.Get<float>(turret, "nextShot");
                if (next > Time.time && shotAt < 0) { shotAt = Time.time; interval = next - Time.time; break; }
                if (shotAt < 0) { Hp(a).Value = 5000; Hp(b).Value = 5000; }
                yield return null;
            }
            int damaged = (Hp(a).Value < 5000 ? 1 : 0) + (Hp(b).Value < 5000 ? 1 : 0);
            turret.NetworkObject.Despawn();
            Fight();
            done(blast ? damaged : interval);
        }

        // Arrow of 10 damage spawned by the player: one field of the host arrow (speed, pierce, bounces, damage).
        static float ArrowField(string field)
        {
            var flying = R.Get<System.Collections.IList>(K, "flying");
            flying.Clear();
            R.Call(K, "ServerSpawnArrow", W.transform.position + Vector3.up * 30, Vector3.up, 30f, 5f, 10f, true);
            float value = Convert.ToSingle(R.Get(flying[flying.Count - 1], field));
            flying.Clear();
            return value;
        }

        // Arrows from one Ok Fırtınası volley (İkiz Tüy adds a ring).
        static float NovaArrows()
        {
            var flying = R.Get<System.Collections.IList>(K, "flying");
            flying.Clear();
            R.Call(K, "FireNova", AugmentFx.Get, 1);
            float n = flying.Count;
            flying.Clear();
            return n;
        }

        // Barut Ucu: arrow into enemy A; enemy B 1 m beside it (off the arrow line) is hurt only by the blast.
        static IEnumerator BlastNeighbour(Action<float> done)
        {
            Fight();
            var a = Enemy(0); var b = Enemy(1);
            var pa = W.transform.position + new Vector3(0, 0, 6);
            void Pin()
            {
                a.transform.position = pa;
                b.transform.position = pa + new Vector3(1f, 0, 0);
                Physics.SyncTransforms();
            }
            Pin();
            Hp(a).Value = 5000; Hp(b).Value = 5000;
            Collider body = null;
            foreach (var c in a.GetComponentsInChildren<Collider>()) if (!c.isTrigger) { body = c; break; }
            Assert.IsNotNull(body, "Düşmanın çarpışma gövdesi yok.");
            var center = body.bounds.center;
            R.Call(K, "ServerSpawnArrow", center - new Vector3(0, 0, 4), Vector3.forward, 30f, 8f, 10f, true);
            bool hitA = false;
            float until = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < until)
            {
                Pin();
                hitA |= Hp(a).Value < 5000;
                yield return null;
            }
            Assert.IsTrue(hitA, "Test oku hedef düşmana çarpmadı.");
            done(5000 - Hp(b).Value);
            Fight();
        }

        // Auto ability timers forced; reading after two host frames.
        static IEnumerator AfterAutoTick(Func<float> read, Action<float> done, bool selfStrike = false)
        {
            Fight();
            var fx = AugmentFx.Get;
            float chance = fx.lightningSelfChance;
            if (selfStrike) fx.lightningSelfChance = 1;
            R.Get<System.Collections.IList>(K, "strikes").Clear();
            R.Get<System.Collections.IList>(K, "flying").Clear();
            R.Get<System.Collections.IList>(K, "stars").Clear();
            ForceAutoAbilities();
            try
            {
                yield return null;
                yield return null;
                done(read());
            }
            finally { fx.lightningSelfChance = chance; }
            Fight();
        }

        static float Strikes(bool selfOnly)
        {
            int n = 0;
            foreach (var s in R.Get<System.Collections.IList>(K, "strikes"))
                if (!selfOnly || (bool)R.Get(s, "Self")) n++;
            return n;
        }

        public static readonly Dictionary<string, Probe> All = new()
        {
            [nameof(AugStat.Attack)] = Probe.Of(() => K.SwingDamage),
            [nameof(AugStat.Tempo)] = Probe.Of(() => R.Get<float>(K, "AttackInterval"), -1),
            [nameof(AugStat.Range)] = Probe.Of(() => (float)R.Call(K, "AugScale", AugStat.Range)),
            [nameof(AugStat.Health)] = Probe.Of(() => K.MaxHealth),
            [nameof(AugStat.Mana)] = Probe.Of(() => K.MaxMana),
            [nameof(AugStat.Close)] = Probe.Of(() => Hit(1f)),
            [nameof(AugStat.Distant)] = Probe.Of(() => Hit(3f)),
            [nameof(AugStat.Siphon)] = Probe.Of(HealOnHit),
            [nameof(AugStat.Regen)] = Probe.Of(() => R.Get<float>(K, "healthRegen")),
            [nameof(AugStat.Desperate)] = Probe.Of(() => Hit(3f, false, .3f)),
            [nameof(AugStat.EHaste)] = Probe.Of(() => (float)R.Call(K, "Cooldown", 10f, AugStat.EHaste), -1),
            [nameof(AugStat.QHaste)] = Probe.Of(() => (float)R.Call(K, "Cooldown", 10f, AugStat.QHaste), -1),
            [nameof(AugStat.Haste)] = Probe.Of(() => (float)R.Call(K, "Cooldown", 10f, AugStat.EHaste), -1),
            [nameof(AugStat.Gold)] = Probe.Of(() => W.GoldMultiplier),
            [nameof(AugStat.XP)] = Probe.Of(() => W.XpMultiplier),
            [nameof(AugStat.Damage)] = Probe.Of(() => Hit(3f)),
            [nameof(AugStat.Boss)] = Probe.Of(() => Hit(3f, true)),
            [nameof(AugStat.AirJump)] = Probe.Of(() => R.Get<int>(Mv, "AirJumps")),
            [nameof(AugStat.HealthPct)] = Probe.Of(() => K.MaxHealth),
            [nameof(AugStat.ManaPct)] = Probe.Of(() => K.MaxMana),
            [nameof(AugStat.Armor)] = Probe.Of(DamageTaken, -1),
            [nameof(AugStat.MoveSpeed)] = Probe.Of(() => Mv.BaseRunSpeed),
            [nameof(AugStat.AbilityPower)] = Probe.Of(() => R.Get<float>(K, "abilityMultiplier")),
            [nameof(AugStat.Lifesteal)] = Probe.Of(HealOnHit),
            [nameof(AugStat.OnHit)] = Probe.Of(() => Hit(3f)),
            [nameof(AugStat.Miss)] = Probe.Of(Misses, 1, "300 vuruşta ıskalama sayısı"),
            [nameof(AugStat.Evasion)] = Probe.Of(Evades, 1, "300 darbede kaçınma sayısı"),
            [nameof(AugStat.Pierce)] = Probe.Of(() => ArrowField("Pierce")),
            [nameof(AugStat.ProjectileSpeed)] = Probe.Of(() => ArrowField("Speed")),
            [nameof(AugStat.ManaRegen)] = Probe.Timed(ManaGained, 1, "1 sn mana dolumu"),
            [nameof(AugStat.ManaBurn)] = Probe.Timed(HealthBurned, 1, "dolu manada 1 sn can kaybı"),
            [nameof(AugStat.BloodMagic)] = Probe.Of(CanPayWithoutMana),
            [nameof(AugStat.BloodRisk)] = Probe.Of(BloodCost, 1, "manasız 30 bedel candan"),
            [nameof(AugStat.NoAbilities)] = Probe.Of(() => (bool)R.Get(K, "AbilitiesBlocked") ? 1 : 0),
            [nameof(AugStat.Cooldown)] = Probe.Of(() => (float)R.Call(K, "Cooldown", 10f, AugStat.EHaste)),
            [nameof(AugStat.DashCharges)] = Probe.Of(() => Mv.MaxDashCharges),
            [nameof(AugStat.DashDistance)] = Probe.Of(() => (float)R.Call(Mv, "AugFactor", AugStat.DashDistance, .1f), 1, "dash mesafe çarpanı"),
            [nameof(AugStat.DashCooldown)] = Probe.Of(() => R.Get<float>(Mv, "RechargeSeconds")),
            [nameof(AugStat.MeleeSize)] = Probe.Of(() => R.Get<float>(K, "MeleeScale")),
            [nameof(AugStat.RareDrop)] = Probe.Of(RareDrops, 1, "400 öldürmede düşen silah"),
            [nameof(AugStat.TurretRate)] = Probe.Timed(done => TurretShot(false, done), -1, "turret atış aralığı"),
            [nameof(AugStat.TurretPrice)] = Probe.Of(() => W.GetComponent<TurretPlacer>().Price),
            [nameof(AugStat.TurretBlast)] = Probe.Timed(done => TurretShot(true, done), 1, "ilk atışta vurulan düşman"),
            [nameof(AugStat.ItemPrice)] = Probe.Of(() => K.WeaponPrice(SoulForest.Combat.WeaponKind.Katana) + K.UpgradePrice(SoulForest.Combat.WeaponKind.Greatsword)),
            [nameof(AugStat.StatShuffle)] = Probe.Of(() => Shuffle(true), 1, "dalga başında kazanılan kademe"),
            ["StatShuffleDown"] = Probe.Of(() => Shuffle(false), 1, "dalga başında kademe kaybeden stat"),
            [nameof(AugStat.Swap)] = Probe.Of(GoldFromAward, -1, "solo: 100 altın ödülden kalan"),
            [nameof(AugStat.EnemyHealth)] = Probe.Of(() => WaveField("waveHealthMul")),
            [nameof(AugStat.EnemyCount)] = Probe.Of(() => WaveField("toSpawn")),
            [nameof(AugStat.EliteExtra)] = Probe.Of(() => WaveField("eliteToSpawn")),
            [nameof(AugStat.GoldNow)] = Probe.Of(() => W.Gold),
            [nameof(AugStat.GoldLoseAll)] = Probe.Of(() => W.Gold, -1),
            [nameof(AugStat.LevelNow)] = Probe.Of(() => Pr.Level),
            [nameof(AugStat.TeamGold)] = Probe.Of(() => W.Gold),
            [nameof(AugStat.NextWaveHealth)] = Probe.Of(() => WaveField("waveHealthMul")),
            [nameof(AugStat.NextWaveCount)] = Probe.Of(() => WaveField("toSpawn")),
            [nameof(AugStat.Lightning)] = Probe.Timed(done => AfterAutoTick(() => Strikes(false), done), 1, "başlayan yıldırım"),
            [nameof(AugStat.LightningSelf)] = Probe.Timed(done => AfterAutoTick(() => Strikes(true), done, true), 1, "şans 1'e çekilince sahibine düşen"),
            [nameof(AugStat.Fireballs)] = Probe.Timed(done => AfterAutoTick(() => R.NV<int>(K, "fireballCount").Value, done), 1, "senkron top sayısı"),
            [nameof(AugStat.ArrowNova)] = Probe.Timed(done => AfterAutoTick(() => R.Get<System.Collections.IList>(K, "flying").Count, done), 1, "havadaki ok"),
            [nameof(AugStat.StarCall)] = Probe.Timed(done => AfterAutoTick(() => R.Get<System.Collections.IList>(K, "stars").Count, done), 1, "düşen yıldız"),
            [nameof(AugStat.Tornado)] = Probe.Timed(done => AfterAutoTick(() => R.Get<double>(K, "tornadoEnd") > Now ? 1 : 0, done), 1, "kasırga aktif"),
            [nameof(AugStat.ArrowBlast)] = Probe.Timed(BlastNeighbour, 1, "yandaki düşmana patlama hasarı"),
            [nameof(AugStat.ArrowBounce)] = Probe.Of(() => ArrowField("Bounces")),
            [nameof(AugStat.Multishot)] = Probe.Of(NovaArrows, 1, "bir Ok Fırtınası atışındaki ok"),
            [nameof(AugStat.ArrowDamage)] = Probe.Of(() => ArrowField("Damage")),
        };

        public static string KeyOf(AugEffect e) => e.Stat == AugStat.StatShuffle && e.Negative ? "StatShuffleDown" : e.Stat.ToString();

        // Expected direction of the reading: value sign x probe direction (Değişken Ay's cost has value 0 and is "count of losses").
        public static int Expected(AugEffect e, Probe p) => e.Stat == AugStat.StatShuffle ? 1 : Math.Sign(e.Value) * p.Dir;

        // State some readings need before the card (gold to lose, levels to drop).
        public static void Prepare(AugEffect e)
        {
            switch (e.Stat)
            {
                case AugStat.GoldLoseAll:
                case AugStat.GoldNow:
                case AugStat.TeamGold:
                    R.NV<int>(W, "gold").Value = 1000;
                    break;
                case AugStat.LevelNow:
                    R.Call(Pr, "ServerShiftLevels", 4);
                    break;
            }
        }
    }
}
