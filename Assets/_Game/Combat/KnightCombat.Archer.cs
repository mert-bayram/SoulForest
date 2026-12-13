using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using Walogamejam.Economy;
using Walogamejam.Network;
using Walogamejam.Player;

namespace Walogamejam.Combat
{
    // Archer (CHAR-ARCHER-01 Ishida) with the Shortbow (WPN-SHORTBOW). Arrows are host-simulated projectiles:
    // the host steps them with raycasts and applies hits; every peer moves a local, non-networked arrow visual.
    public partial class KnightCombat
    {
        [Header("Shortbow prototype")]
        [SerializeField] Transform bowGrip;
        [Tooltip("Local visual only (no collider, no NetworkObject). Forward (+Z) is the flight direction.")]
        [SerializeField] GameObject arrowPrefab;
        [SerializeField, Min(1)] float arrowDamage = 22, arrowSpeed = 45, arrowRange = 60;
        [SerializeField, Min(.1f)] float arrowInterval = .5f;
        [Header("Shortbow aim (right mouse, owner)")]
        [SerializeField, Range(.1f, 1)] float aimMoveMultiplier = .5f, aimLookMultiplier = .5f;
        [SerializeField, Min(1)] float aimZoom = 1.3f;
        [Header("Archer Q / Shortbow E (CONTENT_CATALOG)")]
        [SerializeField, Min(.1f)] float hasteSeconds = 10, hasteSlowSeconds = 5, hasteCooldown = 15, hasteDashRecharge = 2;
        [SerializeField, Min(.1f)] float quickShotSeconds = 4, quickShotCooldown = 4;
        [SerializeField, Min(1)] float quickShotSpeedMultiplier = 5;
        [Tooltip("Open design decision (GAME_DESIGN): off = cooldown starts on use, like the other prototype abilities.")]
        [SerializeField] bool quickShotCooldownAfterEffect;

        readonly NetworkVariable<double> quickShotEnd = new();
        struct Arrow { public WeaponKind Spell; public int Id, Pierce, Bounces; public Vector3 Origin, Position, Direction; public float Speed, Remaining, Damage; public HashSet<Component> Struck; }
        class ArrowView { public WeaponKind Spell; public Vector3 TipOffset; public Transform Body; public Vector3 Position, Direction; public float Speed, Remaining; public double StuckUntil = double.MaxValue; }
        readonly List<Arrow> flying = new();
        readonly Dictionary<int, ArrowView> arrowViews = new();
        readonly List<int> finishedViews = new();
        int nextArrowId;
        InputAction aimAction;
        PlayerLook look;
        double bowShot = double.NegativeInfinity;
        Vector3 bowRest;
        BowVisual activeBow;
        float bowCycle = .5f;

        public bool ArcherHasted => IsArcher && IsSpawned && Now < shieldEnd.Value;
        public bool ArcherSlowed => IsArcher && IsSpawned && shieldEnd.Value > 0 && !ArcherHasted && Now < shieldEnd.Value + hasteSlowSeconds;
        public bool QuickShotActive => IsArcher && IsSpawned && Now < quickShotEnd.Value;
        // Owner only: right mouse held with the bow.
        public bool Aiming { get; private set; }
        float ArrowInterval => Mathf.Max(.15f, arrowInterval * (Weapon == WeaponKind.Longbow ? 1.2f : Weapon == WeaponKind.Swiftbow ? .65f : 1f) / Rate(AugStat.Tempo));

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
            if (activeBow) activeBow.Pose((float)(Now - bowShot) / bowCycle);
            if (bowGrip != null)
                bowGrip.localPosition = bowRest - Vector3.forward * (.06f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((float)(Now - bowShot) / .18f)));
            if (!IsOwner) return;

            Aiming = !IsDown && HasWeapon && aimAction.IsPressed() && Cursor.lockState == CursorLockMode.Locked && !Walogamejam.UI.UIPointer.PanelOpen;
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
            float fov = Walogamejam.UI.GameSettings.Fov;
            aimCamera.fieldOfView = Mathf.Lerp(aimCamera.fieldOfView, Aiming ? fov / aimZoom : fov, 1 - Mathf.Exp(-14 * Time.deltaTime));
        }

        // Host: Character Ability 4. +50% move speed, dash charges refilled, 2 s recharge for the effect;
        // afterwards 5 s at 50% speed. The cooldown starts when the effect ends. Ability power lengthens the effect.
        void ArcherHaste()
        {
            if (health.Value <= 0 || Now < shieldReady.Value || !CanPay(shieldCost)) return;
            Pay(shieldCost);
            shieldEnd.Value = Now + hasteSeconds * abilityMultiplier;
            shieldReady.Value = shieldEnd.Value + Cooldown(hasteCooldown, AugStat.QHaste);
        }

        // Host: Weapon Ability 5. Much faster arrows, half range, no damage penalty.
        // Cooldown start is an open decision (Inspector toggle, default on use). Ability power lengthens the effect.
        void QuickShot()
        {
            if (health.Value <= 0 || QuickShotActive || Now < slamReady.Value || !CanPay(slamCost)) return;
            Pay(slamCost);
            quickShotEnd.Value = Now + quickShotSeconds * abilityMultiplier;
            slamReady.Value = (quickShotCooldownAfterEffect ? quickShotEnd.Value : Now) + Cooldown(quickShotCooldown, AugStat.EHaste);
        }

        // Owner sends its aim; the host checks it against the synced camera and the fire rate.
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void ShootArrowRpc(Vector3 direction)
        {
            if (!IsArcher || !HasWeapon || health.Value <= 0 || SlamLocked || Now < swingReady || aimCamera == null) return;
            var reference = aimCamera.transform.forward;
            direction = direction.sqrMagnitude > .01f ? direction.normalized : reference;
            if (Vector3.Dot(direction, reference) < .8f) direction = reference;
            swingReady = Now + ArrowInterval;
            bool quick = QuickShotActive;
            float speed = arrowSpeed * (quick ? quickShotSpeedMultiplier : 1f);
            float range = arrowRange * AugScale(AugStat.Range) * (quick ? .5f : 1f);
            var origin = aimCamera.transform.position;
            ServerSpawnArrow(origin, direction, speed, range, arrowDamage * strengthMultiplier * WeaponAttackFactor, false);
            // İkiz Tüy: extra arrows fanned left/right around the aim.
            int extra = Mathf.Max(0, wallet.Bonus(AugStat.Multishot));
            float spread = AugmentFx.Get != null ? AugmentFx.Get.multishotSpread : 5f;
            for (int k = 1; k <= extra; k++)
            {
                float angle = spread * ((k + 1) / 2) * (k % 2 == 1 ? 1 : -1);
                ServerSpawnArrow(origin, Quaternion.AngleAxis(angle, Vector3.up) * direction, speed, range, arrowDamage * strengthMultiplier * WeaponAttackFactor, true);
            }
        }

        // Host: one host-simulated arrow with this player's arrow augments (Shortbow shots and Ok Fırtınası).
        void ServerSpawnArrow(Vector3 origin, Vector3 direction, float speed, float range, float damage, bool quiet)
        {
            var arrow = new Arrow
            {
                Id = nextArrowId++,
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
            LaunchArrowRpc(arrow.Id, arrow.Origin, arrow.Direction, arrow.Speed, arrow.Remaining, Now, quiet, ArrowInterval);
        }

        void SimulateArrows(float dt)
        {
            var fx = AugmentFx.Get;
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var arrow = flying[i];
                float step = Mathf.Min(arrow.Speed * dt, arrow.Remaining);
                var hits = Physics.RaycastAll(arrow.Position, arrow.Direction, step, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                bool stopped = false, redirected = false;
                foreach (var hit in hits)
                {
                    if (hit.transform.IsChildOf(transform)) continue;
                    var ally = hit.collider.GetComponentInParent<KnightCombat>();
                    if (ally != null && !CanHitAlly(ally)) continue; // passes through team mates without friendly fire
                    var target = hit.collider.GetComponentInParent<IKnightDamageTarget>();
                    if (target != null && arrow.Struck != null && arrow.Struck.Contains((Component)target)) continue;
                    if (target != null && health.Value > 0)
                    {
                        DealHit(target, arrow.Damage, Vector3.Distance(arrow.Origin, hit.point));
                        ConfirmHitRpc();
                    }
                    // Barut Ucu: small explosion where the arrow lands (target or ground).
                    if (arrow.Spell == WeaponKind.None && wallet.Bonus(AugStat.ArrowBlast) > 0 && fx != null) ArrowBlast(hit.point, arrow.Damage * fx.arrowBlastShare, target as Component, fx);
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
                        float reach = arrow.Spell == WeaponKind.Wand ? 8f : fx != null ? fx.arrowBounceRange : 0;
                        if (arrow.Bounces > 0 && reach > 0 && BounceTarget(hit.point, arrow.Struck, reach, out var next))
                        {
                            arrow.Bounces--;
                            arrow.Direction = (next - hit.point).normalized;
                            arrow.Position = hit.point;
                            arrow.Remaining = Mathf.Max(arrow.Remaining, reach + 2);
                            if (arrow.Spell == WeaponKind.Wand) arrow.Damage *= .6f;
                            RedirectArrowRpc(arrow.Id, hit.point, arrow.Direction);
                            redirected = true;
                            break;
                        }
                    }
                    if (arrow.Spell == WeaponKind.Staff && health.Value > 0)
                    {
                        LiveEnemiesNear(hit.point, 2.4f);
                        foreach (var enemy in scratchEnemies)
                            if (enemy && enemy.IsSpawned && arrow.Struck?.Contains(enemy) != true)
                                DealHit(enemy, arrow.Damage * .4f, Vector3.Distance(arrow.Origin, hit.point));
                    }
                    StopArrowRpc(arrow.Id, hit.point, target != null);
                    stopped = true;
                    break;
                }
                if (!redirected)
                {
                    arrow.Position += arrow.Direction * step;
                    arrow.Remaining -= step;
                }
                if (stopped || arrow.Remaining <= 0) flying.RemoveAt(i);
                else flying[i] = arrow;
            }
        }

        // Host: nearest live enemy (chest height) not yet struck by this arrow, in reach.
        bool BounceTarget(Vector3 from, HashSet<Component> struck, float range, out Vector3 point)
        {
            point = default;
            var director = Walogamejam.Enemies.WaveDirector.Instance;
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
            var director = Walogamejam.Enemies.WaveDirector.Instance;
            if (director == null) return;
            var hit = new List<Walogamejam.Enemies.EnemyBase>();
            foreach (var enemy in director.LiveEnemies)
                if (enemy != null && enemy.IsSpawned && enemy != skip && (enemy.transform.position - at).sqrMagnitude <= fx.arrowBlastRadius * fx.arrowBlastRadius)
                    hit.Add(enemy);
            foreach (var enemy in hit) DealHit(enemy, damage, Vector3.Distance(transform.position, at));
            ArrowBlastRpc(at);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ArrowBlastRpc(Vector3 at)
        {
            Walogamejam.Audio.AudioManager.Play(Walogamejam.Audio.SoundId.ArrowBlast, at);
            var fx = AugmentFx.Get;
            if (fx != null && fx.arrowBlast != null) Instantiate(fx.arrowBlast, at, Quaternion.identity);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void RedirectArrowRpc(int id, Vector3 from, Vector3 direction)
        {
            if (!arrowViews.TryGetValue(id, out var view) || view.Body == null) return;
            if (view.Spell == WeaponKind.Wand) MageVfx.Burst(from, false);
            else Walogamejam.Audio.AudioManager.Play(Walogamejam.Audio.SoundId.ArrowBounce, from);
            view.TipOffset = Vector3.zero;
            view.Position = from;
            view.Direction = direction;
            view.Remaining = Mathf.Max(view.Remaining, (view.Spell == WeaponKind.Wand || AugmentFx.Get == null ? 8f : AugmentFx.Get.arrowBounceRange) + 2);
            view.Body.SetPositionAndRotation(from, Quaternion.LookRotation(direction));
        }

        [Rpc(SendTo.ClientsAndHost)]
        void LaunchArrowRpc(int id, Vector3 origin, Vector3 direction, float speed, float range, double started, bool quiet, float interval)
        {
            // quiet: extra arrows of one shot / Ok Fırtınası (one sound, no bow recoil, no camera origin snap).
            if (!quiet)
            {
                Walogamejam.Audio.AudioManager.Play(Walogamejam.Audio.SoundId.ShortbowShot, origin);
                bowShot = started;
                bowCycle = interval;
            }
            if (arrowPrefab == null) return;
            // The shooter sees the arrow leave its own camera (the host's copy of it lags a little on clients).
            if (!quiet && IsOwner && aimCamera != null) origin = aimCamera.transform.position;
            float travelled = Mathf.Min(range, speed * Mathf.Max(0, (float)(Now - started)));
            var view = new ArrowView
            {
                Body = Instantiate(arrowPrefab, origin, Quaternion.LookRotation(direction)).transform,
                Position = origin + direction * travelled,
                Direction = direction,
                Speed = speed,
                Remaining = range - travelled,
            };
            view.Body.position = view.Position;
            view.Body.name = "Arrow (" + OwnerClientId + ")";
            arrowViews[id] = view;
        }

        [Rpc(SendTo.ClientsAndHost)]
        void StopArrowRpc(int id, Vector3 point, bool hitTarget)
        {
            if (!arrowViews.TryGetValue(id, out var view)) return;
            if (view.Spell != WeaponKind.None) MageVfx.Burst(point, view.Spell == WeaponKind.Staff);
            if (view.Spell != WeaponKind.None || hitTarget || view.Body == null)
            {
                if (view.Body != null) Destroy(view.Body.gameObject);
                arrowViews.Remove(id);
                return;
            }
            view.Body.position = point - view.Direction * .25f; // stuck in the obstacle for a moment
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
                view.Position += view.Direction * step;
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
