using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Walogamejam.Combat;
using Walogamejam.Environment;
using Walogamejam.Network;

namespace Walogamejam.Enemies
{
    public enum WavePhase : byte { WaitingForPlayers, Active, Preparation, Defeat }

    // Host-authoritative wave flow. Scene object with NetworkObject; clients only read the synced state.
    public sealed class WaveDirector : NetworkBehaviour
    {
        [SerializeField] ArenaBoundary boundary;
        [SerializeField] MeshCollider ground;
        [SerializeField] MeleeEnemy prefab;

        [Header("Wave table (balance TBD)")]
        [SerializeField, Min(1)] int baseEnemies = 6;
        [SerializeField, Min(0)] int extraEnemiesPerWave = 2;
        [SerializeField, Min(1)] int groupSize = 3;
        [SerializeField, Min(.1f)] float groupInterval = 3f;
        [SerializeField, Min(1)] int maxAlive = 12;
        [Tooltip("Used when there is no GameSession (direct scene test).")]
        [SerializeField, Min(1)] int fallbackPrepSeconds = 20;

        public static WaveDirector Instance { get; private set; }

        readonly NetworkVariable<int> wave = new();
        readonly NetworkVariable<WavePhase> phase = new();
        readonly NetworkVariable<int> remaining = new();
        readonly NetworkVariable<double> phaseEnd = new();

        readonly List<MeleeEnemy> live = new();
        EnemySpawnPoint[] spawnPoints;
        int toSpawn;
        double nextGroup;

        public int Wave => wave.Value;
        public WavePhase Phase => phase.Value;
        public int EnemiesRemaining => remaining.Value;
        public float PrepRemaining => IsSpawned ? (float)System.Math.Max(0, phaseEnd.Value - Now) : 0;
        double Now => NetworkManager.ServerTime.Time;

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer) MatchResults.BeginMatch();
            spawnPoints = FindObjectsByType<EnemySpawnPoint>(FindObjectsInactive.Exclude);
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (!IsSpawned || !IsServer || phase.Value == WavePhase.Defeat) return;
            if (phase.Value != WavePhase.WaitingForPlayers && AllPlayersDown())
            {
                Defeat();
                return;
            }
            switch (phase.Value)
            {
                case WavePhase.WaitingForPlayers:
                    // First wave starts as soon as every connected client has its player in the arena; no extra prep.
                    if (AllPlayersPresent()) StartWave(1);
                    break;
                case WavePhase.Preparation:
                    if (Now >= phaseEnd.Value) StartWave(wave.Value + 1);
                    break;
                case WavePhase.Active:
                    TickActiveWave();
                    break;
            }
        }

        bool AllPlayersPresent()
        {
            var clients = NetworkManager.ConnectedClientsList;
            if (clients.Count == 0) return false;
            foreach (var client in clients)
                if (client.PlayerObject == null) return false;
            return true;
        }

        // Every connected player down (solo: at zero health) ends the match.
        bool AllPlayersDown()
        {
            int players = 0;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                var knight = client.PlayerObject != null ? client.PlayerObject.GetComponent<KnightCombat>() : null;
                if (knight == null) continue;
                if (!knight.IsDown) return false;
                players++;
            }
            return players > 0;
        }

        void Defeat()
        {
            phase.Value = WavePhase.Defeat;
            toSpawn = 0;
            foreach (var enemy in live)
                if (enemy != null && enemy.IsSpawned) enemy.NetworkObject.Despawn();
            live.Clear();
            remaining.Value = 0;
            var players = new List<(ulong, string)>();
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                var tag = client.PlayerObject != null ? client.PlayerObject.GetComponent<PlayerName>() : null;
                players.Add((client.ClientId, tag != null ? tag.Value : "Oyuncu " + (client.ClientId + 1)));
            }
            var result = MatchResults.Build(wave.Value, players);
            PublishResultRpc(result.WaveReached, result.Players);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void PublishResultRpc(int waveReached, PlayerMatchResult[] players)
        {
            MatchResults.Publish(new MatchResult { WaveReached = waveReached, Players = players });
        }

        void StartWave(int number)
        {
            wave.Value = number;
            phase.Value = WavePhase.Active;
            toSpawn = baseEnemies + extraEnemiesPerWave * (number - 1);
            remaining.Value = toSpawn;
            nextGroup = Now;
        }

        void TickActiveWave()
        {
            // Standing time counts only during active waves and only while not down.
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                var knight = client.PlayerObject != null ? client.PlayerObject.GetComponent<KnightCombat>() : null;
                if (knight != null && !knight.IsDown) MatchResults.AddStanding(client.ClientId, Time.deltaTime);
            }
            live.RemoveAll(enemy => enemy == null || !enemy.IsSpawned);
            if (toSpawn > 0 && Now >= nextGroup)
            {
                nextGroup = Now + groupInterval;
                int count = Mathf.Min(groupSize, toSpawn, maxAlive - live.Count);
                for (int i = 0; i < count; i++)
                    if (SpawnOne()) toSpawn--;
            }
            remaining.Value = toSpawn + live.Count;
            // Proposed end rule (GAME_DESIGN open question): every planned enemy spawned and killed.
            if (remaining.Value == 0) EndWave();
        }

        void EndWave()
        {
            phase.Value = WavePhase.Preparation;
            foreach (var client in NetworkManager.ConnectedClientsList)
                if (client.PlayerObject != null && client.PlayerObject.TryGetComponent<PlayerDownState>(out var downed))
                    downed.ServerRevive();
            int seconds = GameSession.Instance != null ? GameSession.Instance.WaveInterval : fallbackPrepSeconds;
            phaseEnd.Value = Now + seconds;
        }

        bool SpawnOne()
        {
            Vector3 origin;
            if (spawnPoints != null && spawnPoints.Length > 0)
                origin = spawnPoints[Random.Range(0, spawnPoints.Length)].transform.position;
            else
            {
                float angle = Random.value * Mathf.PI * 2;
                var edge = boundary.center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * boundary.radius;
                origin = new Vector3(edge.x, 0, edge.y);
            }
            origin += new Vector3(Random.Range(-1.5f, 1.5f), 0, Random.Range(-1.5f, 1.5f));
            if (!TryGround(origin, out var point)) return false;
            var enemy = Instantiate(prefab, point, Quaternion.identity);
            enemy.Arena = this;
            enemy.NetworkObject.Spawn(true);
            live.Add(enemy);
            return true;
        }

        public bool TryGround(Vector3 position, out Vector3 center)
        {
            var bounds = ground.bounds;
            position.y = bounds.max.y + 1;
            if (ground.Raycast(new Ray(position, Vector3.down), out var hit, bounds.size.y + 2))
            {
                center = hit.point + Vector3.up * .5f;
                return true;
            }
            center = default;
            return false;
        }
    }
}
