using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using SoulForest.Combat;
using SoulForest.Enemies;

namespace SoulForest.Turrets
{
    // Team turret (GAME_DESIGN "Turret"). Host-simulated: shoots the nearest enemy in range (unlimited ammo), regenerates
    // while working, breaks at zero health (stays in place, not targeted) and is repaired by holding Interact (F) nearby.
    // No colliders: nobody is blocked by it; enemies still target and damage it through IEnemyTarget.
    // Its own stats only (no player bonuses). Damage is credited to the buyer (MatchResults through EnemyBase.ReceiveKnightHit).
    [RequireComponent(typeof(NetworkObject))]
    public sealed class Turret : NetworkBehaviour, IEnemyTarget
    {
        [Header("Shop / placement (balance TBD)")]
        [SerializeField, Min(0)] int price = 300;
        [Tooltip("Minimum distance between two turrets (no stacking).")]
        [SerializeField, Min(.5f)] float spacing = 1.8f;

        [Header("Combat (balance TBD)")]
        [SerializeField, Min(1)] float maxHealth = 150;
        [SerializeField, Min(0)] float regenPerSecond = 3;
        [SerializeField, Min(1)] float range = 14;
        [SerializeField, Min(.05f)] float fireInterval = .6f;
        [SerializeField, Min(0)] float damage = 12;
        [Tooltip("Kara Barut augment (buyer): explosion radius around the target and damage share for the others.")]
        [SerializeField, Min(.1f)] float blastRadius = 2.5f;
        [SerializeField, Range(0, 1)] float blastDamageShare = .5f;

        [Header("Repair (F hold, shared progress)")]
        [SerializeField, Min(.1f)] float repairSeconds = 4;
        [SerializeField, Min(.5f)] float repairRadius = 2.5f;

        [Header("Visual (Visual child, primitive)")]
        [SerializeField] Transform head;
        [SerializeField] Transform muzzle;
        [SerializeField] Renderer[] tinted;
        [Tooltip("Assets/_Game/Materials/Runtime. Broken look replaces the materials of 'tinted'.")]
        [SerializeField] Material brokenMaterial, tracerMaterial, barBackMaterial, barFillMaterial;

        static readonly List<Turret> all = new();
        public static IReadOnlyList<Turret> All => all;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear(); // domain reload is off

        readonly NetworkVariable<float> health = new();
        readonly NetworkVariable<float> repair = new();
        readonly NetworkVariable<ulong> buyer = new();
        readonly NetworkVariable<ulong> target = new();     // NetworkObjectId, 0 = none
        readonly NetworkVariable<bool> moving = new();

        ulong spawnBuyer;
        float nextShot;
        Material[] workingMaterials;
        bool shownBroken;
        LineRenderer tracer;
        float tracerUntil;
        Transform barRoot, barFill;
        Quaternion headRest;

        public int Price => price;
        public float Spacing => spacing;
        public float MaxHealth => maxHealth;
        public float Health => health.Value;
        public bool Broken => IsSpawned && health.Value <= 0;
        public float RepairProgress => repair.Value;
        public ulong Buyer => buyer.Value;
        public bool Moving => moving.Value;

        // IEnemyTarget
        public bool IsTargetable => IsSpawned && health.Value > 0;
        public float AimHeight => 1f;
        public bool Dodging => false;

        public void TakeEnemyDamage(float amount)
        {
            if (!IsServer || !IsTargetable || amount <= 0) return;
            health.Value = Mathf.Max(0, health.Value - amount);
            if (health.Value <= 0) target.Value = 0;
        }

        // Host only, before Spawn.
        internal void Restore(Network.RunTurret state)
        {
            health.Value = state.hp;
            repair.Value = state.repair;
        }

        internal void Reassign(ulong id) => buyer.Value = id;

        public void SetBuyer(ulong clientId) => spawnBuyer = clientId;

        void Awake()
        {
            if (tinted != null)
            {
                workingMaterials = new Material[tinted.Length];
                for (int i = 0; i < tinted.Length; i++) workingMaterials[i] = tinted[i] != null ? tinted[i].sharedMaterial : null;
            }
            if (head != null) headRest = head.localRotation;
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                buyer.Value = spawnBuyer;
                health.Value = maxHealth;
            }
            if (!all.Contains(this)) all.Add(this);
            CreateBar();
            ShowBroken(health.Value <= 0);
        }

        public override void OnDestroy()
        {
            all.Remove(this);
            base.OnDestroy();
        }

        public override void OnNetworkDespawn()
        {
            all.Remove(this);
            if (barRoot != null) Destroy(barRoot.gameObject);
        }

        // Host: full health after a successful move (broken stays broken).
        public void ServerMoveTo(Vector3 position, float yaw)
        {
            if (!IsServer) return;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            if (health.Value > 0) health.Value = maxHealth;
            moving.Value = false;
        }

        public void ServerSetMoving(bool value)
        {
            if (IsServer) moving.Value = value;
        }

        void Update()
        {
            if (!IsSpawned) return;
            if (IsServer) ServerTick(Time.deltaTime);
            bool broken = health.Value <= 0;
            if (broken != shownBroken)
            {
                if (broken) SoulForest.Audio.AudioManager.Play(SoulForest.Audio.SoundId.TurretBreak, transform.position + Vector3.up);
                ShowBroken(broken);
            }
            AimHead();
            if (tracer != null && tracer.enabled && Time.time >= tracerUntil) tracer.enabled = false;
        }

        void LateUpdate()
        {
            if (barRoot == null) return;
            barRoot.position = transform.position + Vector3.up * 2.1f;
            var cam = Camera.main;
            if (cam == null) foreach (var c in Camera.allCameras) if (c.isActiveAndEnabled) { cam = c; break; }
            if (cam != null) barRoot.rotation = cam.transform.rotation;
            float f = health.Value <= 0 ? repair.Value : Mathf.Clamp01(health.Value / maxHealth);
            barFill.localScale = new Vector3(f, 1, 1);
            barFill.localPosition = new Vector3((f - 1) * .5f, 0, -.01f);
        }

        void ServerTick(float dt)
        {
            if (health.Value <= 0)
            {
                TickRepair(dt);
                return;
            }
            if (regenPerSecond > 0 && health.Value < maxHealth)
                health.Value = Mathf.Min(maxHealth, health.Value + regenPerSecond * dt);
            var director = WaveDirector.Instance;
            if (director == null || director.Phase != WavePhase.Active)
            {
                if (target.Value != 0) target.Value = 0;
                return;
            }
            var enemy = NearestEnemy(director);
            ulong id = enemy != null ? enemy.NetworkObjectId : 0;
            if (target.Value != id) target.Value = id;
            if (enemy == null || Time.time < nextShot) return;
            // Buyer's augments (Hızlı Çark / Kara Barut): fire rate and explosive shots. The rest stays the turret's own stats.
            var owner = SoulForest.Economy.PlayerWallet.For(buyer.Value);
            int rate = owner != null ? owner.Bonus(SoulForest.Economy.AugStat.TurretRate) : 0;
            float speed = rate >= 0 ? 1f + .01f * rate : 1f / (1f - .01f * rate);
            nextShot = Time.time + fireInterval / speed;
            var aim = enemy.transform.position;
            bool blast = owner != null && owner.Bonus(SoulForest.Economy.AugStat.TurretBlast) > 0;
            if (blast) Splash(director, enemy, aim);
            enemy.ReceiveKnightHit(damage, buyer.Value); // MatchResults damage goes to the buyer
            FireRpc(aim, blast);
        }

        // Host: Kara Barut explosion hurts the other enemies around the target.
        void Splash(WaveDirector director, EnemyBase target, Vector3 at)
        {
            var hit = new List<EnemyBase>();
            foreach (var other in director.LiveEnemies)
                if (other != null && other != target && other.IsSpawned && (other.transform.position - at).sqrMagnitude <= blastRadius * blastRadius)
                    hit.Add(other);
            foreach (var other in hit) other.ReceiveKnightHit(damage * blastDamageShare, buyer.Value);
        }

        EnemyBase NearestEnemy(WaveDirector director)
        {
            EnemyBase best = null;
            float bestSqr = range * range;
            var from = MuzzlePosition;
            foreach (var enemy in director.LiveEnemies)
            {
                if (enemy == null || !enemy.IsSpawned) continue;
                float sqr = (enemy.transform.position - from).sqrMagnitude;
                if (sqr >= bestSqr || !LineOfSight(from, enemy)) continue;
                best = enemy;
                bestSqr = sqr;
            }
            return best;
        }

        // Only solid scenery blocks the shot.
        static bool LineOfSight(Vector3 from, EnemyBase enemy)
        {
            var to = enemy.transform.position;
            foreach (var hit in Physics.RaycastAll(from, to - from, Vector3.Distance(from, to), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<EnemyBase>() == null && hit.collider.GetComponentInParent<KnightCombat>() == null)
                    return false;
            return true;
        }

        void TickRepair(float dt)
        {
            int helpers = 0;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent<PlayerDownState>(out var down)) continue;
                if (!down.Helping(this) || Moving) continue;
                var offset = client.PlayerObject.transform.position - transform.position;
                offset.y = 0;
                if (offset.sqrMagnitude <= repairRadius * repairRadius) helpers++;
            }
            if (helpers == 0) return; // progress is kept
            repair.Value = Mathf.Min(1, repair.Value + helpers * dt / repairSeconds);
            if (repair.Value < 1) return;
            repair.Value = 0;
            health.Value = maxHealth;
        }

        public bool InRepairReach(Vector3 position)
        {
            var offset = position - transform.position;
            offset.y = 0;
            return offset.sqrMagnitude <= repairRadius * repairRadius;
        }

        Vector3 MuzzlePosition => muzzle != null ? muzzle.position : transform.position + Vector3.up * 1.2f;

        void AimHead()
        {
            if (head == null) return;
            Quaternion goal = headRest;
            if (health.Value <= 0) goal = headRest * Quaternion.Euler(35, 0, 0); // slumped
            else if (target.Value != 0 && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(target.Value, out var obj) && obj != null)
            {
                var dir = obj.transform.position - head.position;
                dir.y = 0;
                if (dir.sqrMagnitude > .01f) goal = Quaternion.Inverse(transform.rotation) * Quaternion.LookRotation(dir);
            }
            head.localRotation = Quaternion.Slerp(head.localRotation, goal, 1 - Mathf.Exp(-10 * Time.deltaTime));
        }

        [Rpc(SendTo.ClientsAndHost)]
        void FireRpc(Vector3 end, bool blast)
        {
            if (blast) SoulForest.Combat.CombatText.Show(L10n.T("BUM"), end + Vector3.up, new Color(1f, .55f, .2f));
            SoulForest.Audio.AudioManager.Play(SoulForest.Audio.SoundId.TurretFire, transform.position + Vector3.up);
            if (tracer == null)
            {
                tracer = new GameObject("Turret tracer").AddComponent<LineRenderer>();
                tracer.transform.SetParent(transform, false);
                tracer.sharedMaterial = tracerMaterial;
                tracer.startWidth = .06f;
                tracer.endWidth = .02f;
                tracer.positionCount = 2;
                tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            tracer.SetPosition(0, MuzzlePosition);
            tracer.SetPosition(1, end);
            tracer.enabled = true;
            tracerUntil = Time.time + .07f;
        }

        void ShowBroken(bool broken)
        {
            shownBroken = broken;
            if (tinted == null) return;
            for (int i = 0; i < tinted.Length; i++)
                if (tinted[i] != null) tinted[i].sharedMaterial = broken && brokenMaterial != null ? brokenMaterial : workingMaterials[i];
        }

        // Local floating bar: health while working, repair progress while broken.
        void CreateBar()
        {
            if (barBackMaterial == null || barFillMaterial == null) return;
            barRoot = new GameObject("Turret bar").transform;
            var back = Bar(barRoot, barBackMaterial);
            back.localScale = new Vector3(1, 1, .02f);
            barFill = Bar(barRoot, barFillMaterial);
            barRoot.localScale = new Vector3(1.2f, .12f, 1);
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
