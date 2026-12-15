using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using SoulForest.Combat;
using SoulForest.Player;

namespace SoulForest.Enemies
{
    // Elite: Wraith (GAME_DESIGN "Düşmanlar"). A cloaked specter floating about 0.5 m up, moving like a horse:
    // no sharp turns (heading turns along a circle of turnRadius), smooth speed changes, leaning into turns. When it faces
    // a player in range it locks on: a thin red line from it along the charge (charge length) blinks, then thickens and
    // turns white (~0.8 s); then it charges along the line very fast, hitting and knocking back every player on the way.
    // It never stops on a hit or a miss: it rides to the line's end, brakes and makes a wide U-turn back toward a player,
    // then locks on again. A wall or obstacle ahead starts the U-turn early (tighter), it never rides through.
    // On death it drops a random class's starter weapon (GAME_DESIGN "Silahlar ve özel drop'lar").
    public sealed class EliteEnemy : EnemyBase
    {
        [Header("Wraith: riding (balance TBD)")]
        [Tooltip("Speed change per second (m/s²) while riding and warning.")]
        [SerializeField, Min(.1f)] float acceleration = 7f;
        [Tooltip("Turning circle radius (wide, horse-like arcs; also the U-turn).")]
        [SerializeField, Min(1)] float turnRadius = 7f;
        [Tooltip("Turning uses at least this share of the ride speed, so it never turns on the spot.")]
        [SerializeField, Range(.1f, 1)] float minTurnSpeedShare = .5f;
        [Tooltip("Looks this far ahead for walls, obstacles and the arena edge: a blocked way starts the turn early and tighter.")]
        [SerializeField, Min(.5f)] float lookAhead = 3f;
        [Tooltip("Turn rate multiplier while the way ahead is blocked.")]
        [SerializeField, Min(1)] float blockedTurnBoost = 3f;

        [Header("Charge (balance TBD)")]
        [Tooltip("Locks on within this distance; keep it below chargeDistance so the line always reaches past the player.")]
        [SerializeField, Min(1)] float lockRange = 12f;
        [SerializeField, Min(0)] float minLockDistance = 3f;
        [Tooltip("Locks on only when facing the player within this angle.")]
        [SerializeField, Range(1, 90)] float lockAngle = 22f;
        [Tooltip("Warning time of the line before the charge.")]
        [SerializeField, Min(.1f)] float warnSeconds = .8f;
        [Tooltip("Speed while the line warns, as a share of the ride speed.")]
        [SerializeField, Range(0, 1)] float warnSpeedShare = .25f;
        [SerializeField, Min(1)] float chargeSpeed = 22f;
        [Tooltip("Charge length: the line is this long.")]
        [SerializeField, Min(1)] float chargeDistance = 16f;
        [Tooltip("Players this close to the rider's path during the charge are hit (on top of the body radius).")]
        [SerializeField, Min(0)] float chargeHitPadding = .6f;
        [Tooltip("Knockback to a player hit by the charge: m/s along the charge, then upwards.")]
        [SerializeField, Min(0)] float knockback = 11f, knockUp = 4f;
        [Tooltip("Braking after the charge (m/s²) down to the ride speed of the U-turn.")]
        [SerializeField, Min(.1f)] float brake = 16f;

        [Header("Look (every peer, local)")]
        [Tooltip("Child holding the Wraith model (floats, bobs and leans; the root keeps the heading).")]
        [SerializeField] Transform visual;
        [SerializeField, Min(0)] float hoverHeight = .5f, bobAmplitude = .12f, bobFrequency = 1.1f;
        [SerializeField, Range(0, 45)] float bankAngle = 15f;

        [Header("Charge line (Materials/Runtime/EnemyIndicator.mat)")]
        [SerializeField] LineRenderer chargeLine;
        [SerializeField, Min(.005f)] float lineThin = .07f, lineThick = .42f;
        [SerializeField, Min(1)] float blinkPerSecond = 8f;
        [Tooltip("Share of the warning spent blinking thin and red; the rest thickens and turns white.")]
        [SerializeField, Range(0, 1)] float blinkShare = .55f;
        [SerializeField] Color lineRed = new(1f, .1f, .1f, .95f);
        [SerializeField, Min(0)] float lineHeight = .15f;

        [Header("Weapon drop")]
        [Tooltip("Assets/_Game/Weapons/WeaponPickup.prefab (in DefaultNetworkPrefabs).")]
        [SerializeField] GameObject weaponPickupPrefab;

        enum Phase : byte { Ride, Warn, Charge, Turn }
        readonly NetworkVariable<Phase> phase = new();
        readonly NetworkVariable<Vector3> lineEnd = new();

        // Host
        float heading, speedNow;
        Vector3 chargeDir;
        bool blocked, turningStrike;
        float followedFor;
        const float FollowSeconds = .9f;
        readonly HashSet<IEnemyTarget> struck = new();

        // Every peer (look only)
        float lastYaw, bank;

        protected override float WarningSeconds => warnSeconds;
        // The body only darkens a little: the line is the warning.
        protected override Color WarningTint(float progress) => Color.Lerp(new Color(.45f, .08f, .12f, .55f), new Color(.85f, .8f, .85f, .7f), progress);

        public bool Charging => phase.Value == Phase.Charge;
        public bool Warning => phase.Value == Phase.Warn;
        public bool Turning => phase.Value == Phase.Turn;
        public Vector3 LineEnd => lineEnd.Value;
        public float ChargeDistance => chargeDistance;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            heading = lastYaw = transform.eulerAngles.y;
            followedFor = 0;
            turningStrike = false;
            if (chargeLine != null) chargeLine.enabled = false;
        }

        protected override void Think(Vector3 here, Vector3 push)
        {
            float dt = Time.fixedDeltaTime;
            var target = NearestTarget(out float distance);
            float targetYaw = heading;
            if (target != null)
            {
                var to = target.transform.position - here;
                to.y = 0;
                if (to.sqrMagnitude > .01f) targetYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            }
            float off = Mathf.Abs(Mathf.DeltaAngle(heading, targetYaw));
            // A player inside the turning circle can never be faced (it would circle forever): ride on straight to open
            // the distance, then come back around in a wide loop. Point at distance d, off-angle a: reachable when d >= 2R·sin(a).
            float reachable = 2 * turnRadius * Mathf.Sin(Mathf.Min(off, 90) * Mathf.Deg2Rad);
            bool insideTurn = target != null && off > lockAngle && distance < reachable;
            float steerYaw = insideTurn ? heading : targetYaw;

            // A close follower can match the straight escape indefinitely, even after a charge.
            // Commit to its current position, then pivot during the normal, dodgeable warning.
            bool followed = (phase.Value == Phase.Ride || phase.Value == Phase.Turn)
                && insideTurn && distance <= lockRange && distance > .01f;
            followedFor = followed ? followedFor + dt : 0;
            if (followedFor >= FollowSeconds)
            {
                var direction = Vector3.ProjectOnPlane(target.transform.position - here, Vector3.up).normalized;
                if (!Blocked(here, direction, Mathf.Min(distance, lookAhead)))
                {
                    BeginChargeWarning(here, direction, true);
                    return;
                }
            }

            switch (phase.Value)
            {
                case Phase.Ride:
                    Ride(here, push, steerYaw, target != null ? moveSpeed : 0, acceleration, dt);
                    if (target != null && distance <= lockRange && distance >= minLockDistance && off <= lockAngle && !blocked)
                    {
                        var dir = Vector3.ProjectOnPlane(target.transform.position - here, Vector3.up);
                        BeginChargeWarning(here, dir.normalized, false);
                    }
                    return;
                case Phase.Warn:
                    float aim = Mathf.Atan2(chargeDir.x, chargeDir.z) * Mathf.Rad2Deg;
                    if (turningStrike)
                    {
                        heading = Mathf.MoveTowardsAngle(heading, aim, 180f * dt / warnSeconds);
                        transform.rotation = Quaternion.Euler(0, heading, 0);
                    }
                    else Ride(here, push, aim, moveSpeed * warnSpeedShare, acceleration, dt);
                    if (Now < strikeAt.Value) return;
                    strikeAt.Value = 0; // attack sound on every peer
                    heading = aim;
                    speedNow = chargeSpeed;
                    struck.Clear();
                    phase.Value = Phase.Charge;
                    return;
                case Phase.Charge:
                    Charge(here, dt);
                    return;
                case Phase.Turn:
                    // Brakes down to the ride speed while turning along the wide arc back toward the player.
                    Ride(here, push, steerYaw, moveSpeed, brake, dt);
                    if (target != null && off <= lockAngle && speedNow <= moveSpeed * 1.05f) phase.Value = Phase.Ride;
                    return;
            }
        }

        void BeginChargeWarning(Vector3 here, Vector3 direction, bool pivot)
        {
            followedFor = 0;
            turningStrike = pivot;
            if (pivot) speedNow = 0;
            chargeDir = direction;
            lineEnd.Value = here + direction * chargeDistance;
            strikeAt.Value = Now + warnSeconds;
            phase.Value = Phase.Warn;
        }

        // Steers the heading toward yaw at the turning circle's rate, eases the speed toward wantSpeed and moves forward.
        void Ride(Vector3 here, Vector3 push, float yaw, float wantSpeed, float rate, float dt)
        {
            speedNow = Mathf.MoveTowards(speedNow, wantSpeed, rate * dt);
            var forward = Quaternion.Euler(0, heading, 0) * Vector3.forward;
            blocked = Blocked(here, forward, lookAhead);
            float turnSpeed = Mathf.Max(speedNow, moveSpeed * minTurnSpeedShare);
            float maxDegrees = turnSpeed / turnRadius * Mathf.Rad2Deg * dt * (blocked ? blockedTurnBoost : 1);
            if (blocked && Mathf.Abs(Mathf.DeltaAngle(heading, yaw)) < 30) yaw = heading + 90; // facing the wall: turn away anyway
            heading = Mathf.MoveTowardsAngle(heading, yaw, maxDegrees);
            if (blocked) speedNow = Mathf.MoveTowards(speedNow, moveSpeed * minTurnSpeedShare, brake * dt);
            transform.rotation = Quaternion.Euler(0, heading, 0);
            forward = transform.forward;
            if (!MoveTo(here + forward * speedNow * dt + push, false) && push != Vector3.zero) MoveTo(here + push, false);
        }

        void Charge(Vector3 here, float dt)
        {
            float left = Vector3.Dot(lineEnd.Value - here, chargeDir);
            float step = Mathf.Min(chargeSpeed * dt, Mathf.Max(0, left));
            // Charging, it only stops for a wall right in front (a player standing by a wall is still hit).
            bool wall = Blocked(here, chargeDir, Radius + .5f) || !MoveTo(here + chargeDir * step, false);
            HitAlongPath();
            if (!wall && left - step > .01f) return;
            // End of the line or a wall: no stop, it brakes into the U-turn.
            speedNow = wall ? moveSpeed * minTurnSpeedShare : chargeSpeed;
            phase.Value = Phase.Turn;
        }

        // Wall, obstacle or arena edge within `distance` ahead.
        bool Blocked(Vector3 here, Vector3 forward, float distance)
        {
            var ahead = here + forward * distance;
            if ((Arena.ClampToArena(ahead, Radius) - ahead).sqrMagnitude > .01f) return true;
            return !Arena.TryEnemyPosition(ahead, this, out _);
        }

        void HitAlongPath()
        {
            Vector3 here = transform.position;
            float reach = Radius + chargeHitPadding;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                var knight = client.PlayerObject != null ? client.PlayerObject.GetComponent<KnightCombat>() : null;
                if (knight == null || knight.IsDown || struck.Contains(knight)) continue;
                var feet = knight.transform.position;
                if (new Vector2(feet.x - here.x, feet.z - here.z).sqrMagnitude > reach * reach) continue;
                if (Mathf.Abs(feet.y - (here.y - HalfHeight)) > 1.8f) continue;
                struck.Add(knight);
                knight.TakeEnemyDamage(hitDamage); // evasion and the other augments apply inside
                if (!knight.IsDown && knight.TryGetComponent<PlayerMovement>(out var move))
                {
                    // Thrown forward and out of the line, to the side the player stood on.
                    var aside = Vector3.ProjectOnPlane(feet - here, chargeDir);
                    aside.y = 0;
                    if (aside.sqrMagnitude < .01f) aside = Vector3.Cross(Vector3.up, chargeDir);
                    var push = (chargeDir + aside.normalized).normalized;
                    move.KnockbackRpc(push * knockback + Vector3.up * knockUp);
                }
            }
            // Working turrets in the path are rammed too (no collider, same footprint test).
            if (Arena != null)
                foreach (var turret in Arena.Turrets)
                {
                    if (!IsAlive(turret) || struck.Contains(turret)) continue;
                    var foot = turret.transform.position;
                    if (new Vector2(foot.x - here.x, foot.z - here.z).sqrMagnitude > (reach + .3f) * (reach + .3f)) continue;
                    struck.Add(turret);
                    turret.TakeEnemyDamage(hitDamage);
                }
        }

        // ---------- Look, every peer ----------

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (!IsSpawned) return;
            float dt = Mathf.Max(Time.deltaTime, .0001f);
            float yaw = transform.eulerAngles.y;
            float yawRate = Mathf.DeltaAngle(lastYaw, yaw) / dt;
            lastYaw = yaw;
            float fullRate = speed / turnRadius * Mathf.Rad2Deg; // turning at ride speed: full lean
            float wantBank = -Mathf.Clamp(yawRate / Mathf.Max(1, fullRate), -1, 1) * bankAngle;
            bank = Mathf.Lerp(bank, wantBank, 1 - Mathf.Exp(-6 * dt));
            if (visual != null)
            {
                float metres = hoverHeight + Mathf.Sin(Time.time * Mathf.PI * 2 * bobFrequency + NetworkObjectId) * bobAmplitude;
                visual.localPosition = new Vector3(0, metres / Mathf.Max(.01f, transform.lossyScale.y), 0);
                visual.localRotation = Quaternion.Euler(0, 0, bank);
            }
            DrawLine();
        }

        // Undertale-like line: blinks thin and red, then thickens and turns white; gone when the charge starts.
        void DrawLine()
        {
            if (chargeLine == null) return;
            bool on = phase.Value == Phase.Warn && strikeAt.Value > 0;
            float progress = on ? 1f - Mathf.Clamp01((float)(strikeAt.Value - Now) / warnSeconds) : 0;
            if (on && progress < blinkShare) on = Mathf.FloorToInt(Time.time * blinkPerSecond * 2) % 2 == 0;
            if (chargeLine.enabled != on) chargeLine.enabled = on;
            if (!on) return;
            float t = progress < blinkShare ? 0 : (progress - blinkShare) / Mathf.Max(.01f, 1 - blinkShare);
            float width = Mathf.Lerp(lineThin, lineThick, t);
            var color = Color.Lerp(lineRed, Color.white, t);
            // Laid on the ground point by point, so bumps in the terrain do not hide parts of it.
            const int points = 16;
            var from = transform.position;
            var to = lineEnd.Value;
            float flat = from.y - HalfHeight;
            var director = WaveDirector.Instance;
            chargeLine.positionCount = points;
            for (int i = 0; i < points; i++)
            {
                var p = Vector3.Lerp(from, to, i / (points - 1f));
                p.y = director != null && director.TryGround(p, out var g, 0f) ? g.y : flat;
                chargeLine.SetPosition(i, p + Vector3.up * lineHeight);
            }
            chargeLine.startWidth = chargeLine.endWidth = width;
            chargeLine.startColor = chargeLine.endColor = color;
        }

        // Host: a random class's starter weapon pops out of the body.
        protected override void OnKilled(ulong attacker)
        {
            var picks = SoulForest.Network.GameSession.Picks;
            var kind = picks[Random.Range(0, picks.Length)].Weapon;
            var toss = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward;
            WeaponPickup.ServerSpawn(weaponPickupPrefab, kind, 0, transform.position + Vector3.up * .5f,
                Quaternion.LookRotation(toss), toss * 1.5f + Vector3.up * 4f, Random.onUnitSphere * 4f);
        }
    }
}
