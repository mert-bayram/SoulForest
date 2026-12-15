using Unity.Netcode;
using UnityEngine;
using SoulForest.Network;

namespace SoulForest.Combat
{
    // None = empty hands. Values are synced; append new weapons at the end.
    public enum WeaponKind : byte { None, Broadsword, Shortbow, Wand, Grimoire, Staff, Katana, HeavyBlade, Longbow, Swiftbow }

    public static class Weapons
    {
        public static CharacterClass ClassOf(WeaponKind kind) => kind switch
        {
            WeaponKind.Shortbow or WeaponKind.Longbow or WeaponKind.Swiftbow => CharacterClass.Archer,
            WeaponKind.Wand or WeaponKind.Grimoire or WeaponKind.Staff => CharacterClass.Mage,
            _ => CharacterClass.Knight,
        };

        public static WeaponKind StarterOf(CharacterClass character) => character switch
        {
            CharacterClass.Archer => WeaponKind.Shortbow,
            CharacterClass.Mage => WeaponKind.Staff,
            _ => WeaponKind.Broadsword,
        };

        public static string Name(WeaponKind kind) => kind switch
        {
            WeaponKind.Broadsword => "Doublesword", // Knight starter weapon
            WeaponKind.Katana => "Katana",
            WeaponKind.Shortbow => "Icebow",
            WeaponKind.HeavyBlade => "Ağır Kılıç",
            WeaponKind.Longbow => "Uzun Yay",
            WeaponKind.Swiftbow => "Seri Yay",
            WeaponKind.Wand => "Starwand",
            WeaponKind.Grimoire => "Stargrimoire",
            WeaponKind.Staff => "Frieren Asası",
            _ => "Silah yok",
        };

        public static string ClassName(CharacterClass character) => character switch
        {
            CharacterClass.Archer => "Archer",
            CharacterClass.Mage => "Mage",
            _ => "Knight",
        };

        internal static int NormalManaCost(WeaponKind kind) => kind switch
        {
            WeaponKind.Wand => 4,
            WeaponKind.Staff => 5,
            WeaponKind.Grimoire => 12,
            _ => 0
        };

        // Kodeks (main menu) texts. The Kodeks lists every WeaponKind / CharacterClass value, so a new weapon or class shows up
        // there by itself; give it its texts here (an empty text shows as "Açıklama henüz yok").
        public static string Attack(WeaponKind kind) => kind switch
        {
            WeaponKind.Broadsword => "Önündeki düşmanlara yakın vuruş (en az 2,5 m menzil).",
            WeaponKind.Katana => "Hızlı yakın vuruş.",
            WeaponKind.HeavyBlade => "Vuruş hasarı +%40, saldırı aralığı +%25.",
            WeaponKind.Longbow => "Basılı tutup bırak. Ok hasarı +%35, germe süresi +%20.",
            WeaponKind.Swiftbow => "Basılı tutup bırak. Germe süresi −%35, ok hasarı −%20.",
            WeaponKind.Shortbow => "Sol tıkla ger, bırakınca ateş et. Üç kademede hasar ve menzil artar. Sağ tıkla nişan al.",
            WeaponKind.Wand => "Dönen yıldız, 8 m içindeki ikinci düşmana sekerek %60 hasar verir.",
            WeaponKind.Grimoire => "Nişan noktasına gökten yıldız düşürür (3 m alan hasarı). Kitap saldırıda açılır.",
            WeaponKind.Staff => "Kırmızı taşta yüklenen ateş topu, çarptığı noktanın 2,4 m çevresine %40 hasar verir.",
            _ => "",
        };

        public static string Ability(WeaponKind kind) => kind switch
        {
            WeaponKind.Broadsword or WeaponKind.HeavyBlade => "Kasırga: 1,5 sn dönerek 2,5 m çevreye 360° alan hasarı; dönerken yürüyebilirsin. Bekleme 5 sn.",
            WeaponKind.Katana => "Basılı tut ve şarj et, bırakınca ani darbe + yere yayılan geniş kesik dalgası (7,5 m). Bekleme 5 sn.",
            WeaponKind.Shortbow or WeaponKind.Longbow or WeaponKind.Swiftbow => "Hızlı atış: 4 sn oklar mermi gibi hızlı uçar, menzil yarıya iner. Bekleme 4 sn.",
            WeaponKind.Wand => "Takımyıldız: Mana dolar, 1 sn sabit kalıp yakındaki düşmanlara üç yıldız fırlatırsın. Bekleme 10 sn.",
            WeaponKind.Grimoire or WeaponKind.Staff => "Mana dolumu: mana anında dolar, 1 sn hareket edemezsin. Bekleme 10 sn.",
            _ => "",
        };

        public static string Source(WeaponKind kind) =>
            StarterOf(ClassOf(kind)) == kind ? "Başlangıç silahı · elite düşmandan da düşer"
            : "Dükkân · Silahlar";

        public static string ClassRole(CharacterClass character) => character switch
        {
            CharacterClass.Archer => "Uzak menzilli, hareketli nişancı.",
            CharacterClass.Mage => "Mana harcayan büyücü; yetenekleri yetenek gücüyle büyür.",
            _ => "Yakın dövüşçü tank; kalkanla hasarı emer.",
        };

        public static string ClassAbility(CharacterClass character) => character switch
        {
            CharacterClass.Archer => "Rüzgâr koşusu: +%50 hareket hızı, bütün dash hakları dolar, dash 2 sn'de yenilenir (10 sn). Sonra 5 sn yavaşlarsın. Bekleme 15 sn.",
            CharacterClass.Mage => "Güçlenme: 8 sn verilen bütün hasar +%50, mana bedelleri +%30. Bekleme 12 sn.",
            _ => "Kalkan: 8 sn alınan hasar −%80, verilen hasar −%20. Bekleme 12 sn.",
        };
    }

    // Weapon lying on the ground: host-simulated rigidbody, everyone sees it. It carries the weapon's identity
    // and its E ready time (absolute server time, so the cooldown keeps running on the ground).
    // Host only: Take() is first come first served; the second request finds it already claimed.
    [RequireComponent(typeof(NetworkObject))]
    public sealed class WeaponPickup : NetworkBehaviour
    {
        [Tooltip("One child per WeaponKind (Doublesword, Shortbow, Wand, Grimoire, Staff, Katana); only the matching one is active.")]
        [SerializeField] GameObject broadswordVisual, shortbowVisual, wandVisual, grimoireVisual, staffVisual, katanaVisual;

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
            if (broadswordVisual != null) broadswordVisual.SetActive(current is WeaponKind.Broadsword or WeaponKind.HeavyBlade);
            if (katanaVisual != null) katanaVisual.SetActive(current == WeaponKind.Katana);
            if (shortbowVisual != null)
            {
                bool bow = current is WeaponKind.Shortbow or WeaponKind.Longbow or WeaponKind.Swiftbow;
                shortbowVisual.SetActive(bow);
                if (bow) BowVisual.Select(shortbowVisual.transform, current, true);
            }
            if (wandVisual != null) wandVisual.SetActive(current == WeaponKind.Wand);
            if (grimoireVisual != null) grimoireVisual.SetActive(current == WeaponKind.Grimoire);
            if (staffVisual != null) staffVisual.SetActive(current == WeaponKind.Staff);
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
