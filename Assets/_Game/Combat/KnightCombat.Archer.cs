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
        struct Arrow { public int Id, Pierce; public Vector3 Origin, Position, Direction; public float Speed, Remaining, Damage; public HashSet<Component> Struck; }
        class ArrowView { public Transform Body; public Vector3 Position, Direction; public float Speed, Remaining; public double StuckUntil = double.MaxValue; }
        readonly List<Arrow> flying = new();
        readonly Dictionary<int, ArrowView> arrowViews = new();
        readonly List<int> finishedViews = new();
        int nextArrowId;
        InputAction aimAction;
        PlayerLook look;
        double bowShot = double.NegativeInfinity;
        Vector3 bowRest;

        public bool ArcherHasted => IsArcher && IsSpawned && Now < shieldEnd.Value;
        public bool ArcherSlowed => IsArcher && IsSpawned && shieldEnd.Value > 0 && !ArcherHasted && Now < shieldEnd.Value + hasteSlowSeconds;
        public bool QuickShotActive => IsArcher && IsSpawned && Now < quickShotEnd.Value;
        // Owner only: right mouse held with the bow.
        public bool Aiming { get; private set; }
        float ArrowInterval => Mathf.Max(.15f, arrowInterval / Rate(AugStat.Tempo));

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
            var arrow = new Arrow
            {
                Id = nextArrowId++,
                Origin = aimCamera.transform.position,
                Direction = direction,
                Speed = arrowSpeed * (quick ? quickShotSpeedMultiplier : 1f) * wallet.Factor(AugStat.ProjectileSpeed),
                Pierce = Mathf.Max(0, wallet.Bonus(AugStat.Pierce)),
                Remaining = arrowRange * AugScale(AugStat.Range) * (quick ? .5f : 1f),
                Damage = arrowDamage * strengthMultiplier,
            };
            arrow.Position = arrow.Origin;
            flying.Add(arrow);
            LaunchArrowRpc(arrow.Id, arrow.Origin, direction, arrow.Speed, arrow.Remaining, Now);
        }

        void SimulateArrows(float dt)
        {
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var arrow = flying[i];
                float step = Mathf.Min(arrow.Speed * dt, arrow.Remaining);
                var hits = Physics.RaycastAll(arrow.Position, arrow.Direction, step, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                bool stopped = false;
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
                    // Diken Ucu: the arrow flies on through a target while it has pierces left.
                    if (target != null && arrow.Pierce > 0)
                    {
                        arrow.Pierce--;
                        (arrow.Struck ??= new HashSet<Component>()).Add((Component)target);
                        continue;
                    }
                    StopArrowRpc(arrow.Id, hit.point, target != null);
                    stopped = true;
                    break;
                }
                arrow.Position += arrow.Direction * step;
                arrow.Remaining -= step;
                if (stopped || arrow.Remaining <= 0) flying.RemoveAt(i);
                else flying[i] = arrow;
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void LaunchArrowRpc(int id, Vector3 origin, Vector3 direction, float speed, float range, double started)
        {
            Walogamejam.Audio.AudioManager.Play(Walogamejam.Audio.SoundId.ShortbowShot, origin);
            bowShot = started;
            if (arrowPrefab == null) return;
            // The shooter sees the arrow leave its own camera (the host's copy of it lags a little on clients).
            if (IsOwner && aimCamera != null) origin = aimCamera.transform.position;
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
            if (hitTarget || view.Body == null)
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
                view.Body.position = view.Position;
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
