using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using SoulForest.Economy;

namespace SoulForest.Combat
{
    // Magic Book normal attack (Mage): a star falls from the sky onto the aimed point and deals area damage.
    // Host authoritative: the host picks the point, waits for the fall and applies the hit; every peer plays the
    // fall and the impact locally (FallingStar prefab, no NetworkObject). Damage uses strength, augments,
    // MatchResults (EnemyBase.ReceiveKnightHit) and the friendly fire rule (CanHitAlly).
    public partial class KnightCombat
    {
        [Header("Magic Book (star fall)")]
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

        [Tooltip("Seconds the book stays open after a star; each new star restarts the countdown. Closes after it runs out.")]
        [SerializeField, Min(0)] float bookOpenSeconds = 3f;
        [Tooltip("Open/close speed of the book (multiples of the team clip's own speed).")]
        [SerializeField, Min(.1f)] float bookTurnSpeed = 2.5f;

        static readonly int OpenState = Animator.StringToHash("Open");
        // Magic Book model animator (team clip: closed at 0, open at 1); found under grimoireGrip.
        // Driven by code: the clip's normalized time follows bookOpen, so the book opens once and stays open.
        Animator grimoireAnimator;
        double bookOpenUntil;
        float bookOpen;
        float bookDuration = 1f;
        double bookStrike = double.NegativeInfinity;
        internal Vector3 BookHand => Vector3.Lerp(new Vector3(0, -.21f, -.26f), new Vector3(.32f, -.21f, -.04f), bookOpen);

        // Every peer (StarFallRpc sets bookOpenUntil everywhere).
        void UpdateGrimoireBook()
        {
            if (grimoireAnimator == null || !grimoireAnimator.isActiveAndEnabled || grimoireAnimator.runtimeAnimatorController == null) return;
            float target = Now < bookOpenUntil ? 1f : 0f;
            var clips = grimoireAnimator.runtimeAnimatorController.animationClips;
            bookDuration = clips.Length > 0 && clips[0] != null ? Mathf.Max(.05f, clips[0].length) : 1f;
            bookOpen = Mathf.MoveTowards(bookOpen, target, Time.deltaTime * bookTurnSpeed / bookDuration);
            grimoireAnimator.speed = 0f;
            grimoireAnimator.Play(OpenState, 0, Mathf.Min(.9999f, bookOpen));
            if (!IsOwner) return;

            // Turn the moon cover towards the camera at rest, then present both pages.
            float stance = Mathf.SmoothStep(0, 1, bookOpen);
            var pos = Vector3.Lerp(new Vector3(.015f, .035f, .17f), new Vector3(.105f, -.015f, .22f), stance);
            var rot = Quaternion.Slerp(Quaternion.Euler(0, -65, 10), Quaternion.Euler(28, 28, -8), stance);
            float t = Mathf.Clamp01((float)(Now - bookStrike) / .32f);
            float pulse = Mathf.Sin(Mathf.PI * t) * stance;
            pos += new Vector3(-.012f, .035f, .04f) * pulse;
            grimoireGrip.SetLocalPositionAndRotation(pos, Quaternion.Euler(-6 * pulse, 0, 3 * pulse) * rot);
        }

        struct PendingStar { public double At; public Vector3 Point; public float Damage, Radius; }
        readonly List<PendingStar> stars = new();

        int starStep;
        void CastStar()
        {
            var origin = aimCamera.transform.position;
            var direction = aimCamera.transform.forward;
            float range = starRange;
            if (!AimPoint(origin, direction, range, out var point) || !TryPayMageAttack()) return;
            swingReady = Now + starInterval * (AttackInterval / .45f);
            float damage = starDamage * NormalPower * WeaponAttackFactor * (Empowered ? 1.5f : 1f);

            // Comes in over the target, away from the caster, so the fall is in view.
            var away = point - transform.position;
            away.y = 0;
            away = away.sqrMagnitude > .01f ? away.normalized : transform.forward;
            int count = 1 + starStep;
            starStep = count % 3;
            var side = Vector3.Cross(Vector3.up, away);
            for (int i = 0; i < count; i++)
            {
                float offset = (i - (count - 1) * .5f);
                var landing = point + side * (offset * .85f);
                float duration = starFallSeconds + i * .12f;
                stars.Add(new PendingStar { At = Now + duration, Point = landing, Damage = damage, Radius = starRadius * MeleeScale });
                var from = landing + Vector3.up * starDropHeight + away * (starSlant * starDropHeight) + side * (offset * 4);
                StarFallRpc(from, landing, Now, duration, i == 0);
            }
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
                ExplodeStar(star.Point, star.Damage, star.Radius);
            }
        }

        void ExplodeStar(Vector3 point, float damage, float radius)
        {
            var center = point + Vector3.up * .3f;
            var struck = new HashSet<Component>();
            bool connected = false;
            float distance = Vector3.Distance(transform.position, point); // Close / Distant augments
            foreach (var hit in Physics.OverlapSphere(point, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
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
        void StarFallRpc(Vector3 from, Vector3 point, double started, float fallSeconds, bool first)
        {
            if (!first) { ShowFallingStar(from, point, started, fallSeconds); return; }
            SoulForest.Audio.AudioManager.Play(SoulForest.Audio.SoundId.GrimoireStarFall, point);
            castStarted = started;
            refilling = false;
            // On the opening cast, finish turning the cover before the short attack pulse.
            bookStrike = started + (1f - bookOpen) * bookDuration / bookTurnSpeed;
            bookOpenUntil = started + bookOpenSeconds;
            ShowFallingStar(from, point, started, fallSeconds);
        }

        void ShowFallingStar(Vector3 from, Vector3 point, double started, float fallSeconds)
        {
            if (starPrefab == null) return;
            var star = Instantiate(starPrefab);
            star.transform.localScale *= MeleeScale;
            star.Launch(from, point, started, fallSeconds, starRadius * MeleeScale);
        }
    }
}
