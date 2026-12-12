using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Walogamejam.Audio;
using Walogamejam.Economy;
using Walogamejam.Enemies;

namespace Walogamejam.Combat
{
    // Altın-tier auto abilities (CONTENT_CATALOG "Altın otomatik yetenek ve ok eklentileri"): Gök Öfkesi lightning, Ateş Halesi fireballs,
    // Ok Fırtınası 360° arrows, Yıldız Lütfu falling star, Rüzgâr Çemberi tornado. Host authoritative: the host picks
    // targets and applies damage through DealHit (augments, MatchResults); every peer plays the visuals from RPCs or
    // from synced values. They only fire during an active wave and while the player is standing. Tuning: AugmentFx.
    public partial class KnightCombat
    {
        // Host-written so every peer can draw the orbit (augment copies are host/owner only).
        readonly NetworkVariable<int> fireballCount = new();

        double nextLightning, nextNova, nextStarCall, nextTornado, tornadoEnd, nextTornadoTick;
        float tornadoRadiusNow;
        struct PendingStrike { public double At; public Vector3 Point; public bool Self; }
        readonly List<PendingStrike> strikes = new();
        readonly Dictionary<EnemyBase, double> fireballHitReady = new();
        readonly List<Transform> fireballViews = new();
        readonly List<EnemyBase> scratchEnemies = new();

        int Stacks(AugStat stat) => wallet != null ? Mathf.Max(0, wallet.Bonus(stat)) : 0;

        // Interval shortened by stacks (factor per extra copy) and by Sabırsız Ruh.
        float StackedInterval(float seconds, float perStack, int stacks) =>
            seconds * Mathf.Pow(perStack, Mathf.Max(0, stacks - 1)) * wallet.Factor(AugStat.Cooldown);

        static bool WaveActive => WaveDirector.Instance != null && WaveDirector.Instance.IsSpawned && WaveDirector.Instance.Phase == WavePhase.Active;

        // Host, every frame.
        void TickAutoAbilities()
        {
            var fx = AugmentFx.Get;
            if (fx == null || wallet == null) return;
            int balls = Stacks(AugStat.Fireballs);
            if (fireballCount.Value != balls) fireballCount.Value = balls;
            TickStrikes(fx);
            bool active = WaveActive && !IsDown;
            TickTornado(fx, active);
            if (!active)
            {
                // Timers restart at the next wave instead of all firing at once.
                nextLightning = nextNova = nextStarCall = nextTornado = 0;
                return;
            }
            TickFireballHits(fx, balls);

            int n = Stacks(AugStat.Lightning);
            if (n > 0 && Ready(ref nextLightning, StackedInterval(fx.lightningCooldown, fx.lightningCooldownPerStack, n))) StartLightning(fx);
            n = Stacks(AugStat.ArrowNova);
            if (n > 0 && Ready(ref nextNova, StackedInterval(fx.novaInterval, fx.novaIntervalPerStack, n))) FireNova(fx, n);
            n = Stacks(AugStat.StarCall);
            if (n > 0 && Ready(ref nextStarCall, StackedInterval(fx.starInterval, fx.starIntervalPerStack, n))) CallStar(fx);
            n = Stacks(AugStat.Tornado);
            if (n > 0 && Ready(ref nextTornado, fx.tornadoInterval * wallet.Factor(AugStat.Cooldown))) StartTornado(fx, n);
        }

        // First call of a wave only arms the timer; afterwards true once per interval.
        bool Ready(ref double next, float interval)
        {
            if (next <= 0) { next = Now + interval; return false; }
            if (Now < next) return false;
            next = Now + interval;
            return true;
        }

        void LiveEnemiesNear(Vector3 center, float range)
        {
            scratchEnemies.Clear();
            var director = WaveDirector.Instance;
            if (director == null) return;
            foreach (var enemy in director.LiveEnemies)
                if (enemy != null && enemy.IsSpawned && (enemy.transform.position - center).sqrMagnitude <= range * range)
                    scratchEnemies.Add(enemy);
        }

        // ---------- Gök Öfkesi ----------

        void StartLightning(AugmentFx fx)
        {
            bool self = Random.value < fx.lightningSelfChance && Stacks(AugStat.LightningSelf) > 0;
            Vector3 point;
            if (self)
            {
                var offset = Random.insideUnitCircle * fx.lightningRadius * .6f;
                point = transform.position + new Vector3(offset.x, 0, offset.y);
            }
            else
            {
                LiveEnemiesNear(transform.position, fx.lightningRange);
                if (scratchEnemies.Count == 0) return;
                point = scratchEnemies[Random.Range(0, scratchEnemies.Count)].transform.position;
            }
            if (WaveDirector.Instance != null && WaveDirector.Instance.TryGround(point, out var ground, 0)) point = ground;
            double at = Now + fx.lightningWarnSeconds;
            strikes.Add(new PendingStrike { At = at, Point = point, Self = self });
            LightningWarnRpc(point, at);
        }

        void TickStrikes(AugmentFx fx)
        {
            for (int i = strikes.Count - 1; i >= 0; i--)
            {
                if (Now < strikes[i].At) continue;
                var strike = strikes[i];
                strikes.RemoveAt(i);
                LiveEnemiesNear(strike.Point, fx.lightningRadius);
                bool connected = false;
                foreach (var enemy in scratchEnemies)
                {
                    DealHit(enemy, fx.lightningDamage * abilityMultiplier, Vector3.Distance(transform.position, strike.Point));
                    connected = true;
                }
                if (connected) ConfirmHitRpc();
                // The owner is hurt only if still inside the ring (moving out or dashing avoids it).
                var flat = transform.position - strike.Point;
                flat.y = 0;
                if (strike.Self && !IsDown && flat.sqrMagnitude <= fx.lightningRadius * fx.lightningRadius)
                    TakeDamage(fx.lightningSelfDamage, true);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void LightningWarnRpc(Vector3 point, double strikeAt)
        {
            var fx = AugmentFx.Get;
            AudioManager.Play(SoundId.Thunder, point);
            var ring = new GameObject("Lightning warning").AddComponent<LightningMarker>();
            ring.Begin(point, strikeAt, fx);
        }

        // ---------- Ateş Halesi ----------

        Vector3 FireballPosition(int i, int count, AugmentFx fx)
        {
            float angle = ((float)(Now * fx.fireballOrbitSpeed) + 360f * i / Mathf.Max(1, count)) * Mathf.Deg2Rad;
            return transform.position + Vector3.up * 1.1f + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * fx.fireballOrbitRadius;
        }

        void TickFireballHits(AugmentFx fx, int count)
        {
            if (count <= 0) return;
            LiveEnemiesNear(transform.position, fx.fireballOrbitRadius + fx.fireballHitRadius + 2f);
            bool connected = false;
            foreach (var enemy in scratchEnemies)
            {
                if (fireballHitReady.TryGetValue(enemy, out var ready) && Now < ready) continue;
                var body = enemy.transform.position;
                for (int i = 0; i < count; i++)
                {
                    var ball = FireballPosition(i, count, fx);
                    var flat = ball - body;
                    float reach = fx.fireballHitRadius + enemy.Radius;
                    if (new Vector2(flat.x, flat.z).sqrMagnitude > reach * reach || Mathf.Abs(flat.y) > enemy.HalfHeight + 1f) continue;
                    DealHit(enemy, fx.fireballDamage * abilityMultiplier, fx.fireballOrbitRadius);
                    fireballHitReady[enemy] = Now + fx.fireballHitInterval;
                    FireballHitRpc(ball);
                    connected = true;
                    break;
                }
            }
            if (connected) ConfirmHitRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        void FireballHitRpc(Vector3 at) => AudioManager.Play(SoundId.FireballHit, at);

        // Every peer: keep one looping fire effect per synced fireball, moved along the orbit.
        void UpdateFireballViews()
        {
            var fx = AugmentFx.Get;
            int count = fx != null && fx.fireball != null && !IsDown ? fireballCount.Value : 0;
            while (fireballViews.Count < count) fireballViews.Add(Instantiate(fx.fireball).transform);
            while (fireballViews.Count > count)
            {
                var last = fireballViews[^1];
                fireballViews.RemoveAt(fireballViews.Count - 1);
                if (last != null) Destroy(last.gameObject);
            }
            for (int i = 0; i < fireballViews.Count; i++)
                if (fireballViews[i] != null) fireballViews[i].position = FireballPosition(i, count, fx);
        }

        void ReleaseAutoAbilities()
        {
            foreach (var view in fireballViews) if (view != null) Destroy(view.gameObject);
            fireballViews.Clear();
        }

        // ---------- Ok Fırtınası ----------

        void FireNova(AugmentFx fx, int stacks)
        {
            int count = fx.novaArrows + fx.novaArrowsPerStack * (stacks - 1);
            count = Mathf.Min(72, count * (1 + Stacks(AugStat.Multishot))); // İkiz Tüy: one more ring per copy
            var origin = transform.position + Vector3.up * 1.2f;
            var forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            float damage = arrowDamage * fx.novaDamageScale * strengthMultiplier;
            for (int i = 0; i < count; i++)
                ServerSpawnArrow(origin, Quaternion.AngleAxis(360f * i / count, Vector3.up) * forward, arrowSpeed, arrowRange * .5f, damage, true);
            NovaSoundRpc(origin);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void NovaSoundRpc(Vector3 at) => AudioManager.Play(SoundId.ArrowNova, at);

        // ---------- Yıldız Lütfu ----------

        void CallStar(AugmentFx fx)
        {
            LiveEnemiesNear(transform.position, fx.starRange);
            if (scratchEnemies.Count == 0) return;
            var target = scratchEnemies[Random.Range(0, scratchEnemies.Count)];
            var point = target.transform.position;
            if (WaveDirector.Instance != null && WaveDirector.Instance.TryGround(point, out var ground, 0)) point = ground;
            // Half ability power, half strength.
            float damage = starDamage * (.5f * abilityMultiplier + .5f * strengthMultiplier);
            stars.Add(new PendingStar { At = Now + starFallSeconds, Point = point, Damage = damage });
            var away = point - transform.position;
            away.y = 0;
            away = away.sqrMagnitude > .01f ? away.normalized : transform.forward;
            StarCallRpc(point + Vector3.up * starDropHeight + away * (starSlant * starDropHeight), point, Now, starFallSeconds);
        }

        // Like StarFallRpc, without opening the Mage book or moving the held weapon.
        [Rpc(SendTo.ClientsAndHost)]
        void StarCallRpc(Vector3 from, Vector3 point, double started, float fallSeconds)
        {
            AudioManager.Play(SoundId.StarCall, point);
            if (starPrefab == null) return;
            Instantiate(starPrefab).Launch(from, point, started, fallSeconds, starRadius);
        }

        // ---------- Rüzgâr Çemberi ----------

        void StartTornado(AugmentFx fx, int stacks)
        {
            float duration = fx.tornadoDuration + fx.tornadoDurationPerStack * (stacks - 1);
            tornadoRadiusNow = fx.tornadoRadius * (1 + fx.tornadoRadiusPerStack * (stacks - 1));
            tornadoEnd = Now + duration;
            nextTornadoTick = Now;
            TornadoRpc(duration, tornadoRadiusNow);
        }

        void TickTornado(AugmentFx fx, bool active)
        {
            if (!active) { tornadoEnd = 0; return; }
            if (Now >= tornadoEnd || Now < nextTornadoTick) return;
            nextTornadoTick = Now + fx.tornadoTick;
            LiveEnemiesNear(transform.position, tornadoRadiusNow);
            bool connected = false;
            foreach (var enemy in scratchEnemies)
            {
                var outward = enemy.transform.position - transform.position;
                outward.y = 0;
                float distance = outward.magnitude;
                outward = distance > .1f ? outward / distance : Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward;
                DealHit(enemy, fx.tornadoDamage * abilityMultiplier, distance);
                if (enemy != null && enemy.IsSpawned) enemy.ServerShove(outward.normalized * fx.tornadoPush);
                connected = true;
            }
            if (connected) ConfirmHitRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        void TornadoRpc(float duration, float radius)
        {
            AudioManager.Play(SoundId.TornadoStart, transform.position + Vector3.up);
            var fx = AugmentFx.Get;
            if (fx == null || fx.tornado == null) return;
            var swirl = Instantiate(fx.tornado, transform);
            swirl.transform.localPosition = Vector3.up * .1f;
            swirl.transform.localScale = Vector3.one * radius;
            swirl.AddComponent<StopEmittingAfter>().Begin(duration);
        }
    }

    // Lets a looping effect run for `seconds`, then stops emitting and removes it once its particles faded.
    internal sealed class StopEmittingAfter : MonoBehaviour
    {
        float stopAt;
        bool stopped;

        public void Begin(float seconds) => stopAt = Time.time + seconds;

        void Update()
        {
            if (stopped || Time.time < stopAt) return;
            stopped = true;
            foreach (var ps in GetComponentsInChildren<ParticleSystem>()) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(gameObject, 1.5f);
        }
    }

    // Local ground ring before a lightning strike, then the bolt and impact effects at the strike time (every peer).
    internal sealed class LightningMarker : MonoBehaviour
    {
        double strikeAt;
        AugmentFx fx;
        Vector3 point;
        LineRenderer line;

        public void Begin(Vector3 at, double when, AugmentFx effects)
        {
            point = at;
            strikeAt = when;
            fx = effects;
            line = gameObject.AddComponent<LineRenderer>();
            line.loop = true;
            line.useWorldSpace = true;
            line.positionCount = 40;
            line.widthMultiplier = .08f;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (fx != null && fx.ringMaterial != null) line.sharedMaterial = fx.ringMaterial;
            Draw(1f);
        }

        void Draw(float scale)
        {
            float r = (fx != null ? fx.lightningRadius : 2.5f) * scale;
            for (int i = 0; i < 40; i++)
            {
                float a = i * Mathf.PI * 2 / 40;
                line.SetPosition(i, point + new Vector3(Mathf.Cos(a) * r, .06f, Mathf.Sin(a) * r));
            }
        }

        void Update()
        {
            var nm = NetworkManager.Singleton;
            double now = nm != null && nm.IsListening ? nm.ServerTime.Time : strikeAt;
            // Shrinking pulse while it charges.
            float left = (float)(strikeAt - now);
            Draw(.35f + .65f * Mathf.Clamp01(left / Mathf.Max(.1f, fx != null ? fx.lightningWarnSeconds : .6f)));
            if (left > 0) return;
            AudioManager.Play(SoundId.LightningFlash, point);
            if (fx != null && fx.lightningBolt != null) Instantiate(fx.lightningBolt, point, Quaternion.identity);
            if (fx != null && fx.lightningImpact != null) Instantiate(fx.lightningImpact, point, Quaternion.identity);
            Destroy(gameObject);
        }
    }
}
