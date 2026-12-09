using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Walogamejam.Player
{
    /// <summary>
    /// Mouse look. Yaw rotates the player root (replicated by NetworkTransform),
    /// pitch rotates CameraRoot and is replicated through an owner-write NetworkVariable
    /// so other players see where the WeaponSocket points.
    /// Camera and AudioListener are enabled only on the owner; renderers under the Visual root
    /// are shadow-only for the owner, so a replacement model needs no relinking.
    /// </summary>
    public class PlayerLook : NetworkBehaviour
    {
        [SerializeField] Transform cameraRoot;
        [SerializeField] Camera playerCamera;
        [SerializeField] AudioListener audioListener;
        [Tooltip("Root of the swappable player model. All renderers under it are hidden (shadow only) for the owner.")]
        [SerializeField] Transform visualRoot;

        [Header("Geçici değerler")]
        [SerializeField] float sensitivity = 0.1f;
        [SerializeField] float minPitch = -85f;
        [SerializeField] float maxPitch = 85f;

        readonly NetworkVariable<float> pitch = new(0f,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        InputAction lookAction;
        float localPitch;
        GameObject sceneCamera;

        /// <summary>Owner-side multiplier for look sensitivity (e.g. Archer aim).</summary>
        public float SensitivityMultiplier { get; set; } = 1f;
        public Transform CameraRoot => cameraRoot;
        public Camera PlayerCamera => playerCamera;

        void Awake()
        {
            SetOwnerView(false);
        }

        public override void OnNetworkSpawn()
        {
            if (IsOwner)
            {
                // The scene's overview camera (pre-connect view) gives way to the owner's camera.
                var main = Camera.main;
                if (main != null && main != playerCamera)
                {
                    sceneCamera = main.gameObject;
                    sceneCamera.SetActive(false);
                }
            }

            SetOwnerView(IsOwner);
            if (!IsOwner)
                return;

            lookAction = InputSystem.actions.FindAction("Player/Look", true);
            SetCursorLocked(true);
        }

        public override void OnNetworkDespawn()
        {
            if (!IsOwner)
                return;
            SetCursorLocked(false);
            if (sceneCamera != null)
                sceneCamera.SetActive(true);
        }

        void SetOwnerView(bool owner)
        {
            if (playerCamera != null)
                playerCamera.enabled = owner;
            if (audioListener != null)
                audioListener.enabled = owner;
            if (visualRoot == null)
                return;
            foreach (var r in visualRoot.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = owner
                        ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly
                        : UnityEngine.Rendering.ShadowCastingMode.On;
        }

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void Update()
        {
            if (!IsSpawned)
                return;

            if (!IsOwner)
            {
                cameraRoot.localRotation = Quaternion.Euler(pitch.Value, 0f, 0f);
                return;
            }

            // Esc frees the cursor; a click on the game area (not on UI) captures it again.
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                SetCursorLocked(false);
            else if (Cursor.lockState != CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame
                     && !Walogamejam.UI.UIPointer.IsOverUI)
                SetCursorLocked(true);

            if (Cursor.lockState != CursorLockMode.Locked)
                return;

            Vector2 delta = lookAction.ReadValue<Vector2>() * (sensitivity * SensitivityMultiplier);
            transform.Rotate(0f, delta.x, 0f, Space.Self);
            localPitch = Mathf.Clamp(localPitch - delta.y, minPitch, maxPitch);
            cameraRoot.localRotation = Quaternion.Euler(localPitch, 0f, 0f);

            if (!Mathf.Approximately(pitch.Value, localPitch))
                pitch.Value = localPitch;
        }
    }
}
