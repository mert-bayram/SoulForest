using Unity.Netcode;
using SoulForest.Economy;
using UnityEngine;
using SoulForest.Network;

namespace SoulForest.Combat
{
    public partial class KnightCombat
    {
        [Header("Mage projectiles")]
        [SerializeField] Transform wandGrip;
        [Tooltip("Magic Book and fire staff grips.")]
        [SerializeField] Transform grimoireGrip, staffGrip, staffTip;
        [Tooltip("Knight weapon visuals under the shared grip.")]
        [UnityEngine.Serialization.FormerlySerializedAs("doubleswordVisual")]
        [SerializeField] GameObject greatswordVisual;
        [SerializeField] GameObject katanaVisual;
        [SerializeField] Transform scytheGrip;
        [SerializeField] MeshRenderer scytheBlade;
        [SerializeField, Min(1)] float boltDamage = 20, boltRange = 45;
        readonly NetworkVariable<CharacterClass> character = new();
        Camera aimCamera;
        double castStarted = double.NegativeInfinity;
        Quaternion wandRest, staffRest;

        // The Mage weapon in hand (Starwand, Magic Book or Asa grip).
        Transform MageGrip => weapon.Value switch
        {
            WeaponKind.MagicBook => grimoireGrip,
            WeaponKind.BlazingWand => staffGrip,
            _ => wandGrip,
        };
        Quaternion MageRest => weapon.Value switch
        {
            WeaponKind.BlazingWand => staffRest,
            _ => wandRest,
        };
        const float FireDelay = .16f;
        double fireAt, salvoAt;
        int salvoLeft;
        GameObject chargeFx;
        Vector3 SpellTip(WeaponKind kind) => kind == WeaponKind.BlazingWand
            ? staffTip.position
            : wandGrip.TransformPoint(new Vector3(0, .82f, 0));
        bool refilling;

        void UpdateWandPose()
        {
            var grip = MageGrip;
            if (grip == null) return;
            float t = (float)(Now - castStarted);
            float angle = refilling
                ? 28f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t))
                : -14f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .24f));
            if (!refilling && Weapon == WeaponKind.BlazingWand)
                angle = chargeFx ? 5f * Mathf.Clamp01(t / FireDelay) : 11f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .24f));
            if (Weapon != WeaponKind.MagicBook)
                grip.localRotation = Quaternion.Euler(angle, 0, 0) * MageRest;
            if (chargeFx)
            {
                if (IsDown || Weapon != WeaponKind.BlazingWand || t >= FireDelay) Destroy(chargeFx);
                else chargeFx.transform.position = SpellTip(WeaponKind.BlazingWand);
            }
        }
        public CharacterClass Character => character.Value;
        public bool IsMage => character.Value == CharacterClass.Mage;
        public bool IsArcher => character.Value == CharacterClass.Archer;
        public bool Empowered => IsMage && IsSpawned && Now < shieldEnd.Value;

        Vector3 bladeScale;
        void InitializeLoadout()
        {
            if (greatswordVisual) bladeScale = greatswordVisual.transform.localScale;
            if (scytheGrip) scytheGrip.localPosition = -BroadswordMotion.ScytheHand;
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
            CancelCasting();
            ReleaseArcher();
            ClearPowers();
            ReleaseWeapon();
            ReleaseAutoAbilities();
            base.OnNetworkDespawn();
        }

        void LoadoutChanged(CharacterClass previous, CharacterClass selected)
        {
            CancelCasting();
            bool holdsGreatsword = Holds(selected, WeaponKind.Greatsword);
            bool reaping = Holds(selected, WeaponKind.DeathScythe);
            if (scytheGrip) scytheGrip.gameObject.SetActive(reaping);
            if (IsServer && IsSpawned) CancelPower();
            bool holdsKatana = Holds(selected, WeaponKind.Katana);
            if (sword != null) sword.gameObject.SetActive(holdsGreatsword || holdsKatana || reaping);
            if (greatswordVisual != null)
            {
                greatswordVisual.SetActive(holdsGreatsword);
                shownMeleeScale = -1;
                UpdateMeleeScale();
            }
            if (katanaVisual != null) katanaVisual.SetActive(holdsKatana);
            if (wandGrip != null) wandGrip.gameObject.SetActive(Holds(selected, WeaponKind.Starwand));
            if (grimoireGrip != null)
            {
                bool equipped = Holds(selected, WeaponKind.MagicBook);
                grimoireGrip.gameObject.SetActive(equipped);
                if (!equipped) { bookOpen = 0; bookOpenUntil = 0; bookStrike = double.NegativeInfinity; }
            }
            if (staffGrip != null) staffGrip.gameObject.SetActive(Holds(selected, WeaponKind.BlazingWand));
            if (bowGrip != null)
            {
                bowGrip.gameObject.SetActive(selected == CharacterClass.Archer && HasWeapon);
                activeBow = bowGrip.gameObject.activeSelf ? BowVisual.Select(bowGrip, Weapon) : null;
                ResetBowDraw();
            }
        }

        void EmpowerMage()
        {
            if (health.Value <= 0 || Now < shieldReady.Value || !CanPay(shieldCost)) return;
            Pay(shieldCost);
            shieldEnd.Value = Now + 8f * SkillPower;
            shieldReady.Value = (startShieldCooldownAfterEffect ? shieldEnd.Value : Now) + Cooldown(12, AugStat.QHaste);
        }

        // Host only. Blood Magic and ability locks apply to Q/E, never to normal casts.
        bool TryPayMageAttack()
        {
            float cost = Weapons.NormalManaCost(Weapon) * (Empowered ? 1.3f : 1f);
            // A max mana penalty must not permanently disable every Mage weapon.
            cost = Mathf.Min(MaxMana, cost);
            if (!HasManaForAction(cost, allowBloodMagic: false)) return false;
            mana.Value -= cost;
            return true;
        }

        void CastWand(bool refill)
        {
            if (refill)
            {
                float cost = slamCost * (Empowered ? 1.3f : 1f);
                if (Weapon == WeaponKind.BlazingWand)
                {
                    if (BeginPower(3, 15, cost)) nextVolley = Now;
                    return;
                }
                if (Weapon == WeaponKind.MagicBook)
                {
                    BeginPower(10, 20, cost);
                    return;
                }
                if (Now < slamReady.Value || !CanPay(cost)) return;
                if (mana.Value < cost) Pay(cost); // Kan Büyüsü: the missing mana is paid in health first
                mana.Value = MaxMana;
                lockEnd.Value = Now + 1;
                slamReady.Value = Now + Cooldown(10, AugStat.EHaste);
                if (Weapon == WeaponKind.Starwand)
                {
                    salvoLeft = 3;
                    salvoAt = Now + .25;
                }
                WandRefillRpc(Now);
                return;
            }
            if (weapon.Value == WeaponKind.MagicBook) { CastStar(); return; }
            if (BarrageActive || !TryPayMageAttack()) return;

            if (Weapon == WeaponKind.BlazingWand)
            {
                swingReady = Now + AttackInterval * 1.3f;
                fireAt = Now + FireDelay;
                ChargeStaffRpc(Now);
            }
            else
            {
                swingReady = Now + AttackInterval;
                LaunchSpell(false);
            }
        }

        void CancelCasting()
        {
            fireAt = 0;
            salvoLeft = 0;
            if (chargeFx) Destroy(chargeFx);
        }

        // Host only. Resolve aim on release so a moving player can track the target during wind-up.
        void TickSpells()
        {
            if (fireAt == 0 && salvoLeft == 0) return;
            if (IsDown || !IsMage) { CancelCasting(); return; }
            if (fireAt > 0 && Now >= fireAt)
            {
                fireAt = 0;
                if (Weapon == WeaponKind.BlazingWand) LaunchSpell(false);
            }
            while (salvoLeft > 0 && Now >= salvoAt)
            {
                salvoLeft--;
                salvoAt += .26;
                if (Weapon == WeaponKind.Starwand) LaunchSpell(true);
            }
        }

        void LaunchSpell(bool salvo)
        {
            bool fire = Weapon == WeaponKind.BlazingWand;
            var origin = aimCamera.transform.position;
            var direction = aimCamera.transform.forward;
            float range = boltRange;
            if (salvo)
            {
                LiveEnemiesNear(origin, Mathf.Min(25, range));
                scratchEnemies.Sort((a,b) => (a.transform.position-origin).sqrMagnitude.CompareTo((b.transform.position-origin).sqrMagnitude));
                if (scratchEnemies.Count > 0)
                    direction = (scratchEnemies[(2-salvoLeft) % scratchEnemies.Count].transform.position - origin).normalized;
                else direction = Quaternion.AngleAxis((1-salvoLeft)*10, Vector3.up) * direction;
            }
            var shot = new Arrow
            {
                Id = nextArrowId++, Spell = Weapon, Position = origin, Origin = origin,
                Direction = direction, Remaining = range, Radius = (fire ? .25f : .18f) * MeleeScale,
                Speed = (fire ? 32f : 49f) * wallet.Factor(AugStat.ProjectileSpeed),
                Pierce = Mathf.Max(0, wallet.Bonus(AugStat.Pierce)),
                Bounces = fire || salvo ? 0 : 1,
                Damage = boltDamage * (fire ? 1.45f : 1f) * (Empowered ? 1.5f : 1f)
                    * (salvo ? SkillPower * WeaponAbilityFactor : NormalPower * WeaponAttackFactor)
            };
            flying.Add(shot);
            LaunchSpellRpc(shot.Id, shot.Spell, origin, direction, shot.Speed, range, Now, salvo);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ChargeStaffRpc(double started)
        {
            castStarted = started;
            refilling = false;
            if (chargeFx) Destroy(chargeFx);
            if (staffGrip && Now < started + FireDelay)
                chargeFx = MageVfx.Gather(SpellTip(WeaponKind.BlazingWand), FireDelay);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void WandRefillRpc(double started)
        {
            castStarted = started;
            refilling = true;
            if (Weapon == WeaponKind.Starwand && wandGrip) MageVfx.Constellation(wandGrip);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void LaunchSpellRpc(int id, WeaponKind kind, Vector3 origin, Vector3 direction, float speed, float range, double started, bool salvo)
        {
            bool fire = kind == WeaponKind.BlazingWand;
            if (fire && chargeFx) { Destroy(chargeFx); chargeFx = null; }
            if (!salvo) { castStarted = started; refilling = false; }
            SoulForest.Audio.AudioManager.Play(fire ? SoulForest.Audio.SoundId.StaffBolt : SoulForest.Audio.SoundId.StarwandBolt, origin);
            float travelled = Mathf.Min(range, speed * Mathf.Max(0, (float)(Now - started)));
            var tip = Weapon == kind && MageGrip ? SpellTip(kind) : origin;
            var offset = Vector3.ClampMagnitude(tip-origin, 1.8f) * (1 - Mathf.Clamp01(travelled/4));
            var position = origin + direction * travelled;
            arrowViews[id] = new ArrowView
            {
                Spell = kind, Position = position, Direction = direction, TipOffset = offset,
                Body = MageVfx.Projectile(position + offset, direction, fire, MeleeScale),
                Speed = speed, Remaining = range - travelled
            };
        }
    }
}
