using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using SoulForest.Combat;

namespace SoulForest.Enemies
{
    // Shared host-authoritative enemy core: health, hit flash, attack warning tint, loot, MatchResults damage,
    // separation, wave multipliers (with the wave speed cap) and the per-type sound slots. Every enemy type
    // (MeleeEnemy, RangedEnemy, EliteEnemy = Wraith, FlyingEye) only adds its own movement/attack.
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
        [Tooltip("Move speed limit for a type made faster on purpose (e.g. a hound), in m/s. 0 = the wave cap from WaveDirector (95% of the player's run speed).")]
        [SerializeField, Min(0)] float ownSpeedCap;
        [Tooltip("Players walk through this body (rushing / charging types): its collider ignores the player CharacterControllers on every peer, so a charge does not drag the player along. Weapon and turret queries still hit it.")]
        [SerializeField] bool passThroughPlayers;
        [Tooltip("Seconds between movement sounds while the body moves (each peer, local).")]
        [SerializeField, Min(.1f)] float moveSoundInterval = 1.4f;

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

        Renderer[] surfaces;
        MaterialPropertyBlock tint;
        float flashEnd;
        bool flashing, showingWarning;
        protected bool dead;
        bool configured, configuredBoss;
        float configuredHealth;
        protected float hitDamage, moveSpeed;

        public bool IsBoss => boss.Value;
        public bool PreparingStrike => IsSpawned && strikeAt.Value > 0;
        internal float RemainingHealth => dead || !IsSpawned ? 0f : Mathf.Max(0, hp.Value);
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

        protected void UseModelRenderers(GameObject model)
        {
            surfaces = model.GetComponentsInChildren<Renderer>(true);
            ApplyBaseTint();
        }

        // Host only, before Spawn. Multipliers are fixed for the whole wave (WaveDirector computes them at wave start).
        // speedCap: the wave's move speed limit (WaveDirector: share of the player's run speed); ownSpeedCap replaces it.
        public virtual void Configure(bool isBoss, float healthMultiplier, float damageMultiplier, float bossHealthMultiplier, float speedMultiplier = 1, float speedCap = float.PositiveInfinity)
        {
            configured = true;
            configuredBoss = isBoss;
            configuredHealth = (isBoss ? BossHealth * bossHealthMultiplier : health) * healthMultiplier;
            hitDamage = (isBoss ? BossDamage : damage) * damageMultiplier;
            float cap = ownSpeedCap > 0 ? ownSpeedCap : speedCap;
            float baseSpeed = isBoss ? BossSpeed : speed;
            moveSpeed = Mathf.Min(baseSpeed * speedMultiplier, Mathf.Max(cap, 0)); // never above the cap, even when the base is
        }

        /// <summary>Host: chase / move speed this enemy got for its wave (after growth and the cap).</summary>
        public float MoveSpeed => moveSpeed;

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

        Vector3 lastSoundPos;
        float nextMoveSound, nextIgnoreScan;
        Collider[] bodyColliders;

        protected virtual void Update()
        {
            if (passThroughPlayers && IsSpawned && Time.time >= nextIgnoreScan) IgnorePlayers();
            // Movement sound, every peer: the body moved enough since the last one.
            if (IsSpawned && Time.time >= nextMoveSound)
            {
                nextMoveSound = Time.time + moveSoundInterval;
                if ((transform.position - lastSoundPos).sqrMagnitude > .25f) PlaySound(SoundKind.Move);
                lastSoundPos = transform.position;
            }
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
                var color = WarningTint(progress);
                if (color.a > 0f) SetTint(color, color * (.3f + progress));
            }
            else if (showingWarning) ApplyBaseTint();
            if (warning && !showingWarning) PlaySound(SoundKind.Warning);
            if (!warning && showingWarning && !dead) PlaySound(SoundKind.Attack); // the wind-up ended: the attack goes off
            showingWarning = warning;
        }

        // Players joining later are picked up by the next scan (once a second).
        void IgnorePlayers()
        {
            nextIgnoreScan = Time.time + 1;
            bodyColliders ??= GetComponentsInChildren<Collider>(true);
            foreach (var player in FindObjectsByType<CharacterController>())
                foreach (var body in bodyColliders)
                    if (body != null && player != null) Physics.IgnoreCollision(body, player, true);
        }

        // Only enemies with their own wind-up color override the normal material.
        protected virtual Color WarningTint(float progress) => Color.clear;

        /// <summary>Flies (Uçan Göz): its height is its own, ground and obstacle placement do not apply.</summary>
        protected virtual bool Flying => false;

        double rootedUntil, chilledUntil;
        internal void RootForStrike() { if (IsSpawned && IsServer) rootedUntil = Now + .2; }

        internal void Chill()
        {
            if (!IsSpawned || !IsServer) return;
            chilledUntil = Now + 2;
            ElementRpc(true);
        }

        internal void Ignite()
        {
            if (IsSpawned && IsServer) ElementRpc(false);
        }

        ParticleSystem ice, embers;
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        void ElementRpc(bool frost)
        {
            var fx = frost ? ice : embers;
            if (!fx)
            {
                var color = frost ? new Color(.12f,.58f,1) : new Color(1,.05f,.01f);
                fx = WitchMagic.Motes(transform,.115f,.45f,18,Mathf.Max(.2f,Radius),.38f,
                    color, frost ? Color.cyan : new Color(1,.25f,.05f));
                fx.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = fx.main;
                main.loop = false;
                main.duration = 1.65f;
                main.gravityModifier = frost ? .12f : -.16f;
                var burst = fx.emission;
                burst.SetBursts(new[] { new ParticleSystem.Burst(0, (short)8) });
                if (frost) ice = fx; else embers = fx;
            }
            fx.Stop(false,ParticleSystemStopBehavior.StopEmitting);
            fx.Play();
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || Arena == null || dead) return;
            var start = transform.position;
            Think(start, Separation(start));
            if (this && !dead && IsSpawned && (transform.position-start).sqrMagnitude < 4f)
            {
                // Includes flying and charging movement. Leave boss teleports and attack timers alone.
                if (Now < rootedUntil) transform.position = start;
                else if (Now < chilledUntil) transform.position = Vector3.Lerp(start, transform.position, .7f);
            }
        }

        // Host, every physics tick while alive: move and attack. push = separation to add to the move.
        protected abstract void Think(Vector3 here, Vector3 push);

        // Host: knock the body by `offset` (e.g. Rüzgâr Çemberi tornado) when the new spot is free ground.
        public void ServerShove(Vector3 offset)
        {
            if (!IsServer || !IsSpawned || dead || Arena == null || Now < rootedUntil) return;
            if (Flying) { offset.y = 0; transform.position = Arena.ClampToArena(transform.position + offset, Radius); return; }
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
                if (Mathf.Abs(offset.y) > HalfHeight + other.HalfHeight) continue; // one flies above the other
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

        protected enum SoundKind { Hit, Death, Warning, Move, Attack }

        // Sound slot by enemy type (SoundId comments); the boss (any type in boss mode) has its own.
        SoulForest.Audio.SoundId SoundFor(SoundKind kind)
        {
            if (this is FlyingEye && !IsBoss)
            {
                int i = kind switch { SoundKind.Move => 0, SoundKind.Warning => 1, SoundKind.Attack => 2, SoundKind.Hit => 3, _ => 4 };
                return SoulForest.Audio.SoundId.FlyingEyeMove + i;
            }
            int type = IsBoss ? 3 : this is EliteEnemy ? 2 : this is RangedEnemy ? 1 : 0;
            if (kind == SoundKind.Move || kind == SoundKind.Attack)
                return SoulForest.Audio.SoundId.MeleeMove + type * 2 + (kind == SoundKind.Attack ? 1 : 0);
            return (SoulForest.Audio.SoundId)((int)SoulForest.Audio.SoundId.MeleeHit + type * 3 + (int)kind);
        }

        protected void PlaySound(SoundKind kind) => SoulForest.Audio.AudioManager.Play(SoundFor(kind), transform.position + Vector3.up);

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
