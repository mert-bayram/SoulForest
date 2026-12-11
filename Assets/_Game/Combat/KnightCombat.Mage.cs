using Unity.Netcode;
using Walogamejam.Economy;
using UnityEngine;
using Walogamejam.Network;

namespace Walogamejam.Combat
{
    public partial class KnightCombat
    {
        [Header("Starwand prototype")]
        [SerializeField] Transform wandGrip;
        [SerializeField] Material boltMaterial;
        [SerializeField, Min(1)] float boltDamage = 20, boltRange = 45;
        readonly NetworkVariable<CharacterClass> character = new();
        LineRenderer bolt;
        Camera aimCamera;
        double flashUntil, castStarted = double.NegativeInfinity;
        Quaternion wandRest;
        bool refilling;

        void UpdateWandPose()
        {
            if (wandGrip == null) return;
            float t = (float)(Now - castStarted);
            float angle = refilling
                ? 28f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t))
                : -14f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .24f));
            wandGrip.localRotation = wandRest * Quaternion.Euler(angle, 0, 0);
            if (bolt != null && bolt.enabled)
            {
                bolt.SetPosition(0, wandGrip.TransformPoint(Vector3.up * .95f));
                if (Now >= flashUntil) bolt.enabled = false;
            }
        }
        public CharacterClass Character => character.Value;
        public bool IsMage => character.Value == CharacterClass.Mage;
        public bool IsArcher => character.Value == CharacterClass.Archer;
        public bool Empowered => IsMage && IsSpawned && Now < shieldEnd.Value;

        void InitializeLoadout()
        {
            if (IsServer) character.Value = GameSession.Instance != null ? GameSession.Instance.SpawnClass(OwnerClientId) : CharacterClass.Knight;
            if (wandGrip != null) wandRest = wandGrip.localRotation;
            aimCamera = GetComponentInChildren<Camera>(true);
            character.OnValueChanged += LoadoutChanged;
            InitializeArcher();
            InitializeWeapon();
            LoadoutChanged(CharacterClass.Knight, Character);
        }

        public override void OnNetworkDespawn()
        {
            character.OnValueChanged -= LoadoutChanged;
            ReleaseArcher();
            ReleaseWeapon();
            base.OnNetworkDespawn();
        }

        void LoadoutChanged(CharacterClass previous, CharacterClass selected)
        {
            if (sword != null) sword.gameObject.SetActive(Holds(selected, WeaponKind.Broadsword));
            if (wandGrip != null) wandGrip.gameObject.SetActive(Holds(selected, WeaponKind.Wand));
            if (bowGrip != null) bowGrip.gameObject.SetActive(Holds(selected, WeaponKind.Shortbow));
        }

        void EmpowerMage()
        {
            if (health.Value <= 0 || Now < shieldReady.Value || mana.Value < shieldCost) return;
            mana.Value -= shieldCost;
            shieldEnd.Value = Now + 8;
            shieldReady.Value = (startShieldCooldownAfterEffect ? shieldEnd.Value : Now) + Cooldown(12, AugStat.QHaste);
        }

        void CastWand(bool refill)
        {
            if (refill)
            {
                float cost = slamCost * (Empowered ? 1.3f : 1f);
                if (Now < slamReady.Value || mana.Value < cost) return;
                mana.Value = MaxMana;
                lockEnd.Value = Now + 1;
                slamReady.Value = Now + Cooldown(10, AugStat.EHaste);
                WandRefillRpc(Now);
                return;
            }

            swingReady = Now + AttackInterval;
            var origin = aimCamera.transform.position;
            var direction = aimCamera.transform.forward;
            float range = boltRange * AugScale(AugStat.Range);
            var end = origin + direction * range;
            float nearest = range;
            IKnightDamageTarget target = null;
            KnightCombat ally = null;
            foreach (var hit in Physics.RaycastAll(origin, direction, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= nearest || hit.transform.IsChildOf(transform)) continue;
                nearest = hit.distance;
                end = hit.point;
                target = hit.collider.GetComponentInParent<IKnightDamageTarget>();
                ally = hit.collider.GetComponentInParent<KnightCombat>();
            }
            float damage = boltDamage * strengthMultiplier * (Empowered ? 1.5f : 1f);
            if (target != null && (ally == null || CanHitAlly(ally)))
            {
                DealHit(target, damage, nearest);
                ConfirmHitRpc();
            }
            ShowBoltRpc(end, Now);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void WandRefillRpc(double started)
        {
            castStarted = started;
            refilling = true;
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ShowBoltRpc(Vector3 end, double started)
        {
            if (wandGrip == null) return;
            castStarted = started;
            refilling = false;
            if (bolt == null)
            {
                var effect = new GameObject("Wand bolt");
                effect.transform.SetParent(wandGrip, false);
                bolt = effect.AddComponent<LineRenderer>();
                bolt.sharedMaterial = boltMaterial;
                bolt.startWidth = .038f;
                bolt.endWidth = .012f;
                bolt.positionCount = 2;
            }
            bolt.SetPosition(0, wandGrip.TransformPoint(Vector3.up * .95f));
            bolt.SetPosition(1, end);
            bolt.enabled = true;
            flashUntil = Now + .10;
        }
    }
}
