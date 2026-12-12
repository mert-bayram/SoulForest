using UnityEngine;
using Walogamejam.Combat;

namespace Walogamejam.Enemies
{
    // Host-simulated melee enemy: chases the nearest standing player and hits on a cooldown.
    // The same prefab doubles as the slice boss (bigger, tougher, floating health bar) via Configure().
    public sealed class MeleeEnemy : EnemyBase
    {
        [Header("Melee (balance TBD)")]
        [SerializeField, Min(.1f)] float stopDistance = 1.1f, attackRange = 1.6f, attackCooldown = 1.2f;
        [SerializeField, Min(.1f)] float windup = .45f, bossWindup = .85f;

        [Header("Boss (balance TBD)")]
        [SerializeField, Min(.1f)] float bossSpeed = 6.8f;
        [SerializeField, Min(1)] float bossHealth = 600;
        [SerializeField, Min(0)] float bossDamage = 25;
        [SerializeField, Min(1)] float bossScale = 2.5f;
        [SerializeField, Min(0)] float bossXpDrop = 200;
        [SerializeField] Color bossColor = new(.45f, .1f, .6f);
        [Tooltip("Boss bar materials (Assets/_Game/Materials/Runtime). Assigned on the prefab so the shaders are included in builds.")]
        [SerializeField] Material healthBarBackMaterial, healthBarFillMaterial;

        IEnemyTarget strikeTarget;
        Transform barRoot, barFill;
        float nextAttack;

        protected override float WarningSeconds => IsBoss ? bossWindup : windup;
        protected override Color BaseColor => IsBoss ? bossColor : Color.clear;
        protected override float BossHealth => bossHealth;
        protected override float BossDamage => bossDamage;
        protected override float BossSpeed => bossSpeed;
        protected override float BossXpDrop => bossXpDrop;

        public override void Configure(bool isBoss, float healthMultiplier, float damageMultiplier, float bossHealthMultiplier, float speedMultiplier = 1, float speedCap = float.PositiveInfinity)
        {
            base.Configure(isBoss, healthMultiplier, damageMultiplier, bossHealthMultiplier, speedMultiplier, speedCap);
            if (isBoss) transform.localScale = Vector3.one * bossScale; // NetworkTransform syncs scale
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (boss.Value) CreateHealthBar();
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            if (barRoot != null) Destroy(barRoot.gameObject);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (barRoot == null) return;
            barRoot.position = transform.position + Vector3.up * (HalfHeight + .8f);
            var cam = Camera.main;
            if (cam != null) barRoot.rotation = cam.transform.rotation;
            float f = HealthFraction;
            barFill.localScale = new Vector3(f, 1, 1);
            barFill.localPosition = new Vector3((f - 1) * .5f, 0, -.01f);
        }

        protected override void Think(Vector3 here, Vector3 push)
        {
            float reach = HalfHeight - .5f;
            if (strikeAt.Value > 0)
            {
                if (Now < strikeAt.Value) return;
                strikeAt.Value = 0;
                if (IsAlive(strikeTarget))
                {
                    var feet = strikeTarget.transform.position;
                    var gap = new Vector2(feet.x - here.x, feet.z - here.z);
                    if (gap.magnitude <= attackRange + reach && Mathf.Abs(feet.y - (here.y - HalfHeight)) < 1.8f)
                        strikeTarget.TakeEnemyDamage(hitDamage);
                }
                strikeTarget = null;
                return;
            }
            var target = NearestTarget(out float distance);
            if (target == null)
            {
                if (push != Vector3.zero) MoveTo(here + push);
                return;
            }
            Vector3 goal = target.transform.position;
            goal.y = here.y;
            if (distance > .01f) transform.rotation = Quaternion.LookRotation(goal - here);
            if (distance <= attackRange + reach && Time.time >= nextAttack)
            {
                nextAttack = Time.time + attackCooldown;
                strikeTarget = target;
                strikeAt.Value = Now + WarningSeconds;
                return;
            }
            Vector3 next = here;
            if (distance > stopDistance + reach)
            {
                float step = Mathf.Min(moveSpeed * Time.fixedDeltaTime, distance - stopDistance - reach);
                next = Vector3.MoveTowards(here, goal, step);
            }
            MoveTo(next + push);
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
