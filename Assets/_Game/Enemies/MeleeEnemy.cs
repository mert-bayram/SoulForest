using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using Walogamejam.Combat;

namespace Walogamejam.Enemies
{
    // Host-simulated melee enemy: chases the nearest standing player and hits on a cooldown.
    // The same prefab doubles as the slice boss (bigger, tougher, floating health bar) via Configure().
    [RequireComponent(typeof(NetworkObject), typeof(NetworkTransform))]
    public sealed class MeleeEnemy : NetworkBehaviour, IKnightDamageTarget
    {
        [Header("Normal (balance TBD)")]
        [SerializeField, Min(.1f)] float speed = 3.5f;
        [SerializeField, Min(1)] float health = 50;
        [SerializeField, Min(0)] float damage = 10;
        [SerializeField, Min(.1f)] float stopDistance = 1.1f, attackRange = 1.6f, attackCooldown = 1.2f;
        [SerializeField, Min(0)] float xpDrop = 10;

        [Header("Boss (balance TBD)")]
        [SerializeField, Min(.1f)] float bossSpeed = 2.6f;
        [SerializeField, Min(1)] float bossHealth = 600;
        [SerializeField, Min(0)] float bossDamage = 25;
        [SerializeField, Min(1)] float bossScale = 2.5f;
        [SerializeField, Min(0)] float bossXpDrop = 200;
        [SerializeField] Color bossColor = new(.45f, .1f, .6f);
        [Tooltip("Boss bar materials (Assets/_Game/Materials/Runtime). Assigned on the prefab so the shaders are included in builds.")]
        [SerializeField] Material healthBarBackMaterial, healthBarFillMaterial;

        [Header("Separation (host; enemies do not overlap, heavier bodies push lighter ones)")]
        [Tooltip("Extra gap kept between bodies, in metres.")]
        [SerializeField, Min(0)] float separationPadding = .15f;
        [Tooltip("Fraction of the overlap resolved per physics tick (lower = softer).")]
        [SerializeField, Range(.05f, 1)] float separationStrength = .5f;

        public WaveDirector Arena { private get; set; }

        readonly NetworkVariable<bool> boss = new();
        readonly NetworkVariable<float> hp = new();
        readonly NetworkVariable<float> maxHp = new();

        readonly NetworkVariable<double> strikeAt = new();
        KnightCombat strikeTarget;
        [SerializeField, Min(.1f)] float windup = .45f, bossWindup = .85f;
        bool showingWarning;

        MeshRenderer surface;
        MaterialPropertyBlock tint;
        Transform barRoot, barFill;
        float flashEnd, nextAttack, hitDamage, moveSpeed;
        bool flashing, dead, configured, configuredBoss;
        float configuredHealth;

        public bool IsBoss => boss.Value;
        public float HealthFraction => maxHp.Value > 0 ? Mathf.Clamp01(hp.Value / maxHp.Value) : 0;
        public float HalfHeight => .5f * transform.localScale.y;
        float Radius => .5f * transform.localScale.x;
        float Weight => transform.localScale.x * transform.localScale.x * transform.localScale.x; // boss 2.5 -> ~15.6

        void Awake()
        {
            surface = GetComponent<MeshRenderer>();
            tint = new MaterialPropertyBlock();
        }

        // Host only, before Spawn. Multipliers are fixed for the whole wave (WaveDirector computes them at wave start).
        public void Configure(bool isBoss, float healthMultiplier, float damageMultiplier, float bossHealthMultiplier, float speedMultiplier = 1)
        {
            configured = true;
            configuredBoss = isBoss;
            configuredHealth = (isBoss ? bossHealth * bossHealthMultiplier : health) * healthMultiplier;
            hitDamage = (isBoss ? bossDamage : damage) * damageMultiplier;
            moveSpeed = (isBoss ? bossSpeed : speed) * speedMultiplier;
            if (isBoss) transform.localScale = Vector3.one * bossScale; // NetworkTransform syncs scale
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                if (!configured) Configure(false, 1, 1, 1); // spawned without WaveDirector
                boss.Value = configuredBoss;
                hp.Value = maxHp.Value = configuredHealth;
            }
            ApplyBaseTint();
            if (boss.Value) CreateHealthBar();
        }

        public override void OnNetworkDespawn()
        {
            if (barRoot != null) Destroy(barRoot.gameObject);
        }

        void Update()
        {
            if (flashing && Time.time >= flashEnd)
            {
                flashing = false;
                showingWarning = false;
                ApplyBaseTint();
            }
        }

        void DrawWarning()
        {
            bool warning = strikeAt.Value > 0;
            if (warning)
            {
                float duration = IsBoss ? bossWindup : windup;
                float progress = 1f - Mathf.Clamp01((float)(strikeAt.Value - NetworkManager.ServerTime.Time) / duration);
                var color = Color.Lerp(new Color(1f, .3f, .02f), new Color(1f, .9f, .25f), progress);
                tint.SetColor("_BaseColor", color);
                tint.SetColor("_EmissionColor", color * (.3f + progress));
                surface.SetPropertyBlock(tint);
            }
            else if (showingWarning) ApplyBaseTint();
            showingWarning = warning;
        }

        void LateUpdate()
        {
            if (IsSpawned && !flashing) DrawWarning();
            if (barRoot == null) return;
            barRoot.position = transform.position + Vector3.up * (HalfHeight + .8f);
            var cam = Camera.main;
            if (cam != null) barRoot.rotation = cam.transform.rotation;
            float f = HealthFraction;
            barFill.localScale = new Vector3(f, 1, 1);
            barFill.localPosition = new Vector3((f - 1) * .5f, 0, -.01f);
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || Arena == null || dead) return;
            Vector3 here = transform.position;
            Vector3 push = Separation(here);
            float reach = HalfHeight - .5f;
            if (strikeAt.Value > 0)
            {
                if (NetworkManager.ServerTime.Time < strikeAt.Value) return;
                strikeAt.Value = 0;
                if (strikeTarget != null && strikeTarget.IsSpawned && !strikeTarget.IsDown)
                {
                    var feet = strikeTarget.transform.position;
                    var gap = new Vector2(feet.x - here.x, feet.z - here.z);
                    if (gap.magnitude <= attackRange + reach && Mathf.Abs(feet.y - (here.y - HalfHeight)) < 1.8f)
                        strikeTarget.TakeDamage(hitDamage);
                }
                strikeTarget = null;
                return;
            }
            var target = NearestStanding(out float distance);
            if (target == null)
            {
                if (push != Vector3.zero && Arena.TryGround(here + push, out var pushed, HalfHeight)) transform.position = pushed;
                return;
            }
            Vector3 goal = target.transform.position;
            goal.y = here.y;
            if (distance > .01f) transform.rotation = Quaternion.LookRotation(goal - here);
            if (distance <= attackRange + reach && Time.time >= nextAttack)
            {
                nextAttack = Time.time + attackCooldown;
                strikeTarget = target;
                strikeAt.Value = NetworkManager.ServerTime.Time + (IsBoss ? bossWindup : windup);
                return;
            }
            Vector3 next = here;
            if (distance > stopDistance + reach)
            {
                float step = Mathf.Min(moveSpeed * Time.fixedDeltaTime, distance - stopDistance - reach);
                next = Vector3.MoveTowards(here, goal, step);
            }
            next += push;
            if (next != here && Arena.TryGround(next, out var grounded, HalfHeight))
                transform.position = grounded;
        }

        // Simple flat separation against other live enemies. Each side takes the share of the overlap
        // proportional to the other's weight, so the boss shoves normal enemies and barely moves itself.
        Vector3 Separation(Vector3 here)
        {
            Vector3 push = Vector3.zero;
            foreach (var other in Arena.LiveEnemies)
            {
                if (other == null || other == this || other.dead || !other.IsSpawned) continue;
                Vector3 offset = here - other.transform.position;
                offset.y = 0;
                float minGap = Radius + other.Radius + separationPadding;
                float sqr = offset.sqrMagnitude;
                if (sqr >= minGap * minGap) continue;
                float d = Mathf.Sqrt(sqr);
                // Exactly stacked (same spawn point): split by network id so the pair moves apart.
                Vector3 dir = d > .001f ? offset / d
                    : Quaternion.Euler(0, (int)(NetworkObjectId * 137 % 360), 0) * Vector3.forward;
                float share = other.Weight / (Weight + other.Weight);
                push += dir * ((minGap - d) * share);
            }
            return push * separationStrength;
        }

        KnightCombat NearestStanding(out float distance)
        {
            KnightCombat best = null;
            float bestSqr = float.PositiveInfinity;
            Vector3 here = transform.position;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                var knight = client.PlayerObject.GetComponent<KnightCombat>();
                if (knight == null || knight.IsDown) continue;
                var pos = knight.transform.position;
                pos.y = here.y;
                float sqr = (pos - here).sqrMagnitude;
                if (sqr >= bestSqr) continue;
                best = knight;
                bestSqr = sqr;
            }
            distance = best == null ? 0 : Mathf.Sqrt(bestSqr);
            return best;
        }

        public void ReceiveKnightHit(float amount, ulong attacker)
        {
            if (!IsSpawned || !IsServer || amount <= 0 || dead) return;
            MatchResults.AddDamage(attacker, Mathf.Min(amount, hp.Value)); // real health removed
            hp.Value -= amount;
            if (hp.Value > 0)
            {
                FlashRpc(Color.red);
                return;
            }
            dead = true;
            if (Arena != null)
                Arena.DropEnemyLoot(transform.position, boss.Value ? bossXpDrop : xpDrop, boss.Value, attacker);
            NetworkObject.Despawn();
        }

        [Rpc(SendTo.ClientsAndHost)]
        void FlashRpc(Color color)
        {
            tint.SetColor("_BaseColor", color);
            tint.SetColor("_EmissionColor", color);
            surface.SetPropertyBlock(tint);
            flashEnd = Time.time + .16f;
            flashing = true;
        }

        void ApplyBaseTint()
        {
            if (!boss.Value)
            {
                surface.SetPropertyBlock(null);
                return;
            }
            tint.SetColor("_BaseColor", bossColor);
            tint.SetColor("_EmissionColor", Color.black);
            surface.SetPropertyBlock(tint);
        }

        // Local, primitive-only floating bar that billboards to the camera on every peer (Quad front faces -Z = toward camera).
        void CreateHealthBar()
        {
            barRoot = new GameObject("Boss health bar").transform;
            var back = Bar(barRoot, healthBarBackMaterial);
            back.localScale = new Vector3(1, 1, .02f);
            barFill = Bar(barRoot, healthBarFillMaterial);
            barRoot.localScale = new Vector3(2.4f, .22f, 1);
        }

        static Transform Bar(Transform parent, Material material)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.sharedMaterial = material;
            return quad.transform;
        }
    }
}
