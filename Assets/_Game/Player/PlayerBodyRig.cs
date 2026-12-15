using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using SoulForest.Combat;

namespace SoulForest.Player
{
    /// <summary>
    /// Owns how the player body is posed and shown on every peer. Runs after every other LateUpdate
    /// (CharacterGait, KnightCombat spin, FirstPersonGauntlet), so it has the last word:
    /// - The body stands upright and only turns around Y; root tilt or look pitch never lean it.
    ///   Only the head and the weapon arm follow the look pitch (other peers).
    /// - Owner in first person: body renderers are shadow-only; the FirstPersonGauntlet and the weapon are the only
    ///   visible parts. The owner sees the body while down (from the ghost) and during the Greatsword third-person spin.
    /// - Other peers: the weapon socket is moved so the held weapon sits in the figure's right hand, and the right arm
    ///   aims along the look pitch. The owner's socket stays under its camera (first-person weapon).
    /// - Down: the body lies flat on its back on the ground under the player; the held weapon is hidden on every peer
    ///   (PlayerDownState throws a local physics copy instead).
    /// - Owner shadows: the first-person weapon casts none; a shadow-only copy of the weapon in the body's right hand
    ///   (mirroring the real weapon's local poses, swings included) casts it with the body.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class PlayerBodyRig : MonoBehaviour
    {
        // Figure-local height of the neck gap in the PlayerFigure torso mesh: triangles above it form the head.
        const float NeckHeight = .84f;
        static readonly Dictionary<Mesh, (Mesh torso, Mesh head)> SplitMeshes = new();

        [Tooltip("Hand target from the right shoulder in look space (x right, y up, z forward), metres.")]
        [SerializeField] Vector3 holdOffset = new(-.04f, -.30f, .44f);
        [Tooltip("Centre of the right fist (the point the weapon passes through), in the arm's local space.")]
        [SerializeField] Vector3 armHand = new(.022f, -.30f, .06f);
        [SerializeField, Range(0f, 80f)] float headPitchLimit = 45f;

        KnightCombat combat;
        MaviMotion mavi;
        PlayerAnimationState motionState;
        PlayerLook look;
        Transform visual, figure, rightArm, head, socket;
        Vector3 socketRestPosition;
        Quaternion socketRestRotation;
        readonly List<Renderer> bodyRenderers = new();
        bool wasDown;
        float downLift;
        static readonly List<Vector3> vertexBuffer = new();
        // Weapon visuals under the socket (all grips) and whether each is drawn when the weapon is in hand.
        readonly List<(Renderer renderer, bool enabled)> weaponRenderers = new();
        // Owner only: shadow-only copy of the socket subtree, held by the body figure.
        Transform shadowWeapon;
        readonly List<(Transform real, Transform copy)> shadowNodes = new();
        // Baked skinned meshes (Magic Book): bone scales make the bake's size differ from the drawn one, so each copy
        // is scaled once to the real renderer's measured size.
        readonly List<(Renderer real, Renderer copy)> bakedNodes = new();
        readonly List<float> bakedScale = new();
        readonly List<Mesh> bakedMeshes = new();

        public Transform Figure => figure;

        /// <summary>World point where the hand holds the current weapon (null weapon: default).</summary>
        public static Vector3 HandPoint(KnightCombat combat)
        {
            var grip = combat.HeldWeapon;
            if (grip == null) return default;
            var point = combat.Weapon switch
            {
                WeaponKind.Starwand => new Vector3(0, .17f, 0),
                WeaponKind.BlazingWand => new Vector3(-.005f, .065f, -.06f),
                WeaponKind.MagicBook => combat.BookHand,
                _ => GripHandOffset(combat.Weapon)
            };
            return grip.TransformPoint(point);
        }

        // Grip-local point the hand closes around. Most grips are authored at the handle; the Magic Book grip sits in
        // the middle of the book, so the hand holds its lower right edge instead.
        static Vector3 GripHandOffset(WeaponKind kind) => kind switch
        {
            WeaponKind.MagicBook => new Vector3(.36f, -.2f, -.05f),
            _ => Vector3.zero,
        };

        // Third person (the body's hand, as other peers and the owner's shadow see it). First person keeps HandPoint.
        // Asa: the fist closes around the shaft's centre line, on its lower-middle part.
        // Greatsword (WeaponKind.Greatsword): the model sits in "Greatsword Grip" with the middle of its hilt on the Sword
        // Grip origin, so the fist closes around the grip origin itself (offset kept here to tune the third-person hold).
        static Vector3 BodyGripOffset(WeaponKind kind) => kind switch
        {
            WeaponKind.BlazingWand => new Vector3(-.005f, -.05f, -.06f),
            WeaponKind.Starwand => new Vector3(0, .17f, 0),
            WeaponKind.Greatsword => Vector3.zero,
            _ => GripHandOffset(kind),
        };

        static Vector3 BodyHandPoint(KnightCombat combat)
        {
            var grip = combat.HeldWeapon;
            return grip == null ? default : grip.TransformPoint(combat.Weapon == WeaponKind.MagicBook ? combat.BookHand : BodyGripOffset(combat.Weapon));
        }

        // Magic Book read pose in body space: pages (grip -z) face the head, top of the spine (grip +y) tips away.
        static readonly Quaternion BookReadPose = Quaternion.LookRotation(new Vector3(0f, -.5f, .866f), new Vector3(0f, .866f, .5f)); // ~60° up from flat

        // World rotation for the socket while the body holds the weapon.
        Quaternion BodySocketRotation(Quaternion aim, Quaternion upright, float pitch)
        {
            if (combat.Weapon != WeaponKind.MagicBook) return aim * socketRestRotation;
            var grip = combat.HeldWeapon;
            Quaternion gripInSocket = Quaternion.Inverse(socket.rotation) * grip.rotation;
            Quaternion book = upright * Quaternion.Euler(pitch * .5f, 0f, 0f) * BookReadPose;
            return book * Quaternion.Inverse(gripInSocket);
        }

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
                foreach (var r in socket.GetComponentsInChildren<Renderer>(true))
                    if (r is MeshRenderer || r is SkinnedMeshRenderer) weaponRenderers.Add((r, r.enabled));
            }
            motionState = GetComponent<PlayerAnimationState>();
            if (figure && motionState && figure.TryGetComponent<SkinnedMeshRenderer>(out var skin))
                mavi = new MaviMotion(skin);
            else SplitHead();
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

            bool firstPerson = owner && !down && !combat.ThirdPersonActive;
            UpdateVisibility(firstPerson);
            UpdateWeaponRenderers(down, firstPerson);

            if (down)
            {
                mavi?.Pose(motionState, combat, 0);
                LieDown(upright);
                if (head != null) head.localRotation = Quaternion.identity;
                RestoreSocket();
                SetShadowWeapon(false);
                return;
            }
            if (wasDown) { wasDown = false; visual.localPosition = Vector3.zero; }

            // KnightCombat spins Visual around its local Y during the whirlwind; keep that turn, drop everything else.
            float spinYaw = spinning ? visual.localEulerAngles.y : 0f;
            visual.localPosition = Vector3.zero;
            visual.rotation = upright * Quaternion.Euler(0f, spinYaw, 0f);

            mavi?.Pose(motionState, combat, pitch);
            if (head != null) head.localRotation = Quaternion.Euler(spinning ? 0f : Mathf.Clamp(pitch, -headPitchLimit, headPitchLimit), 0f, 0f);

            // The spin places the sword itself; the owner's weapon stays in first person under the camera, and only its
            // shadow copy is held by the body.
            bool holding = spawned && !spinning && combat.HeldWeapon != null && (mavi != null || rightArm != null) && socket != null;
            SetShadowWeapon(holding && firstPerson);
            if (!holding)
            {
                if (!spinning) RestoreSocket();
                return;
            }
            Quaternion aim = upright * Quaternion.Euler(pitch, 0f, 0f);
            Vector3 hand = mavi != null ? mavi.Hand : AimArm(aim, upright);
            if (owner)
            {
                RestoreSocket();
                if (firstPerson) PlaceShadowWeapon(BodySocketRotation(aim, upright, pitch), hand);
                return;
            }
            socket.SetPositionAndRotation(socket.parent.TransformPoint(socketRestPosition), BodySocketRotation(aim, upright, pitch));
            socket.position += hand - BodyHandPoint(combat);
        }

        // Down hides the weapon in hand everywhere. Owner first person: the weapon is drawn but casts no shadow.
        void UpdateWeaponRenderers(bool down, bool firstPerson)
        {
            var mode = firstPerson ? ShadowCastingMode.Off : ShadowCastingMode.On;
            foreach (var (r, enabled) in weaponRenderers)
            {
                if (r == null) continue;
                bool show = enabled && !down;
                if (r.enabled != show) r.enabled = show;
                if (r.shadowCastingMode != mode) r.shadowCastingMode = mode;
            }
        }

        void SetShadowWeapon(bool active)
        {
            if (active && shadowWeapon == null) BuildShadowWeapon();
            if (shadowWeapon != null && shadowWeapon.gameObject.activeSelf != active) shadowWeapon.gameObject.SetActive(active);
        }

        // Copies the socket subtree (transforms + meshes, shadow-only). Skinned meshes (Magic Book) are baked once.
        void BuildShadowWeapon()
        {
            shadowWeapon = new GameObject("Weapon shadow").transform;
            shadowWeapon.SetParent(transform, false);
            CopyNode(socket, shadowWeapon);
        }

        void CopyNode(Transform real, Transform copyParent)
        {
            foreach (Transform child in real)
            {
                var copy = new GameObject(child.name).transform;
                copy.SetParent(copyParent, false);
                Mesh mesh = null;
                Renderer bakedFrom = null;
                Material[] materials = null;
                if (child.TryGetComponent<MeshRenderer>(out var meshRenderer) && child.TryGetComponent<MeshFilter>(out var filter))
                {
                    mesh = filter.sharedMesh;
                    materials = meshRenderer.sharedMaterials;
                }
                else if (child.TryGetComponent<SkinnedMeshRenderer>(out var skinned) && skinned.sharedMesh != null)
                {
                    mesh = new Mesh { name = skinned.sharedMesh.name + " shadow" };
                    skinned.BakeMesh(mesh);
                    bakedMeshes.Add(mesh);
                    bakedFrom = skinned;
                    materials = skinned.sharedMaterials;
                }
                if (mesh != null)
                {
                    copy.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = copy.gameObject.AddComponent<MeshRenderer>();
                    r.sharedMaterials = materials;
                    r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                    if (bakedFrom != null) { bakedNodes.Add((bakedFrom, r)); bakedScale.Add(0f); }
                }
                shadowNodes.Add((child, copy));
                CopyNode(child, copy);
            }
        }

        // The copy root stands where the socket would be if the body's hand held the weapon (as other peers see it).
        void PlaceShadowWeapon(Quaternion socketRotation, Vector3 hand)
        {
            foreach (var (real, copy) in shadowNodes)
            {
                if (copy.gameObject.activeSelf != real.gameObject.activeSelf) copy.gameObject.SetActive(real.gameObject.activeSelf);
                copy.SetLocalPositionAndRotation(real.localPosition, real.localRotation);
                copy.localScale = real.localScale;
            }
            shadowWeapon.rotation = socketRotation;
            Vector3 gripInSocket = socket.InverseTransformPoint(BodyHandPoint(combat));
            shadowWeapon.position = hand - shadowWeapon.rotation * Vector3.Scale(gripInSocket, socket.lossyScale);
            for (int i = 0; i < bakedNodes.Count; i++)
            {
                var (real, copy) = bakedNodes[i];
                if (real == null || copy == null) continue;
                if (bakedScale[i] <= 0f)
                {
                    float drawn = real.bounds.size.magnitude, baked = copy.bounds.size.magnitude;
                    if (drawn < 1e-4f || baked < 1e-6f) continue;
                    bakedScale[i] = drawn / baked;
                }
                copy.transform.localScale *= bakedScale[i];
            }
        }

        void OnDestroy()
        {
            if (shadowWeapon != null) Destroy(shadowWeapon.gameObject);
            foreach (var mesh in bakedMeshes) if (mesh != null) Destroy(mesh);
        }

        void UpdateVisibility(bool firstPerson)
        {
            var mode = firstPerson ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            foreach (var r in bodyRenderers)
                if (r != null && r.shadowCastingMode != mode) r.shadowCastingMode = mode;
        }

        // Right arm reaches along the look direction; returns the hand point at its end.
        Vector3 AimArm(Quaternion aim, Quaternion upright)
        {
            Vector3 reach = aim * holdOffset;
            if (reach.sqrMagnitude > 1e-4f)
                rightArm.rotation = Quaternion.FromToRotation(upright * Vector3.down, reach.normalized) * upright;
            return rightArm.TransformPoint(armHand);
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
                if (r == null || !r.enabled) continue;
                if (r is SkinnedMeshRenderer skin)
                {
                    var baked = new Mesh();
                    skin.BakeMesh(baked);
                    baked.GetVertices(vertexBuffer);
                    foreach (var v in vertexBuffer) lowest = Mathf.Min(lowest, skin.transform.TransformPoint(v).y);
                    Destroy(baked);
                    continue;
                }
                if (!r.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) continue;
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
