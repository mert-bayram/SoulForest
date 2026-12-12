using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using Walogamejam.Combat;

namespace Walogamejam.Enemies
{
    // Shared host-authoritative enemy core: health, hit flash, attack warning tint, loot, MatchResults damage,
    // separation and wave multipliers. MeleeEnemy and RangedEnemy only add their own movement/attack.
    [RequireComponent(typeof(NetworkObject), typeof(NetworkTransform))]
    public abstract class EnemyBase : NetworkBehaviour, IKnightDamageTarget
    {
        [Header("Normal (balance TBD)")]
        [SerializeField, Min(.1f)] protected float speed = 3.5f;
        [SerializeField, Min(1)] protected float health = 50;
        [SerializeField, Min(0)] protected float damage = 10;
        [SerializeField, Min(0)] protected float xpDrop = 10;
        [Tooltip("Body diameter (x) and height (y) at scale 1, used for separation, ground height and reach.")]
        [SerializeField] Vector2 bodySize = Vector2.one;

        [Header("Separation (host; enemies do not overlap, heavier bodies push lighter ones)")]
        [Tooltip("Extra gap kept between bodies, in metres.")]
        [SerializeField, Min(0)] float separationPadding = .15f;
        [Tooltip("Fraction of the overlap resolved per physics tick (lower = softer).")]
        [SerializeField, Range(.05f, 1)] float separationStrength = .5f;

        public WaveDirector Arena { protected get; set; }

        protected readonly NetworkVariable<bool> boss = new();
        readonly NetworkVariable<float> hp = new();
        readonly NetworkVariable<float> maxHp = new();
        // Server time the current attack lands / fires (0 = no attack winding up). Drives the warning tint everywhere.
        protected readonly NetworkVariable<double> strikeAt = new();

        MeshRenderer[] surfaces;
        MaterialPropertyBlock tint;
        float flashEnd;
        bool flashing, showingWarning;
        protected bool dead;
        bool configured, configuredBoss;
        float configuredHealth;
        protected float hitDamage, moveSpeed;

        public bool IsBoss => boss.Value;
        public bool PreparingStrike => IsSpawned && strikeAt.Value > 0;
        public float HealthFraction => maxHp.Value > 0 ? Mathf.Clamp01(hp.Value / maxHp.Value) : 0;
        public float HalfHeight => .5f * bodySize.y * transform.localScale.y;
        protected internal float Radius => .5f * bodySize.x * transform.localScale.x;
        float Weight => Mathf.Pow(bodySize.x * transform.localScale.x, 3); // boss 2.5 -> ~15.6
        protected double Now => NetworkManager.ServerTime.Time;
        protected virtual float WarningSeconds => .45f;
        protected virtual Color BaseColor => Color.clear; // clear = the material's own color
        protected virtual float BossHealth => health;
        protected virtual float BossDamage => damage;
        protected virtual float BossSpeed => speed;
        protected virtual float BossXpDrop => xpDrop;

        protected virtual void Awake()
        {
            surfaces = GetComponentsInChildren<MeshRenderer>(true);
            tint = new MaterialPropertyBlock();
        }

        // Host only, before Spawn. Multipliers are fixed for the whole wave (WaveDirector computes them at wave start).
        public virtual void Configure(bool isBoss, float healthMultiplier, float damageMultiplier, float bossHealthMultiplier, float speedMultiplier = 1)
        {
            configured = true;
            configuredBoss = isBoss;
            configuredHealth = (isBoss ? BossHealth * bossHealthMultiplier : health) * healthMultiplier;
            hitDamage = (isBoss ? BossDamage : damage) * damageMultiplier;
            moveSpeed = (isBoss ? BossSpeed : speed) * speedMultiplier;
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
        }

        protected virtual void Update()
        {
            if (flashing && Time.time >= flashEnd)
            {
                flashing = false;
                showingWarning = false;
                ApplyBaseTint();
            }
        }

        protected virtual void LateUpdate()
        {
            if (IsSpawned && !flashing) DrawWarning();
        }

        void DrawWarning()
        {
            bool warning = strikeAt.Value > 0;
            if (warning)
            {
                float progress = 1f - Mathf.Clamp01((float)(strikeAt.Value - Now) / WarningSeconds);
                var color = Color.Lerp(new Color(1f, .3f, .02f), new Color(1f, .9f, .25f), progress);
                SetTint(color, color * (.3f + progress));
            }
            else if (showingWarning) ApplyBaseTint();
            if (warning && !showingWarning) PlaySound(SoundKind.Warning);
            showingWarning = warning;
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || Arena == null || dead) return;
            Think(transform.position, Separation(transform.position));
        }

        // Host, every physics tick while alive: move and attack. push = separation to add to the move.
        protected abstract void Think(Vector3 here, Vector3 push);

        // Host: knock the body by `offset` (e.g. Rüzgâr Çemberi tornado) when the new spot is free ground.
        public void ServerShove(Vector3 offset)
        {
            if (!IsServer || !IsSpawned || dead || Arena == null) return;
            if (Arena.TryEnemyPosition(transform.position + offset, this, out var grounded)) transform.position = grounded;
        }

        // Moves to the grounded point (host). False when off the arena ground.
        protected bool MoveTo(Vector3 next, bool steer = true)
        {
            var start = transform.position;
            if (next == start) return false;
            if (!Arena.TryEnemyPosition(next, this, out var grounded))
            {
                if (!steer) return false;
                Vector3 side = Quaternion.Euler(0, 75, 0) * (next - start);
                if (!Arena.TryEnemyPosition(start + side, this, out grounded) &&
                    !Arena.TryEnemyPosition(start + Quaternion.Euler(0, -75, 0) * (next - start), this, out grounded))
                    return false;
            }
            transform.position = grounded;
            return true;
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

        // Nearest thing enemies may attack: standing players and working turrets (IEnemyTarget).
        protected IEnemyTarget NearestTarget(out float distance)
        {
            var knight = NearestStanding(out distance);
            IEnemyTarget best = knight;
            float bestSqr = knight != null ? distance * distance : float.PositiveInfinity;
            Vector3 here = transform.position;
            if (Arena != null)
                foreach (var turret in Arena.Turrets)
                {
                    if (!IsAlive(turret)) continue;
                    var pos = turret.transform.position;
                    pos.y = here.y;
                    float sqr = (pos - here).sqrMagnitude;
                    if (sqr >= bestSqr) continue;
                    best = turret;
                    bestSqr = sqr;
                }
            distance = best == null ? 0 : Mathf.Sqrt(bestSqr);
            return best;
        }

        // Unity-null safe check for an interface reference.
        protected static bool IsAlive(IEnemyTarget target) => target is UnityEngine.Object o && o != null && target.IsTargetable;

        protected KnightCombat NearestStanding(out float distance)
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
            // The death sound goes through the WaveDirector: this object's own RPCs may not arrive after its despawn.
            if (WaveDirector.Instance != null) WaveDirector.Instance.BroadcastSound(SoundFor(SoundKind.Death), transform.position + Vector3.up);
            OnKilled(attacker);
            if (Arena != null)
                Arena.DropEnemyLoot(transform.position, boss.Value ? BossXpDrop : xpDrop, boss.Value, attacker);
            NetworkObject.Despawn();
        }

        enum SoundKind { Hit, Death, Warning }

        // Sound slot by enemy type; the boss (any type in boss mode) has its own.
        Walogamejam.Audio.SoundId SoundFor(SoundKind kind)
        {
            int type = IsBoss ? 3 : this is EliteEnemy ? 2 : this is RangedEnemy ? 1 : 0;
            return (Walogamejam.Audio.SoundId)((int)Walogamejam.Audio.SoundId.MeleeHit + type * 3 + (int)kind);
        }

        void PlaySound(SoundKind kind) => Walogamejam.Audio.AudioManager.Play(SoundFor(kind), transform.position + Vector3.up);

        // Host, once, right before loot and despawn (e.g. elite weapon drop).
        protected virtual void OnKilled(ulong attacker) { }

        [Rpc(SendTo.ClientsAndHost)]
        void FlashRpc(Color color)
        {
            PlaySound(SoundKind.Hit);
            SetTint(color, color);
            flashEnd = Time.time + .16f;
            flashing = true;
        }

        void ApplyBaseTint()
        {
            var color = BaseColor;
            if (color.a <= 0)
            {
                foreach (var surface in surfaces) if (surface != null) surface.SetPropertyBlock(null);
                return;
            }
            SetTint(color, Color.black);
        }

        void SetTint(Color color, Color emission)
        {
            tint.SetColor("_BaseColor", color);
            tint.SetColor("_EmissionColor", emission);
            foreach (var surface in surfaces) if (surface != null) surface.SetPropertyBlock(tint);
        }
    }
}
