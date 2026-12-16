using System.Collections.Generic;
using Unity.Netcode;
using SoulForest.Economy;
using UnityEngine;
using UnityEngine.InputSystem;
using SoulForest.Player;

namespace SoulForest.Combat
{
    // Enemy health components implement this on their collider or one of its parents.
    public interface IKnightDamageTarget
    {
        void ReceiveKnightHit(float damage, ulong attacker);
    }

    public partial class KnightCombat : NetworkBehaviour, IKnightDamageTarget, IEnemyTarget
    {
        [Header("Prototype tuning")]
        [SerializeField, Min(1)] float maxHealth = 100, maxMana = 100;
        [SerializeField, Min(0)] float manaPerSecond = 5, shieldCost = 20, slamCost = 15;
        [SerializeField, Min(1)] float swingDamage = 25, slamDamage = 100;
        [SerializeField, Min(0.1f)] float swingReach = 1.8f, slamRadius = 2.5f;
        [SerializeField] bool startShieldCooldownAfterEffect;

        readonly NetworkVariable<float> health = new(), mana = new();
        // Effective maxima after stat upgrades / permanent bonus (server-write, everyone reads).
        readonly NetworkVariable<float> maxHealthNow = new(), maxManaNow = new();
        // Host-only stat modifiers written by PlayerProgression (C-PROGRESSION).
        float healthRegen, armorReduction, strengthMultiplier = 1, abilityMultiplier = 1;
        readonly NetworkVariable<double> shieldEnd = new(), shieldReady = new(), slamReady = new(), lockEnd = new();
        Transform shieldRing;
        Mesh shieldMesh;
        PlayerMovement movement;

        void ShowShields()
        {
            if (!ShieldActive)
            {
                if (shieldRing != null) shieldRing.gameObject.SetActive(false);
                return;
            }
            if (shieldRing == null)
            {
                shieldRing = new GameObject("Knight shields").transform;
                shieldRing.SetParent(transform, false);
                shieldRing.localPosition = Vector3.up * 1.25f;
                shieldMesh = new Mesh { name = "Shield marker" };
                shieldMesh.vertices = new[] { new Vector3(-.12f,.13f,0), new Vector3(.12f,.13f,0),
                    new Vector3(.1f,-.04f,0), new Vector3(0,-.15f,0), new Vector3(-.1f,-.04f,0) };
                shieldMesh.triangles = new[] { 0,1,2, 0,2,3, 0,3,4, 2,1,0, 3,2,0, 4,3,0 };
                shieldMesh.RecalculateNormals();
                var source = transform.Find("Visual").GetComponentInChildren<MeshRenderer>();
                for (int i = 0; i < 3; i++)
                {
                    var marker = new GameObject("Shield").transform;
                    marker.SetParent(shieldRing, false);
                    marker.localRotation = Quaternion.Euler(0, i * 120, 0);
                    marker.localPosition = marker.localRotation * Vector3.forward * .78f;
                    marker.gameObject.AddComponent<MeshFilter>().sharedMesh = shieldMesh;
                    marker.gameObject.AddComponent<MeshRenderer>().sharedMaterial = source.sharedMaterial;
                }
            }
            shieldRing.gameObject.SetActive(true);
            shieldRing.localRotation = Quaternion.Euler(0, (float)(Now % 6) * 60, 0);
        }

        public override void OnDestroy()
        {
            if (shieldMesh != null) Destroy(shieldMesh);
            DestroySpinResources();
            base.OnDestroy();
        }
        InputAction attack, shield, slam;
        BroadswordMotion sword;
        double attackStarted = double.NegativeInfinity;
        float attackPlayback = 1f;
        double impactAt;
        SwordStrike nextCut, visualStrike;
        bool pendingImpact, pendingSlam, pendingScythe;
        double swingReady, nextManaTick;
        double hitMarkerEnd;
        public bool HitConfirmed => IsSpawned && Now < hitMarkerEnd;
        PlayerWallet wallet;
        float AugScale(AugStat stat) => Mathf.Max(.1f, 1f + .01f * (wallet != null ? wallet.Bonus(stat) : 0));
        // Speed-like bonus: +x% = x faster, -x% = 1/(1+x) (so -100% doubles the interval instead of stopping).
        float Rate(AugStat stat)
        {
            int b = wallet != null ? wallet.Bonus(stat) : 0;
            return b >= 0 ? 1f + .01f * b : 1f / (1f - .01f * b);
        }
        // Q/E cooldowns: ability haste, then "bütün bekleme süreleri" (Sabırsız Ruh).
        float Cooldown(float seconds, AugStat stat) => seconds * AugmentCatalog.CooldownFactor(wallet.Bonus(AugStat.Haste) + wallet.Bonus(stat) + (UsesKatana ? 20 : 0))
                                                       * wallet.Factor(AugStat.Cooldown);
        float AttackInterval => Mathf.Max(.18f, (Weapon == WeaponKind.DeathScythe ? .5625f : .45f) / Rate(AugStat.Tempo));

        [Header("Augment effects (Yan Etki, CONTENT_CATALOG)")]
        [Tooltip("Health lost per second per ManaBurn point while mana is full (never below 1 health).")]
        [SerializeField, Min(0)] float manaBurnScale = 1f;
        [Tooltip("Mezar Soyucu: weapon drop chance per kill = this x RareDrop bonus (0.06 x 50% = 3%).")]
        [SerializeField, Range(0, 1)] float rareDropBaseChance = .06f;

        // Host: every damaging hit of every weapon (swing, spin, katana, arrow, bolt, star, wave) goes through here.
        bool DealHit(IKnightDamageTarget target, float damage, float distance)
        {
            var targetBody = target as Component;
            Vector3 at = targetBody != null ? targetBody.transform.position + Vector3.up * 1.6f : transform.position;
            if (Random.value < .01f * wallet.Bonus(AugStat.Miss))
            {
                ShowTextRpc("ISKA", at, false);
                return false;
            }
            int bonus = wallet.Bonus(AugStat.Damage) + wallet.Bonus(distance < 1.5f ? AugStat.Close : AugStat.Distant);
            if (HealthFraction < .4f) bonus += wallet.Bonus(AugStat.Desperate);
            if (target is SoulForest.Enemies.EnemyBase enemy && enemy.IsBoss) bonus += wallet.Bonus(AugStat.Boss);
            float dealt = damage * Mathf.Max(.1f, 1f + bonus * .01f) + Mathf.Max(0, wallet.Bonus(AugStat.OnHit));
            float removed = target is SoulForest.Enemies.EnemyBase victim ? Mathf.Min(dealt, victim.RemainingHealth) : 0;
            target.ReceiveKnightHit(dealt, OwnerClientId);
            if (removed > 0 && !IsDown)
                health.Value = Mathf.Min(MaxHealth, health.Value + wallet.Bonus(AugStat.Siphon) + removed * .01f * Mathf.Max(0, wallet.Bonus(AugStat.Lifesteal)));
            return true;
        }

        // Host: Q/E availability.
        bool AbilitiesBlocked => wallet != null && wallet.Bonus(AugStat.NoAbilities) > 0;

        float manaFlashUntil;
        const float ManaFlashDuration = .5f;
        internal float ManaFlash => Mathf.SmoothStep(0f, 1f, (manaFlashUntil - Time.unscaledTime) / ManaFlashDuration);

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        void ManaDeniedRpc() => manaFlashUntil = Time.unscaledTime + ManaFlashDuration;

        // Called on the host only after the action passes cooldown and state checks.
        bool HasManaForAction(float cost, bool allowBloodMagic)
        {
            if (mana.Value >= cost) return true;
            if (allowBloodMagic && wallet.Bonus(AugStat.BloodMagic) > 0 && health.Value > 1f) return true;
            ManaDeniedRpc();
            return false;
        }

        bool CanPay(float cost)
        {
            if (AbilitiesBlocked) return false;
            return HasManaForAction(cost, allowBloodMagic: true);
        }

        // Host: pays from mana; with Kan Büyüsü the missing part comes from health (stops at 1, never downs).
        void Pay(float cost)
        {
            float fromMana = Mathf.Min(mana.Value, cost);
            mana.Value -= fromMana;
            float rest = cost - fromMana;
            if (rest > 0 && wallet.Bonus(AugStat.BloodMagic) > 0)
                health.Value = Mathf.Max(1f, health.Value - rest);
        }

        double Now => NetworkManager.ServerTime.Time;
        public bool ShieldActive => Character == SoulForest.Network.CharacterClass.Knight && IsSpawned && Now < shieldEnd.Value;
        public bool SlamLocked => IsSpawned && Now < lockEnd.Value;
        internal float BodyStrike
        {
            get
            {
                if (!IsSpawned) return 0;
                double start = IsArcher ? bowShot : IsMage ? (Weapon == WeaponKind.MagicBook ? bookStrike : castStarted) : attackStarted;
                float duration = Weapon == WeaponKind.DeathScythe ? 2 * BroadswordMotion.ScytheImpact / attackPlayback
                    : IsArcher ? .28f : IsMage && refilling ? 1f : .38f;
                float t = (float)(Now - start)/duration;
                return t > 0 && t < 1 ? Mathf.Sin(t*Mathf.PI) : 0;
            }
        }

        public Transform HeldWeapon => !HasWeapon ? null : IsMage ? MageGrip : IsArcher ? bowGrip : sword != null ? sword.transform : null;
        public bool IsDown => IsSpawned && health.Value <= 0;
        public float MaxHealth => maxHealthNow.Value > 0 ? maxHealthNow.Value : maxHealth;
        public float MaxMana => maxManaNow.Value > 0 ? maxManaNow.Value : maxMana;
        public float Health => health.Value;
        public float HealthFraction => Mathf.Clamp01(health.Value / MaxHealth);
        public float ManaFraction => Mathf.Clamp01(mana.Value / MaxMana);
        public float BaseMaxHealth => maxHealth;
        public float BaseMaxMana => maxMana;
        // Apply one class multiplier when a hit or projectile is created.
        float NormalPower => IsMage ? abilityMultiplier : strengthMultiplier;
        float SkillPower => IsArcher || IsMage ? abilityMultiplier : strengthMultiplier;
        public float SwingDamage => swingDamage * NormalPower;
        public float SlamDamage => slamDamage * SkillPower;
        public float ShieldWait => (float)System.Math.Max(0, shieldReady.Value - Now);
        public float SlamWait => (float)System.Math.Max(0, slamReady.Value - Now);

        public override void OnNetworkSpawn()
        {
            nextCut = SwordStrike.LeftCut;
            sword = GetComponentInChildren<BroadswordMotion>(true);
            movement = GetComponent<PlayerMovement>();
            wallet = GetComponent<PlayerWallet>();
            if (IsServer)
            {
                maxHealthNow.Value = maxHealth;
                maxManaNow.Value = maxMana;
                health.Value = maxHealth;
                mana.Value = maxMana;
                nextManaTick = Now + 0.25;
            }
            InitializeLoadout();
            InitializeSpin();
            if (!IsOwner) return;
            var map = InputSystem.actions.FindActionMap("Player", true);
            attack = map.FindAction("Attack", true);
            shield = map.FindAction("CharacterAbility", true);
            slam = map.FindAction("WeaponAbility", true);
        }

        void Update()
        {
            if (!IsSpawned) return;
            while (soulExpiries.Count > 0 && soulExpiries.Peek() <= Now) soulExpiries.Dequeue();
            ShowShields();
            UpdateMeleeScale();
            if (IsMage) { UpdateWandPose(); UpdateGrimoireBook(); }
            UpdateArcher();
            if (Character == SoulForest.Network.CharacterClass.Knight && sword != null && !Spinning)
            {
                if (Weapon == WeaponKind.DeathScythe) sword.SampleScythe(visualStrike, (float)(Now - attackStarted) * attackPlayback);
                else if (KatanaCharging) sword.SampleCharge((float)(Now - chargeStarted.Value), KatanaCharge);
                else sword.Sample(visualStrike, (float)(Now - attackStarted));
            }
            if (IsServer && pendingImpact && Now >= impactAt)
            {
                pendingImpact = false;
                if (health.Value > 0) ApplyHit(pendingSlam);
            }
            if (IsServer) { TickStars(); TickSpells(); TickWeaponPowers(); }
            UpdateScytheGlow();
            if (IsServer) TickKatana();
            if (IsServer) TickSpinServer();
            if (IsServer) TickAutoAbilities();
            UpdateFireballViews();
            if (IsServer && Now >= nextManaTick)
            {
                float dt = (float)(Now - nextManaTick + 0.25);
                bool wasFull = mana.Value >= MaxMana - .01f;
                mana.Value = Mathf.Min(MaxMana, mana.Value + manaPerSecond * wallet.Factor(AugStat.ManaRegen, 0f) * dt);
                // Yakıcı Çiy: full mana burns a little health (not while down, never below 1).
                int burn = wallet.Bonus(AugStat.ManaBurn);
                if (burn > 0 && wasFull && health.Value > 1 && !PlayerProgression.SpendingOpen)
                    health.Value = Mathf.Max(1f, health.Value - burn * manaBurnScale * dt);
                // Regen stops while down (GAME_DESIGN, Down/revive).
                if (healthRegen > 0 && health.Value > 0 && health.Value < MaxHealth)
                    health.Value = Mathf.Min(MaxHealth, health.Value + healthRegen * dt);
                nextManaTick = Now + 0.25;
            }
            if (!IsOwner || Cursor.lockState != CursorLockMode.Locked)
            {
                if (IsOwner) { LookedAtPickup = null; CancelLocalKatanaCharge(); }
                return;
            }
            UpdateWeaponInput();
            if (SoulForest.Turrets.TurretPlacer.LocalBusy) { CancelLocalKatanaCharge(); return; } // left click confirms turret placement
            if (shield.WasPressedThisFrame()) UseShieldRpc();
            if (!HasWeapon) { CancelLocalKatanaCharge(); return; } // no normal attack and no weapon E without a weapon
            if (IsArcher)
            {
                if (slam.WasPressedThisFrame()) AttackRpc(true);
                UpdateBowInput();
                return;
            }
            if (IsMage)
            {
                if (slam.WasPressedThisFrame()) AttackRpc(true);
                else if (attack.WasPressedThisFrame()) AttackRpc(false);
                return;
            }
            // Katana charges on hold. Other weapons activate E immediately.
            if (UsesKatana)
            {
                UpdateKatanaInput();
                if (!localCharging && attack.WasPressedThisFrame()) AttackRpc(false);
                return;
            }
            CancelLocalKatanaCharge();
            if (Spinning) return;
            if (slam.WasPressedThisFrame()) AttackRpc(true);
            else if (attack.WasPressedThisFrame()) AttackRpc(false);
        }

        void LateUpdate() => LateUpdateSpin();

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void UseShieldRpc()
        {
            if (AbilitiesBlocked) return;
            if (IsMage) { EmpowerMage(); return; }
            if (IsArcher) { ArcherHaste(); return; }
            if (health.Value <= 0 || ShieldActive || Now < shieldReady.Value) return;
            shieldEnd.Value = Now + 8f * SkillPower;
            shieldReady.Value = (startShieldCooldownAfterEffect ? shieldEnd.Value : Now) + Cooldown(12, AugStat.QHaste);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void AttackRpc(bool heavy)
        {
            if (!HasWeapon) return;
            if (heavy && AbilitiesBlocked) return;
            if (IsArcher) { if (heavy) UseBowPower(); return; }
            if (health.Value <= 0 || SlamLocked || KatanaCharging || Spinning || Now < swingReady) return;
            if (IsMage) { CastWand(heavy); return; }
            if (heavy)
            {
                if (UsesKatana) return; // Katana E goes through ChargeKatanaRpc / ReleaseKatanaRpc
                if (Weapon == WeaponKind.DeathScythe) BeginPower(5, 12, 0);
                else ServerStartSpin();
                return;
            }
            float interval = AttackInterval;
            swingReady = Now + interval;
            pendingScythe = ScytheActive;
            pendingSlam = heavy;
            pendingImpact = true;
            bool scythe = Weapon == WeaponKind.DeathScythe;
            float playback = scythe ? Mathf.Max(1f, BroadswordMotion.ScytheEnd / interval) : 1f;
            float impact = scythe ? BroadswordMotion.ScytheImpact : heavy ? BroadswordMotion.SlamImpact : BroadswordMotion.SwingImpact;
            impactAt = Now + impact / playback;
            if (scythe && nextCut == SwordStrike.Thrust) nextCut = SwordStrike.LeftCut;
            PlayAttackRpc(heavy ? SwordStrike.Slam : nextCut, Now, playback);
            if (!heavy)
                nextCut = nextCut switch
                {
                    SwordStrike.LeftCut => SwordStrike.RightCut,
                    SwordStrike.RightCut => Weapon == WeaponKind.DeathScythe ? SwordStrike.LeftCut : SwordStrike.Thrust,
                    _ => SwordStrike.LeftCut
                };
        }

        [Rpc(SendTo.ClientsAndHost)]
        void PlayAttackRpc(SwordStrike strike, double started, float playback)
        {
            SoulForest.Audio.AudioManager.Play(UsesKatana ? SoulForest.Audio.SoundId.KatanaAttack : SoulForest.Audio.SoundId.GreatswordAttack,
                transform.position + Vector3.up * 1.2f);
            visualStrike = strike;
            attackStarted = started;
            attackPlayback = playback;
        }

        void ApplyHit(bool heavy)
        {
            Vector3 origin = transform.position + Vector3.up * 0.95f;
            Vector3 forward = aimCamera.transform.forward;
            Vector3 center = heavy ? origin + transform.forward * 1.5f : origin;
            float reach = (UsesKatana ? swingReach : Mathf.Max(swingReach, 2.5f)) * MeleeScale;
            var hits = Physics.OverlapSphere(center, heavy ? slamRadius * MeleeScale : reach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var struck = new HashSet<Component>();
            bool katanaHeavy = heavy && UsesKatana;
            float baseDmg = heavy
                ? (katanaHeavy ? SlamDamage * KatanaStrikeScale : SlamDamage) * WeaponAbilityFactor
                : SwingDamage * WeaponAttackFactor; // shop upgrades (Sv.1→5) of the held weapon
            float damage = baseDmg * (ShieldActive ? .8f : 1f);
            bool connected = false, harvested = false;
            foreach (var hit in hits)
            {
                var enemy = hit.GetComponentInParent<IKnightDamageTarget>();
                var ally = hit.GetComponentInParent<KnightCombat>();
                Component receiver = enemy as Component;
                if (receiver == null || receiver == this || struck.Contains(receiver)) continue;
                var point = hit.ClosestPoint(origin);
                var offset = point - origin;
                if (!heavy && Vector3.Dot(forward, offset.normalized) < .45f && offset.sqrMagnitude > .01f) continue;
                if (Obstructed(origin, point, receiver)) continue;
                struck.Add(receiver);
                if (ally != null && !CanHitAlly(ally)) continue;
                if (!DealHit(enemy, damage, offset.magnitude)) continue;
                if (receiver is SoulForest.Enemies.EnemyBase victim)
                {
                    if (Weapon == WeaponKind.Greatsword && victim) victim.RootForStrike();
                    if (!heavy && Weapon == WeaponKind.DeathScythe && !harvested)
                    {
                        health.Value = Mathf.Min(MaxHealth, health.Value + 2);
                        harvested = true;
                    }
                }
                connected = true;
            }
            if (connected) ConfirmHitRpc();
            if (!heavy && pendingScythe && Weapon == WeaponKind.DeathScythe) ThrowScythe(forward, !harvested);
            pendingScythe = false;
            if (katanaHeavy) LaunchSlashWave(struck);
        }

        bool CanHitAlly(KnightCombat ally) => ally != null && ally != this && ally.health.Value > 0 &&
            !ally.movement.IsDashing && SoulForest.Network.GameSession.Instance != null &&
            SoulForest.Network.GameSession.Instance.FriendlyFire;

        bool Obstructed(Vector3 origin, Vector3 point, Component receiver)
        {
            var delta = point - origin;
            foreach (var hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude,
                         Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(receiver.transform)) continue;
                if (hit.collider.GetComponentInParent<IKnightDamageTarget>() == null &&
                    hit.collider.GetComponentInParent<KnightCombat>() == null) return true;
            }
            return false;
        }

        [Rpc(SendTo.Owner)]
        void ConfirmHitRpc() => hitMarkerEnd = Now + .15;

        // Players had no IKnightDamageTarget, so swings never reached them: friendly fire goes through here.
        public void ReceiveKnightHit(float damage, ulong attacker)
        {
            if (attacker == OwnerClientId || IsDown) return;
            var session = SoulForest.Network.GameSession.Instance;
            if (session == null || !session.FriendlyFire) return;
            float before = health.Value;
            TakeDamage(damage);
            MatchResults.AddFriendlyDamage(attacker, before - health.Value);
        }

        internal void Capture(Network.RunPlayer state)
        {
            state.character = Character;
            state.weapon = Weapon;
            state.owned = ownedWeapons.Value;
            state.levels = weaponLevels.Value;
            state.hp = health.Value;
            state.mana = mana.Value;
            state.q = ShieldWait;
            state.e = SlamWait;
        }

        internal void Restore(Network.RunPlayer state)
        {
            character.Value = state.character;
            ownedWeapons.Value = state.owned;
            weaponLevels.Value = state.levels;
            weapon.Value = state.weapon;
            GetComponent<PlayerProgression>().Restore(state);
            health.Value = Mathf.Clamp(state.hp, 0, MaxHealth);
            mana.Value = Mathf.Clamp(state.mana, 0, MaxMana);
            shieldReady.Value = Now + state.q;
            slamReady.Value = Now + state.e;
            ServerTeleport(state.position);
        }

        internal void ServerRefillHealth()
        {
            if (IsServer && IsSpawned) health.Value = MaxHealth;
        }

        // Host only: stand back up with the given fraction of max health.
        public void Revive(float fraction)
        {
            if (!IsSpawned || !IsServer || !IsDown) return;
            health.Value = MaxHealth * Mathf.Clamp01(fraction);
        }

        // Host only (PlayerProgression): effective stats. A higher maximum also adds the difference to the current value
        // (not while down); a lower one clamps. armor is a 0..1 damage reduction; multipliers scale swing (strength) and E (ability power).
        public void ServerSetStats(float maxHealthValue, float maxManaValue, float regenPerSecond, float armor, float strength, float abilityPower)
        {
            if (!IsSpawned || !IsServer) return;
            float healthGain = maxHealthValue - MaxHealth, manaGain = maxManaValue - MaxMana;
            maxHealthNow.Value = Mathf.Max(1, maxHealthValue);
            maxManaNow.Value = Mathf.Max(1, maxManaValue);
            if (health.Value > 0) health.Value = Mathf.Clamp(health.Value + Mathf.Max(0, healthGain), 1, MaxHealth);
            mana.Value = Mathf.Clamp(mana.Value + Mathf.Max(0, manaGain), 0, MaxMana);
            healthRegen = Mathf.Max(0, regenPerSecond);
            armorReduction = Mathf.Min(armor, .99f); // penalties can make armor negative
            strengthMultiplier = Mathf.Max(0, strength);
            abilityMultiplier = Mathf.Max(0, abilityPower);
        }

        // IEnemyTarget (host): enemies target standing players.
        public bool IsTargetable => IsSpawned && !IsDown;
        public float AimHeight => 1.1f;
        public bool Dodging => movement != null && movement.IsDashing;
        public void TakeEnemyDamage(float amount) => TakeDamage(amount);

        readonly Queue<double> soulExpiries = new();
        internal int SoulStacks => soulExpiries.Count;

        internal void TakeSoulHit(float amount)
        {
            if (!IsServer) return;
            float before = Health;
            TakeEnemyDamage(amount);
            if (Health < before) DarkenVisionRpc(Now + 5);
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        void DarkenVisionRpc(double expiry)
        {
            if (expiry > Now) soulExpiries.Enqueue(expiry);
        }

        public void TakeDamage(float amount) => TakeDamage(amount, false);

        // nonLethal (Gök Öfkesi self strike): same dodge/evasion/armor, but never below 1 health.
        public void TakeDamage(float amount, bool nonLethal)
        {
            if (!IsSpawned || !IsServer || amount <= 0 || movement.IsDashing || IsDown) return;
            // Sis Pelerini: the whole hit is ignored.
            if (Random.value < .01f * wallet.Bonus(AugStat.Evasion))
            {
                ShowTextRpc("KAÇINDI", transform.position + Vector3.up * 2.1f, true);
                return;
            }
            float left = health.Value - amount * (1 - armorReduction) * (ShieldActive ? 0.2f : 1f);
            health.Value = nonLethal ? Mathf.Max(Mathf.Min(1f, health.Value), left) : Mathf.Max(0, left);
        }
    }
}
