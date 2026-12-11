using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Walogamejam.Player
{
    /// <summary>
    /// First-person movement: walk, sprint, jump, grounded horizontal dash.
    /// Owner-authoritative (CONTRACTS C-NET-AUTHORITY): only the owner simulates movement;
    /// the owner-authority NetworkTransform replicates the result to everyone.
    /// Speed, jump and dash values are temporary tuning values (design TBD).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : NetworkBehaviour
    {
        [Header("Movement (geçici değerler)")]
        [SerializeField] float walkSpeed = 5f;
        [SerializeField] float sprintSpeed = 8f;
        [SerializeField] float jumpHeight = 1.2f;
        [SerializeField] float gravity = -20f;

        [Header("Dash (geçici değerler)")]
        [SerializeField] float dashDistance = 6f;
        [SerializeField] float dashDuration = 0.2f;
        [SerializeField] int maxDashCharges = 2;
        [SerializeField] float dashRechargeSeconds = 5f;

        readonly NetworkVariable<bool> isDashing = new(false,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        Walogamejam.Combat.KnightCombat knight;
        CharacterController controller;
        InputAction moveAction, sprintAction, jumpAction, dashAction;

        float verticalVelocity;
        int dashCharges;
        float dashRechargeTimer;
        float dashTimeLeft;
        Vector3 dashDirection;

        /// <summary>True while a dash is active. Readable on every peer, including the host (dash immunity).</summary>
        public bool IsDashing => isDashing.Value;
        /// <summary>Owner-side grounded state from the CharacterController.</summary>
        public bool IsGrounded => controller.isGrounded;
        /// <summary>Owner-side: sprint input held while moving.</summary>
        public bool IsSprinting { get; private set; }
        public int DashCharges => dashCharges;
        public int MaxDashCharges => maxDashCharges;
        /// <summary>0..1 progress of the charge currently refilling (1 when full).</summary>
        public float DashRechargeProgress => dashCharges >= maxDashCharges ? 1f : Mathf.Clamp01(dashRechargeTimer / RechargeSeconds);
        /// <summary>Owner-side: seconds per dash charge while above 0 (e.g. Archer Q), otherwise the Inspector value.</summary>
        public float DashRechargeOverride { get; set; }
        float RechargeSeconds => DashRechargeOverride > 0f ? DashRechargeOverride : dashRechargeSeconds;

        /// <summary>Owner-side: fill every dash charge at once (Archer Q).</summary>
        public void RefillDashCharges()
        {
            dashCharges = maxDashCharges;
            dashRechargeTimer = 0f;
        }

        /// <summary>Set by other systems (e.g. down state) to stop movement input. Owner-side only.</summary>
        public bool MovementLocked { get; set; }
        /// <summary>Multiplier applied to walk/sprint speed (e.g. Archer aim slow). Owner-side only.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        Walogamejam.Environment.ArenaBoundary arenaBoundary;

        void MovePlayer(Vector3 motion)
        {
            if (arenaBoundary != null && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "ForestArena")
                motion = arenaBoundary.LimitMove(controller, motion);
            controller.Move(motion);
        }

        void Awake()
        {
            knight = GetComponent<Walogamejam.Combat.KnightCombat>();
            controller = GetComponent<CharacterController>();
            arenaBoundary = Resources.Load<Walogamejam.Environment.ArenaBoundary>("ForestArenaBoundary");
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner)
                return;

            var actions = InputSystem.actions;
            moveAction = actions.FindAction("Player/Move", true);
            sprintAction = actions.FindAction("Player/Sprint", true);
            jumpAction = actions.FindAction("Player/Jump", true);
            dashAction = actions.FindAction("Player/Dash", true);
            actions.FindActionMap("Player", true).Enable();

            dashCharges = maxDashCharges;
            MoveToSpawnPoint();
        }

        // Runs before NetworkTransform.OnNetworkSpawn (component order on the prefab),
        // so the owner's first replicated state is already the spawn point.
        void MoveToSpawnPoint()
        {
            var spawn = PlayerSpawnPoint.Get(OwnerClientId);
            if (spawn == null)
                return;
            controller.enabled = false;
            transform.SetPositionAndRotation(spawn.position, Quaternion.Euler(0f, spawn.eulerAngles.y, 0f));
            controller.enabled = true;
        }

        void Update()
        {
            if (!IsSpawned || !IsOwner)
                return;

            TickDashRecharge(Time.deltaTime);

            // Down body stays where it fell. CharacterController.Move also pushes out of overlaps, so moving it every
            // frame let crowding enemies and players drag the (owner-authoritative) body away from the ghost's start.
            if (knight != null && knight.IsDown)
            {
                if (dashTimeLeft > 0f)
                {
                    dashTimeLeft = 0f;
                    isDashing.Value = false;
                }
                if (!controller.isGrounded) // still falling: land first, then stop moving
                {
                    verticalVelocity += gravity * Time.deltaTime;
                    MovePlayer(Vector3.up * verticalVelocity * Time.deltaTime);
                }
                else verticalVelocity = -2f;
                return;
            }

            bool locked = Walogamejam.UI.UIPointer.PanelOpen || MovementLocked || (knight != null && knight.SlamLocked);
            if (locked && dashTimeLeft > 0f)
            {
                dashTimeLeft = 0f;
                isDashing.Value = false;
            }
            if (dashTimeLeft > 0f)
            {
                UpdateDash(Time.deltaTime);
                return;
            }

            Vector2 input = locked ? Vector2.zero : moveAction.ReadValue<Vector2>();
            Vector3 wishDir = transform.right * input.x + transform.forward * input.y;
            if (wishDir.sqrMagnitude > 1f)
                wishDir.Normalize();

            bool grounded = controller.isGrounded;
            if (grounded && verticalVelocity < 0f)
                verticalVelocity = -2f; // keep the controller snapped to the ground

            if (!locked && grounded)
            {
                if (dashAction.WasPressedThisFrame() && dashCharges > 0)
                {
                    StartDash(wishDir);
                    return;
                }
                if (jumpAction.WasPressedThisFrame())
                    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            IsSprinting = sprintAction.IsPressed() && wishDir.sqrMagnitude > 0.01f;
            float speed = (IsSprinting ? sprintSpeed : walkSpeed) * SpeedMultiplier;
            verticalVelocity += gravity * Time.deltaTime;
            MovePlayer((wishDir * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
        }

        void StartDash(Vector3 wishDir)
        {
            Vector3 dir = new Vector3(wishDir.x, 0f, wishDir.z);
            if (dir.sqrMagnitude < 0.0001f)
                dir = new Vector3(transform.forward.x, 0f, transform.forward.z); // no input: look direction
            dashDirection = dir.normalized;

            if (dashCharges == maxDashCharges)
                dashRechargeTimer = 0f;
            dashCharges--;
            dashTimeLeft = Mathf.Max(0.01f, dashDuration);
            verticalVelocity = 0f;
            isDashing.Value = true;
        }

        void UpdateDash(float dt)
        {
            float step = Mathf.Min(dt, dashTimeLeft);
            MovePlayer(dashDirection * (dashDistance / Mathf.Max(0.01f, dashDuration)) * step);
            dashTimeLeft -= step;
            if (dashTimeLeft <= 0f)
            {
                isDashing.Value = false;
                verticalVelocity = -2f;
            }
        }

        // Charges refill one at a time: each missing charge takes dashRechargeSeconds.
        void TickDashRecharge(float dt)
        {
            if (dashCharges >= maxDashCharges)
                return;
            dashRechargeTimer += dt;
            if (dashRechargeTimer >= RechargeSeconds)
            {
                dashRechargeTimer -= RechargeSeconds;
                dashCharges++;
                if (dashCharges >= maxDashCharges)
                    dashRechargeTimer = 0f;
            }
        }
    }
}
