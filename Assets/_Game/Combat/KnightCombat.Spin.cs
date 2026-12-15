using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using SoulForest.Economy;
using SoulForest.Network;

namespace SoulForest.Combat
{
    // The owner keeps the camera and hand in first person. Other clients see the full spin.
    public partial class KnightCombat
    {
        [Header("Greatsword spin (E)")]
        [SerializeField, Min(.2f)] float spinDuration = 1.5f;
        [SerializeField, Min(.05f)] float spinTickInterval = .25f;
        [SerializeField, Min(1)] float spinTickDamage = 28f;
        [SerializeField, Min(.5f)] float spinRadius = 2.5f;
        [SerializeField, Min(90)] float spinDegreesPerSecond = 820f;

        readonly NetworkVariable<double> spinEnd = new(-1);
        double nextSpinTick;
        Transform visualBody, spinRing;
        Mesh spinRingMesh;
        bool wasSpinning;

        public bool Spinning => IsSpawned && Now < spinEnd.Value && !IsDown &&
            Character == CharacterClass.Knight && weapon.Value == WeaponKind.Greatsword;
        // True while the owner camera is pulled out in third-person (hides the FPS gauntlet).
        public bool ThirdPersonActive => false;

        void InitializeSpin() => visualBody = transform.Find("Visual");

        void DestroySpinResources()
        {
            if (spinRingMesh != null) Destroy(spinRingMesh);
        }

        // Host only: starts the whirlwind spin attack.
        void ServerStartSpin()
        {
            if (Spinning || SlamLocked || KatanaCharging || pendingImpact || IsDown) return;
            if (Now < slamReady.Value || AbilitiesBlocked) return;
            slamReady.Value = Now + Cooldown(5, AugStat.EHaste);
            spinEnd.Value = Now + spinDuration;
            nextSpinTick = Now + .06;
        }

        // Host, every frame: deal periodic 360° AoE hits around the spinning Knight.
        void TickSpinServer()
        {
            if (!Spinning) return;
            while (Now >= nextSpinTick && nextSpinTick <= spinEnd.Value + .01)
            {
                nextSpinTick += spinTickInterval;
                ApplySpinTick();
            }
        }

        void ApplySpinTick()
        {
            Vector3 origin = transform.position + Vector3.up * 1.0f;
            float radius = spinRadius * MeleeScale;
            float damage = spinTickDamage * SkillPower * WeaponAbilityFactor * (ShieldActive ? .8f : 1f);
            var struck = new HashSet<Component>();
            bool connected = false;
            foreach (var hit in Physics.OverlapSphere(origin, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var enemy = hit.GetComponentInParent<IKnightDamageTarget>();
                var ally = hit.GetComponentInParent<KnightCombat>();
                var receiver = enemy as Component;
                if (receiver == null || receiver == this || struck.Contains(receiver)) continue;
                var point = hit.ClosestPoint(origin);
                if (Obstructed(origin, point, receiver)) continue;
                struck.Add(receiver);
                if (ally != null && !CanHitAlly(ally)) continue;
                if (!DealHit(enemy, damage, Vector3.Distance(origin, point))) continue;
                if (receiver is SoulForest.Enemies.EnemyBase victim && victim) victim.RootForStrike();
                connected = true;
            }
            if (connected) ConfirmHitRpc();
        }

        // Rotate the body independently from the local aim.
        void LateUpdateSpin()
        {
            if (!IsSpawned) return;
            bool spinning = Spinning;

            if (spinning)
            {
                float elapsed = Mathf.Max(0f, (float)(Now - (spinEnd.Value - spinDuration)));
                float angle = elapsed * spinDegreesPerSecond;
                if (visualBody != null) visualBody.localRotation = Quaternion.Euler(0f, angle, 0f);

                // Extend the Greatsword horizontally out from the spinning torso so its tip sweeps the spin ring.
                if (IsOwner && sword != null)
                {
                    float phase = angle * Mathf.Deg2Rad;
                    sword.transform.SetLocalPositionAndRotation(
                        new Vector3(-.26f + .42f * Mathf.Cos(phase), .055f + .06f * Mathf.Sin(phase), .18f),
                        Quaternion.Euler(22, 0, 78 * Mathf.Sin(phase)) * Quaternion.Euler(0, 58, 0));
                }
                else if (sword != null && sword.gameObject.activeInHierarchy)
                {
                    var spinRot = transform.rotation * Quaternion.Euler(0f, angle, 0f);
                    var outward = spinRot * Vector3.right;
                    var forward = spinRot * Vector3.forward;
                    Vector3 handPos = transform.position + Vector3.up * 1.05f + outward * .48f;
                    // Grip-local +Y is the blade length axis: LookRotation(forward, outward) points the blade straight outward!
                    sword.transform.SetPositionAndRotation(handPos, Quaternion.LookRotation(forward, outward));
                }

                UpdateSpinRing(true, angle);
                wasSpinning = true;
            }
            else if (wasSpinning)
            {
                wasSpinning = false;
                if (!IsDown && visualBody != null) visualBody.localRotation = Quaternion.identity;
                UpdateSpinRing(false, 0f);
                if (sword != null) sword.Sample(visualStrike, (float)(Now - attackStarted));
            }

        }

        void UpdateSpinRing(bool active, float angle)
        {
            if (!active)
            {
                if (spinRing != null) spinRing.gameObject.SetActive(false);
                return;
            }
            if (spinRing == null && slashWaveMaterial != null)
            {
                var ring = new GameObject("Greatsword spin ring");
                spinRing = ring.transform;
                spinRing.SetParent(transform, false);
                spinRing.localPosition = Vector3.up * 1.05f;
                spinRingMesh = BuildSpinRingMesh();
                ring.AddComponent<MeshFilter>().sharedMesh = spinRingMesh;
                var renderer = ring.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = slashWaveMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                var block = new MaterialPropertyBlock();
                block.SetColor(Shader.PropertyToID("_BaseColor"), new Color(.78f, .90f, 1f, .48f));
                renderer.SetPropertyBlock(block);
            }
            if (spinRing == null) return;
            spinRing.gameObject.SetActive(true);
            float scale = spinRadius * MeleeScale;
            spinRing.localScale = new Vector3(scale, 1f, scale);
            spinRing.localRotation = Quaternion.Euler(0f, angle * 1.25f, 0f);
        }

        // Sleek tapered 360° dual-arc whirlwind ribbon in XZ (radius 1) that shows the spin reach clearly in third person.
        static Mesh BuildSpinRingMesh()
        {
            const int segments = 48;
            var verts = new Vector3[(segments + 1) * 2];
            var tris = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float rad = t * Mathf.PI * 2f;
                // Two opposing blade trails (sin^2 of 2*theta) around the circle matching the twin blades.
                float trail = .10f + .26f * Mathf.Pow(Mathf.Abs(Mathf.Sin(rad)), 1.2f);
                var dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                verts[i * 2] = dir;
                verts[i * 2 + 1] = dir * (1f - trail);
                if (i == segments) break;
                int v = i * 2, k = i * 6;
                tris[k] = v; tris[k + 1] = v + 2; tris[k + 2] = v + 1;
                tris[k + 3] = v + 1; tris[k + 4] = v + 2; tris[k + 5] = v + 3;
            }
            var mesh = new Mesh { name = "Greatsword spin ring", vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
