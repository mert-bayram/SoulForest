using UnityEngine;
using Walogamejam.Combat;

namespace Walogamejam.Enemies
{
    // Host-simulated ranged enemy: keeps a distance band to the nearest standing player and, after a short
    // warning tint, fires a slow visible projectile (WaveDirector simulates it; a dash avoids the hit).
    public sealed class RangedEnemy : EnemyBase
    {
        [Header("Ranged (balance TBD)")]
        [Tooltip("Backs away when the player is closer than x, walks in when farther than y.")]
        [SerializeField] Vector2 keepDistance = new(8, 13);
        [SerializeField, Min(1)] float fireRange = 18;
        [SerializeField, Min(.1f)] float fireCooldown = 2.4f, fireWindup = .6f;
        [SerializeField, Min(.1f)] float projectileSpeed = 9, projectileRange = 26;
        [Tooltip("Height of the muzzle above the body centre.")]
        [SerializeField] float muzzleHeight = .45f;

        [Tooltip("Placeholder body tint so ranged enemies read differently from melee ones (alpha 0 = material colour).")]
        [SerializeField] Color bodyColor = new(.2f, .75f, .7f);

        IEnemyTarget aimTarget;
        float nextShot;

        protected override float WarningSeconds => fireWindup;
        protected override Color BaseColor => bodyColor;

        protected override void Think(Vector3 here, Vector3 push)
        {
            if (strikeAt.Value > 0)
            {
                if (IsAlive(aimTarget)) Face(here, aimTarget.transform.position);
                if (Now < strikeAt.Value) return;
                strikeAt.Value = 0;
                if (IsAlive(aimTarget) && HasLineOfSight(here, aimTarget))
                {
                    var muzzle = here + Vector3.up * muzzleHeight;
                    var chest = aimTarget.transform.position + Vector3.up * aimTarget.AimHeight;
                    Arena.ServerFireProjectile(muzzle, chest - muzzle, projectileSpeed, projectileRange, hitDamage);
                }
                aimTarget = null;
                return;
            }

            var target = NearestTarget(out float distance);
            if (target == null)
            {
                if (push != Vector3.zero) MoveTo(here + push);
                return;
            }
            Face(here, target.transform.position);
            if (distance <= fireRange && Time.time >= nextShot && HasLineOfSight(here, target))
            {
                nextShot = Time.time + fireCooldown;
                aimTarget = target;
                strikeAt.Value = Now + fireWindup;
                return;
            }

            Vector3 away = here - target.transform.position;
            away.y = 0;
            away = away.sqrMagnitude > .001f ? away.normalized : transform.forward;
            Vector3 move = Vector3.zero;
            if (distance > keepDistance.y) move = -away * Mathf.Min(moveSpeed * Time.fixedDeltaTime, distance - keepDistance.y);
            else if (distance < keepDistance.x) move = away * Mathf.Min(moveSpeed * Time.fixedDeltaTime, keepDistance.x - distance);
            // Cornered at the arena edge: a retreat that leaves the ground is dropped, separation still applies.
            if (!MoveTo(here + move + push) && push != Vector3.zero) MoveTo(here + push);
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
