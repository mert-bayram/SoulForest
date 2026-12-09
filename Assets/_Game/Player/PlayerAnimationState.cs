using Unity.Netcode;
using UnityEngine;

namespace Walogamejam.Player
{
    /// <summary>
    /// Read-only motion data for a future Animator (no Animator is set up here).
    /// Works on every peer: speed is measured from the replicated transform, and the owner
    /// shares grounded/sprint state so remote players can be animated the same way.
    /// </summary>
    public class PlayerAnimationState : NetworkBehaviour
    {
        [SerializeField] float speedSmoothing = 12f;

        readonly NetworkVariable<bool> grounded = new(true,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<bool> sprinting = new(false,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        PlayerMovement movement;
        Vector3 lastPosition;

        /// <summary>Horizontal speed in m/s (smoothed).</summary>
        public float Speed { get; private set; }
        /// <summary>Velocity in the player's local space (x = strafe, z = forward), for blend trees.</summary>
        public Vector3 LocalVelocity { get; private set; }
        /// <summary>Vertical speed in m/s (positive = rising).</summary>
        public float VerticalSpeed { get; private set; }
        public bool IsGrounded => grounded.Value;
        public bool IsSprinting => sprinting.Value;
        public bool IsDashing => movement != null && movement.IsDashing;

        void Awake()
        {
            movement = GetComponent<PlayerMovement>();
        }

        public override void OnNetworkSpawn()
        {
            lastPosition = transform.position;
        }

        void LateUpdate()
        {
            if (!IsSpawned)
                return;

            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            Vector3 velocity = (transform.position - lastPosition) / dt;
            lastPosition = transform.position;

            float k = 1f - Mathf.Exp(-speedSmoothing * dt);
            Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
            Speed = Mathf.Lerp(Speed, horizontal.magnitude, k);
            LocalVelocity = Vector3.Lerp(LocalVelocity, transform.InverseTransformDirection(horizontal), k);
            VerticalSpeed = Mathf.Lerp(VerticalSpeed, velocity.y, k);

            if (IsOwner && movement != null)
            {
                if (grounded.Value != movement.IsGrounded)
                    grounded.Value = movement.IsGrounded;
                if (sprinting.Value != movement.IsSprinting)
                    sprinting.Value = movement.IsSprinting;
            }
        }
    }
}
