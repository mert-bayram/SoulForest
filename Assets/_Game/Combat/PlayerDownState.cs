using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using SoulForest.Enemies;
using SoulForest.Player;
using SoulForest.Turrets;

namespace SoulForest.Combat
{
    // Down / ghost / revive. Body stays on the ground; the owner flies a see-through ghost that everyone sees.
    // Revive: standing players hold Interact (F) near the body; host advances progress, several revivers stack linearly.
    public sealed class PlayerDownState : NetworkBehaviour
    {
        [Header("Prototype tuning")]
        [SerializeField, Min(.1f)] float reviveSeconds = 4f, reviveRadius = 2.5f;
        [SerializeField, Range(.05f, 1f)] float reviveHealth = .5f;
        [SerializeField, Min(.1f)] float ghostSpeed = 9f, ghostSensitivity = .1f;
        [Tooltip("Transparent ghost material (Assets/_Game/Materials/Runtime/Ghost). Assigned on the prefab so its shader is included in builds.")]
        [SerializeField] Material ghostMaterial;

        readonly NetworkVariable<Vector3> ghostPosition = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        const ulong NoTarget = ulong.MaxValue;
        bool pressed;
        readonly NetworkVariable<ulong> interaction = new(NoTarget, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<float> reviveProgress = new();

        KnightCombat knight;
        PlayerMovement movement;
        PlayerLook look;
        Transform visual, ghost, ghostBody;
        // Ghost figure hangs below the eye point (ghost root = camera position) like the body below its camera.
        const float GhostEyeHeight = 1.6f;
        Camera ghostCamera;
        InputAction move, lookAction, up, down, interact;
        float yaw, pitch;
        bool wasDown;
        GUIStyle style;
        GameObject droppedWeapon;

        public float ReviveProgress => reviveProgress.Value;
        // Owner holds Interact (F) while standing; read by the host for revive and turret repair.
        internal bool Helping(NetworkBehaviour target) => !knight.IsDown && interaction.Value == target.NetworkObjectId;

        // Lock one target until release. Each target still validates distance on the server.
        internal NetworkBehaviour InteractionTarget()
        {
            if (!IsSpawned || !IsOwner || !knight || knight.IsDown || TurretPlacer.LocalBusy) return null;
            NetworkBehaviour best = null;
            float nearest = float.PositiveInfinity;
            void Consider(NetworkBehaviour item)
            {
                if (pressed && interaction.Value != item.NetworkObjectId) return;
                float distance = (item.transform.position - transform.position).sqrMagnitude;
                if (distance >= nearest) return;
                nearest = distance;
                best = item;
            }
            foreach (var obj in NetworkManager.SpawnManager.SpawnedObjectsList)
            {
                if (!obj.IsPlayerObject || obj.IsOwner || !obj.TryGetComponent<PlayerDownState>(out var other) ||
                    !other.knight || !other.knight.IsDown) continue;
                if ((other.transform.position - transform.position).sqrMagnitude <= other.reviveRadius * other.reviveRadius)
                    Consider(other);
            }
            if (best) return best;
            foreach (var turret in Turret.All)
                if (turret && turret.Broken && !turret.Moving && turret.InRepairReach(transform.position)) Consider(turret);
            return best;
        }

        public override void OnNetworkSpawn()
        {
            pressed = false;
            knight = GetComponent<KnightCombat>();
            movement = GetComponent<PlayerMovement>();
            look = GetComponent<PlayerLook>();
            visual = transform.Find("Visual");
            if (!IsOwner) return;
            var map = InputSystem.actions.FindActionMap("Player", true);
            move = map.FindAction("Move", true);
            lookAction = map.FindAction("Look", true);
            up = map.FindAction("Jump", true);
            down = map.FindAction("Dash", true);
            interact = map.FindAction("Interact", true);
        }

        public override void OnNetworkDespawn()
        {
            if (wasDown) SetDown(false);
        }

        public override void OnDestroy()
        {
            if (droppedWeapon != null) Destroy(droppedWeapon);
            if (ghost != null) Destroy(ghost.gameObject);
            base.OnDestroy();
        }

        void Update()
        {
            if (!IsSpawned || knight == null) return;
            bool isDown = knight.IsDown;
            if (isDown != wasDown) SetDown(isDown);
            if (IsOwner)
            {
                bool held = !isDown && Cursor.lockState == CursorLockMode.Locked && interact.IsPressed();
                if (held && !pressed) interaction.Value = InteractionTarget()?.NetworkObjectId ?? NoTarget;
                if (!held && pressed) interaction.Value = NoTarget;
                pressed = held;
                if (isDown) FlyGhost();
            }
            if (isDown && ghost != null && !IsOwner)
            {
                var before = ghost.position;
                ghost.position = Vector3.Lerp(before, ghostPosition.Value, 1 - Mathf.Exp(-15 * Time.deltaTime));
                // Ghost look direction is not synced: other peers turn it toward where it flies.
                var travel = Vector3.ProjectOnPlane(ghost.position - before, Vector3.up);
                if (travel.sqrMagnitude > 1e-6f)
                    ghost.rotation = Quaternion.Slerp(ghost.rotation, Quaternion.LookRotation(travel), 1 - Mathf.Exp(-8 * Time.deltaTime));
            }
            if (isDown && ghostBody != null)
            {
                // Upright figure under the eye point; only the yaw of the look is used.
                var forward = Vector3.ProjectOnPlane(ghost.forward, Vector3.up);
                ghostBody.SetPositionAndRotation(ghost.position - Vector3.up * GhostEyeHeight,
                    Quaternion.LookRotation(forward.sqrMagnitude > 1e-4f ? forward : Vector3.forward));
            }
            if (IsServer && isDown) TickRevive();
        }

        void SetDown(bool isDown)
        {
            wasDown = isDown;
            // The body pose (lying flat on the ground) and its visibility for the owner belong to PlayerBodyRig.
            EnsureGhost();
            if (isDown) ghost.position = IsOwner || ghostPosition.Value == default
                ? transform.position + Vector3.up * 1.6f : ghostPosition.Value;
            ghost.gameObject.SetActive(isDown);
            SetWeaponDropped(isDown);
            if (!IsOwner) return;

            movement.MovementLocked = isDown;
            look.enabled = !isDown;
            var bodyCam = look.PlayerCamera;
            var listener = bodyCam.GetComponent<AudioListener>();
            bodyCam.enabled = !isDown;
            if (listener != null) listener.enabled = !isDown;
            if (isDown)
            {
                ghostCamera.CopyFrom(bodyCam);
                ghost.position = bodyCam.transform.position;
                yaw = bodyCam.transform.eulerAngles.y;
                pitch = Mathf.DeltaAngle(0, bodyCam.transform.eulerAngles.x);
                ghost.rotation = Quaternion.Euler(pitch, yaw, 0);
                ghostCamera.transform.localPosition = Vector3.zero;
                ghostCamera.transform.localRotation = Quaternion.identity;
                ghostPosition.Value = ghost.position;
            }
        }

        // Local, non-networked prop: each peer drops its own physics copy of the held weapon and hides the real one.
        // Cosmetic only. The player keeps the weapon and nobody can pick up this copy.
        void SetWeaponDropped(bool dropped)
        {
            var heldWeapon = knight.HeldWeapon;
            if (heldWeapon == null) return;
            // PlayerBodyRig hides the weapon in hand while down (every peer) and shows it again on revive.
            if (droppedWeapon != null) Destroy(droppedWeapon);
            droppedWeapon = null;
            if (!dropped) return;

            var source = heldWeapon;
            var start = source.position;
            // Non-owners render the sword at the synced camera pose; keep the copy above the floor and near the body.
            if ((start - transform.position).sqrMagnitude > 4) start = transform.position + transform.forward * .5f + Vector3.up * 1.2f;
            droppedWeapon = Instantiate(source.gameObject, start, source.rotation);
            droppedWeapon.name = "Dropped weapon (" + OwnerClientId + ")";
            droppedWeapon.transform.localScale = source.lossyScale;
            foreach (var motion in droppedWeapon.GetComponentsInChildren<BroadswordMotion>(true)) Destroy(motion);
            foreach (var beam in droppedWeapon.GetComponentsInChildren<LineRenderer>(true)) beam.enabled = false;
            foreach (var collider in droppedWeapon.GetComponentsInChildren<Collider>(true)) Destroy(collider);
            foreach (var r in droppedWeapon.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                r.enabled = true;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                if (r.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null)
                    r.gameObject.AddComponent<BoxCollider>(); // auto-fits the mesh bounds
            }
            if (droppedWeapon.GetComponentInChildren<Collider>() == null)
            {
                // Skinned-only weapons (Magic Book) have no MeshFilter: one box around the whole copy.
                var root = droppedWeapon.transform;
                var bounds = new Bounds(root.position, Vector3.zero);
                foreach (var r in droppedWeapon.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
                var box = droppedWeapon.AddComponent<BoxCollider>();
                box.center = root.InverseTransformPoint(bounds.center);
                var size = root.InverseTransformVector(bounds.size);
                box.size = new Vector3(Mathf.Max(.05f, Mathf.Abs(size.x)), Mathf.Max(.05f, Mathf.Abs(size.y)), Mathf.Max(.05f, Mathf.Abs(size.z)));
            }
            var body = droppedWeapon.AddComponent<Rigidbody>();
            body.mass = 3;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            // Flung out of the hand: forward and up with a random tumble.
            body.linearVelocity = transform.forward * Random.Range(2f, 3.5f) + Vector3.up * Random.Range(2f, 3f) + transform.right * Random.Range(-1f, 1f);
            body.angularVelocity = Random.onUnitSphere * Random.Range(4f, 8f);
        }

        void EnsureGhost()
        {
            if (ghost != null) return;
            ghost = new GameObject("Ghost (" + OwnerClientId + ")").transform;
            // Same figure as the player body (meshes only, neutral pose), drawn with the see-through ghost material.
            var rig = GetComponent<PlayerBodyRig>();
            var figure = rig != null && rig.Figure != null ? rig.Figure : visual != null ? visual.Find("Forest figure") : null;
            ghostBody = new GameObject("Ghost body").transform;
            ghostBody.SetParent(ghost, false);
            if (figure != null)
            {
                var copy = figure.TryGetComponent<SkinnedMeshRenderer>(out _)
                    ? Instantiate(figure, ghostBody, false) : CopyMeshes(figure, ghostBody);
                if (copy.TryGetComponent<SkinnedMeshRenderer>(out var skin))
                {
                    var materials = skin.sharedMaterials;
                    for (int i=0; i<materials.Length; i++) materials[i] = ghostMaterial;
                    skin.sharedMaterials = materials;
                    skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    skin.receiveShadows = false;
                }
                copy.localPosition = Vector3.zero;
                copy.localRotation = Quaternion.identity;
            }
            foreach (var renderer in ghostBody.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = !IsOwner; // the owner looks out of the ghost; everyone else sees it
            if (IsOwner)
            {
                ghostCamera = new GameObject("Ghost camera").AddComponent<Camera>();
                ghostCamera.transform.SetParent(ghost, false);
                ghostCamera.gameObject.AddComponent<AudioListener>();
                ghostCamera.fieldOfView = SoulForest.UI.GameSettings.Fov;
            }
            ghost.gameObject.SetActive(false);
        }

        // Copies the mesh parts of the body figure (no gait or other components) in a neutral pose, every
        // sub-mesh drawn with the ghost material.
        Transform CopyMeshes(Transform source, Transform parent)
        {
            var copy = new GameObject(source.name).transform;
            copy.SetParent(parent, false);
            copy.SetLocalPositionAndRotation(source.localPosition, Quaternion.identity);
            copy.localScale = source.localScale;
            if (source.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null &&
                source.TryGetComponent<MeshRenderer>(out var sourceRenderer) && sourceRenderer.enabled)
            {
                copy.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var renderer = copy.gameObject.AddComponent<MeshRenderer>();
                var materials = new Material[Mathf.Max(1, filter.sharedMesh.subMeshCount)];
                for (int i = 0; i < materials.Length; i++) materials[i] = ghostMaterial;
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            foreach (Transform child in source) CopyMeshes(child, copy);
            return copy;
        }

        void FlyGhost()
        {
            if (WaveDirector.Instance != null && WaveDirector.Instance.Phase == WavePhase.Defeat) return; // result screen owns the cursor
            if (Cursor.lockState != CursorLockMode.Locked && Mouse.current != null
                     && Mouse.current.leftButton.wasPressedThisFrame && !SoulForest.UI.UIPointer.IsOverUI) LockCursor(true);
            if (Cursor.lockState != CursorLockMode.Locked) return;

            if (ghostCamera != null) ghostCamera.fieldOfView = SoulForest.UI.GameSettings.Fov;
            var delta = lookAction.ReadValue<Vector2>() * (ghostSensitivity * SoulForest.UI.GameSettings.MouseSensitivity);
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -89, 89);
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            ghost.rotation = rotation;

            var input = move.ReadValue<Vector2>();
            var dir = rotation * new Vector3(input.x, 0, input.y);
            if (up.IsPressed()) dir += Vector3.up;
            if (down.IsPressed()) dir += Vector3.down;
            if (dir.sqrMagnitude > 1) dir.Normalize();
            var next = ghost.position + dir * ghostSpeed * Time.deltaTime;
            // Noclip everywhere except below the arena floor.
            float floor = WaveDirector.Instance != null && WaveDirector.Instance.TryGround(next, out var ground)
                ? ground.y + .1f : transform.position.y + .5f;
            next.y = Mathf.Max(next.y, floor);
            ghost.position = next;
            if ((ghostPosition.Value - next).sqrMagnitude > .0004f) ghostPosition.Value = next;
        }

        static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void TickRevive()
        {
            int helpers = 0;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null || client.ClientId == OwnerClientId) continue;
                var other = client.PlayerObject.GetComponent<PlayerDownState>();
                if (other == null || !other.Helping(this)) continue;
                if ((other.transform.position - transform.position).sqrMagnitude <= reviveRadius * reviveRadius) helpers++;
            }
            if (helpers == 0) return; // progress is kept when nobody is reviving
            reviveProgress.Value = Mathf.Min(1, reviveProgress.Value + helpers * Time.deltaTime / reviveSeconds);
            if (reviveProgress.Value >= 1) ServerRevive();
        }

        // A wave transition also clears any unfinished rescue.
        internal void ServerRestoreForWave()
        {
            if (!IsServer || !IsSpawned) return;
            reviveProgress.Value = 0;
            knight.ServerRefillHealth();
        }

        // A teammate's mid-wave revive uses the configured fraction.
        public void ServerRevive()
        {
            if (!IsServer || !knight.IsDown) return;
            reviveProgress.Value = 0;
            knight.Revive(reviveHealth);
        }

        void OnGUI()
        {

            SoulForest.UI.GameFont.Apply();
            if (!IsSpawned || !IsOwner || knight == null || Event.current.type != EventType.Repaint ||
                SoulForest.UI.UIPointer.PanelOpen || WaveDirector.Instance?.Phase == WavePhase.Defeat) return;
            style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 20, fontStyle = FontStyle.Bold };
            style.normal.textColor = Color.white;
            string text = null;
            float progress = 0;
            if (knight.IsDown)
            {
                text = L10n.F("Hayalet modu  ·  Kaldırılma %{0}", Mathf.RoundToInt(reviveProgress.Value * 100));
                progress = reviveProgress.Value;
            }
            else if (InteractionTarget() is PlayerDownState other)
            {
                progress = other.ReviveProgress;
                text = L10n.F("{0} basılı tut · Kaldır  %{1}", SoulForest.UI.KeyBindings.Display("Interact"), Mathf.RoundToInt(progress * 100));
            }
            if (text == null) return;
            GUI.Label(new Rect(0, Screen.height * .62f, Screen.width, 40), text, style);
            var bar = new Rect(Screen.width * .5f - 90, Screen.height * .62f + 38, 180, 5);
            var color = GUI.color;
            GUI.color = Color.gray;
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            bar.width *= progress;
            GUI.color = Color.white;
            if (progress > 0) GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = color;
        }
    }
}
