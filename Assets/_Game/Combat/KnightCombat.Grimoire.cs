using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Walogamejam.Economy;

namespace Walogamejam.Combat
{
    // Stargrimoire normal attack (Mage): a star falls from the sky onto the aimed point and deals area damage.
    // Host authoritative: the host picks the point, waits for the fall and applies the hit; every peer plays the
    // fall and the impact locally (FallingStar prefab, no NetworkObject). Damage uses strength, augments,
    // MatchResults (EnemyBase.ReceiveKnightHit) and the friendly fire rule (CanHitAlly).
    public partial class KnightCombat
    {
        [Header("Stargrimoire (star fall)")]
        [Tooltip("Assets/_Game/Weapons/Effects/FallingStar.prefab (local visual: starefect model, trail and impact particles).")]
        [SerializeField] FallingStar starPrefab;
        [SerializeField, Min(1)] float starRange = 30;
        [SerializeField, Min(.1f)] float starRadius = 3;
        [SerializeField, Min(0)] float starDamage = 45;
        [Tooltip("Seconds between stars (the Tempo augment shortens it like the normal attack interval).")]
        [SerializeField, Min(.2f)] float starInterval = 1.5f;
        [SerializeField, Min(.1f)] float starFallSeconds = .6f;
        [SerializeField, Min(1)] float starDropHeight = 16;
        [Tooltip("Horizontal start offset per metre of height, away from the caster.")]
        [SerializeField, Min(0)] float starSlant = .7f;

        static readonly int CastTrigger = Animator.StringToHash("Cast");
        // Stargrimoire model animator (team clip: the book opens); found under grimoireGrip.
        Animator grimoireAnimator;

        struct PendingStar { public double At; public Vector3 Point; public float Damage; }
        readonly List<PendingStar> stars = new();

        void CastStar()
        {
            swingReady = Now + starInterval * (AttackInterval / .45f);
            var origin = aimCamera.transform.position;
            var direction = aimCamera.transform.forward;
            float range = starRange * AugScale(AugStat.Range);
            if (!AimPoint(origin, direction, range, out var point)) return;
            float damage = starDamage * strengthMultiplier * (Empowered ? 1.5f : 1f);
            stars.Add(new PendingStar { At = Now + starFallSeconds, Point = point, Damage = damage });
            // Comes in over the target, away from the caster, so the fall is in view.
            var away = point - transform.position;
            away.y = 0;
            away = away.sqrMagnitude > .01f ? away.normalized : transform.forward;
            var from = point + Vector3.up * starDropHeight + away * (starSlant * starDropHeight);
            StarFallRpc(from, point, Now, starFallSeconds);
        }

        // Crosshair hit within range; otherwise the ground under the end of the range.
        bool AimPoint(Vector3 origin, Vector3 direction, float range, out Vector3 point)
        {
            float nearest = float.PositiveInfinity;
            point = default;
            foreach (var hit in Physics.RaycastAll(origin, direction, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= nearest || hit.transform.IsChildOf(transform)) continue;
                nearest = hit.distance;
                point = hit.point;
            }
            if (nearest < float.PositiveInfinity) return true;
            var end = origin + direction * range;
            nearest = float.PositiveInfinity;
            foreach (var hit in Physics.RaycastAll(end + Vector3.up * 60, Vector3.down, 200, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= nearest || hit.collider.GetComponentInParent<NetworkObject>() != null) continue; // ground only
                nearest = hit.distance;
                point = hit.point;
            }
            return nearest < float.PositiveInfinity;
        }

        void TickStars()
        {
            for (int i = stars.Count - 1; i >= 0; i--)
            {
                if (Now < stars[i].At) continue;
                var star = stars[i];
                stars.RemoveAt(i);
                ExplodeStar(star.Point, star.Damage);
            }
        }

        void ExplodeStar(Vector3 point, float damage)
        {
            var center = point + Vector3.up * .3f;
            var struck = new HashSet<Component>();
            bool connected = false;
            float distance = Vector3.Distance(transform.position, point); // Close / Distant augments
            foreach (var hit in Physics.OverlapSphere(point, starRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var target = hit.GetComponentInParent<IKnightDamageTarget>();
                var receiver = target as Component;
                if (receiver == null || receiver == this || struck.Contains(receiver)) continue;
                if (Obstructed(center, hit.ClosestPoint(center), receiver)) continue;
                struck.Add(receiver);
                var ally = hit.GetComponentInParent<KnightCombat>();
                if (ally != null && !CanHitAlly(ally)) continue;
                DealHit(target, damage, distance);
                connected = true;
            }
            if (connected) ConfirmHitRpc();
        }

        // Host sends start, target, server start time and fall duration; every peer moves the star with the same formula.
        // Damage is applied on the host at the same moment (TickStars).
        [Rpc(SendTo.ClientsAndHost)]
        void StarFallRpc(Vector3 from, Vector3 point, double started, float fallSeconds)
        {
            Walogamejam.Audio.AudioManager.Play(Walogamejam.Audio.SoundId.GrimoireStarFall, point);
            castStarted = started;
            refilling = false;
            if (grimoireAnimator != null && grimoireAnimator.isActiveAndEnabled) grimoireAnimator.SetTrigger(CastTrigger);
            if (starPrefab == null) return;
            var star = Instantiate(starPrefab);
            star.Launch(from, point, started, fallSeconds, starRadius);
        }
    }
}
