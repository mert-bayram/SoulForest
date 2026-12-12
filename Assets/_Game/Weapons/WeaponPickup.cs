using Unity.Netcode;
using UnityEngine;
using Walogamejam.Network;

namespace Walogamejam.Combat
{
    // None = empty hands. Values are synced; append new weapons at the end.
    public enum WeaponKind : byte { None, Broadsword, Shortbow, Wand, Grimoire, Staff, Katana }

    public static class Weapons
    {
        public static CharacterClass ClassOf(WeaponKind kind) => kind switch
        {
            WeaponKind.Shortbow => CharacterClass.Archer,
            WeaponKind.Wand or WeaponKind.Grimoire or WeaponKind.Staff => CharacterClass.Mage,
            _ => CharacterClass.Knight,
        };

        public static WeaponKind StarterOf(CharacterClass character) => character switch
        {
            CharacterClass.Archer => WeaponKind.Shortbow,
            CharacterClass.Mage => WeaponKind.Wand,
            _ => WeaponKind.Broadsword,
        };

        public static string Name(WeaponKind kind) => kind switch
        {
            WeaponKind.Broadsword => "Doublesword", // enum name kept for the contract; Knight starter weapon
            WeaponKind.Katana => "Katana",
            WeaponKind.Shortbow => "Shortbow",
            WeaponKind.Wand => "Starwand",
            WeaponKind.Grimoire => "Stargrimoire",
            WeaponKind.Staff => "Asa",
            _ => "Silah yok",
        };

        public static string ClassName(CharacterClass character) => character switch
        {
            CharacterClass.Archer => "Archer",
            CharacterClass.Mage => "Mage",
            _ => "Knight",
        };
    }

    // Weapon lying on the ground: host-simulated rigidbody, everyone sees it. It carries the weapon's identity
    // and its E ready time (absolute server time, so the cooldown keeps running on the ground).
    // Host only: Take() is first come first served; the second request finds it already claimed.
    [RequireComponent(typeof(NetworkObject))]
    public sealed class WeaponPickup : NetworkBehaviour
    {
        [Tooltip("One child per WeaponKind (Broadsword/Doublesword, Shortbow, Wand, Grimoire, Staff, Katana); only the matching one is active.")]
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
            if (broadswordVisual != null) broadswordVisual.SetActive(current == WeaponKind.Broadsword);
            if (katanaVisual != null) katanaVisual.SetActive(current == WeaponKind.Katana);
            if (shortbowVisual != null) shortbowVisual.SetActive(current == WeaponKind.Shortbow);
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
