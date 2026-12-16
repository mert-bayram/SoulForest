using UnityEngine;
using Unity.Netcode;
using SoulForest.Combat;

namespace SoulForest.Enemies
{
    // Host-simulated melee enemy: chases the nearest standing player and hits on a cooldown.
    // The same prefab doubles as the slice boss (bigger, tougher, floating health bar) via Configure().
    public sealed partial class MeleeEnemy : EnemyBase
    {
        [Header("Melee (balance TBD)")]
        [SerializeField, Min(.1f)] float stopDistance = 1.1f, attackRange = 1.6f, attackCooldown = 1.2f;
        [SerializeField, Min(.1f)] float windup = .45f, bossWindup = .6f;

        [Header("Boss (balance TBD)")]
        [SerializeField, Min(.1f)] float bossSpeed = 6.8f;
        [SerializeField, Min(.1f)] float bossAttackSpeed = 1.25f;
        [SerializeField, Min(1)] float bossHealth = 600;
        [SerializeField, Min(0)] float bossDamage = 35;
        [SerializeField, Min(1)] float bossScale = 2.5f;
        [SerializeField, Min(0)] float bossXpDrop = 200;
        [SerializeField] Color bossColor = new(.45f, .1f, .6f);
        [Tooltip("Boss bar materials (Assets/_Game/Materials/Runtime). Assigned on the prefab so the shaders are included in builds.")]
        [SerializeField] Material healthBarBackMaterial, healthBarFillMaterial;

        IEnemyTarget strikeTarget;
        Transform barRoot, barFill;
        float nextAttack;

        // The host's contact deadlines and the sampled clips share one attack rate.
        float BossWindup => bossWindup / bossAttackSpeed;
        protected override float WarningSeconds => !IsBoss ? windup :
            specialStart.Value >= 0 ? SpecialContact : BossWindup;
        readonly NetworkVariable<double> comboStart = new(-100);
        GameObject bossView;
        AnimationClip idle, walk, run;
        readonly AnimationClip[] attacks = new AnimationClip[3];
        Vector3 lastPosition;
        float movingUntil, visualSpeed;
        int comboHit;
        const float BossReach = 4.5f;
        const float FollowUpRange = 6.5f;
        BossStrikeMarker marker;
        protected override Color BaseColor => IsBoss && bossView == null ? bossColor : Color.clear;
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
            if (!boss.Value) { CreateSoulView(); return; }
            CreateHealthBar();
            var prefab = Resources.Load<GameObject>("Boss/BossView");
            foreach (var clip in Resources.LoadAll<AnimationClip>("Boss/boss"))
            {
                // Blender may prefix action names with the armature name.
                string action = clip.name;
                switch (action.Substring(action.LastIndexOf('|') + 1).Trim())
                {
                    case "boss idle": idle = clip; break;
                    case "bosswalk": walk = clip; break;
                    case "boss run": run = clip; break;
                    case "special atk enter": chargeClip = clip; break;
                    case "special atk": specialClip = clip; break;
                    case "special atk out": recoveryClip = clip; break;
                    case "atack string 1":
                    case "atack string 1.001": attacks[0] = clip; break;
                    case "atack string 2": attacks[1] = clip; break;
                    case "atack string 3":
                    case "atack string 3.001": attacks[2] = clip; break;
                }
            }
            if (!prefab || !idle || !walk || !run || System.Array.Exists(attacks, c => !c)) return;
            bossView = Instantiate(prefab, transform, false);
            SampledAnimation.Prepare(bossView);
            bossView.transform.localPosition = Vector3.down * .5f;
            bossView.transform.localScale = Vector3.one * .25f;
            transform.Find("Forest figure")?.gameObject.SetActive(false);
            UseModelRenderers(bossView);
            lastPosition = transform.position;
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            if (barRoot != null) Destroy(barRoot.gameObject);
            if (soulView) Destroy(soulView);
            if (bossView != null) Destroy(bossView);
            if (sparkRoot != null) Destroy(sparkRoot.gameObject);
            marker?.Dispose();
            marker = null;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (soulView && IsSpawned) AnimateSoul();
            if (barRoot == null) return;
            if (bossView != null)
            {
                AnimateBoss();
                UpdateStrikeMarker();
            }
            barRoot.position = transform.position + Vector3.up * (HalfHeight + .8f);
            var cam = Camera.main;
            if (cam != null) barRoot.rotation = cam.transform.rotation;
            float f = HealthFraction;
            barFill.localScale = new Vector3(f, 1, 1);
            barFill.localPosition = new Vector3((f - 1) * .5f, 0, -.01f);
        }

        // Magnitude is the server contact time. Its sign selects the hand for all peers.
        readonly NetworkVariable<double> soulStrike = new();
        GameObject soulView;
        AnimationClip strikeLeft, strikeRight;

        void CreateSoulView()
        {
            const string path = "SoulStealer/soulstealer";
            var model = Resources.Load<GameObject>(path);
            foreach (var clip in Resources.LoadAll<AnimationClip>(path))
            {
                if (clip.name == "Armature|run") run = clip;
                if (clip.name == "Armature|mirrorlanacak atk 1") strikeRight = clip;
            }
            strikeLeft = Resources.Load<AnimationClip>("SoulStealer/SoulStrikeLeft");
            if (!model || !run || !strikeLeft || !strikeRight) return;
            soulView = Instantiate(model, transform, false);
            soulView.transform.localPosition = Vector3.down * .5f;
            soulView.transform.localScale = Vector3.one * .088f;
            SampledAnimation.Prepare(soulView);
            transform.Find("Forest figure")?.gameObject.SetActive(false);
            UseModelRenderers(soulView);
            lastPosition = transform.position;
        }

        void AnimateSoul()
        {
            if ((transform.position - lastPosition).sqrMagnitude > .00001f) movingUntil = Time.time + .12f;
            lastPosition = transform.position;
            double hit = soulStrike.Value;
            float dt = (float)(Now - System.Math.Abs(hit));
            const float recovery = .29f;
            bool attacking = hit != 0 && dt >= -windup && dt < recovery;
            // The attack keys only the upper torso and one arm. Reset the opposite arm and plant the feet.
            float stride = !attacking && Time.time < movingUntil ? (float)(Now * 1.65 % 1) : .22f;
            if (!attacking) strikeRight.SampleAnimation(soulView, 0); // reset torso.001 before running
            run.SampleAnimation(soulView, stride * run.length);
            if (attacking)
            {
                var clip = hit < 0 ? strikeLeft : strikeRight;
                // Fingers reach full extension at the last key. Retrace to recover.
                float pose = dt < 0 ? 1 + dt / windup : 1 - Mathf.SmoothStep(0, 1, dt / recovery);
                clip.SampleAnimation(soulView, pose * clip.length);
            }
        }

        // The middle of each clip is the contact pose. All peers use the same server clock.
        void AnimateBoss()
        {
            float step = BossWindup * 2;
            float elapsed = (float)(Now - comboStart.Value);
            var delta = transform.position - lastPosition;
            lastPosition = transform.position;
            if (AnimateSpecial()) return;
            if (delta.sqrMagnitude > .00001f) movingUntil = Time.time + .12f;
            visualSpeed = Mathf.Lerp(visualSpeed, delta.magnitude / Mathf.Max(.001f, Time.deltaTime),
                1 - Mathf.Exp(-10 * Time.deltaTime));
            if (elapsed >= 0 && elapsed < step * attacks.Length)
            {
                int index = Mathf.Min(2, (int)(elapsed / step));
                var clip = attacks[index];
                clip.SampleAnimation(bossView, (elapsed / step - index) * clip.length);
                return;
            }
            var motion = Time.time >= movingUntil ? idle : visualSpeed > 4 ? run : walk;
            motion.SampleAnimation(bossView, (float)(Now % motion.length));
        }

        bool InSweep(Vector3 here, IEnemyTarget candidate)
        {
            if (!IsAlive(candidate)) return false;
            Vector3 gap = candidate.transform.position - here;
            if (Mathf.Abs(gap.y + HalfHeight) >= 1.8f) return false;
            gap.y = 0;
            return gap.sqrMagnitude <= BossReach * BossReach && Vector3.Dot(transform.forward, gap) >= 0;
        }

        void StrikeArea(Vector3 here)
        {
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                var body = client.PlayerObject;
                if (body && body.TryGetComponent<KnightCombat>(out var player) && InSweep(here, player))
                    player.TakeEnemyDamage(hitDamage);
            }
            if (!Arena) return;
            foreach (var turret in Arena.Turrets)
                if (InSweep(here, turret)) turret.TakeEnemyDamage(hitDamage);
        }

        bool TickCombo(Vector3 here)
        {
            double start = comboStart.Value;
            if (start < 0) return false;
            if (comboHit >= attacks.Length)
            {
                if (Now < start + attacks.Length * 2 * BossWindup) return true;
                comboStart.Value = -100;
                strikeTarget = null;
                return false;
            }

            double impact = start + (2 * comboHit + 1) * BossWindup;
            // A missed swing does not end the combo. Reposition during recovery,
            // then commit to the facing and footprint shown by the next telegraph.
            if (comboHit > 0 && strikeAt.Value <= 0)
            {
                double windupStart = impact - BossWindup;
                if (Now < windupStart - BossWindup * .75f) return true;
                bool alive = IsAlive(strikeTarget);
                Vector3 gap = alive ? strikeTarget.transform.position - here : Vector3.zero;
                gap.y = 0;
                float distance = gap.magnitude;
                if (!alive || distance > FollowUpRange)
                {
                    comboStart.Value = -100;
                    strikeTarget = null;
                    nextAttack = Time.time + BossWindup;
                    return false;
                }
                if (distance > .01f) transform.rotation = Quaternion.LookRotation(gap);
                if (Now < windupStart)
                {
                    float advance = Mathf.Min(moveSpeed * Time.fixedDeltaTime, distance - BossReach * .55f);
                    if (advance > 0) MoveTo(here + transform.forward * advance);
                    return true;
                }
            }
            strikeAt.Value = impact;
            if (Now < impact) return true;
            strikeAt.Value = 0;
            comboHit++;
            StrikeArea(here);
            return true;
        }

        void UpdateStrikeMarker()
        {
            if (!IsSpawned || specialStart.Value >= 0 || strikeAt.Value <= Now || dead)
            {
                marker?.Hide();
                return;
            }
            float progress = 1 - Mathf.Clamp01((float)(strikeAt.Value - Now) / WarningSeconds);
            marker ??= new BossStrikeMarker();
            marker.Show(WaveDirector.Instance, transform.position - Vector3.up * HalfHeight,
                transform.forward, BossReach, progress);
        }

        protected override void Think(Vector3 here, Vector3 push)
        {
            float reach = HalfHeight - .5f;
            float range = IsBoss ? BossReach : attackRange + reach;
            if (IsBoss && bossView && TickCombo(here)) return;
            if (IsBoss && bossView && TickSpecial(here)) return;
            if (strikeAt.Value > 0)
            {
                if (Now < strikeAt.Value) return;
                strikeAt.Value = 0;
                if (IsAlive(strikeTarget))
                {
                    var feet = strikeTarget.transform.position;
                    var gap = new Vector2(feet.x - here.x, feet.z - here.z);
                    if (gap.magnitude <= range && Mathf.Abs(feet.y - (here.y - HalfHeight)) < 1.8f)
                    {
                        if (!IsBoss && strikeTarget is KnightCombat player) player.TakeSoulHit(hitDamage);
                        else strikeTarget.TakeEnemyDamage(hitDamage);
                    }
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
            if (distance <= range && Time.time >= nextAttack)
            {
                nextAttack = Time.time + attackCooldown;
                strikeTarget = target;
                if (IsBoss && bossView != null)
                {
                    comboStart.Value = Now;
                    comboHit = 0;
                    nextAttack = Time.time + attacks.Length * 2 * BossWindup + attackCooldown / bossAttackSpeed;
                }
                strikeAt.Value = Now + WarningSeconds;
                if (!IsBoss) soulStrike.Value = Random.value < .5f ? -strikeAt.Value : strikeAt.Value;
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
