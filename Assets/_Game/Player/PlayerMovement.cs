using Unity.Netcode;
using SoulForest.Enemies;
using SoulForest.Economy;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SoulForest.Player
{
    /// <summary>
    /// First-person movement: automatic run, jump, grounded horizontal dash, and Krunker-style crouch-slide bunny hopping.
    /// Owner-authoritative (CONTRACTS C-NET-AUTHORITY): only the owner simulates movement;
    /// the owner-authority NetworkTransform replicates the result to everyone.
    /// Speed, jump, slide and dash values are temporary tuning values (design TBD).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : NetworkBehaviour
    {
        [Header("Movement (geçici değerler)")]
        [SerializeField] float runSpeed = 9f;
        [SerializeField] float jumpHeight = 1.2f;
        [SerializeField] float gravity = -20f;

        [Header("Crouch & slidehop (geçici değerler)")]
        [SerializeField] float crouchSpeed = 5.2f;
        [SerializeField] float crouchHeight = 1.2f;
        [SerializeField] float crouchEyeHeight = 1.02f;
        [SerializeField] float slideBoost = 2.8f;
        [SerializeField] float maxBunnySpeed = 20f;
        [SerializeField] float slideFriction = 5.5f;
        [SerializeField] float groundFriction = 24f;
        [SerializeField] float airTurnRate = 9f;
        [SerializeField] float slideTurnRate = 11f;
        [SerializeField] float slideCooldown = 0.2f;
        [SerializeField] float jumpBufferSeconds = 0.12f;
        [SerializeField] float landingSlideGrace = 0.14f;

        [Header("Dash (geçici değerler)")]
        [SerializeField] float dashDistance = 6f;
        [SerializeField] float dashDuration = 0.2f;
        [SerializeField] int maxDashCharges = 2;
        [SerializeField] float dashRechargeSeconds = 5f;

        readonly NetworkVariable<bool> isDashing = new(false,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        SoulForest.Combat.KnightCombat knight;
        PlayerLook look;
        CharacterController controller;
        InputAction moveAction, jumpAction, dashAction, crouchAction;
        PlayerWallet wallet;
        int airJumpsUsed;

        Vector3 horizontalVelocity;
        float verticalVelocity;
        bool wasGrounded;
        const float FlightHeight = 10f;
        float? flightGround, airbornePeak;
        bool isCrouching, isSliding;
        bool airborneSinceJump;
        float jumpBufferTimer, landingGraceTimer, nextSlideTime;
        float standHeight, standEyeHeight;
        Vector3 standCenter;

        int dashCharges;
        float dashRechargeTimer;
        float dashTimeLeft;
        Vector3 dashDirection;

        /// <summary>True while a dash is active. Readable on every peer, including the host (dash immunity).</summary>
        public bool IsDashing => isDashing.Value;
        /// <summary>Owner-side grounded state from the CharacterController.</summary>
        public bool IsGrounded => controller.isGrounded;
        /// <summary>Owner-side: moving horizontally at or above run speed.</summary>
        public bool IsSprinting { get; private set; }
        /// <summary>Owner-side crouch/slide states and current horizontal speed (m/s).</summary>
        public bool IsCrouching => isCrouching;
        public bool IsSliding => isSliding;
        public float HorizontalSpeed => horizontalVelocity.magnitude;
        public float BaseRunSpeed => runSpeed * Speed;
        public int DashCharges => Mathf.Min(dashCharges, MaxDashCharges);
        // Augments (owner reads its own copies): Tavşan Ayağı +3, Yarasa Kanadı -2 (at least 0).
        public int MaxDashCharges => Mathf.Max(0, maxDashCharges + (wallet != null ? wallet.Bonus(AugStat.DashCharges) : 0));
        // Hava Adımı +1, Yarasa Kanadı +5 jumps in the air before landing.
        int AirJumps => wallet != null ? Mathf.Max(0, wallet.Bonus(AugStat.AirJump)) : 0;
        float AugFactor(AugStat stat, float min = .1f) => wallet != null ? wallet.Factor(stat, min) : 1f;
        // Run speed multiplier: other systems' SpeedMultiplier x the move speed augment.
        double witchSlowUntil;
        float witchSlow;
        float Speed => SpeedMultiplier * AugFactor(AugStat.MoveSpeed) *
            (IsSpawned && NetworkManager.ServerTime.Time < witchSlowUntil ? 1 - witchSlow : 1);

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        internal void WitchSlowRpc(double until, float fraction)
        {
            if (until <= witchSlowUntil) return;
            witchSlowUntil = until;
            witchSlow = Mathf.Clamp01(fraction);
        }
        /// <summary>0..1 progress of the charge currently refilling (1 when full).</summary>
        public float DashRechargeProgress => dashCharges >= MaxDashCharges ? 1f : Mathf.Clamp01(dashRechargeTimer / RechargeSeconds);
        /// <summary>Owner-side: seconds per dash charge while above 0 (e.g. Archer Q), otherwise the Inspector value.</summary>
        public float DashRechargeOverride { get; set; }
        float RechargeSeconds => (DashRechargeOverride > 0f ? DashRechargeOverride : dashRechargeSeconds)
                                 * AugFactor(AugStat.DashCooldown) * AugFactor(AugStat.Cooldown);

        /// <summary>Owner-side: fill every dash charge at once (Archer Q).</summary>
        public void RefillDashCharges()
        {
            dashCharges = MaxDashCharges;
            dashRechargeTimer = 0f;
        }

        [Tooltip("Knockback from enemies (Süvari Hayalet charge) fades by this many m/s per second.")]
        [SerializeField, Min(.1f)] float knockDecay = 18f;
        Vector3 knock;

        /// <summary>Base run speed of the class without stat or augment bonuses (enemy speed cap reference).</summary>
        public float DefaultRunSpeed => runSpeed;

        /// <summary>Host → owner: knockback (Süvari Hayalet charge). The horizontal push fades on its own; y lifts the player.</summary>
        [Rpc(SendTo.Owner)]
        public void KnockbackRpc(Vector3 velocity)
        {
            if (knight != null && knight.IsDown) return;
            knock += new Vector3(velocity.x, 0, velocity.z);
            if (velocity.y > 0) verticalVelocity = Mathf.Max(verticalVelocity, velocity.y);
        }

        /// <summary>Owner-side: move instantly (Ruh Değişimi swap, sent by the host).</summary>
        public void Teleport(Vector3 position)
        {
            if (!IsOwner) return;
            controller.enabled = false;
            transform.position = position;
            flightGround = airbornePeak = null;
            controller.enabled = true;
            ResetMomentum();
            knock = Vector3.zero;
            verticalVelocity = -2f;
            dashTimeLeft = 0f;
            isDashing.Value = false;
        }

        /// <summary>Set by other systems (e.g. down state) to stop movement input. Owner-side only.</summary>
        public bool MovementLocked { get; set; }
        /// <summary>Multiplier applied to run speed (e.g. Archer aim slow). Owner-side only.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        SoulForest.Environment.ArenaBoundary arenaBoundary;

        void MovePlayer(Vector3 motion)
        {
            if (arenaBoundary != null && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "ForestArena")
                motion = arenaBoundary.LimitMove(controller, motion);
            var start = transform.position;
            if (knight != null && knight.BookFlying)
            {
                // Sample the terrain at the destination, ignoring enemies and props.
                var arena = WaveDirector.Instance;
                if (arena && arena.IsSpawned && arena.TryGround(start + motion, out var ground, 0f))
                    flightGround = ground.y;
                flightGround ??= start.y;
                float height = start.y - flightGround.Value;
                if (motion.y > 0)
                {
                    float fraction = Mathf.Clamp01(height / FlightHeight);
                    motion.y *= 1f - fraction * fraction;
                }
                motion.y = Mathf.Min(motion.y, FlightHeight - height);
            }
            else flightGround = null;

            controller.Move(motion);
            var feet = transform.position;
            if (!controller.isGrounded)
                airbornePeak = Mathf.Max(airbornePeak ?? start.y, feet.y);
            else
            {
                if (airbornePeak.HasValue && airbornePeak.Value - feet.y >= .6f)
                    LandingDustRpc(feet);
                airbornePeak = null;
            }
        }

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Owner, Delivery = RpcDelivery.Unreliable)]
        void LandingDustRpc(Vector3 feet)
        {
            var puff = new GameObject("Landing dust");
            puff.transform.position = feet + Vector3.up * .06f;
            var dust = WitchMagic.Motes(puff.transform, .19f, .38f, 0, .02f, 0,
                new Color(.44f,.39f,.32f,.45f), new Color(.75f,.72f,.62f,.5f));
            for (int i = 0; i < 16; i++)
            {
                float angle = i * (2f * Mathf.PI / 16);
                var outward = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                dust.Emit(new ParticleSystem.EmitParams
                {
                    position = puff.transform.position + outward * .25f,
                    velocity = outward * (1f + .25f * (i % 3)) + Vector3.up * (.25f + .1f * (i % 4))
                }, 1);
            }
            Destroy(puff, .5f);
        }

        void Awake()
        {
            knight = GetComponent<SoulForest.Combat.KnightCombat>();
            look = GetComponent<PlayerLook>();
            wallet = GetComponent<PlayerWallet>();
            controller = GetComponent<CharacterController>();
            standHeight = controller.height;
            standCenter = controller.center;
            standEyeHeight = look != null && look.CameraRoot != null ? look.CameraRoot.localPosition.y : 1.6f;
            arenaBoundary = Resources.Load<SoulForest.Environment.ArenaBoundary>("ForestArenaBoundary");
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner)
                return;

            flightGround = airbornePeak = null;
            witchSlowUntil = 0;
            var actions = InputSystem.actions;
            moveAction = actions.FindAction("Player/Move", true);
            airJumpsUsed = 0;
            jumpAction = actions.FindAction("Player/Jump", true);
            dashAction = actions.FindAction("Player/Dash", true);
            crouchAction = actions.FindAction("Player/Crouch", false);
            actions.FindActionMap("Player", true).Enable();

            dashCharges = MaxDashCharges;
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

            float dt = Time.deltaTime;
            IsSprinting = false;
            TickDashRecharge(dt);

            // Down body stays where it fell. CharacterController.Move also pushes out of overlaps, so moving it every
            // frame let crowding enemies and players drag the (owner-authoritative) body away from the ghost's start.
            if (knight != null && knight.IsDown)
            {
                ResetMomentum();
                if (dashTimeLeft > 0f)
                {
                    dashTimeLeft = 0f;
                    isDashing.Value = false;
                }
                if (!controller.isGrounded) // still falling: land first, then stop moving
                {
                    verticalVelocity += gravity * dt;
                    MovePlayer(Vector3.up * verticalVelocity * dt);
                }
                else verticalVelocity = -2f;
                UpdateStance(true, dt);
                return;
            }

            bool locked = SoulForest.UI.UIPointer.PanelOpen || MovementLocked || (knight != null && knight.SlamLocked);
            if (knight != null && knight.BookFlying)
            {
                if (dashTimeLeft > 0) { dashTimeLeft = 0; isDashing.Value = false; }
                ResetMomentum();
                verticalVelocity = 0;
                wasGrounded = false;
                if (!locked)
                {
                    var axes = moveAction.ReadValue<Vector2>();
                    var basis = look != null && look.CameraRoot ? look.CameraRoot : transform;
                    var flight = basis.rotation * new Vector3(axes.x, 0, axes.y);
                    if (jumpAction.IsPressed()) flight += Vector3.up;
                    if (dashAction.IsPressed()) flight -= Vector3.up;
                    MovePlayer(Vector3.ClampMagnitude(flight, 1) * (BaseRunSpeed * dt));
                }
                UpdateStance(false, dt);
                return;
            }
            if (locked && dashTimeLeft > 0f)
            {
                dashTimeLeft = 0f;
                isDashing.Value = false;
            }
            if (dashTimeLeft > 0f)
            {
                UpdateDash(dt);
                UpdateStance(true, dt);
                return;
            }

            if (locked)
            {
                ResetMomentum();
                bool lockedGrounded = controller.isGrounded;
                if (lockedGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
                verticalVelocity += gravity * dt;
                MovePlayer(Vector3.up * verticalVelocity * dt);
                wasGrounded = lockedGrounded;
                UpdateStance(lockedGrounded, dt);
                return;
            }

            Vector2 input = moveAction.ReadValue<Vector2>();
            Vector3 wishDir = transform.right * input.x + transform.forward * input.y;
            wishDir.y = 0f;
            if (wishDir.sqrMagnitude > 1f)
                wishDir.Normalize();

            bool crouchHeld = crouchAction != null && crouchAction.IsPressed();
            bool crouchPressed = crouchAction != null && crouchAction.WasPressedThisFrame();
            if (jumpAction.WasPressedThisFrame())
                jumpBufferTimer = jumpBufferSeconds;
            else if (jumpBufferTimer > 0f)
                jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - dt);

            bool grounded = controller.isGrounded;
            if (grounded && verticalVelocity < 0f)
                verticalVelocity = -2f; // keep the controller snapped to the ground

            float baseRun = runSpeed * Speed;
            float maxSpeed = maxBunnySpeed * Mathf.Max(0.5f, Speed);
            if (Speed < 0.8f && horizontalVelocity.magnitude > baseRun)
                horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, horizontalVelocity.normalized * baseRun, groundFriction * dt);

            if (grounded)
            {
                airJumpsUsed = 0;
                if (!wasGrounded && airborneSinceJump)
                {
                    // Just landed from a jump: crouching on touchdown triggers the Krunker-style slidehop boost.
                    landingGraceTimer = landingSlideGrace;
                    if (crouchHeld && TryStartSlide(wishDir, baseRun, maxSpeed, true))
                    {
                        landingGraceTimer = 0f;
                        airborneSinceJump = false;
                    }
                }
                else if (landingGraceTimer > 0f)
                {
                    landingGraceTimer -= dt;
                    if (crouchPressed && !isSliding && TryStartSlide(wishDir, baseRun, maxSpeed, true))
                    {
                        landingGraceTimer = 0f;
                        airborneSinceJump = false;
                    }
                    else if (landingGraceTimer <= 0f)
                        airborneSinceJump = false;
                }
                else
                {
                    airborneSinceJump = false;
                }

                // Grounded crouch-press while running starts a shorter flat slide (smaller boost than an air slidehop).
                if (!isSliding && crouchPressed && Time.time >= nextSlideTime &&
                    horizontalVelocity.magnitude >= baseRun * 0.85f && wishDir.sqrMagnitude > 0.01f)
                {
                    TryStartSlide(wishDir, baseRun, maxSpeed, false);
                }

                if (dashAction.WasPressedThisFrame() && dashCharges > 0)
                {
                    isSliding = false;
                    isCrouching = false;
                    StartDash(wishDir);
                    UpdateStance(true, dt);
                    return;
                }
            }

            // Jump or bunny hop out of a slide (preserves the boosted horizontal speed).
            if (jumpBufferTimer > 0f)
            {
                bool canAirJump = !grounded && airJumpsUsed < AirJumps;
                if (grounded || canAirJump)
                {
                    if (!grounded) airJumpsUsed++;
                    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                    jumpBufferTimer = 0f;
                    landingGraceTimer = 0f;
                    isSliding = false;
                    airborneSinceJump = true;
                    grounded = false;
                    if (wishDir.sqrMagnitude > 0.01f)
                    {
                        float spd = Mathf.Max(horizontalVelocity.magnitude, baseRun);
                        horizontalVelocity = Vector3.RotateTowards(
                            horizontalVelocity.sqrMagnitude > 0.01f ? horizontalVelocity.normalized : wishDir,
                            wishDir, 0.55f, 0f).normalized * spd;
                    }
                }
            }

            if (grounded)
            {
                if (isSliding)
                {
                    if (!crouchHeld)
                    {
                        isSliding = false;
                    }
                    else
                    {
                        float spd = horizontalVelocity.magnitude;
                        if (wishDir.sqrMagnitude > 0.01f && spd > 0.01f)
                            horizontalVelocity = Vector3.RotateTowards(horizontalVelocity / spd, wishDir, slideTurnRate * dt, 0f).normalized * spd;
                        spd = Mathf.Max(0f, spd - slideFriction * dt);
                        horizontalVelocity = spd > 0.01f ? horizontalVelocity.normalized * spd : Vector3.zero;
                        if (spd <= crouchSpeed * Speed)
                            isSliding = false;
                    }
                }

                if (!isSliding)
                {
                    isCrouching = crouchHeld || !CanStandUp();
                    float targetSpeed = (isCrouching ? crouchSpeed : runSpeed) * Speed;
                    if (wishDir.sqrMagnitude > 0.01f)
                    {
                        float spd = horizontalVelocity.magnitude;
                        if (spd > targetSpeed + 0.1f)
                        {
                            // Smoothly bleed excess momentum if the player stopped slidehopping.
                            spd = Mathf.Max(targetSpeed, spd - groundFriction * dt);
                            horizontalVelocity = Vector3.RotateTowards(horizontalVelocity.normalized, wishDir, slideTurnRate * dt, 0f).normalized * spd;
                        }
                        else
                        {
                            horizontalVelocity = wishDir * targetSpeed;
                        }
                    }
                    else
                    {
                        horizontalVelocity = Vector3.zero;
                    }
                }
            }
            else
            {
                airborneSinceJump = true;
                isSliding = false;
                isCrouching = crouchHeld;
                if (wishDir.sqrMagnitude > 0.01f)
                {
                    float spd = horizontalVelocity.magnitude;
                    if (spd < baseRun)
                    {
                        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, wishDir * baseRun, baseRun * 4f * dt);
                    }
                    else
                    {
                        // Preserve full bunny-hop momentum in the air while allowing smooth Krunker-style turning.
                        horizontalVelocity = Vector3.RotateTowards(horizontalVelocity / spd, wishDir, airTurnRate * dt, 0f).normalized * spd;
                    }
                }
            }

            IsSprinting = horizontalVelocity.sqrMagnitude > 0.01f && (!isCrouching || isSliding);
            verticalVelocity += gravity * dt;

            Vector3 before = transform.position;
            MovePlayer((horizontalVelocity + knock + Vector3.up * verticalVelocity) * dt);
            knock = Vector3.MoveTowards(knock, Vector3.zero, knockDecay * dt);

            // Only kill banked bunny speed on a real wall/tree collision, not tiny terrain-mesh creases.
            if (dt > 0.0001f && (controller.collisionFlags & CollisionFlags.Sides) != 0)
            {
                Vector3 actual = (transform.position - before) / dt;
                actual.y = 0f;
                if (actual.sqrMagnitude < horizontalVelocity.sqrMagnitude * 0.35f)
                    horizontalVelocity = actual;
            }

            // Store pre-move grounded state so the next frame sees !wasGrounded -> grounded on touchdown.
            wasGrounded = grounded;
            UpdateStance(controller.isGrounded, dt);
        }

        bool TryStartSlide(Vector3 wishDir, float baseRun, float maxSpeed, bool fromAir)
        {
            if (Time.time < nextSlideTime && !fromAir)
                return false;
            float current = horizontalVelocity.magnitude;
            if (wishDir.sqrMagnitude < 0.01f && current < 2f)
                return false;
            Vector3 dir = wishDir.sqrMagnitude > 0.01f ? wishDir.normalized
                : current > 0.1f ? horizontalVelocity / current
                : Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            float boost = fromAir ? slideBoost : slideBoost * 0.45f;
            float target = Mathf.Min(maxSpeed, Mathf.Max(current, baseRun) + boost);
            horizontalVelocity = dir * target;
            isSliding = true;
            isCrouching = true;
            nextSlideTime = Time.time + slideCooldown;
            return true;
        }

        void ResetMomentum()
        {
            horizontalVelocity = Vector3.zero;
            isSliding = false;
            isCrouching = false;
            airborneSinceJump = false;
            jumpBufferTimer = 0f;
            landingGraceTimer = 0f;
        }

        bool CanStandUp()
        {
            if (controller.height >= standHeight - 0.05f) return true;
            float r = Mathf.Max(0.1f, controller.radius * 0.9f);
            Vector3 top = transform.position + Vector3.up * (standHeight - r);
            foreach (var hit in Physics.OverlapSphere(top, r, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(transform)) return false;
            return true;
        }

        void UpdateStance(bool grounded, float dt)
        {
            bool low = isSliding || isCrouching;
            float targetHeight = low ? crouchHeight : standHeight;
            if (!Mathf.Approximately(controller.height, targetHeight))
            {
                controller.height = targetHeight;
                controller.center = new Vector3(standCenter.x, targetHeight * 0.5f, standCenter.z);
            }
            if (look != null && look.CameraRoot != null)
            {
                float targetEye = isSliding ? crouchEyeHeight
                    : isCrouching ? (grounded ? crouchEyeHeight : Mathf.Lerp(standEyeHeight, crouchEyeHeight, 0.45f))
                    : standEyeHeight;
                var lp = look.CameraRoot.localPosition;
                lp.y = Mathf.Lerp(lp.y, targetEye, 1f - Mathf.Exp(-16f * dt));
                look.CameraRoot.localPosition = lp;
            }
        }

        void StartDash(Vector3 wishDir)
        {
            Vector3 dir = new Vector3(wishDir.x, 0f, wishDir.z);
            if (dir.sqrMagnitude < 0.0001f)
                dir = new Vector3(transform.forward.x, 0f, transform.forward.z); // no input: look direction
            dashDirection = dir.normalized;

            if (dashCharges >= MaxDashCharges)
                dashRechargeTimer = 0f;
            dashCharges = Mathf.Min(dashCharges, MaxDashCharges);
            dashCharges--;
            dashTimeLeft = Mathf.Max(0.01f, dashDuration);
            verticalVelocity = 0f;
            isDashing.Value = true;
        }

        void UpdateDash(float dt)
        {
            float step = Mathf.Min(dt, dashTimeLeft);
            MovePlayer(dashDirection * (dashDistance * AugFactor(AugStat.DashDistance) / Mathf.Max(0.01f, dashDuration)) * step);
            dashTimeLeft -= step;
            if (dashTimeLeft <= 0f)
            {
                isDashing.Value = false;
                verticalVelocity = -2f;
                horizontalVelocity = dashDirection * Mathf.Max(horizontalVelocity.magnitude, runSpeed * Speed);
            }
        }

        // Charges refill one at a time: each missing charge takes dashRechargeSeconds.
        void TickDashRecharge(float dt)
        {
            int max = MaxDashCharges;
            if (dashCharges > max) dashCharges = max; // lost charges (Yarasa Kanadı)
            if (dashCharges >= max)
                return;
            dashRechargeTimer += dt;
            if (dashRechargeTimer >= RechargeSeconds)
            {
                dashRechargeTimer -= RechargeSeconds;
                dashCharges++;
                if (dashCharges >= max)
                    dashRechargeTimer = 0f;
            }
        }
    }
}
