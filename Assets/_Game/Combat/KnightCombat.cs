using System.Collections.Generic;
using Unity.Netcode;
using Walogamejam.Economy;
using UnityEngine;
using UnityEngine.InputSystem;
using Walogamejam.Player;

namespace Walogamejam.Combat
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
        double impactAt;
        SwordStrike nextCut, visualStrike;
        bool pendingImpact, pendingSlam;
        double swingReady, nextManaTick;
        double hitMarkerEnd;
        public bool HitConfirmed => IsSpawned && Now < hitMarkerEnd;
        PlayerWallet wallet;
        float AugScale(AugStat stat) => Mathf.Max(.1f, 1f + .01f * (wallet != null ? wallet.Bonus(stat) : 0));
        float Cooldown(float seconds, AugStat stat) => seconds / Mathf.Max(.1f, 1f + .01f * (wallet.Bonus(AugStat.Haste) + wallet.Bonus(stat)));
        float AttackInterval => Mathf.Max(.18f, .45f / AugScale(AugStat.Tempo));

        void DealHit(IKnightDamageTarget target, float damage, float distance)
        {
            int bonus = wallet.Bonus(AugStat.Damage) + wallet.Bonus(distance < 1.5f ? AugStat.Close : AugStat.Distant);
            if (HealthFraction < .4f) bonus += wallet.Bonus(AugStat.Desperate);
            if (target is Walogamejam.Enemies.EnemyBase enemy && enemy.IsBoss) bonus += wallet.Bonus(AugStat.Boss);
            target.ReceiveKnightHit(damage * Mathf.Max(.1f, 1f + bonus * .01f), OwnerClientId);
            if (target is Walogamejam.Enemies.EnemyBase && !IsDown)
                health.Value = Mathf.Min(MaxHealth, health.Value + wallet.Bonus(AugStat.Siphon));
        }

        double Now => NetworkManager.ServerTime.Time;
        public bool ShieldActive => Character == Walogamejam.Network.CharacterClass.Knight && IsSpawned && Now < shieldEnd.Value;
        public bool SlamLocked => IsSpawned && Now < lockEnd.Value;
        public Transform HeldWeapon => !HasWeapon ? null : IsMage ? MageGrip : IsArcher ? bowGrip : sword != null ? sword.transform : null;
        public bool IsDown => IsSpawned && health.Value <= 0;
        public float MaxHealth => maxHealthNow.Value > 0 ? maxHealthNow.Value : maxHealth;
        public float MaxMana => maxManaNow.Value > 0 ? maxManaNow.Value : maxMana;
        public float Health => health.Value;
        public float HealthFraction => Mathf.Clamp01(health.Value / MaxHealth);
        public float ManaFraction => Mathf.Clamp01(mana.Value / MaxMana);
        public float BaseMaxHealth => maxHealth;
        public float BaseMaxMana => maxMana;
        public float SwingDamage => swingDamage * strengthMultiplier;
        public float SlamDamage => slamDamage * abilityMultiplier;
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
            ShowShields();
            if (IsMage) { UpdateWandPose(); UpdateGrimoireBook(); }
            UpdateArcher();
            if (Character == Walogamejam.Network.CharacterClass.Knight && sword != null && !Spinning)
            {
                if (KatanaCharging) sword.SampleCharge((float)(Now - chargeStarted.Value), KatanaCharge);
                else sword.Sample(visualStrike, (float)(Now - attackStarted));
            }
            if (IsServer && pendingImpact && Now >= impactAt)
            {
                pendingImpact = false;
                if (health.Value > 0) ApplyHit(pendingSlam);
            }
            if (IsServer) TickStars();
            if (IsServer) TickKatana();
            if (IsServer) TickSpinServer();
            if (IsServer && Now >= nextManaTick)
            {
                float dt = (float)(Now - nextManaTick + 0.25);
                mana.Value = Mathf.Min(MaxMana, mana.Value + manaPerSecond * dt);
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
            if (Walogamejam.Turrets.TurretPlacer.LocalBusy) { CancelLocalKatanaCharge(); return; } // left click confirms turret placement
            if (shield.WasPressedThisFrame()) UseShieldRpc();
            if (!HasWeapon) { CancelLocalKatanaCharge(); return; } // no normal attack and no weapon E without a weapon
            if (IsArcher)
            {
                if (slam.WasPressedThisFrame()) AttackRpc(true);
                else if (attack.WasPressedThisFrame()) ShootArrowRpc(aimCamera.transform.forward);
                return;
            }
            if (IsMage)
            {
                if (slam.WasPressedThisFrame()) AttackRpc(true);
                else if (attack.WasPressedThisFrame()) AttackRpc(false);
                return;
            }
            // Knight: Katana uses hold-to-charge E (+ slash wave); starter Doublesword uses third-person whirlwind E spin.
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
            if (IsMage) { EmpowerMage(); return; }
            if (IsArcher) { ArcherHaste(); return; }
            if (health.Value <= 0 || ShieldActive || Now < shieldReady.Value || mana.Value < shieldCost) return;
            mana.Value -= shieldCost;
            shieldEnd.Value = Now + 8;
            shieldReady.Value = (startShieldCooldownAfterEffect ? shieldEnd.Value : Now) + Cooldown(12, AugStat.QHaste);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void AttackRpc(bool heavy)
        {
            if (!HasWeapon) return;
            if (IsArcher) { if (heavy) QuickShot(); return; }
            if (health.Value <= 0 || SlamLocked || KatanaCharging || Spinning || Now < swingReady) return;
            if (IsMage) { CastWand(heavy); return; }
            if (heavy)
            {
                if (UsesKatana) return; // Katana E goes through ChargeKatanaRpc / ReleaseKatanaRpc
                ServerStartSpin();      // Doublesword E is the third-person whirlwind spin attack
                return;
            }
            swingReady = Now + AttackInterval;
            pendingSlam = heavy;
            pendingImpact = true;
            impactAt = Now + (heavy ? BroadswordMotion.SlamImpact : BroadswordMotion.SwingImpact);
            PlayAttackRpc(heavy ? SwordStrike.Slam : nextCut, Now);
            if (!heavy)
                nextCut = nextCut switch
                {
                    SwordStrike.LeftCut => SwordStrike.RightCut,
                    SwordStrike.RightCut => SwordStrike.Thrust,
                    _ => SwordStrike.LeftCut
                };
        }

        [Rpc(SendTo.ClientsAndHost)]
        void PlayAttackRpc(SwordStrike strike, double started)
        {
            Walogamejam.Audio.AudioManager.Play(UsesKatana ? Walogamejam.Audio.SoundId.KatanaAttack : Walogamejam.Audio.SoundId.DoubleswordAttack,
                transform.position + Vector3.up * 1.2f);
            visualStrike = strike;
            attackStarted = started;
        }

        void ApplyHit(bool heavy)
        {
            Vector3 origin = transform.position + Vector3.up * 0.95f;
            Vector3 forward = aimCamera.transform.forward;
            Vector3 center = heavy ? origin + transform.forward * 1.5f : origin;
            float reach = (UsesKatana ? swingReach : Mathf.Max(swingReach, 2.5f)) * AugScale(AugStat.Range);
            var hits = Physics.OverlapSphere(center, heavy ? slamRadius : reach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var struck = new HashSet<Component>();
            bool katanaHeavy = heavy && UsesKatana;
            float baseDmg = heavy
                ? (katanaHeavy ? SlamDamage * KatanaStrikeScale * KatanaDamageMultiplier : SlamDamage)
                : SwingDamage * KatanaDamageMultiplier;
            float damage = baseDmg * (ShieldActive ? .8f : 1f);
            bool connected = false;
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
                DealHit(enemy, damage, offset.magnitude);
                connected = true;
            }
            if (connected) ConfirmHitRpc();
            if (katanaHeavy) LaunchSlashWave(struck);
        }

        bool CanHitAlly(KnightCombat ally) => ally != null && ally != this && ally.health.Value > 0 &&
            !ally.movement.IsDashing && Walogamejam.Network.GameSession.Instance != null &&
            Walogamejam.Network.GameSession.Instance.FriendlyFire;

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
            var session = Walogamejam.Network.GameSession.Instance;
            if (session == null || !session.FriendlyFire) return;
            float before = health.Value;
            TakeDamage(damage);
            MatchResults.AddFriendlyDamage(attacker, before - health.Value);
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
            armorReduction = Mathf.Clamp(armor, 0, .9f);
            strengthMultiplier = Mathf.Max(0, strength);
            abilityMultiplier = Mathf.Max(0, abilityPower);
        }

        // IEnemyTarget (host): enemies target standing players.
        public bool IsTargetable => IsSpawned && !IsDown;
        public float AimHeight => 1.1f;
        public bool Dodging => movement != null && movement.IsDashing;
        public void TakeEnemyDamage(float amount) => TakeDamage(amount);

        public void TakeDamage(float amount)
        {
            if (!IsSpawned || !IsServer || amount <= 0 || movement.IsDashing) return;
            health.Value = Mathf.Max(0, health.Value - amount * Mathf.Max(.1f, 1 - .01f * wallet.Bonus(AugStat.Ward)) * (1 - armorReduction) * (ShieldActive ? 0.2f : 1f));
        }
    }
}
