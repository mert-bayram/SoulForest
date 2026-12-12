using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using Walogamejam.Network;

namespace Walogamejam.Combat
{
    // Carried weapon (GAME_DESIGN "Silahlar ve özel drop'lar"). One weapon in hand; only the own class's weapon can be held.
    // Picking one up adds it to the owned weapons (KnightCombat.WeaponShop.cs) and equips it; G drops the held one (no longer owned).
    // No weapon: no normal attack, no E, no Archer aim; Q (character ability) still works.
    // The weapon's E cooldown is slamReady (absolute server time): it moves into the pickup on drop and back on pick up.
    public partial class KnightCombat
    {
        [Header("Weapon pickup (G drop / F pick up)")]
        [Tooltip("Assets/_Game/Weapons/WeaponPickup.prefab; must be in DefaultNetworkPrefabs.")]
        [SerializeField] GameObject weaponPickupPrefab;
        [SerializeField, Min(.5f)] float pickupRange = 3f;
        [SerializeField, Min(0)] float dropThrowSpeed = 3f, dropLiftSpeed = 1.5f;

        readonly NetworkVariable<WeaponKind> weapon = new();
        InputAction dropAction, interactAction;

        public WeaponKind Weapon => weapon.Value;
        public bool HasWeapon => weapon.Value != WeaponKind.None && Weapons.ClassOf(weapon.Value) == Character;
        // Owner only: the pickup under the crosshair within reach (may be another class's weapon).
        public WeaponPickup LookedAtPickup { get; private set; }

        void InitializeWeapon()
        {
            if (IsServer)
            {
                // Lobby pick's weapon (e.g. Gandalf (Grimoire)); falls back to the class starter.
                var picked = GameSession.Instance != null ? GameSession.Instance.SpawnWeapon(OwnerClientId) : WeaponKind.None;
                weapon.Value = Weapons.ClassOf(picked) == Character && picked != WeaponKind.None ? picked : Weapons.StarterOf(Character);
                ServerResetWeapons(); // starter and lobby pick are owned (shop "Mevcut")
            }
            weapon.OnValueChanged += WeaponChanged;
            if (!IsOwner) return;
            var map = InputSystem.actions.FindActionMap("Player", true);
            dropAction = map.FindAction("Drop", true);
            interactAction = map.FindAction("Interact", true);
        }

        void ReleaseWeapon() => weapon.OnValueChanged -= WeaponChanged;

        void WeaponChanged(WeaponKind previous, WeaponKind current) => LoadoutChanged(Character, Character);

        bool Holds(CharacterClass selected, WeaponKind kind) => selected == Weapons.ClassOf(kind) && weapon.Value == kind;

        // Owner, every frame (cursor locked).
        void UpdateWeaponInput()
        {
            LookedAtPickup = IsDown ? null : FindLookedAtPickup();
            if (dropAction.WasPressedThisFrame()) DropWeaponRpc();
            else if (interactAction.WasPressedThisFrame() && LookedAtPickup != null && Weapons.ClassOf(LookedAtPickup.Kind) == Character)
                PickUpWeaponRpc(LookedAtPickup.NetworkObject);
        }

        WeaponPickup FindLookedAtPickup()
        {
            if (aimCamera == null) return null;
            var ray = new Ray(aimCamera.transform.position, aimCamera.transform.forward);
            WeaponPickup best = null;
            float bestScore = float.MaxValue;
            foreach (var hit in Physics.SphereCastAll(ray, .3f, pickupRange, ~0, QueryTriggerInteraction.Ignore))
            {
                var pickup = hit.collider.GetComponentInParent<WeaponPickup>();
                if (pickup == null || !pickup.IsSpawned) continue;
                var point = hit.distance > 0 ? hit.point : hit.collider.bounds.center;
                // Prefer what the crosshair is closest to; reject anything behind a wall.
                float score = Vector3.Cross(ray.direction, point - ray.origin).magnitude;
                if (score >= bestScore || Blocked(ray.origin, point, pickup.transform)) continue;
                best = pickup;
                bestScore = score;
            }
            return best;
        }

        bool Blocked(Vector3 from, Vector3 to, Transform pickup)
        {
            var delta = to - from;
            foreach (var hit in Physics.RaycastAll(from, delta.normalized, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(pickup)) return true;
            return false;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void DropWeaponRpc()
        {
            if (IsDown || !HasWeapon || SlamLocked || KatanaCharging || Spinning || pendingImpact) return;
            ServerDropWeapon();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void PickUpWeaponRpc(NetworkObjectReference target)
        {
            if (IsDown || SlamLocked || KatanaCharging || Spinning || pendingImpact || !target.TryGet(out var obj) || !obj.TryGetComponent<WeaponPickup>(out var pickup)) return;
            if (!pickup.Available || Weapons.ClassOf(pickup.Kind) != Character || aimCamera == null) return;
            if ((pickup.transform.position - aimCamera.transform.position).sqrMagnitude > (pickupRange + 1.5f) * (pickupRange + 1.5f)) return;
            var kind = pickup.Kind;
            double ready = pickup.AbilityReady;
            if (!pickup.ServerTake()) return; // somebody else was first
            ServerOwn(kind); // the held weapon stays owned (shop: equip it again from its card)
            weapon.Value = kind;
            slamReady.Value = ready;
        }

        // Host: throw the held weapon out of the hand as a networked pickup that keeps its E cooldown.
        void ServerDropWeapon()
        {
            var kind = weapon.Value;
            if (kind == WeaponKind.None) return;
            var forward = aimCamera != null ? aimCamera.transform.forward : transform.forward;
            var flat = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            if (flat.sqrMagnitude < .01f) flat = transform.forward;
            var start = transform.position + Vector3.up * 1.3f + flat * .6f;
            var velocity = flat * dropThrowSpeed + Vector3.up * dropLiftSpeed;
            WeaponPickup.ServerSpawn(weaponPickupPrefab, kind, slamReady.Value, start,
                Quaternion.LookRotation(flat) * Quaternion.Euler(0, 90, 0), velocity, Random.onUnitSphere * 3f);
            weapon.Value = WeaponKind.None;
            ownedWeapons.Value &= ~Bit(kind); // a dropped weapon is no longer owned (whoever picks it up owns it)
            if (quickShotEnd.Value > Now) quickShotEnd.Value = Now; // the bow's E effect leaves with the bow
        }
    }
}
