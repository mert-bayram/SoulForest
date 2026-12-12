using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using Walogamejam.Economy;
using Walogamejam.Network;

namespace Walogamejam.Combat
{
    // Doublesword E (Knight starter weapon, WeaponKind.Broadsword): Garen-style whirlwind spin attack!
    // - Host authoritative: spins for spinDuration seconds, dealing 360° AoE ticks every spinTickInterval around the
    //   player (the player can keep moving freely while spinning).
    // - All peers see the Knight's body and horizontally extended Doublesword spin rapidly inside a glowing slash ring.
    // - Owner smoothly pulls out into third-person view with their full Knight body visible while spinning, then
    //   smoothly returns to first-person when the spin ends (or immediately yields to PlayerDownState if downed).
    public partial class KnightCombat
    {
        [Header("Doublesword spin (E)")]
        [SerializeField, Min(.2f)] float spinDuration = 1.5f;
        [SerializeField, Min(.05f)] float spinTickInterval = .25f;
        [SerializeField, Min(1)] float spinTickDamage = 28f;
        [SerializeField, Min(.5f)] float spinRadius = 2.5f;
        [SerializeField, Min(90)] float spinDegreesPerSecond = 820f;
        [SerializeField, Min(1)] float thirdPersonDistance = 4.2f;
        [SerializeField] float thirdPersonHeight = 1.0f;

        readonly NetworkVariable<double> spinEnd = new(-1);
        double nextSpinTick;
        Transform visualBody, spinRing;
        Mesh spinRingMesh;
        bool wasSpinning, showingThirdPersonBody;
        float thirdPersonBlend;

        public bool Spinning => IsSpawned && Now < spinEnd.Value && !IsDown &&
            Character == CharacterClass.Knight && weapon.Value == WeaponKind.Broadsword;
        // True while the owner camera is pulled out in third-person (hides the FPS gauntlet).
        public bool ThirdPersonActive => Spinning || thirdPersonBlend > 0.05f;

        void InitializeSpin() => visualBody = transform.Find("Visual");

        void DestroySpinResources()
        {
            if (spinRingMesh != null) Destroy(spinRingMesh);
        }

        // Host only: starts the whirlwind spin attack.
        void ServerStartSpin()
        {
            if (Spinning || SlamLocked || KatanaCharging || pendingImpact || IsDown) return;
            if (Now < slamReady.Value || mana.Value < slamCost) return;
            mana.Value -= slamCost;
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
            float radius = spinRadius * AugScale(AugStat.Range);
            float damage = spinTickDamage * abilityMultiplier * (ShieldActive ? .8f : 1f);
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
                DealHit(enemy, damage, Vector3.Distance(origin, point));
                connected = true;
            }
            if (connected) ConfirmHitRpc();
        }

        // Runs in LateUpdate after PlayerLook and BroadswordMotion so the third-person camera and spinning blade never fight them.
        void LateUpdateSpin()
        {
            if (!IsSpawned) return;
            bool spinning = Spinning;

            if (spinning)
            {
                float elapsed = Mathf.Max(0f, (float)(Now - (spinEnd.Value - spinDuration)));
                float angle = elapsed * spinDegreesPerSecond;
                if (visualBody != null) visualBody.localRotation = Quaternion.Euler(0f, angle, 0f);

                // Extend the 1.7 m Doublesword horizontally out from the spinning torso so its tip sweeps the spin ring.
                if (sword != null && sword.gameObject.activeInHierarchy)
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

            UpdateThirdPersonCamera(spinning);
        }

        void UpdateThirdPersonCamera(bool spinning)
        {
            if (!IsOwner || look == null || look.PlayerCamera == null || look.CameraRoot == null) return;
            var cam = look.PlayerCamera;

            // PlayerDownState owns Visual and camera visibility when down; reset cleanly and yield.
            if (IsDown)
            {
                if (thirdPersonBlend > 0f)
                {
                    thirdPersonBlend = 0f;
                    cam.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                }
                showingThirdPersonBody = false;
                return;
            }

            float target = spinning ? 1f : 0f;
            float rate = spinning ? 8.5f : 7.5f;
            thirdPersonBlend = Mathf.MoveTowards(thirdPersonBlend, target, rate * Time.deltaTime);

            bool showBody = thirdPersonBlend > 0.05f;
            if (showBody != showingThirdPersonBody)
            {
                showingThirdPersonBody = showBody;
                if (visualBody != null)
                    foreach (var r in visualBody.GetComponentsInChildren<Renderer>(true))
                        r.shadowCastingMode = showBody ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
            }

            if (thirdPersonBlend <= 0.001f)
            {
                cam.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                return;
            }

            Vector3 pivot = look.CameraRoot.position + Vector3.up * .25f;
            // Orbit behind the player's horizontal yaw with a slight downward look angle so the whole spin is framed.
            Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (flatForward.sqrMagnitude < .01f) flatForward = Vector3.forward;
            Vector3 desiredPos = pivot - flatForward * thirdPersonDistance + Vector3.up * thirdPersonHeight;
            Vector3 safePos = ResolveThirdPersonCollision(pivot, desiredPos);

            float t = Mathf.SmoothStep(0f, 1f, thirdPersonBlend);
            Vector3 pos = Vector3.Lerp(look.CameraRoot.position, safePos, t);
            Quaternion thirdRot = Quaternion.LookRotation((pivot + flatForward * 1.8f) - safePos, Vector3.up);
            Quaternion rot = Quaternion.Slerp(look.CameraRoot.rotation, thirdRot, t);
            cam.transform.SetPositionAndRotation(pos, rot);
        }

        // Pulls the third-person camera closer if a tree trunk or terrain slope lies directly behind the player.
        Vector3 ResolveThirdPersonCollision(Vector3 pivot, Vector3 desired)
        {
            Vector3 delta = desired - pivot;
            float dist = delta.magnitude;
            if (dist < .05f) return desired;
            Vector3 dir = delta / dist;
            float best = dist;
            foreach (var hit in Physics.SphereCastAll(pivot, .22f, dir, dist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;
                if (hit.collider.GetComponentInParent<IKnightDamageTarget>() != null) continue;
                if (hit.collider.GetComponentInParent<NetworkObject>() != null) continue;
                if (hit.distance < best) best = hit.distance;
            }
            return pivot + dir * Mathf.Max(.45f, best - .1f);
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
                var ring = new GameObject("Doublesword spin ring");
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
            float scale = spinRadius * AugScale(AugStat.Range);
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
            var mesh = new Mesh { name = "Doublesword spin ring", vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
