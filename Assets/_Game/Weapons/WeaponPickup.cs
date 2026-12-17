using Unity.Netcode;
using UnityEngine;
using SoulForest.Network;

namespace SoulForest.Combat
{
    // None = empty hands. Values are synced; append new weapons at the end.
    public enum WeaponKind : byte { None = 0, Greatsword = 1, IceBow = 2, Starwand = 3, MagicBook = 4, BlazingWand = 5, Katana = 6, DeathScythe = 7, InfernalBow = 8, VoidBow = 9 }

    public static class Weapons
    {
        public static CharacterClass ClassOf(WeaponKind kind) => kind switch
        {
            WeaponKind.IceBow or WeaponKind.InfernalBow or WeaponKind.VoidBow => CharacterClass.Archer,
            WeaponKind.Starwand or WeaponKind.MagicBook or WeaponKind.BlazingWand => CharacterClass.Mage,
            _ => CharacterClass.Knight,
        };

        public static WeaponKind StarterOf(CharacterClass character) => character switch
        {
            CharacterClass.Archer => WeaponKind.IceBow,
            CharacterClass.Mage => WeaponKind.BlazingWand,
            _ => WeaponKind.Greatsword,
        };

        public static string Name(WeaponKind kind) => kind switch
        {
            WeaponKind.Greatsword => "Greatsword", // Knight starter weapon
            WeaponKind.Katana => "Katana",
            WeaponKind.IceBow => "Ice Bow",
            WeaponKind.DeathScythe => "Death Scythe",
            WeaponKind.InfernalBow => "Infernal Bow",
            WeaponKind.VoidBow => "Void Bow",
            WeaponKind.Starwand => "Starwand",
            WeaponKind.MagicBook => "Magic Book",
            WeaponKind.BlazingWand => "Blazing Wand",
            _ => L10n.T("Silah yok"),
        };

        public static string ClassName(CharacterClass character) => character switch
        {
            CharacterClass.Archer => "Archer",
            CharacterClass.Mage => "Mage",
            _ => "Knight",
        };

        internal static int NormalManaCost(WeaponKind kind) => kind switch
        {
            WeaponKind.Starwand => 4,
            WeaponKind.BlazingWand => 5,
            WeaponKind.MagicBook => 12,
            _ => 0
        };

        // Kodeks (main menu) texts. The Kodeks lists every WeaponKind / CharacterClass value, so a new weapon or class shows up
        // there by itself; give it its texts here (an empty text shows as "Açıklama henüz yok").
        public static string Attack(WeaponKind kind) => kind switch
        {
            WeaponKind.Greatsword => L10n.T("Öne doğru geniş bir kesiş yapar."),
            WeaponKind.Katana => L10n.T("Hızlı yakın vuruş."),
            WeaponKind.DeathScythe => L10n.T("Geniş bir yay çizerek biçer. Vuruş hasarı +%40, saldırı aralığı +%25."),
            WeaponKind.InfernalBow => L10n.T("Basılı tutup bırak. Ok hasarı +%35, germe süresi +%20."),
            WeaponKind.VoidBow => L10n.T("Basılı tutup bırak. Germe süresi −%35, ok hasarı −%20."),
            WeaponKind.IceBow => L10n.T("Gerip bırak. Üç kademede hasar ve menzil artar. Sağ tıkla nişan al."),
            WeaponKind.Starwand => L10n.T("Yıldız, 8 m içindeki ikinci düşmana sekerek %60 hasar verir."),
            WeaponKind.MagicBook => L10n.T("Nişan aldığın yere yıldız düşürerek alan hasarı verir."),
            WeaponKind.BlazingWand => L10n.T("Ateş topu, çarptığı noktanın 2,4 m çevresine %40 hasar verir."),
            _ => "",
        };

        public static string Passive(WeaponKind kind) => kind switch
        {
            WeaponKind.Katana => L10n.T("Kuşanıldığında +%20 yetenek hızı."),
            WeaponKind.Greatsword => L10n.T("Vurduğun düşmanı 0,2 sn yerinde sabitler."),
            WeaponKind.DeathScythe => L10n.T("Düşmana isabet eden her normal saldırı 2 can yeniler."),
            WeaponKind.IceBow => L10n.T("Okların düşmanı 2 sn boyunca %30 yavaşlatır."),
            WeaponKind.InfernalBow => L10n.T("Her isabet 2 sn boyunca toplam 6 yakma hasarı verir."),
            WeaponKind.VoidBow => L10n.T("Ok çarptığı yerde hafifçe çeken küçük bir kara delik açar."),
            WeaponKind.BlazingWand => L10n.T("4 sn arayla 25 m içindeki düşmanların bulunduğu yerlere meteor düşürür."),
            WeaponKind.MagicBook => L10n.T("Başarılı atışlar sırayla 1, 2 ve 3 yıldız düşürür. Sonra başa döner."),
            WeaponKind.Starwand => L10n.T("Kuşanıldığında +%20 XP kazanırsın."),
            _ => "",
        };

        public static string Ability(WeaponKind kind) => kind switch
        {
            WeaponKind.Greatsword => L10n.T("Kasırga ile 1,5 sn dönerek 2,5 m çevreye hasar verirsin. Bekleme 5 sn."),
            WeaponKind.Katana => L10n.T("Basılı tut ve şarj et, bırakınca ani darbe ve geniş kesik dalgası vurur. Bekleme 5 sn."),
            WeaponKind.DeathScythe => L10n.T("5 sn boyunca normal saldırılar ileriye dönen tırpanlar yollar. Bekleme 12 sn."),
            WeaponKind.IceBow => L10n.T("Önündeki daireye üç dalga buz oku yağar. Bekleme 10 sn."),
            WeaponKind.InfernalBow => L10n.T("5 sn boyunca okların patlayan ateş toplarına dönüşür. Bekleme 12 sn."),
            WeaponKind.VoidBow => L10n.T("Sıradaki okun büyük bir kara delik açar. Bekleme 12 sn."),
            WeaponKind.Starwand => L10n.T("Mana dolar, 1 sn sabit kalıp yakındaki düşmanlara üç yıldız fırlatırsın. Bekleme 10 sn."),
            WeaponKind.MagicBook => L10n.T("10 sn boyunca yerden 10 m yüksekliğe kadar uçup savaşabilirsin. Zıplama ile yüksel, dash ile alçal. Bekleme 20 sn."),
            WeaponKind.BlazingWand => L10n.T("3 sn boyunca +%500 saldırı hızıyla baktığın yöne otomatik ateş eder. Bekleme 15 sn."),
            _ => "",
        };

        public static string Source(WeaponKind kind) =>
            StarterOf(ClassOf(kind)) == kind ? L10n.T("Başlangıç silahı · elite düşmandan da düşer")
            : L10n.T("Dükkân · Silahlar");

        public static string ClassRole(CharacterClass character) => character switch
        {
            CharacterClass.Archer => L10n.T("Oklar saldırı gücünden, yetenekler yetenek gücünden hasar kazanır."),
            CharacterClass.Mage => L10n.T("Normal saldırı ve yetenek hasarı yetenek gücüyle artar."),
            _ => L10n.T("Normal saldırı ve yetenek hasarı saldırı gücüyle artar."),
        };

        public static string ClassAbility(CharacterClass character) => character switch
        {
            CharacterClass.Archer => L10n.T("Rüzgâr koşusu: +%50 hareket hızı, bütün dash hakları dolar, dash 2 sn'de yenilenir (temel süre 10 sn, yetenek gücüyle uzar). Sonra 5 sn yavaşlarsın. Bekleme 15 sn."),
            CharacterClass.Mage => L10n.T("Güçlenme: Hasar +%50, mana bedelleri +%30. Temel süre 8 sn, yetenek gücüyle uzar. Bekleme 12 sn."),
            _ => L10n.T("Kalkan: Alınan hasar −%80, verilen hasar −%20. Temel süre 8 sn, saldırı gücüyle uzar. Bekleme 12 sn."),
        };
    }

    // Weapon lying on the ground: host-simulated rigidbody, everyone sees it. It carries the weapon's identity
    // and its E ready time (absolute server time, so the cooldown keeps running on the ground).
    // Host only: Take() is first come first served; the second request finds it already claimed.
    [RequireComponent(typeof(NetworkObject))]
    public sealed class WeaponPickup : NetworkBehaviour
    {
        [Tooltip("Only the matching weapon visual is active.")]
        [UnityEngine.Serialization.FormerlySerializedAs("broadswordVisual")]
        [SerializeField] GameObject greatswordVisual;
        [SerializeField] GameObject shortbowVisual, wandVisual, grimoireVisual, staffVisual, katanaVisual;

        [SerializeField] GameObject scytheVisual;
        readonly NetworkVariable<WeaponKind> kind = new();
        readonly NetworkVariable<double> abilityReady = new();
        bool claimed;
        WeaponKind spawnKind;     // host: set before Spawn, written to the NetworkVariables in OnNetworkSpawn
        double spawnReady;

        public WeaponKind Kind => kind.Value;
        public double AbilityReady => abilityReady.Value;
        public bool Available => IsSpawned && !claimed;

        public override void OnNetworkSpawn()
        {
            if (IsServer && spawnKind != WeaponKind.None)
            {
                kind.Value = spawnKind;
                abilityReady.Value = spawnReady;
            }
            kind.OnValueChanged += ShowKind;
            ShowKind(WeaponKind.None, kind.Value);
        }

        public override void OnNetworkDespawn() => kind.OnValueChanged -= ShowKind;

        void ShowKind(WeaponKind previous, WeaponKind current)
        {
            if (greatswordVisual != null) greatswordVisual.SetActive(current == WeaponKind.Greatsword);
            if (scytheVisual != null) scytheVisual.SetActive(current == WeaponKind.DeathScythe);
            if (katanaVisual != null) katanaVisual.SetActive(current == WeaponKind.Katana);
            if (shortbowVisual != null)
            {
                bool bow = current is WeaponKind.IceBow or WeaponKind.InfernalBow or WeaponKind.VoidBow;
                shortbowVisual.SetActive(bow);
                if (bow) BowVisual.Select(shortbowVisual.transform, current, true);
            }
            if (wandVisual != null) wandVisual.SetActive(current == WeaponKind.Starwand);
            if (grimoireVisual != null) grimoireVisual.SetActive(current == WeaponKind.MagicBook);
            if (staffVisual != null) staffVisual.SetActive(current == WeaponKind.BlazingWand);
        }

        // Host only. prefab: Assets/_Game/Weapons/WeaponPickup.prefab (registered in DefaultNetworkPrefabs).
        public static WeaponPickup ServerSpawn(GameObject prefab, WeaponKind weapon, double abilityReadyTime,
            Vector3 position, Quaternion rotation, Vector3 velocity, Vector3 angularVelocity)
        {
            var network = NetworkManager.Singleton;
            if (prefab == null || weapon == WeaponKind.None || network == null || !network.IsServer) return null;
            var pickup = Instantiate(prefab, position, rotation).GetComponent<WeaponPickup>();
            pickup.spawnKind = weapon;
            pickup.spawnReady = abilityReadyTime;
            pickup.ShowKind(WeaponKind.None, weapon); // colliders of the right shape before the first physics step
            pickup.NetworkObject.Spawn(true);
            if (pickup.TryGetComponent<Rigidbody>(out var body))
            {
                body.linearVelocity = velocity;
                body.angularVelocity = angularVelocity;
            }
            return pickup;
        }

        // Host only: claim and remove from the world. False if someone else got it first.
        public bool ServerTake()
        {
            if (!IsServer || !Available) return false;
            claimed = true;
            NetworkObject.Despawn(true);
            return true;
        }
    }
}
