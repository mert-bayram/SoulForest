using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Walogamejam.Economy;

namespace Walogamejam.Enemies
{
    public enum LootKind : byte { Gold, Xp }

    // Host-authoritative gold/XP drops. The host owns orb positions and pickups; every peer only animates
    // local primitive visuals (no NetworkObjects per orb). Collected value goes to PlayerWallet.ServerShare.
    public sealed partial class WaveDirector
    {
        [Header("Loot (balance TBD)")]
        [SerializeField, Min(1)] int orbsPerDrop = 2;
        [SerializeField, Min(1)] int bossOrbsPerDrop = 10;
        [SerializeField, Min(0)] float scatterRadius = 1.6f, bossScatterRadius = 4f;
        [Tooltip("A player (standing or down body) this close pulls the orb in.")]
        [SerializeField, Min(.1f)] float magnetRadius = 3.5f;
        [Tooltip("Orbs cannot be picked up while still flying out after the kill.")]
        [SerializeField, Min(0)] float settleSeconds = .5f;
        // Orb materials (Assets/_Game/Materials/Runtime) must be assigned here so the shaders are included in builds.
        [Tooltip("Transparent URP Unlit material with the gold coin texture (camera-facing quad).")]
        [SerializeField] Material goldOrbMaterial;
        [Tooltip("Transparent URP Unlit material with the XP souls texture (souls.png, camera-facing quad).")]
        [SerializeField] Material xpSpriteMaterial;
        [SerializeField, Min(.05f)] float xpSpriteSize = .7f; // souls.png: the face needs to read from a few metres
        [SerializeField, Min(.05f)] float goldSpriteSize = .55f; // the coin art has wide transparent margins

        struct Orb
        {
            public LootKind Kind;
            public float Amount;
            public Vector3 Position;
            public double ReadyAt;
            public ulong Killer; // client id; wave-end leftovers fly to this player (visual only)
        }

        readonly Dictionary<int, Orb> orbs = new();          // host
        readonly Dictionary<int, LootOrb> views = new();     // every peer
        readonly List<int> collectedIds = new();
        readonly List<ulong> collectedTargets = new();
        int nextOrbId;

        internal void DropEnemyLoot(Vector3 at, float xp, bool boss, ulong killer)
        {
            if (!IsServer || phase.Value != WavePhase.Active) return;
            int share = boss ? bossGoldPerPlayer : goldPerNormal;
            if (!boss && extraGoldDrops > 0)
            {
                share++;
                extraGoldDrops--;
            }
            DropLoot(at, share * wavePlayers, xp, boss, killer);
            RollRareDrop(at, boss, killer);
        }

        public void DropLoot(Vector3 at, float gold, float xp, bool boss, ulong killer)
        {
            if (!IsServer || phase.Value == WavePhase.Defeat) return;
            int perKind = boss ? bossOrbsPerDrop : orbsPerDrop;
            float radius = boss ? bossScatterRadius : scatterRadius;
            var ids = new List<int>();
            var kinds = new List<byte>();
            var landings = new List<Vector3>();
            AddOrbs(LootKind.Gold, gold, perKind, at, radius, killer, ids, kinds, landings);
            AddOrbs(LootKind.Xp, xp, perKind, at, radius, killer, ids, kinds, landings);
            if (ids.Count > 0) SpawnLootRpc(at, ids.ToArray(), kinds.ToArray(), landings.ToArray());
        }

        void AddOrbs(LootKind kind, float total, int count, Vector3 at, float radius, ulong killer, List<int> ids, List<byte> kinds, List<Vector3> landings)
        {
            if (total <= 0) return;
            for (int i = 0; i < count; i++)
            {
                var offset = Random.insideUnitCircle * radius;
                var landing = at + new Vector3(offset.x, 0, offset.y);
                if (!TryGround(landing, out landing, .25f)) landing = at;
                int id = nextOrbId++;
                orbs[id] = new Orb { Kind = kind, Amount = total / count, Position = landing, ReadyAt = Now + settleSeconds, Killer = killer };
                ids.Add(id);
                kinds.Add((byte)kind);
                landings.Add(landing);
            }
        }

        // Host, during the active wave: magnet pickup. Whoever pulls it, the value is split between all connected players.
        void TickLoot()
        {
            if (orbs.Count == 0) return;
            float gold = 0, xp = 0;
            collectedIds.Clear();
            collectedTargets.Clear();
            float magnetSqr = magnetRadius * magnetRadius;
            foreach (var pair in orbs)
            {
                if (Now < pair.Value.ReadyAt) continue;
                NetworkObject nearest = null;
                float best = magnetSqr;
                foreach (var client in NetworkManager.ConnectedClientsList)
                {
                    if (client.PlayerObject == null) continue;
                    float sqr = (client.PlayerObject.transform.position - pair.Value.Position).sqrMagnitude;
                    if (sqr > best) continue;
                    best = sqr;
                    nearest = client.PlayerObject;
                }
                if (nearest == null) continue;
                if (pair.Value.Kind == LootKind.Gold) gold += pair.Value.Amount;
                else xp += pair.Value.Amount;
                collectedIds.Add(pair.Key);
                collectedTargets.Add(nearest.NetworkObjectId);
            }
            if (collectedIds.Count == 0) return;
            foreach (int id in collectedIds) orbs.Remove(id);
            PlayerWallet.ServerShare(gold, xp);
            CollectLootRpc(collectedIds.ToArray(), collectedTargets.ToArray());
        }

        // Host, at wave end: everything left on the ground is collected and split equally (value unchanged).
        // Visually each orb flies to the player who killed its enemy; if that player left, to the nearest player.
        void ServerCollectAllLoot()
        {
            if (orbs.Count == 0) return;
            float gold = 0, xp = 0;
            collectedIds.Clear();
            collectedTargets.Clear();
            foreach (var pair in orbs)
            {
                var orb = pair.Value;
                if (orb.Kind == LootKind.Gold) gold += orb.Amount;
                else xp += orb.Amount;
                var target = NetworkManager.ConnectedClients.TryGetValue(orb.Killer, out var killer) && killer.PlayerObject != null
                    ? killer.PlayerObject
                    : NearestPlayer(orb.Position);
                if (target == null) continue; // nobody left to fly to; the view is cleared below
                collectedIds.Add(pair.Key);
                collectedTargets.Add(target.NetworkObjectId);
            }
            orbs.Clear();
            PlayerWallet.ServerShare(gold, xp);
            if (collectedIds.Count > 0) CollectLootRpc(collectedIds.ToArray(), collectedTargets.ToArray());
            ClearLootRpc(); // drops any view that had no target
        }

        NetworkObject NearestPlayer(Vector3 position)
        {
            NetworkObject nearest = null;
            float best = float.PositiveInfinity;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                float sqr = (client.PlayerObject.transform.position - position).sqrMagnitude;
                if (sqr >= best) continue;
                best = sqr;
                nearest = client.PlayerObject;
            }
            return nearest;
        }

        void ServerClearLoot()
        {
            orbs.Clear();
            ClearLootRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        void SpawnLootRpc(Vector3 origin, int[] ids, byte[] kinds, Vector3[] landings)
        {
            for (int i = 0; i < ids.Length; i++)
            {
                var kind = (LootKind)kinds[i];
                views[ids[i]] = LootOrb.Create(kind, kind == LootKind.Gold ? goldOrbMaterial : xpSpriteMaterial, origin, landings[i],
                    kind == LootKind.Gold ? goldSpriteSize : xpSpriteSize);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void CollectLootRpc(int[] ids, ulong[] targets)
        {
            var spawned = NetworkManager.SpawnManager.SpawnedObjects;
            for (int i = 0; i < ids.Length; i++)
            {
                if (!views.Remove(ids[i], out var view) || view == null) continue;
                view.FlyTo(spawned.TryGetValue(targets[i], out var target) ? target.transform : null);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ClearLootRpc() => ClearLootViews();

        /// <summary>Host: plays a sound at a point on every peer (for events whose own object is being despawned).</summary>
        public void BroadcastSound(Walogamejam.Audio.SoundId id, Vector3 at)
        {
            if (IsServer && IsSpawned) SoundRpc(id, at);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void SoundRpc(Walogamejam.Audio.SoundId id, Vector3 at) => Walogamejam.Audio.AudioManager.Play(id, at);

        void ClearLootViews()
        {
            foreach (var view in views.Values)
                if (view != null) Destroy(view.gameObject);
            views.Clear();
        }
    }
}
