using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Walogamejam.Combat;

namespace Walogamejam.Player
{
    /// <summary>
    /// Owns how the player body is posed and shown on every peer. Runs after every other LateUpdate
    /// (CharacterGait, KnightCombat spin, FirstPersonGauntlet), so it has the last word:
    /// - The body stands upright and only turns around Y; root tilt or look pitch never lean it.
    ///   Only the head and the weapon arm follow the look pitch (other peers).
    /// - Owner in first person: body renderers are shadow-only; the FirstPersonGauntlet and the weapon are the only
    ///   visible parts. The owner sees the body while down (from the ghost) and during the Doublesword third-person spin.
    /// - Other peers: the weapon socket is moved so the held weapon sits in the figure's right hand, and the right arm
    ///   aims along the look pitch. The owner's socket stays under its camera (first-person weapon).
    /// - Down: the body lies flat on its back on the ground under the player.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class PlayerBodyRig : MonoBehaviour
    {
        // Figure-local height of the neck gap in the PlayerFigure torso mesh: triangles above it form the head.
        const float NeckHeight = .84f;
        static readonly Dictionary<Mesh, (Mesh torso, Mesh head)> SplitMeshes = new();

        [Tooltip("Hand target from the right shoulder in look space (x right, y up, z forward), metres.")]
        [SerializeField] Vector3 holdOffset = new(-.04f, -.30f, .44f);
        [Tooltip("Grip point at the end of the right arm, in the arm's local space.")]
        [SerializeField] Vector3 armHand = new(0f, -.31f, .01f);
        [SerializeField, Range(0f, 80f)] float headPitchLimit = 45f;

        KnightCombat combat;
        PlayerLook look;
        Transform visual, figure, rightArm, head, socket;
        Vector3 socketRestPosition;
        Quaternion socketRestRotation;
        readonly List<Renderer> bodyRenderers = new();
        bool wasDown;
        float downLift;
        static readonly List<Vector3> vertexBuffer = new();

        public Transform Figure => figure;

        /// <summary>World point where the hand holds the current weapon (null weapon: default).</summary>
        public static Vector3 HandPoint(KnightCombat combat)
        {
            var grip = combat.HeldWeapon;
            return grip == null ? default : grip.TransformPoint(GripHandOffset(combat.Weapon));
        }

        // Grip-local point the hand closes around. Most grips are authored at the handle; the Stargrimoire grip sits in
        // the middle of the book, so the hand holds its lower right edge instead.
        static Vector3 GripHandOffset(WeaponKind kind) => kind switch
        {
            WeaponKind.Grimoire => new Vector3(.36f, -.2f, -.05f),
            _ => Vector3.zero,
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => SplitMeshes.Clear(); // Enter Play Mode without domain reload

        void Awake()
        {
            combat = GetComponent<KnightCombat>();
            look = GetComponent<PlayerLook>();
            visual = transform.Find("Visual");
            figure = visual != null ? visual.Find("Forest figure") : null;
            rightArm = figure != null ? figure.Find("Right arm") : null;
            socket = look != null && look.PlayerCamera != null ? look.PlayerCamera.transform.Find("WeaponSocket") : null;
            if (socket != null)
            {
                socketRestPosition = socket.localPosition;
                socketRestRotation = socket.localRotation;
            }
            SplitHead();
            if (visual != null) visual.GetComponentsInChildren(true, bodyRenderers);
        }

        // The figure is one torso+head mesh; split it once per mesh asset so the head can pitch on its own.
        void SplitHead()
        {
            var torso = figure != null ? figure.Find("Torso") : null;
            if (torso == null || !torso.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) return;
            var source = filter.sharedMesh;
            // Runtime meshes die with the Play session, but static fields survive it (domain reload is off): rebuild
            // an entry whose meshes were destroyed instead of handing out null meshes.
            if (!SplitMeshes.TryGetValue(source, out var parts) || parts.torso == null || parts.head == null)
            {
                if (!source.isReadable) return;
                parts = (Split(source, false), Split(source, true));
                SplitMeshes[source] = parts;
            }
            filter.sharedMesh = parts.torso;
            var pivot = new GameObject("Head pivot").transform;
            pivot.SetParent(figure, false);
            pivot.localPosition = torso.localPosition + Vector3.up * NeckHeight;
            var headObject = new GameObject("Head");
            headObject.transform.SetParent(pivot, false);
            headObject.transform.localPosition = -Vector3.up * NeckHeight;
            headObject.AddComponent<MeshFilter>().sharedMesh = parts.head;
            headObject.AddComponent<MeshRenderer>().sharedMaterials = torso.GetComponent<MeshRenderer>().sharedMaterials;
            head = pivot;
        }

        static Mesh Split(Mesh source, bool headPart)
        {
            var vertices = source.vertices;
            var mesh = Object.Instantiate(source);
            mesh.name = source.name + (headPart ? " head" : " body");
            for (int s = 0; s < source.subMeshCount; s++)
            {
                var tris = source.GetTriangles(s);
                var kept = new List<int>(tris.Length);
                for (int i = 0; i < tris.Length; i += 3)
                {
                    float low = Mathf.Min(vertices[tris[i]].y, Mathf.Min(vertices[tris[i + 1]].y, vertices[tris[i + 2]].y));
                    if ((low >= NeckHeight) == headPart)
                    {
                        kept.Add(tris[i]);
                        kept.Add(tris[i + 1]);
                        kept.Add(tris[i + 2]);
                    }
                }
                mesh.SetTriangles(kept, s);
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        void LateUpdate()
        {
            if (visual == null || combat == null) return;
            bool spawned = combat.IsSpawned;
            bool owner = spawned && combat.IsOwner;
            bool down = spawned && combat.IsDown;
            bool spinning = spawned && combat.Spinning;

            // Yaw of the player root, ignoring any tilt it may have picked up.
            Vector3 flat = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            Quaternion upright = Quaternion.LookRotation(flat.sqrMagnitude > 1e-4f ? flat : Vector3.forward, Vector3.up);
            float pitch = look != null && look.CameraRoot != null ? Mathf.DeltaAngle(0f, look.CameraRoot.localEulerAngles.x) : 0f;

            UpdateVisibility(owner && !down && !combat.ThirdPersonActive);

            if (down)
            {
                LieDown(upright);
                if (head != null) head.localRotation = Quaternion.identity;
                RestoreSocket();
                return;
            }
            if (wasDown) { wasDown = false; visual.localPosition = Vector3.zero; }

            // KnightCombat spins Visual around its local Y during the whirlwind; keep that turn, drop everything else.
            float spinYaw = spinning ? visual.localEulerAngles.y : 0f;
            visual.localPosition = Vector3.zero;
            visual.rotation = upright * Quaternion.Euler(0f, spinYaw, 0f);

            if (head != null) head.localRotation = Quaternion.Euler(spinning ? 0f : Mathf.Clamp(pitch, -headPitchLimit, headPitchLimit), 0f, 0f);

            // The spin places the sword itself; the owner's weapon stays in first person under the camera.
            if (owner || spinning || !spawned || combat.HeldWeapon == null || rightArm == null || socket == null)
            {
                if (!spinning) RestoreSocket();
                return;
            }
            HoldWeapon(upright * Quaternion.Euler(pitch, 0f, 0f), upright);
        }

        void UpdateVisibility(bool firstPerson)
        {
            var mode = firstPerson ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            foreach (var r in bodyRenderers)
                if (r != null && r.shadowCastingMode != mode) r.shadowCastingMode = mode;
        }

        // Other peers: right arm reaches along the look direction; the weapon socket follows so the grip lands in the hand.
        void HoldWeapon(Quaternion aim, Quaternion upright)
        {
            Vector3 shoulder = rightArm.position;
            Vector3 reach = aim * holdOffset;
            if (reach.sqrMagnitude < 1e-4f) return;
            rightArm.rotation = Quaternion.FromToRotation(upright * Vector3.down, reach.normalized) * upright;
            Vector3 hand = rightArm.TransformPoint(armHand);

            socket.SetPositionAndRotation(socket.parent.TransformPoint(socketRestPosition), aim * socketRestRotation);
            socket.position += hand - HandPoint(combat);
        }

        void RestoreSocket()
        {
            if (socket == null) return;
            socket.SetLocalPositionAndRotation(socketRestPosition, socketRestRotation);
        }

        // Flat on the back, resting on the ground under the player (no pitch, no float).
        void LieDown(Quaternion upright)
        {
            Vector3 ground = GroundBelow();
            visual.rotation = upright * Quaternion.Euler(-90f, 0f, 0f);
            if (!wasDown)
            {
                wasDown = true;
                visual.position = ground;
                float lowest = LowestPoint();
                downLift = lowest < float.MaxValue ? ground.y - lowest : 0f;
            }
            visual.position = ground + Vector3.up * downLift;
        }

        // Lowest world height of the visible body meshes in their current pose (renderer bounds lag a frame).
        float LowestPoint()
        {
            float lowest = float.MaxValue;
            foreach (var r in bodyRenderers)
            {
                if (r == null || !r.enabled || !r.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) continue;
                var m = r.transform.localToWorldMatrix;
                if (filter.sharedMesh.isReadable)
                {
                    filter.sharedMesh.GetVertices(vertexBuffer);
                    foreach (var v in vertexBuffer) lowest = Mathf.Min(lowest, m.MultiplyPoint3x4(v).y);
                    continue;
                }
                var b = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    lowest = Mathf.Min(lowest, m.MultiplyPoint3x4(corner).y);
                }
            }
            return lowest;
        }

        Vector3 GroundBelow()
        {
            Vector3 from = transform.position + Vector3.up * .5f;
            float best = float.MaxValue;
            Vector3 point = transform.position;
            foreach (var hit in Physics.RaycastAll(from, Vector3.down, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform) || hit.distance >= best) continue;
                if (hit.collider.GetComponentInParent<Unity.Netcode.NetworkObject>() != null) continue; // other players, enemies
                best = hit.distance;
                point = hit.point;
            }
            return point;
        }
    }
}
