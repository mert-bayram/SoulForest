using UnityEngine;
using Unity.Netcode;
using Walogamejam.Combat;
using Walogamejam.Player;

namespace Walogamejam.Enemies
{
    public sealed class RangedEnemy : EnemyBase
    {
        [Header("Witch")]
        [SerializeField, Min(1)] float ringDistance = 12;
        [SerializeField, Min(.5f)] float ringRadius = 3;
        [SerializeField, Range(0, .95f)] float slowFraction = .4f;
        [SerializeField, Min(0)] float slowSeconds = 2;
        [SerializeField, Min(.1f)] float fireCooldown = 2.4f, fireWindup = .6f;
        [SerializeField, Min(.1f)] float projectileSpeed = 9, projectileRange = 120;
        [SerializeField] float muzzleHeight = .45f;
        const float FallSeconds = 1;
        IEnemyTarget aimTarget;
        double nextShot;
        // Signed server time keeps the cast animation and damage synchronized, including recovery.
        readonly NetworkVariable<double> cast = new();
        readonly NetworkVariable<Vector3> center = new();
        bool Ring => cast.Value < 0;
        protected override float WarningSeconds => Ring ? FallSeconds : fireWindup;
        protected override Color WarningTint(float progress) => Color.Lerp(new Color(.29f,.04f,.54f), new Color(.81f,.27f,1), progress);
        GameObject model;
        AnimationClip walk, fire, slam;
        WitchMagic ring;
        Vector3 previous;
        float movingUntil;
        double shownCast;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            const string path = "Witch/witch";
            foreach (var clip in Resources.LoadAll<AnimationClip>(path))
            {
                if (clip.name == "Armature|catwalk") walk = clip;
                if (clip.name == "Armature|standart atk") fire = clip;
                if (clip.name == "Armature|close range atk") slam = clip;
            }
            model = Instantiate(Resources.Load<GameObject>(path), transform, false);
            model.transform.localPosition = Vector3.down * .79f;
            model.transform.localScale = Vector3.one * .19f;
            if (model.TryGetComponent<Animator>(out var animator)) animator.enabled = false;
            transform.Find("Visual")?.gameObject.SetActive(false);
            UseModelRenderers(model);
            previous = transform.position;
        }

        public override void OnNetworkDespawn()
        {
            if (model) Destroy(model);
            if (ring) Destroy(ring.gameObject);
            base.OnNetworkDespawn();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (!IsSpawned || !model) return;
            float dt = (float)(Now - System.Math.Abs(cast.Value));
            if (Ring && shownCast != cast.Value && dt < .23f)
            {
                shownCast = cast.Value;
                ring = WitchMagic.CreateRing(center.Value, ringRadius);
            }
            if (ring) ring.SampleRing(dt);
            if ((transform.position - previous).sqrMagnitude > .00001f) movingUntil = Time.time + .14f;
            previous = transform.position;
            bool casting = cast.Value != 0 && dt < .36f;
            walk.SampleAnimation(model, !casting && Time.time < movingUntil ? (float)(Now * 1.45 % 1) * walk.length : 0);
            if (!casting) return;
            var clip = Ring ? slam : fire;
            float contact = Ring ? .8f : .5f;
            float t = dt < 0 ? contact * Mathf.Clamp01(1 + dt / WarningSeconds) : Mathf.Lerp(contact, 1, dt / .36f);
            clip.SampleAnimation(model, t * clip.length);
        }

        protected override void Think(Vector3 here, Vector3 push)
        {
            if (strikeAt.Value > 0)
            {
                if (!Ring && IsAlive(aimTarget)) Face(here, aimTarget.transform.position);
                if (Now < strikeAt.Value) return;
                strikeAt.Value = 0;
                if (Ring) LandRing();
                else if (IsAlive(aimTarget) && HasLineOfSight(here, aimTarget))
                {
                    var muzzle = here + Vector3.up * muzzleHeight + transform.forward * .55f;
                    var chest = aimTarget.transform.position + Vector3.up * aimTarget.AimHeight;
                    Arena.ServerFireProjectile(muzzle, chest - muzzle, projectileSpeed, projectileRange, hitDamage);
                }
                aimTarget = null;
                return;
            }
            var player = NearestStanding(out float range);
            bool close = player && range <= ringDistance;
            var target = close ? player : NearestTarget(out _);
            if (target == null) return;
            Face(here, target.transform.position);
            if (Now >= nextShot && HasLineOfSight(here, target))
            {
                if (close)
                {
                    var feet = player.transform.position;
                    center.Value = Arena.TryGround(feet, out var ground, 0) ? ground : feet;
                }
                aimTarget = target;
                strikeAt.Value = Now + (close ? FallSeconds : fireWindup);
                cast.Value = close ? -strikeAt.Value : strikeAt.Value;
                nextShot = Now + fireCooldown;
                return;
            }
            var delta = target.transform.position - here;
            delta.y = 0;
            float step = Mathf.Min(moveSpeed * Time.fixedDeltaTime, Mathf.Max(0, delta.magnitude - (target is KnightCombat ? ringDistance * .8f : 8f)));
            if (step > 0 || push != Vector3.zero) MoveTo(here + delta.normalized * step + push);
        }

        void LandRing()
        {
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                if (!client.PlayerObject || !client.PlayerObject.TryGetComponent<KnightCombat>(out var player) || player.IsDown) continue;
                var delta = player.transform.position - center.Value;
                delta.y = 0;
                if (delta.sqrMagnitude > ringRadius * ringRadius) continue;
                float before = player.Health;
                player.TakeEnemyDamage(hitDamage);
                if (player.Health < before && !player.IsDown && player.TryGetComponent<PlayerMovement>(out var movement))
                    movement.WitchSlowRpc(Now + slowSeconds, slowFraction);
            }
        }

        void Face(Vector3 here, Vector3 point)
        {
            point.y = here.y;
            if ((point - here).sqrMagnitude > .0001f) transform.rotation = Quaternion.LookRotation(point - here);
        }

        // Only solid scenery blocks the shot (other enemies and players do not).
        bool HasLineOfSight(Vector3 here, IEnemyTarget target)
        {
            var from = here + Vector3.up * muzzleHeight;
            var to = target.transform.position + Vector3.up * target.AimHeight;
            foreach (var hit in Physics.RaycastAll(from, to - from, Vector3.Distance(from, to), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<EnemyBase>() == null && hit.collider.GetComponentInParent<KnightCombat>() == null && hit.collider.GetComponentInParent<Walogamejam.Turrets.Turret>() == null)
                    return false;
            return true;
        }
    }
}
