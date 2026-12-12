using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Walogamejam.Combat;

namespace Walogamejam.Enemies
{
    // Uçan Göz (GAME_DESIGN "Düşmanlar"): flies about 3.5 m up and circles its target with a slight bob. Every few seconds
    // it locks on (shake, red glow, a thin red line to the aim point and a red circle on the ground), then rushes very
    // fast through that point, slows down a bit beyond it and climbs back; 2-3 rushes, then a rest.
    // Host simulates; target, phase and the aim point are synced. The look is 2D: three quads (front / side / back) picked
    // on every peer from its own camera. Forward is eye → target; front/back quads stand across forward, the side quad
    // lies along it (normal = the eye's right axis) and is mirrored so the pupil always looks at the target.
    public sealed class FlyingEye : EnemyBase
    {
        [Header("Uçan Göz: hover (balance TBD)")]
        [SerializeField, Min(1)] float hoverHeight = 3.5f;
        [Tooltip("Circles the target at this distance (metres).")]
        [SerializeField, Min(1)] float orbitRadius = 6f;
        [SerializeField] float orbitDegreesPerSecond = 35f;
        [SerializeField, Min(0)] float bobAmplitude = .35f, bobFrequency = 1.1f;

        [Header("Rush (balance TBD)")]
        [Tooltip("Lock-on before each rush: shake, red glow and the indicator.")]
        [SerializeField, Min(.1f)] float lockSeconds = .65f;
        [SerializeField, Min(1)] float rushSpeed = 24f;
        [Tooltip("After the aim point the rush goes on about this many metres while slowing to a stop.")]
        [SerializeField, Min(.1f)] float rushOvershoot = 4f;
        [Tooltip("Rushes in a row (random between x and y), then a rest.")]
        [SerializeField] Vector2Int rushesPerVolley = new(2, 3);
        [SerializeField, Min(0)] float betweenRushes = .5f;
        [Tooltip("Hover time after a volley (and before the first one).")]
        [SerializeField, Min(0)] float restSeconds = 3f;
        [Tooltip("The rush aims this high above the target's feet (chest).")]
        [SerializeField, Min(0)] float aimHeight = 1f;
        [Tooltip("Players and turrets this close to the eye during a rush are hit (once per rush).")]
        [SerializeField, Min(.1f)] float hitRadius = 1.1f;
        [Tooltip("A rush never goes lower than this above the ground.")]
        [SerializeField, Min(.2f)] float minRushHeight = .8f;

        [Header("Sprites (Art/Enemies/FlyingEye, quads with Materials/Runtime/FlyingEye*.mat)")]
        [SerializeField] Transform front, side, back;
        [Tooltip("Quad edge in metres (the whole 1024 px drawing).")]
        [SerializeField, Min(.1f)] float spriteSize = 2.6f;
        [Tooltip("Eyeball centre in the front and back drawings (UV from the bottom left). It sits on the body centre.")]
        [SerializeField] Vector2 frontCenter = new(.45f, .45f);
        [Tooltip("Eyeball centre in the side drawing (UV). The pupil is on the left and points forward; the veins trail behind.")]
        [SerializeField] Vector2 sideCenter = new(.44f, .44f);
        [Tooltip("Front below this angle between eye→viewer and forward, back above 180 minus it, side in between.")]
        [SerializeField, Range(10, 80)] float frontAngle = 45f;
        [Tooltip("Stretch along the rush at full rush speed (squash across it).")]
        [SerializeField, Min(1)] float rushStretch = 1.3f;
        [SerializeField, Min(0)] float lockShake = .12f;

        [Header("Indicator (Materials/Runtime/EnemyIndicator.mat)")]
        [SerializeField] LineRenderer aimLine;
        [SerializeField] LineRenderer groundCircle;
        [SerializeField, Min(.1f)] float circleRadius = 1.2f;
        [SerializeField] Color indicatorColor = new(1f, .08f, .08f, .9f);

        enum Phase : byte { Hover, Lock, Rush }
        readonly NetworkVariable<ulong> targetId = new();
        readonly NetworkVariable<Phase> phase = new();
        readonly NetworkVariable<Vector3> rushPoint = new(); // target's feet at lock-on; the rush aims aimHeight above

        // Host
        float orbitAngle, nextRush, rushSpeedNow, rushDecel, rushToPoint;
        int rushesLeft;
        ulong orbiting;
        Vector3 rushDir;
        readonly HashSet<IEnemyTarget> struck = new();

        // Every peer (look only)
        Vector3 lastPos;
        float shownSpeed;
        Vector3 travel;

        protected override bool Flying => true;
        protected override float WarningSeconds => lockSeconds;
        protected override Color WarningTint(float progress) => Color.Lerp(new Color(1f, .45f, .45f), new Color(1f, .08f, .08f), progress);

        /// <summary>Host: the eye is rushing (tests, Kodeks behaviour check).</summary>
        public bool Rushing => phase.Value == Phase.Rush;
        public bool LockedOn => phase.Value == Phase.Lock;
        public Vector3 RushPoint => rushPoint.Value;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (IsServer)
            {
                var p = transform.position;
                p.y = GroundY(p) + hoverHeight; // spawned on the ground point: lift to the flying height at once
                transform.position = p;
                NewVolley();
                nextRush = Time.time + restSeconds * .6f + Random.value;
            }
            lastPos = transform.position;
            SetIndicator(false);
        }

        void NewVolley() => rushesLeft = Random.Range(Mathf.Max(1, rushesPerVolley.x), Mathf.Max(1, rushesPerVolley.y) + 1);

        float GroundY(Vector3 at) => Arena != null && Arena.TryGround(at, out var g, 0f) ? g.y : at.y - hoverHeight;

        protected override void Think(Vector3 here, Vector3 push)
        {
            float dt = Time.fixedDeltaTime;
            push.y = 0;
            switch (phase.Value)
            {
                case Phase.Lock:
                    Face(here, rushPoint.Value + Vector3.up * aimHeight);
                    if (Now < strikeAt.Value) return;
                    strikeAt.Value = 0; // everyone: the warning ends, the attack sound plays
                    StartRush(here);
                    return;
                case Phase.Rush:
                    Rush(here, dt);
                    return;
            }

            var target = NearestTarget(out _);
            if (target == null)
            {
                targetId.Value = 0;
                if (push != Vector3.zero) transform.position = Arena.ClampToArena(here + push, Radius);
                return;
            }
            var center = target.transform.position;
            ulong id = target is NetworkBehaviour nb ? nb.NetworkObjectId : 0;
            if (id != orbiting)
            {
                // New target: start the circle where the eye already is, so it does not jump across.
                orbiting = id;
                var from = here - center;
                orbitAngle = Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg;
            }
            targetId.Value = id;
            orbitAngle += orbitDegreesPerSecond * dt;
            var goal = center + Quaternion.Euler(0, orbitAngle, 0) * Vector3.forward * orbitRadius;
            goal.y = GroundY(goal) + hoverHeight + Mathf.Sin(Time.time * Mathf.PI * 2 * bobFrequency + NetworkObjectId) * bobAmplitude;
            var next = Vector3.MoveTowards(here, goal, moveSpeed * dt) + push;
            transform.position = Arena.ClampToArena(next, Radius);
            Face(here, center + Vector3.up * aimHeight);

            if (Time.time < nextRush) return;
            rushPoint.Value = center; // feet: the ground circle; the rush aims at the chest above it
            strikeAt.Value = Now + lockSeconds;
            phase.Value = Phase.Lock;
        }

        void StartRush(Vector3 here)
        {
            var aim = rushPoint.Value + Vector3.up * aimHeight;
            aim.y = Mathf.Max(aim.y, GroundY(aim) + minRushHeight);
            var line = aim - here;
            rushToPoint = line.magnitude;
            rushDir = rushToPoint > .01f ? line / rushToPoint : transform.forward;
            rushSpeedNow = rushSpeed;
            rushDecel = rushSpeed * rushSpeed / (2f * rushOvershoot); // stops rushOvershoot metres past the point
            struck.Clear();
            phase.Value = Phase.Rush;
        }

        void Rush(Vector3 here, float dt)
        {
            float step = rushSpeedNow * dt;
            if (rushToPoint > 0) rushToPoint -= step;
            else rushSpeedNow = Mathf.Max(0, rushSpeedNow - rushDecel * dt);
            var next = here + rushDir * step;
            next.y = Mathf.Max(next.y, GroundY(next) + minRushHeight);
            transform.position = Arena.ClampToArena(next, Radius);
            if ((next - here).sqrMagnitude > .0001f) transform.rotation = Quaternion.LookRotation(next - here);
            HitAlongPath();
            if (rushSpeedNow > .05f) return;
            phase.Value = Phase.Hover; // climbs back to the hover height on the way back to the circle
            orbiting = 0;
            if (--rushesLeft > 0) nextRush = Time.time + betweenRushes;
            else
            {
                NewVolley();
                nextRush = Time.time + restSeconds;
            }
        }

        void Face(Vector3 here, Vector3 point)
        {
            if ((point - here).sqrMagnitude > .0001f) transform.rotation = Quaternion.LookRotation(point - here);
        }

        void HitAlongPath()
        {
            Vector3 here = transform.position;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                var knight = client.PlayerObject != null ? client.PlayerObject.GetComponent<KnightCombat>() : null;
                if (knight == null || knight.IsDown || struck.Contains(knight)) continue;
                var feet = knight.transform.position;
                // Distance to the player's body (a segment from knee to head height).
                float y = Mathf.Clamp(here.y, feet.y + .3f, feet.y + 1.7f);
                if ((new Vector3(feet.x, y, feet.z) - here).sqrMagnitude > (hitRadius + .4f) * (hitRadius + .4f)) continue;
                struck.Add(knight);
                knight.TakeEnemyDamage(hitDamage); // evasion and the other augments apply inside
            }
            if (Arena == null) return;
            foreach (var turret in Arena.Turrets)
            {
                if (!IsAlive(turret) || struck.Contains(turret)) continue;
                var aim = turret.transform.position + Vector3.up * turret.AimHeight;
                if ((aim - here).sqrMagnitude > (hitRadius + .5f) * (hitRadius + .5f)) continue;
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
            var moved = transform.position - lastPos;
            lastPos = transform.position;
            shownSpeed = Mathf.Lerp(shownSpeed, moved.magnitude / dt, 1 - Mathf.Exp(-12 * dt));
            if (moved.sqrMagnitude > .000001f) travel = moved.normalized;

            var p = phase.Value;
            var body = transform.position;
            if (p == Phase.Lock) body += Random.insideUnitSphere * lockShake;
            var aim = rushPoint.Value + Vector3.up * aimHeight;

            // Forward: eye → target (rush: along the flight once past the point).
            Vector3 look;
            if (p == Phase.Lock) look = aim - body;
            else if (p == Phase.Rush) look = shownSpeed > 2f ? travel : aim - body;
            else look = TargetPosition(out var t) ? t + Vector3.up * aimHeight - body : transform.forward;
            if (look.sqrMagnitude < .0001f) look = transform.forward;
            var f = look.normalized;
            var up = Vector3.ProjectOnPlane(Vector3.up, f);
            up = up.sqrMagnitude > .0001f ? up.normalized : Vector3.forward;
            var right = Vector3.Cross(up, f);

            var cam = LootOrb.Viewer();
            var toViewer = cam != null ? (cam.transform.position - body).normalized : -f;
            float angle = Vector3.Angle(toViewer, f);
            float stretch = p == Phase.Rush ? 1 + (rushStretch - 1) * Mathf.Clamp01(shownSpeed / rushSpeed) : 1;
            float across = spriteSize / Mathf.Sqrt(stretch);

            bool showFront = angle < frontAngle, showBack = angle > 180 - frontAngle;
            Show(front, showFront);
            Show(back, showBack);
            Show(side, !showFront && !showBack);
            if (showFront) Place(front, body, f, up, null, frontCenter, across, across);
            else if (showBack) Place(back, body, -f, up, null, frontCenter, across, across);
            else
            {
                float s = Vector3.Dot(toViewer, right) >= 0 ? 1 : -1;
                // u grows away from the pupil: the pupil (left of the drawing) points along forward.
                Place(side, body, right * s, up, -f, sideCenter, spriteSize * stretch, across);
            }

            DrawIndicator(p == Phase.Lock, body, aim);
        }

        static void Show(Transform quad, bool on)
        {
            if (quad != null && quad.gameObject.activeSelf != on) quad.gameObject.SetActive(on);
        }

        // Quad facing `normal` (its visible side, toward the viewer). uDir: the drawing's +u direction (mirrors when needed).
        static void Place(Transform quad, Vector3 body, Vector3 normal, Vector3 up, Vector3? uDir, Vector2 center, float width, float height)
        {
            if (quad == null) return;
            var rotation = Quaternion.LookRotation(-normal, up); // a Quad's visible face points along its -Z
            var x = rotation * Vector3.right;
            float sx = uDir.HasValue && Vector3.Dot(x, uDir.Value) < 0 ? -width : width;
            var u = x * Mathf.Sign(sx);
            quad.SetPositionAndRotation(body - u * ((center.x - .5f) * width) - up * ((center.y - .5f) * height), rotation);
            quad.localScale = new Vector3(sx, height, 1);
        }

        bool TargetPosition(out Vector3 position)
        {
            position = default;
            if (targetId.Value == 0 || NetworkManager == null || NetworkManager.SpawnManager == null) return false;
            if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(targetId.Value, out var target) || target == null) return false;
            position = target.transform.position;
            return true;
        }

        void SetIndicator(bool on)
        {
            if (aimLine != null && aimLine.enabled != on) aimLine.enabled = on;
            if (groundCircle != null && groundCircle.enabled != on) groundCircle.enabled = on;
        }

        // Thin red line eye → aim point and a red circle on the ground under it, while locking on.
        void DrawIndicator(bool on, Vector3 body, Vector3 aim)
        {
            SetIndicator(on);
            if (!on) return;
            float pulse = .75f + .25f * Mathf.Sin(Time.time * 24f);
            var color = indicatorColor * new Color(1, 1, 1, pulse);
            if (aimLine != null)
            {
                aimLine.positionCount = 2;
                aimLine.SetPosition(0, body);
                aimLine.SetPosition(1, aim);
                aimLine.startColor = aimLine.endColor = color;
            }
            if (groundCircle == null) return;
            const int points = 40;
            groundCircle.loop = true;
            groundCircle.positionCount = points;
            var c = rushPoint.Value + Vector3.up * .06f; // the target's feet: on the ground
            for (int i = 0; i < points; i++)
            {
                float a = i * Mathf.PI * 2 / points;
                groundCircle.SetPosition(i, c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * circleRadius);
            }
            groundCircle.startColor = groundCircle.endColor = color;
        }
    }
}
