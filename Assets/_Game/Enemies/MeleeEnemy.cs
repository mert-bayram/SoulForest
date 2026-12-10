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
        [SerializeField, Min(0)] float goldDrop = 5, xpDrop = 10;

        [Header("Boss (balance TBD)")]
        [SerializeField, Min(.1f)] float bossSpeed = 2.6f;
        [SerializeField, Min(1)] float bossHealth = 600;
        [SerializeField, Min(0)] float bossDamage = 25;
        [SerializeField, Min(1)] float bossScale = 2.5f;
        [SerializeField, Min(0)] float bossGoldDrop = 100, bossXpDrop = 200;
        [SerializeField] Color bossColor = new(.45f, .1f, .6f);

        public WaveDirector Arena { private get; set; }

        readonly NetworkVariable<bool> boss = new();
        readonly NetworkVariable<float> hp = new();
        readonly NetworkVariable<float> maxHp = new();

        MeshRenderer surface;
        MaterialPropertyBlock tint;
        Transform barRoot, barFill;
        float flashEnd, nextAttack, hitDamage, moveSpeed;
        bool flashing, dead, configured, configuredBoss;
        float configuredHealth;

        public bool IsBoss => boss.Value;
        public float HealthFraction => maxHp.Value > 0 ? Mathf.Clamp01(hp.Value / maxHp.Value) : 0;
        public float HalfHeight => .5f * transform.localScale.y;

        void Awake()
        {
            surface = GetComponent<MeshRenderer>();
            tint = new MaterialPropertyBlock();
        }

        // Host only, before Spawn. Multipliers are fixed for the whole wave (WaveDirector computes them at wave start).
        public void Configure(bool isBoss, float healthMultiplier, float damageMultiplier, float bossHealthMultiplier)
        {
            configured = true;
            configuredBoss = isBoss;
            configuredHealth = (isBoss ? bossHealth * bossHealthMultiplier : health) * healthMultiplier;
            hitDamage = (isBoss ? bossDamage : damage) * damageMultiplier;
            moveSpeed = isBoss ? bossSpeed : speed;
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
                ApplyBaseTint();
                flashing = false;
            }
        }

        void LateUpdate()
        {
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
            var target = NearestStanding(out float distance);
            if (target == null) return;
            Vector3 here = transform.position;
            Vector3 goal = target.transform.position;
            goal.y = here.y;
            float reach = HalfHeight - .5f; // bigger body keeps the same gap to the player
            if (distance > .01f) transform.rotation = Quaternion.LookRotation(goal - here);
            if (distance <= attackRange + reach && Time.time >= nextAttack)
            {
                nextAttack = Time.time + attackCooldown;
                target.TakeDamage(hitDamage);
                FlashRpc(new Color(1f, .55f, 0f));
            }
            if (distance <= stopDistance + reach) return;
            float step = Mathf.Min(moveSpeed * Time.fixedDeltaTime, distance - stopDistance - reach);
            if (Arena.TryGround(Vector3.MoveTowards(here, goal, step), out var grounded, HalfHeight))
                transform.position = grounded;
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
                Arena.DropLoot(transform.position, boss.Value ? bossGoldDrop : goldDrop, boss.Value ? bossXpDrop : xpDrop, boss.Value);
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
            var back = Bar(barRoot, new Color(.1f, .1f, .1f));
            back.localScale = new Vector3(1, 1, .02f);
            barFill = Bar(barRoot, new Color(.85f, .1f, .1f));
            barRoot.localScale = new Vector3(2.4f, .22f, 1);
        }

        static Transform Bar(Transform parent, Color color)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(block);
            return quad.transform;
        }
    }
}
