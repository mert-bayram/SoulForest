using Unity.Netcode;
using UnityEngine;
using SoulForest.Economy;
using SoulForest.Network;

namespace SoulForest.Combat
{
    /// <summary>
    /// Weapons in the preparation shop ("Silahlar" tab): what each class can buy, the weapons a player owns, their
    /// levels (Sv.1→5) and the host RPCs to buy, equip and upgrade. Host writes, everyone reads.
    /// Owned weapons: the class starter and the lobby pick from the start; bought or picked-up weapons stay owned.
    /// Only one weapon is held at a time; an owned one is equipped from its shop card.
    /// </summary>
    public static class WeaponShop
    {
        public const int Slots = 3, MaxLevel = 5;

        // Shop line-up, one line per weapon, in card order (slot 1, 2, 3). A class with fewer lines shows "Yakında".
        static readonly (CharacterClass Class, WeaponKind Kind)[] Lineup =
        {
            (CharacterClass.Knight, WeaponKind.Greatsword),
            (CharacterClass.Knight, WeaponKind.Katana),
            (CharacterClass.Knight, WeaponKind.DeathScythe),
            (CharacterClass.Mage, WeaponKind.BlazingWand),
            (CharacterClass.Mage, WeaponKind.MagicBook),
            (CharacterClass.Mage, WeaponKind.Starwand),
            (CharacterClass.Archer, WeaponKind.IceBow),
            (CharacterClass.Archer, WeaponKind.InfernalBow),
            (CharacterClass.Archer, WeaponKind.VoidBow),
        };

        /// <summary>Weapon in a class's shop slot (0..2); None = "Yakında".</summary>
        public static WeaponKind At(CharacterClass c, int slot)
        {
            int n = 0;
            foreach (var line in Lineup)
                if (line.Class == c && n++ == slot) return line.Kind;
            return WeaponKind.None;
        }

        /// <summary>Shop slot of a weapon in its class line-up, -1 if it is not sold.</summary>
        public static int SlotOf(WeaponKind kind)
        {
            for (int s = 0; s < Slots; s++) if (At(Weapons.ClassOf(kind), s) == kind) return s;
            return -1;
        }
    }

    public partial class KnightCombat
    {
        [Header("Shop weapons (B → Silahlar; temporary balance)")]
        [Tooltip("Price of the class's 2nd and 3rd shop weapon (the 1st is the starter, always owned).")]
        [SerializeField, Min(0)] int secondWeaponPrice = 400, thirdWeaponPrice = 600;
        [Tooltip("Upgrade prices Sv.1→2, 2→3, 3→4, 4→5 (every weapon).")]
        [SerializeField] int[] weaponUpgradePrices = { 350, 550, 800, 1100 };
        [Tooltip("Per level above Sv.1: normal attack damage of the held weapon (+0.2 = +%20).")]
        [SerializeField, Min(0)] float upgradeAttackPerLevel = .2f;
        [Tooltip("Per level above Sv.1: damage of the held weapon's E (Greatsword spin, Katana wave).")]
        [SerializeField, Min(0)] float upgradeAbilityPerLevel = .25f;
        [Tooltip("Katana only, per level above Sv.1: wave range (m) and wave half-width (m).")]
        [SerializeField, Min(0)] float katanaRangePerLevel = .8f, katanaWidthPerLevel = .25f;

        readonly NetworkVariable<int> ownedWeapons = new(), weaponLevels = new();

        static int Bit(WeaponKind kind) => 1 << (int)kind;
        public bool Owns(WeaponKind kind) => kind != WeaponKind.None && (ownedWeapons.Value & Bit(kind)) != 0;
        /// <summary>Level 1..5 of an owned weapon (levels are kept per weapon kind), 0 if not owned.</summary>
        public int WeaponLevel(WeaponKind kind) => Owns(kind) ? Mathf.Max(1, (weaponLevels.Value >> (3 * (int)kind)) & 7) : 0;
        int HeldLevel => HasWeapon ? WeaponLevel(weapon.Value) : 1;

        /// <summary>Base price of a shop weapon (before the ItemPrice augments); 0 for the starter slot.</summary>
        public int WeaponBasePrice(WeaponKind kind) => WeaponShop.SlotOf(kind) switch { 1 => secondWeaponPrice, 2 => thirdWeaponPrice, _ => 0 };
        public int WeaponPrice(WeaponKind kind) => wallet != null ? wallet.ScalePrice(WeaponBasePrice(kind), AugStat.ItemPrice) : WeaponBasePrice(kind);

        /// <summary>Price of the next level of an owned weapon, -1 at Sv.5 (or not owned).</summary>
        public int UpgradePrice(WeaponKind kind)
        {
            int level = WeaponLevel(kind);
            if (level < 1 || level >= WeaponShop.MaxLevel || level - 1 >= weaponUpgradePrices.Length) return -1;
            int price = weaponUpgradePrices[level - 1];
            return wallet != null ? wallet.ScalePrice(price, AugStat.ItemPrice) : price;
        }

        /// <summary>Short text of what one more level gives (shop card).</summary>
        public string UpgradeEffect(WeaponKind kind)
        {
            string text = L10n.F("+%{0} saldırı hasarı", Mathf.RoundToInt(upgradeAttackPerLevel * 100));
            if (kind is WeaponKind.Greatsword or WeaponKind.DeathScythe or WeaponKind.Katana or WeaponKind.Starwand or WeaponKind.IceBow or WeaponKind.InfernalBow or WeaponKind.VoidBow) text += L10n.F(", +%{0} E hasarı", Mathf.RoundToInt(upgradeAbilityPerLevel * 100));
            if (kind == WeaponKind.Katana) text += L10n.F(", dalga +{0} m", katanaRangePerLevel.ToString("0.#"));
            return text;
        }

        // Held weapon's upgrade factors (1 at Sv.1).
        float WeaponAttackFactor => (1f + Mathf.Max(0, HeldLevel - 1) * upgradeAttackPerLevel) * WeaponBaseFactor;
        float WeaponBaseFactor => Weapon switch
        {
            WeaponKind.DeathScythe => 1.4f,
            WeaponKind.InfernalBow => 1.35f,
            WeaponKind.VoidBow => .8f,
            _ => 1f
        };
        float WeaponAbilityFactor => 1f + Mathf.Max(0, HeldLevel - 1) * upgradeAbilityPerLevel;

        // Host: the starter and the lobby pick are owned at Sv.1 (spawn and match reset); a held weapon stays owned.
        void ServerResetWeapons()
        {
            if (!IsServer) return;
            var picked = GameSession.Instance != null ? GameSession.Instance.SpawnWeapon(OwnerClientId) : WeaponKind.None;
            int owned = Bit(Weapons.StarterOf(Character));
            if (picked != WeaponKind.None && Weapons.ClassOf(picked) == Character) owned |= Bit(picked);
            if (weapon.Value != WeaponKind.None) owned |= Bit(weapon.Value);
            ownedWeapons.Value = owned;
            weaponLevels.Value = 0;
        }

        // Host: add a weapon to the owned set (at Sv.1 the first time it is owned in this match).
        void ServerOwn(WeaponKind kind)
        {
            if (kind == WeaponKind.None) return;
            ownedWeapons.Value |= Bit(kind);
            if (((weaponLevels.Value >> (3 * (int)kind)) & 7) == 0) SetLevel(kind, 1);
        }

        void SetLevel(WeaponKind kind, int level)
        {
            int shift = 3 * (int)kind;
            weaponLevels.Value = (weaponLevels.Value & ~(7 << shift)) | (Mathf.Clamp(level, 0, 7) << shift);
        }

        bool ShopBusy => !PlayerProgression.SpendingOpen || IsDown || SlamLocked || KatanaCharging || Spinning || pendingImpact;

        /// <summary>Shop weapon card: buys the weapon if it is not owned (personal gold, then the bank), then equips it.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void ShopWeaponRpc(WeaponKind kind)
        {
            if (ShopBusy || wallet == null || kind == WeaponKind.None || Weapons.ClassOf(kind) != Character || WeaponShop.SlotOf(kind) < 0) return;
            if (!Owns(kind))
            {
                if (!wallet.ServerSpendWithBank(WeaponPrice(kind))) return;
                ServerOwn(kind);
                slamReady.Value = Now; // a fresh shop weapon starts with its E ready
            }
            weapon.Value = kind;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void UpgradeWeaponRpc(WeaponKind kind)
        {
            if (ShopBusy || wallet == null || !Owns(kind)) return;
            int price = UpgradePrice(kind);
            if (price < 0 || !wallet.ServerSpendWithBank(price)) return;
            SetLevel(kind, WeaponLevel(kind) + 1);
        }
    }
}
