using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using SoulForest.Combat;

namespace SoulForest.Enemies
{
    public sealed partial class MeleeEnemy
    {
        [Header("Boss teleport strike")]
        [SerializeField, Min(4)] float teleportDistance = 10f;
        [SerializeField, Min(1)] float teleportCooldown = 10f;
        readonly NetworkVariable<double> specialStart = new(-1);
        AnimationClip chargeClip, specialClip, recoveryClip;
        KnightCombat teleportTarget;
        double nextTeleport;
        Transform sparkRoot;
        const int SparkCount = 36;
        float SpecialSpeed => 1.25f * bossAttackSpeed;
        const float TeleportRadius = 2.4f;
        const float DodgeWindow = .6f;
        readonly NetworkVariable<Vector3> teleportPoint = new();
        float SpecialContact => (chargeClip.length + specialClip.length * .5f) / SpecialSpeed;

        void TrackLanding()
        {
            var feet = teleportTarget.transform.position;
            teleportPoint.Value = Arena.TryGround(feet, out var floor, 0) ? floor : feet;
        }

        bool TickSpecial(Vector3 here)
        {
            if (!chargeClip || !specialClip || !recoveryClip) return false;
            if (specialStart.Value < 0)
            {
                bossView.transform.localRotation = Quaternion.identity;
                if (Now < nextTeleport || Time.time < nextAttack || strikeAt.Value > 0) return false;
                var player = NearestStanding(out float distance);
                if (!player || distance < teleportDistance) return false;
                teleportTarget = player;
                TrackLanding();
                transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(player.transform.position - here, Vector3.up));
                specialStart.Value = Now;
                strikeAt.Value = Now + SpecialContact;
                return true;
            }

            // Stop tracking before impact so players can dodge the teleport.
            if (strikeAt.Value - Now > DodgeWindow && IsAlive(teleportTarget)) TrackLanding();

            // Use the same host tick for the snap and hit. Clearing the deadline consumes the hit.
            if (strikeAt.Value > 0 && Now >= strikeAt.Value)
            {
                strikeAt.Value = 0;
                if (IsAlive(teleportTarget)) TeleportStrike(here);
                teleportTarget = null;
            }
            if ((Now - specialStart.Value) * SpecialSpeed >= chargeClip.length + specialClip.length + recoveryClip.length)
            {
                specialStart.Value = -1;
                nextTeleport = Now + teleportCooldown;
            }
            return true;
        }

        void TeleportStrike(Vector3 here)
        {
            Vector3 feet = teleportPoint.Value;
            Vector3 from = Vector3.ProjectOnPlane(here - feet, Vector3.up).normalized;
            if (from == Vector3.zero) from = -transform.forward;
            // Leave room for the player capsule, including near the arena edge.
            for (int i = 0; i < 8; i++)
            {
                Vector3 offset = Quaternion.Euler(0, 45 * i, 0) * from * (Radius + .7f);
                if (!Arena.TryEnemyPosition(feet + offset, this, out var spot, teleport: true)) continue;
                Vector3 facing = Vector3.ProjectOnPlane(feet - spot, Vector3.up);
                if (facing.magnitude < Radius + .5f || Mathf.Abs(spot.y - HalfHeight - feet.y) > 1.8f) continue;
                GetComponent<NetworkTransform>().Teleport(spot, Quaternion.LookRotation(facing), transform.localScale);
                var delta = teleportTarget.transform.position - feet;
                if (Mathf.Abs(delta.y) < 1.8f && delta.x * delta.x + delta.z * delta.z <= TeleportRadius * TeleportRadius)
                    teleportTarget.TakeEnemyDamage(hitDamage);
                return;
            }
        }

        bool AnimateSpecial()
        {
            if (specialStart.Value < 0)
            {
                if (sparkRoot && sparkRoot.gameObject.activeSelf) sparkRoot.gameObject.SetActive(false);
                return false;
            }
            float elapsed = Mathf.Max(0, (float)(Now - specialStart.Value)) * SpecialSpeed;
            if (elapsed < chargeClip.length)
            {
                chargeClip.SampleAnimation(bossView, elapsed);
                DrawCharge(elapsed / chargeClip.length);
                return true;
            }
            if (sparkRoot) sparkRoot.gameObject.SetActive(false);
            float swing = elapsed - chargeClip.length;
            // The exported pose holds the sword out to the left. Turn the visual only,
            // so the blade crosses the target at the midpoint without rotating the collider.
            if (swing < specialClip.length)
            {
                specialClip.SampleAnimation(bossView, swing);
                float sweep = Mathf.InverseLerp(.32f, .68f, swing / specialClip.length);
                bossView.transform.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(0, 160, sweep), 0);
            }
            else
            {
                float recoveryTime = Mathf.Min(swing - specialClip.length, recoveryClip.length);
                recoveryClip.SampleAnimation(bossView, recoveryTime);
                float recovery = recoveryTime / recoveryClip.length;
                bossView.transform.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(160, 360, recovery), 0);
            }
            return true;
        }

        void DrawCharge(float progress)
        {
            if (!sparkRoot)
            {
                sparkRoot = new GameObject("Boss charge").transform;
                sparkRoot.SetParent(transform, false);
                var tint = new MaterialPropertyBlock();
                tint.SetColor("_BaseColor", new Color(4f, .35f, .08f));
                for (int i = 0; i < SparkCount; i++)
                {
                    var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    spark.GetComponent<Collider>().enabled = false;
                    Destroy(spark.GetComponent<Collider>());
                    spark.transform.SetParent(sparkRoot, false);
                    var surface = spark.GetComponent<MeshRenderer>();
                    surface.sharedMaterial = healthBarFillMaterial;
                    surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    surface.SetPropertyBlock(tint);
                }
            }
            sparkRoot.gameObject.SetActive(true);
            for (int i = 0; i < SparkCount; i++)
            {
                float t = Mathf.Clamp01((progress - (i % 9) * .045f) / .64f);
                float angle = i * 2.4f + t;
                var direction = new Vector3(Mathf.Cos(angle), .15f + .7f * Mathf.Sin(i * 5f), Mathf.Sin(angle));
                var spark = sparkRoot.GetChild(i);
                spark.localPosition = Vector3.up * .16f + direction * ((1 - t * t) * 1.15f);
                spark.localScale = Vector3.one * (.045f * Mathf.Sin(t * Mathf.PI));
            }
        }
    }
}
