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
        [Tooltip("Other Mage weapons: Stargrimoire (star fall) and Asa (Starwand bolt for now). Tip = where the bolt starts.")]
        [SerializeField] Transform grimoireGrip, staffGrip, staffTip;
        [Tooltip("Knight held weapon visuals under the BroadswordMotion grip: starter Doublesword and shop Katana.")]
        [SerializeField] GameObject doubleswordVisual;
        [SerializeField] GameObject katanaVisual;
        [SerializeField] Material boltMaterial;
        [SerializeField, Min(1)] float boltDamage = 20, boltRange = 45;
        readonly NetworkVariable<CharacterClass> character = new();
        LineRenderer bolt;
        Camera aimCamera;
        double flashUntil, castStarted = double.NegativeInfinity;
        Quaternion wandRest, staffRest;

        // The Mage weapon in hand (Starwand, Stargrimoire or Asa grip).
        Transform MageGrip => weapon.Value switch
        {
            WeaponKind.Grimoire => grimoireGrip,
            WeaponKind.Staff => staffGrip,
            _ => wandGrip,
        };
        Quaternion MageRest => weapon.Value switch
        {
            WeaponKind.Staff => staffRest,
            _ => wandRest,
        };
        Vector3 BoltOrigin => weapon.Value == WeaponKind.Staff && staffTip != null ? staffTip.position
            : MageGrip != null ? MageGrip.TransformPoint(Vector3.up * .95f) : aimCamera.transform.position;
        bool refilling;

        void UpdateWandPose()
        {
            var grip = MageGrip;
            if (grip == null) return;
            float t = (float)(Now - castStarted);
            float angle = refilling
                ? 28f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t))
                : -14f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .24f));
            if (Weapon != WeaponKind.Grimoire)
                grip.localRotation = Quaternion.Euler(angle, 0, 0) * MageRest;
            if (bolt != null && bolt.enabled)
            {
                bolt.SetPosition(0, BoltOrigin);
                if (Now >= flashUntil) bolt.enabled = false;
            }
        }
        public CharacterClass Character => character.Value;
        public bool IsMage => character.Value == CharacterClass.Mage;
        public bool IsArcher => character.Value == CharacterClass.Archer;
        public bool Empowered => IsMage && IsSpawned && Now < shieldEnd.Value;

        Vector3 bladeScale;
        void InitializeLoadout()
        {
            if (doubleswordVisual) bladeScale = doubleswordVisual.transform.localScale;
            if (IsServer) character.Value = GameSession.Instance != null ? GameSession.Instance.SpawnClass(OwnerClientId) : CharacterClass.Knight;
            if (IsOwner)
            {
                if (wandGrip)
                {
                    wandGrip.SetLocalPositionAndRotation(new Vector3(.15f, -.20f, .065f), Quaternion.Euler(25, -8, 0));
                    wandGrip.localScale = Vector3.one * .9f;
                }
                if (staffGrip)
                {
                    staffGrip.SetLocalPositionAndRotation(new Vector3(.185f, -.12f, .1f), Quaternion.Euler(28, 0, 3) * Quaternion.Euler(0, 90, 0));
                    staffGrip.localScale = Vector3.one * .815f;
                }
                if (grimoireGrip) grimoireGrip.localScale = Vector3.one * .55f;
                if (bowGrip) bowGrip.localPosition = new Vector3(.025f, .12f, .06f);
            }
            if (wandGrip != null) wandRest = wandGrip.localRotation;
            if (grimoireGrip != null) grimoireAnimator = grimoireGrip.GetComponentInChildren<Animator>(true);
            if (staffGrip != null) staffRest = staffGrip.localRotation;
            aimCamera = GetComponentInChildren<Camera>(true);
            character.OnValueChanged += LoadoutChanged;
            InitializeArcher();
            InitializeWeapon();
            LoadoutChanged(CharacterClass.Knight, Character);
        }

        public override void OnNetworkDespawn()
        {
            character.OnValueChanged -= LoadoutChanged;
            soulExpiries.Clear();
            ReleaseArcher();
            ReleaseWeapon();
            ReleaseAutoAbilities();
            base.OnNetworkDespawn();
        }

        void LoadoutChanged(CharacterClass previous, CharacterClass selected)
        {
            bool holdsDoublesword = Holds(selected, WeaponKind.Broadsword) || Holds(selected, WeaponKind.HeavyBlade);
            bool holdsKatana = Holds(selected, WeaponKind.Katana);
            if (sword != null) sword.gameObject.SetActive(holdsDoublesword || holdsKatana);
            if (doubleswordVisual != null)
            {
                doubleswordVisual.SetActive(holdsDoublesword);
                doubleswordVisual.transform.localScale = bladeScale * (Weapon == WeaponKind.HeavyBlade ? 1.15f : 1f);
            }
            if (katanaVisual != null) katanaVisual.SetActive(holdsKatana);
            if (wandGrip != null) wandGrip.gameObject.SetActive(Holds(selected, WeaponKind.Wand));
            if (grimoireGrip != null)
            {
                bool equipped = Holds(selected, WeaponKind.Grimoire);
                grimoireGrip.gameObject.SetActive(equipped);
                if (!equipped) { bookOpen = 0; bookOpenUntil = 0; bookStrike = double.NegativeInfinity; }
            }
            if (staffGrip != null) staffGrip.gameObject.SetActive(Holds(selected, WeaponKind.Staff));
            if (bowGrip != null)
            {
                bowGrip.gameObject.SetActive(selected == CharacterClass.Archer && HasWeapon);
                bowGrip.localScale = Vector3.one * (Weapon == WeaponKind.Longbow ? 1.3f : Weapon == WeaponKind.Swiftbow ? .83f : 1f);
            }
        }

        void EmpowerMage()
        {
            if (health.Value <= 0 || Now < shieldReady.Value || !CanPay(shieldCost)) return;
            Pay(shieldCost);
            shieldEnd.Value = Now + 8;
            shieldReady.Value = (startShieldCooldownAfterEffect ? shieldEnd.Value : Now) + Cooldown(12, AugStat.QHaste);
        }

        void CastWand(bool refill)
        {
            if (refill)
            {
                float cost = slamCost * (Empowered ? 1.3f : 1f);
                if (Now < slamReady.Value || !CanPay(cost)) return;
                if (mana.Value < cost) Pay(cost); // Kan Büyüsü: the missing mana is paid in health first
                mana.Value = MaxMana;
                lockEnd.Value = Now + 1;
                slamReady.Value = Now + Cooldown(10, AugStat.EHaste);
                WandRefillRpc(Now);
                return;
            }
            if (weapon.Value == WeaponKind.Grimoire) { CastStar(); return; }

            swingReady = Now + AttackInterval;
            var origin = aimCamera.transform.position;
            var direction = aimCamera.transform.forward;
            float range = boltRange * AugScale(AugStat.Range);
            var end = origin + direction * range;
            float damage = boltDamage * strengthMultiplier * WeaponAttackFactor * (Empowered ? 1.5f : 1f);
            // Nearest first; Diken Ucu lets the bolt pass through extra targets (scenery always stops it).
            var hits = Physics.RaycastAll(origin, direction, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            int pierce = Mathf.Max(0, wallet.Bonus(AugStat.Pierce));
            var struck = new System.Collections.Generic.HashSet<Component>();
            bool connected = false;
            foreach (var hit in hits)
            {
                if (hit.transform.IsChildOf(transform)) continue;
                var target = hit.collider.GetComponentInParent<IKnightDamageTarget>();
                var ally = hit.collider.GetComponentInParent<KnightCombat>();
                end = hit.point;
                if (target == null) break;
                if (!struck.Add((Component)target)) continue;
                if (ally == null || CanHitAlly(ally))
                {
                    DealHit(target, damage, hit.distance);
                    connected = true;
                }
                if (pierce-- <= 0) break;
            }
            if (connected) ConfirmHitRpc();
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
            Walogamejam.Audio.AudioManager.Play(Weapon == WeaponKind.Staff ? Walogamejam.Audio.SoundId.StaffBolt : Walogamejam.Audio.SoundId.StarwandBolt,
                transform.position + Vector3.up * 1.2f);
            if (MageGrip == null) return;
            castStarted = started;
            refilling = false;
            if (bolt == null)
            {
                var effect = new GameObject("Wand bolt");
                effect.transform.SetParent(transform, false); // not under a grip: any Mage weapon may fire it
                bolt = effect.AddComponent<LineRenderer>();
                bolt.sharedMaterial = boltMaterial;
                bolt.startWidth = .038f;
                bolt.endWidth = .012f;
                bolt.positionCount = 2;
            }
            bolt.SetPosition(0, BoltOrigin);
            bolt.SetPosition(1, end);
            bolt.enabled = true;
            flashUntil = Now + .10;
        }
    }
}
