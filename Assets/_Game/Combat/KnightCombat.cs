using System.Collections.Generic;
using Unity.Netcode;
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

    public class KnightCombat : NetworkBehaviour, IKnightDamageTarget
    {
        [Header("Prototype tuning")]
        [SerializeField, Min(1)] float maxHealth = 100, maxMana = 100;
        [SerializeField, Min(0)] float manaPerSecond = 5, shieldCost = 20, slamCost = 15;
        [SerializeField, Min(1)] float swingDamage = 25, slamDamage = 100;
        [SerializeField, Min(0.1f)] float swingReach = 1.8f, slamRadius = 2.5f;
        [SerializeField] bool startShieldCooldownAfterEffect;

        readonly NetworkVariable<float> health = new(), mana = new();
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
            base.OnDestroy();
        }
        InputAction attack, shield, slam;
        BroadswordMotion sword;
        double attackStarted = double.NegativeInfinity;
        double impactAt;
        bool visualSlam, pendingImpact, pendingSlam;
        double swingReady, nextManaTick;
        double Now => NetworkManager.ServerTime.Time;
        public bool ShieldActive => IsSpawned && Now < shieldEnd.Value;
        public bool SlamLocked => IsSpawned && Now < lockEnd.Value;
        public bool IsDown => IsSpawned && health.Value <= 0;
        public float HealthFraction => Mathf.Clamp01(health.Value / maxHealth);
        public float ManaFraction => Mathf.Clamp01(mana.Value / maxMana);
        public float ShieldWait => (float)System.Math.Max(0, shieldReady.Value - Now);
        public float SlamWait => (float)System.Math.Max(0, slamReady.Value - Now);

        public override void OnNetworkSpawn()
        {
            sword = GetComponentInChildren<BroadswordMotion>();
            movement = GetComponent<PlayerMovement>();
            if (IsServer)
            {
                health.Value = maxHealth;
                mana.Value = maxMana;
                nextManaTick = Now + 0.25;
            }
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
            if (sword != null) sword.Sample(visualSlam, (float)(Now - attackStarted));
            if (IsServer && pendingImpact && Now >= impactAt)
            {
                pendingImpact = false;
                if (health.Value > 0) ApplyHit(pendingSlam);
            }
            if (IsServer && Now >= nextManaTick)
            {
                mana.Value = Mathf.Min(maxMana, mana.Value + manaPerSecond * (float)(Now - nextManaTick + 0.25));
                nextManaTick = Now + 0.25;
            }
            if (!IsOwner || Cursor.lockState != CursorLockMode.Locked) return;
            if (shield.WasPressedThisFrame()) UseShieldRpc();
            if (slam.WasPressedThisFrame()) AttackRpc(true);
            else if (attack.WasPressedThisFrame()) AttackRpc(false);
        }

        [Rpc(SendTo.Server, RequireOwnership = true)]
        void UseShieldRpc()
        {
            if (health.Value <= 0 || ShieldActive || Now < shieldReady.Value || mana.Value < shieldCost) return;
            mana.Value -= shieldCost;
            shieldEnd.Value = Now + 8;
            shieldReady.Value = (startShieldCooldownAfterEffect ? shieldEnd.Value : Now) + 12;
        }

        [Rpc(SendTo.Server, RequireOwnership = true)]
        void AttackRpc(bool heavy)
        {
            if (health.Value <= 0 || SlamLocked || Now < swingReady) return;
            if (heavy)
            {
                if (Now < slamReady.Value || mana.Value < slamCost || movement.IsDashing) return;
                mana.Value -= slamCost;
                slamReady.Value = Now + 5;
                lockEnd.Value = Now + BroadswordMotion.SlamImpact + 1;
            }
            swingReady = Now + 0.45;
            pendingSlam = heavy;
            pendingImpact = true;
            impactAt = Now + (heavy ? BroadswordMotion.SlamImpact : BroadswordMotion.SwingImpact);
            PlayAttackRpc(heavy, Now);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void PlayAttackRpc(bool heavy, double started)
        {
            visualSlam = heavy;
            attackStarted = started;
        }

        void ApplyHit(bool heavy)
        {
            var center = transform.position + Vector3.up * 0.8f + transform.forward * (heavy ? 1.5f : swingReach * 0.5f);
            var hits = Physics.OverlapSphere(center, heavy ? slamRadius : swingReach * 0.5f);
            var struck = new HashSet<IKnightDamageTarget>();
            var damage = (heavy ? slamDamage : swingDamage) * (ShieldActive ? 0.8f : 1f);
            foreach (var hit in hits)
            {
                var target = hit.GetComponentInParent<IKnightDamageTarget>();
                if (target != null && struck.Add(target)) target.ReceiveKnightHit(damage, OwnerClientId);
            }
        }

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
            health.Value = maxHealth * Mathf.Clamp01(fraction);
        }

        public void TakeDamage(float amount)
        {
            if (!IsSpawned || !IsServer || amount <= 0 || movement.IsDashing) return;
            health.Value = Mathf.Max(0, health.Value - amount * (ShieldActive ? 0.2f : 1f));
        }
    }
}
