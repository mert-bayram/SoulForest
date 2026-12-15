using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using SoulForest.Economy;
using SoulForest.Network;
using SoulForest.Player;

namespace SoulForest.Combat
{
    // Archer (CHAR-ARCHER-01) with the Shortbow (WPN-SHORTBOW). Arrows are host-simulated projectiles:
    // the host sweeps their hit spheres and applies hits; every peer moves a local, non-networked arrow visual.
    public partial class KnightCombat
    {
        [Header("Archer bows")]
        [SerializeField] Transform bowGrip;
        [Tooltip("Local visual only (no collider, no NetworkObject). Forward (+Z) is the flight direction.")]
        [SerializeField] GameObject arrowPrefab;
        [SerializeField, Min(1)] float arrowDamage = 22, arrowSpeed = 45, arrowRange = 60;
        [SerializeField, Min(.1f)] float arrowInterval = .5f;
        [Header("Bow aim (right mouse, owner)")]
        [SerializeField, Range(.1f, 1)] float aimMoveMultiplier = .5f, aimLookMultiplier = .5f;
        [SerializeField, Min(1)] float aimZoom = 1.3f;
        [Header("Archer Q")]
        [SerializeField, Min(.1f)] float hasteSeconds = 10, hasteSlowSeconds = 5, hasteCooldown = 15, hasteDashRecharge = 2;
        enum Payload : byte { None, Frost, Ember, Fireball, Void, Vortex, Scythe }
        struct Arrow { public Payload Effect; public bool Harvest; public float AbilityScale; public WeaponKind Spell; public int Id, Pierce, Bounces; public Vector3 Origin, Position, Direction; public float Speed, Remaining, Damage, Radius, Curvature, Travel; public HashSet<Component> Struck; }
        class ArrowView { public Payload Effect; public WeaponKind Spell; public Vector3 TipOffset; public Transform Body; public Vector3 Position, Direction; public float Speed, Remaining, Curvature, Travel; public double StuckUntil = double.MaxValue; }
        readonly List<Arrow> flying = new();
        readonly Dictionary<int, ArrowView> arrowViews = new();
        readonly List<int> finishedViews = new();
        int nextArrowId;
        InputAction aimAction;
        PlayerLook look;
        double bowShot = double.NegativeInfinity;
        Vector3 bowRest;
        BowVisual activeBow;
        // Server start and duration are replicated only on draw start/end. Owner predicts the pose.
        readonly NetworkVariable<Vector2> bowDraw = new();
        double localDrawStart;
        float localDrawSeconds, releasePull;
        float DrawSeconds => ArrowInterval * 1.6f;
        public bool DrawingBow => IsSpawned && IsArcher && HasWeapon && !IsDown &&
            (IsOwner ? localDrawSeconds > 0f : bowDraw.Value.y > 0f);
        public float BowPull
        {
            get
            {
                if (DrawingBow)
                    return IsOwner ? Mathf.Clamp01((float)(Now - localDrawStart) / localDrawSeconds)
                        : Mathf.Clamp01((float)(Now - bowDraw.Value.x) / bowDraw.Value.y);
                return IsSpawned ? releasePull * (1f - Mathf.Clamp01((float)(Now - bowShot) / .13f)) : 0f;
            }
        }

        void ResetBowDraw()
        {
            localDrawSeconds = releasePull = 0;
            bowShot = double.NegativeInfinity;
            if (IsServer && IsSpawned) bowDraw.Value = default;
        }

        bool CanDraw => IsArcher && HasWeapon && !IsDown && !SlamLocked && aimCamera != null;
        bool OwnerCanDraw => CanDraw && Cursor.lockState == CursorLockMode.Locked &&
            !SoulForest.UI.UIPointer.PanelOpen && !SoulForest.Turrets.TurretPlacer.LocalBusy;

        void UpdateBowInput()
        {
            if (OwnerCanDraw) HandleBowButton(attack.WasPressedThisFrame(), attack.IsPressed());
        }

        void HandleBowButton(bool pressed, bool held)
        {
            if (localDrawSeconds <= 0f && pressed)
            {
                localDrawStart = Now;
                localDrawSeconds = DrawSeconds;
                BeginBowDrawRpc();
            }
            // A tap can start and finish within one frame.
            if (localDrawSeconds > 0f && !held)
            {
                float pull = BowPull;
                localDrawSeconds = 0f;
                // Start the owner's return animation now, without waiting for the round trip.
                if (!IsServer) ShowBowRelease(Now, pull);
                ShootArrowRpc(aimCamera.transform.forward, pull);
            }
        }

        void ShowBowRelease(double started, float pull)
        {
            bowShot = started;
            releasePull = Mathf.Max(.16f, pull);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void BeginBowDrawRpc()
        {
            if (CanDraw && bowDraw.Value.y <= 0f)
                bowDraw.Value = new Vector2((float)Now, DrawSeconds);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void CancelBowDrawRpc() => bowDraw.Value = default;

        public bool ArcherHasted => IsArcher && IsSpawned && Now < shieldEnd.Value;
        public bool ArcherSlowed => IsArcher && IsSpawned && shieldEnd.Value > 0 && !ArcherHasted && Now < shieldEnd.Value + hasteSlowSeconds;
        // Owner only: right mouse held with the bow.
        public bool Aiming { get; private set; }
        float ArrowInterval => Mathf.Max(.15f, arrowInterval * (Weapon == WeaponKind.InfernalBow ? 1.2f : Weapon == WeaponKind.VoidBow ? .65f : 1f) / Rate(AugStat.Tempo));

        void InitializeArcher()
        {
            look = GetComponent<PlayerLook>();
            if (bowGrip != null) bowRest = bowGrip.localPosition;
            shieldEnd.OnValueChanged += HasteStarted;
            if (!IsOwner) return;
            aimAction = InputSystem.actions.FindAction("Player/AltAttack", true);
        }

        void ReleaseArcher()
        {
            shieldEnd.OnValueChanged -= HasteStarted;
            foreach (var view in arrowViews.Values) if (view.Body != null) Destroy(view.Body.gameObject);
            arrowViews.Clear();
            flying.Clear();
        }

        // Owner: Q start refills every dash charge at once.
        void HasteStarted(double previous, double current)
        {
            if (IsOwner && IsArcher && current > Now) movement.RefillDashCharges();
        }

        void UpdateArcher()
        {
            if (IsServer) SimulateArrows(Time.deltaTime);
            MoveArrowViews(Time.deltaTime);
            if (!IsArcher)
            {
                if (IsOwner)
                {
                    Aiming = false;
                    UpdateFov();
                }
                return;
            }
            if (IsServer && bowDraw.Value.y > 0f && !CanDraw) bowDraw.Value = default;
            if (IsOwner && localDrawSeconds > 0f && !OwnerCanDraw)
            {
                localDrawSeconds = 0;
                CancelBowDrawRpc();
            }
            if (activeBow)
            {
                float elapsed = (float)(Now - bowShot);
                if (!DrawingBow && elapsed < .13f) activeBow.Release(releasePull, elapsed);
                else activeBow.Pose(BowPull);
            }
            if (bowGrip != null)
                bowGrip.localPosition = bowRest - Vector3.forward * (.06f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((float)(Now - bowShot) / .18f)));
            if (!IsOwner) return;

            Aiming = !IsDown && HasWeapon && aimAction.IsPressed() && Cursor.lockState == CursorLockMode.Locked && !SoulForest.UI.UIPointer.PanelOpen;
            float speed = ArcherHasted ? 1.5f : ArcherSlowed ? .5f : 1f;
            movement.SpeedMultiplier = speed * (Aiming ? aimMoveMultiplier : 1f);
            movement.DashRechargeOverride = ArcherHasted ? hasteDashRecharge : 0f;
            if (look != null) look.SensitivityMultiplier = Aiming ? aimLookMultiplier : 1f;
            UpdateFov();
        }

        // Owner camera FOV: the player's setting (Ayarlar), zoomed in while the Archer aims.
        void UpdateFov()
        {
            if (aimCamera == null) return;
            float fov = SoulForest.UI.GameSettings.Fov;
            aimCamera.fieldOfView = Mathf.Lerp(aimCamera.fieldOfView, Aiming ? fov / aimZoom : fov, 1 - Mathf.Exp(-14 * Time.deltaTime));
        }

        // Host: Character Ability 4. +50% move speed, dash charges refilled, 2 s recharge for the effect;
        // afterwards 5 s at 50% speed. The cooldown starts when the effect ends. Ability power lengthens the effect.
        void ArcherHaste()
        {
            if (health.Value <= 0 || Now < shieldReady.Value || !CanPay(shieldCost)) return;
            Pay(shieldCost);
            shieldEnd.Value = Now + hasteSeconds * SkillPower;
            shieldReady.Value = shieldEnd.Value + Cooldown(hasteCooldown, AugStat.QHaste);
        }

        void UseBowPower()
        {
            if (!CanDraw || Now < slamReady.Value || VoidReady) return;
            switch (Weapon)
            {
                case WeaponKind.IceBow:
                    if (BeginPower(0, 10, slamCost)) StartRain();
                    break;
                case WeaponKind.InfernalBow: BeginPower(5, 12, slamCost); break;
                case WeaponKind.VoidBow:
                    if (BeginPower(0, 12, slamCost)) voidReady.Value = true;
                    break;
            }
        }

        // The owner reports the charge shown on the HUD. Limit it by server elapsed time,
        // allowing two ticks of jitter so releasing on the full pip doesn't lose a tier.
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void ShootArrowRpc(Vector3 direction, float pull)
        {
            var draw = bowDraw.Value;
            bowDraw.Value = default;
            if (!CanDraw || draw.y <= 0f || Now < swingReady || !float.IsFinite(pull)) return;
            float elapsed = (float)(Now - draw.x) + .06f;
            pull = Mathf.Clamp01(Mathf.Min(pull, elapsed / draw.y));
            var reference = aimCamera.transform.forward;
            direction = direction.sqrMagnitude > .01f ? direction.normalized : reference;
            if (!(Vector3.Dot(direction, reference) >= .8f)) direction = reference;
            swingReady = Now + Mathf.Max(.13f, ArrowInterval * .4f);

            bool full = pull >= 1f, medium = pull >= .5f;
            float speed = arrowSpeed * (full ? 1.35f : medium ? .8f : .36f);
            float range = arrowRange * (full ? 1f : medium ? .5f : 1f / 6f);
            float damage = arrowDamage * (full ? 2f : medium ? 1f : .45f);
            var origin = aimCamera.transform.position;
            SpawnArrow(origin, direction, speed, range, damage, false, pull);
            // Only the primary arrow consumes the charge, never a multishot copy or an augment.
            if (VoidReady) voidReady.Value = false;
            // İkiz Tüy: extra arrows fanned left/right around the aim.
            int extra = Mathf.Max(0, wallet.Bonus(AugStat.Multishot));
            float spread = AugmentFx.Get != null ? AugmentFx.Get.multishotSpread : 5f;
            for (int k = 1; k <= extra; k++)
            {
                float angle = spread * ((k + 1) / 2) * (k % 2 == 1 ? 1 : -1);
                SpawnArrow(origin, Quaternion.AngleAxis(angle, Vector3.up) * direction, speed, range, damage, true, pull);
            }
        }

        // Automatic volleys use the same projectile effects without bending their trajectory.
        void ServerSpawnArrow(Vector3 origin, Vector3 direction, float speed, float range, float damage, bool quiet)
            => SpawnArrow(origin, direction, speed, range, damage, quiet, -1f);

        // A negative pull denotes automatic volleys.
        void SpawnArrow(Vector3 origin, Vector3 direction, float speed, float range, float damage, bool quiet, float pull)
        {
            var effect = pull < 0f ? Payload.None : Weapon switch
            {
                WeaponKind.IceBow => Payload.Frost,
                WeaponKind.InfernalBow => InfernalActive ? Payload.Fireball : Payload.Ember,
                WeaponKind.VoidBow => VoidReady ? Payload.Vortex : Payload.Void,
                _ => Payload.None,
            };
            // A transformed shot uses skill power instead of attack power. Nova already supplies scaled damage.
            if (pull >= 0)
                damage *= effect is Payload.Fireball or Payload.Vortex
                    ? SkillPower * WeaponAbilityFactor * WeaponBaseFactor
                    : NormalPower * WeaponAttackFactor;
            var arrow = new Arrow
            {
                Id = nextArrowId++,
                Effect = effect, AbilityScale = SkillPower,
                Radius = (effect == Payload.Fireball ? .18f : .05f) * MeleeScale,
                Curvature = ArrowCurvature(range, pull),
                Origin = origin,
                Position = origin,
                Direction = direction.normalized,
                Speed = speed * wallet.Factor(AugStat.ProjectileSpeed),
                Pierce = Mathf.Max(0, wallet.Bonus(AugStat.Pierce)),
                Bounces = Mathf.Max(0, wallet.Bonus(AugStat.ArrowBounce)),
                Remaining = range,
                Damage = damage * wallet.Factor(AugStat.ArrowDamage),
            };
            flying.Add(arrow);
            LaunchArrowRpc(arrow.Id, arrow.Origin, arrow.Direction, arrow.Speed, arrow.Remaining, Now, quiet, pull, effect);
        }

        // Drop about one camera height by 75% of maximum travel. Use distance rather
        // than time so projectile speed modifiers don't change a tier's effective range.
        static float ArrowCurvature(float range, float pull)
        {
            float distance = Mathf.Max(.1f, range * .75f);
            return pull < 0 ? 0f : 1.6f / (distance * distance);
        }

        static Vector3 FlightDelta(Vector3 direction, float curvature, float travelled, float step)
            => step * (direction - Vector3.up * (curvature * (2f * travelled + step)));

        static void OrientArrow(ArrowView view)
        {
            if (view.Curvature <= 0f) return;
            var tangent = view.Direction - Vector3.up * (2f * view.Curvature * view.Travel);
            if (tangent.sqrMagnitude > .0001f) view.Body.rotation = Quaternion.LookRotation(tangent);
        }

        void SimulateArrows(float dt)
        {
            var fx = AugmentFx.Get;
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var arrow = flying[i];
                float advance = Mathf.Min(arrow.Speed * dt, arrow.Remaining);
                if (advance <= 0f) continue;
                // Subdivide fast, curved shots so a short E shot still follows the arc at low FPS.
                int parts = Mathf.Max(1, Mathf.CeilToInt(advance * Mathf.Sqrt(arrow.Curvature / .04f)));
                float step = advance / parts;
                bool stopped = false;
                for (int part = 0; part < parts; part++)
                {
                    var delta = FlightDelta(arrow.Direction, arrow.Curvature, arrow.Travel, step);
                    if (TraceArrow(ref arrow, delta, fx, out stopped)) break;
                    arrow.Position += delta;
                    arrow.Travel += step;
                    arrow.Remaining -= step;
                }
                if (!stopped && arrow.Remaining <= .0001f && !IsDown &&
                    arrow.Effect is Payload.Void or Payload.Vortex or Payload.Fireball)
                {
                    ApplyPayload(ref arrow, arrow.Position, null);
                    StopArrowRpc(arrow.Id, arrow.Position, false);
                }
                if (stopped || arrow.Remaining <= .0001f) flying.RemoveAt(i);
                else flying[i] = arrow;
            }
        }

        // True when this step ended with a stop or a redirect.
        bool TraceArrow(ref Arrow arrow, Vector3 delta, AugmentFx fx, out bool stopped)
        {
            stopped = false;
            var hits = Physics.SphereCastAll(arrow.Position, arrow.Radius, delta.normalized, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.transform.IsChildOf(transform)) continue;
                var ally = hit.collider.GetComponentInParent<KnightCombat>();
                if (ally != null && !CanHitAlly(ally)) continue; // passes through team mates without friendly fire
                var target = hit.collider.GetComponentInParent<IKnightDamageTarget>();
                if (target != null && arrow.Struck != null && arrow.Struck.Contains((Component)target)) continue;
                // Initial overlaps report a zero contact point, including on a ricochet.
                var contact = hit.distance > 0f ? hit.point : arrow.Position;
                bool landed = target != null && !IsDown && DealHit(target, arrow.Damage, Vector3.Distance(arrow.Origin, contact));
                if (landed) ConfirmHitRpc();
                if (!IsDown && (target == null || landed))
                    ApplyPayload(ref arrow, contact, target as SoulForest.Enemies.EnemyBase);
                // Barut Ucu: small explosion where the arrow lands (target or ground).
                if (arrow.Spell == WeaponKind.None && arrow.Effect != Payload.Scythe && wallet.Bonus(AugStat.ArrowBlast) > 0 && fx != null) ArrowBlast(contact, arrow.Damage * fx.arrowBlastShare, target as Component, fx);
                if (target != null)
                {
                    (arrow.Struck ??= new HashSet<Component>()).Add((Component)target);
                    // Diken Ucu / Kemik Delgi: the arrow flies on through a target while it has pierces left.
                    if (arrow.Pierce > 0)
                    {
                        arrow.Pierce--;
                        continue;
                    }
                    // Sekme Teli: turn toward the nearest other enemy.
                    float reach = arrow.Spell == WeaponKind.Starwand ? 8f : fx != null ? fx.arrowBounceRange : 0;
                    if (arrow.Bounces > 0 && reach > 0 && BounceTarget(contact, arrow.Struck, reach, out var next))
                    {
                        arrow.Bounces--;
                        arrow.Direction = (next - contact).normalized;
                        arrow.Position = contact;
                        arrow.Remaining = Mathf.Max(arrow.Remaining, reach + 2);
                        if (arrow.Spell == WeaponKind.Starwand) arrow.Damage *= .6f;
                        RedirectArrowRpc(arrow.Id, contact, arrow.Direction);
                        arrow.Curvature = 0f; // homing bounce travels directly to the next target
                        return true;
                    }
                }
                if (arrow.Spell == WeaponKind.BlazingWand && health.Value > 0)
                {
                    LiveEnemiesNear(contact, 2.4f);
                    foreach (var enemy in scratchEnemies)
                        if (enemy && enemy.IsSpawned && arrow.Struck?.Contains(enemy) != true)
                            DealHit(enemy, arrow.Damage * .4f, Vector3.Distance(arrow.Origin, contact));
                }
                StopArrowRpc(arrow.Id, contact, target != null);
                stopped = true;
                return true;
            }
            return false;
        }

        // Host: nearest live enemy (chest height) not yet struck by this arrow, in reach.
        bool BounceTarget(Vector3 from, HashSet<Component> struck, float range, out Vector3 point)
        {
            point = default;
            var director = SoulForest.Enemies.WaveDirector.Instance;
            if (director == null) return false;
            float best = range * range;
            foreach (var enemy in director.LiveEnemies)
            {
                if (enemy == null || !enemy.IsSpawned || struck.Contains(enemy)) continue;
                var aim = enemy.transform.position;
                float sqr = (aim - from).sqrMagnitude;
                if (sqr >= best) continue;
                best = sqr;
                point = aim;
            }
            return best < range * range;
        }

        // Host: Barut Ucu explosion (enemies only, the arrow's own target already took the full hit).
        void ArrowBlast(Vector3 at, float damage, Component skip, AugmentFx fx)
        {
            var director = SoulForest.Enemies.WaveDirector.Instance;
            if (director == null) return;
            var hit = new List<SoulForest.Enemies.EnemyBase>();
            foreach (var enemy in director.LiveEnemies)
                if (enemy != null && enemy.IsSpawned && enemy != skip && (enemy.transform.position - at).sqrMagnitude <= fx.arrowBlastRadius * fx.arrowBlastRadius)
                    hit.Add(enemy);
            foreach (var enemy in hit) DealHit(enemy, damage, Vector3.Distance(transform.position, at));
            ArrowBlastRpc(at);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ArrowBlastRpc(Vector3 at)
        {
            SoulForest.Audio.AudioManager.Play(SoulForest.Audio.SoundId.ArrowBlast, at);
            var fx = AugmentFx.Get;
            if (fx != null && fx.arrowBlast != null) Instantiate(fx.arrowBlast, at, Quaternion.identity);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void RedirectArrowRpc(int id, Vector3 from, Vector3 direction)
        {
            if (!arrowViews.TryGetValue(id, out var view) || view.Body == null) return;
            if (view.Spell == WeaponKind.Starwand) MageVfx.Burst(from, false);
            else SoulForest.Audio.AudioManager.Play(SoulForest.Audio.SoundId.ArrowBounce, from);
            view.TipOffset = Vector3.zero;
            view.Position = from;
            view.Direction = direction;
            view.Curvature = 0f;
            view.Remaining = Mathf.Max(view.Remaining, (view.Spell == WeaponKind.Starwand || AugmentFx.Get == null ? 8f : AugmentFx.Get.arrowBounceRange) + 2);
            view.Body.SetPositionAndRotation(from, Quaternion.LookRotation(direction));
        }

        [Rpc(SendTo.ClientsAndHost)]
        void LaunchArrowRpc(int id, Vector3 origin, Vector3 direction, float speed, float range, double started, bool quiet, float pull, Payload effect)
        {
            // quiet: extra arrows of one shot / Ok Fırtınası (one sound, no bow recoil, no camera origin snap).
            if (!quiet)
            {
                SoulForest.Audio.AudioManager.Play(SoulForest.Audio.SoundId.ShortbowShot, origin);
                if (!IsOwner || IsServer) ShowBowRelease(started, pull);
            }
            if (arrowPrefab == null) return;
            // The shooter sees the arrow leave its own camera (the host's copy of it lags a little on clients).
            if (!quiet && IsOwner && aimCamera != null) origin = aimCamera.transform.position;
            float travelled = Mathf.Min(range, speed * Mathf.Max(0, (float)(Now - started)));
            float curve = ArrowCurvature(range, pull);
            var view = new ArrowView
            {
                Effect = effect,
                Body = effect == Payload.Fireball ? MageVfx.Projectile(origin, direction, true, 1)
                    : Instantiate(arrowPrefab, origin, Quaternion.LookRotation(direction)).transform,
                Position = origin + FlightDelta(direction, curve, 0f, travelled),
                Curvature = curve,
                Travel = travelled,
                Direction = direction,
                Speed = speed,
                Remaining = range - travelled,
            };
            view.Body.localScale *= MeleeScale;
            if (effect is Payload.Vortex or Payload.Void)
                WeaponVfx.VoidTrail(view.Body, effect == Payload.Vortex);
            OrientArrow(view);
            view.Body.position = view.Position;
            view.Body.name = "Arrow (" + OwnerClientId + ")";
            arrowViews[id] = view;
        }

        [Rpc(SendTo.ClientsAndHost)]
        void StopArrowRpc(int id, Vector3 point, bool hitTarget)
        {
            if (!arrowViews.TryGetValue(id, out var view)) return;
            if (view.Spell != WeaponKind.None) MageVfx.Burst(point, view.Spell == WeaponKind.BlazingWand);
            if (view.Spell != WeaponKind.None || view.Effect is Payload.Fireball or Payload.Scythe || hitTarget || view.Body == null)
            {
                if (view.Body != null) Destroy(view.Body.gameObject);
                arrowViews.Remove(id);
                return;
            }
            view.Body.position = point - view.Body.forward * .25f; // stuck in the obstacle for a moment
            view.Speed = 0;
            view.StuckUntil = Now + 2;
        }

        void MoveArrowViews(float dt)
        {
            if (arrowViews.Count == 0) return;
            finishedViews.Clear();
            foreach (var pair in arrowViews)
            {
                var view = pair.Value;
                if (view.Body == null || Now >= view.StuckUntil) { finishedViews.Add(pair.Key); continue; }
                if (view.Speed <= 0) continue;
                float step = Mathf.Min(view.Speed * dt, view.Remaining);
                view.Position += FlightDelta(view.Direction, view.Curvature, view.Travel, step);
                view.Travel += step;
                OrientArrow(view);
                view.Remaining -= step;
                view.TipOffset = Vector3.MoveTowards(view.TipOffset, Vector3.zero, dt * 12f);
                view.Body.position = view.Position + view.TipOffset;
                if (view.Remaining <= 0) finishedViews.Add(pair.Key);
            }
            foreach (var id in finishedViews)
            {
                if (arrowViews[id].Body != null) Destroy(arrowViews[id].Body.gameObject);
                arrowViews.Remove(id);
            }
        }
    }
}
