using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using SoulForest.Combat;
using SoulForest.Economy;
using SoulForest.Environment;
using SoulForest.Network;

namespace SoulForest.Enemies
{
    public enum WavePhase : byte { WaitingForPlayers, Active, Preparation, Defeat }

    // Host-authoritative wave flow. Scene object with NetworkObject; clients only read the synced state.
    public sealed partial class WaveDirector : NetworkBehaviour
    {
        [SerializeField] ArenaBoundary boundary;
        [SerializeField] MeshCollider ground;
        [SerializeField] MeleeEnemy prefab;
        [SerializeField] RangedEnemy rangedPrefab;
        [SerializeField] EliteEnemy elitePrefab;
        [SerializeField] FlyingEye flyingEyePrefab;

        [Header("Wave table (balance TBD)")]
        [Tooltip("Normal enemies in wave 1 (one player); grows by countGrowthPerWave every wave.")]
        [SerializeField, Min(1)] int baseEnemies = 6;
        [Tooltip("Linear growth as a fraction of the opening wave, capped at six times the opening count.")]
        [SerializeField, Min(0)] float countGrowthPerWave = .15f;
        [SerializeField, Min(1)] int groupSize = 3;
        [SerializeField, Min(.1f)] float groupInterval = 3f;
        [SerializeField, Min(1)] int maxAlive = 12;
        [Tooltip("First wave that mixes ranged enemies into the normal groups.")]
        [SerializeField, Min(1)] int rangedFromWave = 2;
        [Tooltip("Share of the wave's normal enemies that are ranged (fixed at wave start, spread randomly across groups).")]
        [SerializeField, Range(0, 1)] float rangedShare = .35f;
        [Header("Uçan Göz (balance TBD)")]
        [Tooltip("First wave with flying eyes (at least one from then on).")]
        [SerializeField, Min(1)] int flyingEyeFromWave = 1;
        [Tooltip("Eye target relative to the original normal count. Extra eyes increase the wave total.")]
        [SerializeField, Range(0, 1)] float flyingEyeShare = .30f;
        [SerializeField, Range(0, 1)] float flyingEyeSharePerWave = .02f;
        [SerializeField, Range(0, 1)] float flyingEyeMaxShare = .40f;
        [Header("Elites: Süvari Hayalet (balance TBD)")]
        [Tooltip("First wave with elites.")]
        [SerializeField, Min(1)] int eliteFromWave = 4;
        [Tooltip("Elites per wave from eliteFromWave on (one joins each group spawn until done).")]
        [SerializeField, Min(0)] int elitesPerWave = 1;
        [Tooltip("Elite count x (1 + this x (players - 1)), rounded.")]
        [SerializeField, Min(0)] float elitesPerExtraPlayer = .5f;
        [Tooltip("Used when there is no GameSession (direct scene test).")]
        [SerializeField, Min(1)] int fallbackPrepSeconds = 20;

        [Header("Boss waves")]
        [Tooltip("Every Nth wave is a boss wave (5, 10, 15...): only the boss comes; its death ends the wave at once.")]
        [SerializeField, Min(1)] int bossEvery = 5;

        [Header("Wave growth (after each boss wave: 6, 11, 16...; cumulative)")]
        [SerializeField, Min(1)] float healthGrowth = 1.2f;
        [SerializeField, Min(1)] float damageGrowth = 1.1f;

        [Header("Move speed growth (every wave, bosses included)")]
        [Tooltip("Enemy move speed x (1 + this)^(wave - 1). 0.04 = +4% per wave.")]
        [SerializeField, Min(0)] float speedGrowthPerWave = .04f;
        [Tooltip("Move speed cap as a share of the player's base run speed, so a player can always run away. A type with its own cap (EnemyBase ownSpeedCap, e.g. a hound) ignores it. Charges and rushes are attacks, not moves: not capped.")]
        [SerializeField, Range(.1f, 2)] float speedCapOfPlayerRun = .95f;
        [Tooltip("Player base run speed used when no player is connected yet (else read from PlayerMovement).")]
        [SerializeField, Min(1)] float fallbackPlayerRunSpeed = 9f;

        [Header("Player count scaling (per player beyond the first; fixed for the wave)")]
        [Tooltip("Normal enemy count x (1 + this x (players - 1)).")]
        [SerializeField, Min(0)] float normalCountPerExtraPlayer = .5f;
        [Tooltip("Boss health x (1 + this x (players - 1)).")]
        [SerializeField, Min(0)] float bossHealthPerExtraPlayer = .75f;

        public static WaveDirector Instance { get; private set; }

        readonly NetworkVariable<int> wave = new();
        readonly NetworkVariable<WavePhase> phase = new();
        readonly NetworkVariable<int> remaining = new();
        readonly NetworkVariable<double> phaseEnd = new();
        readonly NetworkVariable<bool> bossWave = new();

        readonly List<EnemyBase> live = new();
        EnemySpawnPoint[] spawnPoints;
        int toSpawn, rangedToSpawn, eliteToSpawn, eyeToSpawn;
        double nextGroup;
        bool bossPending;
        EnemyBase boss; // host: this boss wave's boss once spawned
        int wavePlayers = 1;
        int goldPerNormal, extraGoldDrops, bossGoldPerPlayer;
        float waveHealthMul = 1, waveDamageMul = 1, waveBossHealthMul = 1, waveSpeedMul = 1, waveSpeedCap = float.PositiveInfinity;

        public int Wave => wave.Value;
        public WavePhase Phase => phase.Value;
        public int EnemiesRemaining => remaining.Value;
        public bool IsBossWave => bossWave.Value;
        // Host: enemies currently alive (used by EnemyBase separation). May contain despawned entries until the next tick.
        public IReadOnlyList<EnemyBase> LiveEnemies => live;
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
            ClearLootViews();
            ClearShotViews();
        }

        void Update()
        {
            if (!IsSpawned) return;
            MoveShotViews(Time.deltaTime);
            if (!IsServer) return;
            TransferExpired();
            if (phase.Value == WavePhase.Preparation && Time.unscaledTime >= nextBackup) Checkpoint(wave.Value, true);
            TickVotes();
            if (phase.Value == WavePhase.Defeat) return;
            TickProjectiles(Time.deltaTime);
            if (phase.Value != WavePhase.WaitingForPlayers && AllPlayersDown())
            {
                Defeat();
                return;
            }
            if (IsHost && (phase.Value == WavePhase.Active || phase.Value == WavePhase.Preparation))
                CheckBossShortcut();
            switch (phase.Value)
            {
                case WavePhase.WaitingForPlayers:
                    // First wave starts as soon as every connected client has its player in the arena; no extra prep.
                    if (AllPlayersPresent() && (!GameSession.Instance || !GameSession.Instance.WaitForPeers)) BeginRun();
                    break;
                case WavePhase.Preparation:
                    if (Now >= phaseEnd.Value || ServerAllReady()) StartWave(wave.Value + 1);
                    break;
                case WavePhase.Active:
                    TickActiveWave();
                    break;
            }
        }

        int bossCode;
        float lastDigitAt;

        // Secret host shortcut. Read key edges so holding a zero cannot enter both zeros.
        void CheckBossShortcut()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            for (int digit = 0; digit <= 9; digit++)
            {
                var top = digit == 0 ? Key.Digit0 : Key.Digit1 + (digit - 1);
                if (!keyboard[top].wasPressedThisFrame && !keyboard[Key.Numpad0 + digit].wasPressedThisFrame) continue;
                if (Time.unscaledTime - lastDigitAt > 3f) bossCode = 0;
                lastDigitAt = Time.unscaledTime;
                bossCode = (bossCode % 1000) * 10 + digit;
                if (bossCode != 2007) continue;

                bossCode = 0;
                foreach (var enemy in live)
                    if (enemy != null && enemy.IsSpawned) enemy.NetworkObject.Despawn();
                live.Clear();
                ServerClearProjectiles();
                ServerCollectAllLoot();
                StartWave(5);
                return;
            }
        }

        float waitDeadline;

        bool AllPlayersPresent()
        {
            var clients = NetworkManager.ConnectedClientsList;
            if (clients.Count == 0) return false;
            if (waitDeadline == 0) waitDeadline = Time.realtimeSinceStartup + 35f;
            bool ready = true;
            for (int i = clients.Count - 1; i >= 0; i--)
            {
                var client = clients[i];
                if (client.PlayerObject != null) continue;
                ready = false;
                if (Time.realtimeSinceStartup < waitDeadline || !GameSession.Instance) continue;
                if (client.ClientId == NetworkManager.LocalClientId)
                {
                    GameSession.Instance.AbortLoading();
                    return false;
                }
                GameSession.Instance.DropUnloaded(client.ClientId);
            }
            return ready;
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
            eliteToSpawn = 0;
            foreach (var enemy in live)
                if (enemy != null && enemy.IsSpawned) enemy.NetworkObject.Despawn();
            live.Clear();
            bossPending = false;
            remaining.Value = 0;
            ServerClearLoot();
            ServerClearProjectiles();
            var players = new List<(ulong, string)>();
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                var tag = client.PlayerObject != null ? client.PlayerObject.GetComponent<PlayerName>() : null;
                players.Add((client.ClientId, tag != null ? tag.Value : L10n.T("Oyuncu ") + (client.ClientId + 1)));
            }
            var result = MatchResults.Build(wave.Value, players);
            PublishResultRpc(result.WaveReached, result.Players);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void PublishResultRpc(int waveReached, PlayerMatchResult[] players)
        {
            GameSession.Instance?.MatchEnded();
            MatchResults.Publish(new MatchResult { WaveReached = waveReached, Players = players });
        }

        void StartWave(int number) => StartWave(number, false);

        void StartWave(int number, bool resuming)
        {
            if (number == 1 && !resuming)
            {
                PlayerWallet.ServerResetAll();
                PlayerProgression.ServerResetAll(); // after the wallet: re-applies permanent gold/XP multipliers
                ServerResetBank();
                ServerClearTurrets();
            }
            foreach (var client in NetworkManager.ConnectedClientsList)
                client.PlayerObject?.GetComponent<PlayerWallet>()?.ServerClearGamble(); // Resolve pending paid deals.
            // Difficulty is fixed for the whole wave; recomputed next wave from the connected player count.
            Checkpoint(number, false);
            int players = Mathf.Max(1, CountPlayers());
            int growthSteps = (number - 1) / bossEvery; // 1-5: 0, 6-10: 1, 11-15: 2 ...
            waveHealthMul = Mathf.Pow(healthGrowth, growthSteps);
            waveDamageMul = Mathf.Pow(damageGrowth, growthSteps);
            waveBossHealthMul = 1 + bossHealthPerExtraPlayer * (players - 1);
            waveSpeedMul = Mathf.Pow(1 + speedGrowthPerWave, number - 1);
            waveSpeedCap = speedCapOfPlayerRun * PlayerRunSpeed();
            bool isBoss = number % bossEvery == 0;
            wavePlayers = players;
            float countScale = 1 + normalCountPerExtraPlayer * (players - 1);
            float normals = baseEnemies * Mathf.Min(6f, 1f + countGrowthPerWave * (number - 1)) * countScale;
            int augmentElites = ApplyTeamAugments(number, ref normals);
            if (isBoss) { normals = 0; augmentElites = 0; } // boss waves: only the boss

            RestorePlayersForWave(); // after the final deal and stat shuffle, including the boss shortcut
            readyIds.Clear(); // ready resets every wave
            wave.Value = number;
            phase.Value = WavePhase.Active;
            bossWave.Value = isBoss;
            bossPending = isBoss;
            boss = null;
            toSpawn = Mathf.RoundToInt(normals);
            eliteToSpawn = !isBoss && number >= eliteFromWave && elitePrefab != null
                ? Mathf.RoundToInt(elitesPerWave * (1 + elitesPerExtraPlayer * (players - 1))) : 0;
            eliteToSpawn += augmentElites; // Kurt Çağrısı: from wave 1 on
            rangedToSpawn = number >= rangedFromWave && rangedPrefab != null ? Mathf.RoundToInt(toSpawn * rangedShare) : 0;
            eyeToSpawn = 0;
            if (number >= flyingEyeFromWave && flyingEyePrefab != null && toSpawn > 0)
            {
                float share = Mathf.Min(flyingEyeMaxShare, flyingEyeShare + flyingEyeSharePerWave * (number - flyingEyeFromWave));
                // Preserve the original ground roster. Only the old eye quota came out of the normal pool.
                float originalShare = Mathf.Min(.30f, .08f + .03f * (number - flyingEyeFromWave));
                int originalEyes = Mathf.Clamp(Mathf.RoundToInt(toSpawn * originalShare), 1, toSpawn - rangedToSpawn);
                eyeToSpawn = Mathf.Max(originalEyes, Mathf.RoundToInt(toSpawn * share));
                toSpawn += eyeToSpawn - originalEyes;
            }
            int budget = 1000 + 200 * (number - 1);
            bossGoldPerPlayer = isBoss ? (toSpawn == 0 ? budget : budget / 2) : 0;
            int normalBudget = budget - bossGoldPerPlayer;
            int recipients = Mathf.Max(1, toSpawn + eliteToSpawn);
            goldPerNormal = normalBudget / recipients;
            extraGoldDrops = normalBudget % recipients;
            remaining.Value = toSpawn + eliteToSpawn + (isBoss ? 1 : 0);
            nextGroup = Now;
        }

        // Base run speed of the players' class (no stat/augment bonus): the reference for the wave's enemy speed cap.
        float PlayerRunSpeed()
        {
            foreach (var client in NetworkManager.ConnectedClientsList)
                if (client.PlayerObject != null && client.PlayerObject.TryGetComponent<SoulForest.Player.PlayerMovement>(out var move))
                    return move.DefaultRunSpeed;
            return fallbackPlayerRunSpeed;
        }

        /// <summary>Host: the point kept inside the arena circle (flying enemies; height unchanged).</summary>
        public Vector3 ClampToArena(Vector3 point, float radius) => boundary.ClampPosition(point, radius);

        /// <summary>Host: this wave's enemy move speed cap (m/s).</summary>
        public float WaveSpeedCap => waveSpeedCap;

        int CountPlayers()
        {
            int n = 0;
            foreach (var client in NetworkManager.ConnectedClientsList)
                if (client.PlayerObject != null) n++;
            return n;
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
            if (bossWave.Value && !bossPending && (boss == null || !boss.IsSpawned))
            {
                BossDefeated();
                return;
            }
            // Boss arrives first; normal groups follow one interval later.
            if (bossPending)
            {
                if (SpawnOne(true)) bossPending = false;
                nextGroup = Now + groupInterval;
            }
            else if ((toSpawn > 0 || eliteToSpawn > 0) && Now >= nextGroup)
            {
                nextGroup = Now + groupInterval;
                if (eliteToSpawn > 0 && live.Count < maxAlive && SpawnEnemy(elitePrefab, false)) eliteToSpawn--;
                int count = Mathf.Min(groupSize + wavePlayers - 1, toSpawn, maxAlive - live.Count);
                for (int i = 0; i < count; i++)
                    if (SpawnOne(false)) toSpawn--;
            }
            TickLoot();
            TickSwaps();
            remaining.Value = toSpawn + eliteToSpawn + live.Count + (bossPending ? 1 : 0);
            // Proposed end rule (GAME_DESIGN open question): every planned enemy spawned and killed.
            if (remaining.Value == 0) EndWave();
        }

        // The boss dropped its loot. Clear remaining enemies without loot and end the wave immediately.
        void BossDefeated()
        {
            toSpawn = rangedToSpawn = eliteToSpawn = eyeToSpawn = 0;
            foreach (var enemy in live)
                if (enemy != null && enemy.IsSpawned) enemy.NetworkObject.Despawn();
            live.Clear();
            boss = null;
            remaining.Value = 0;
            EndWave();
        }

        void RestorePlayersForWave()
        {
            foreach (var player in away.Values) player.hp = float.MaxValue;
            foreach (var client in NetworkManager.ConnectedClientsList)
                if (client.PlayerObject != null && client.PlayerObject.TryGetComponent<PlayerDownState>(out var state))
                    state.ServerRestoreForWave();
        }

        void EndWave()
        {
            phase.Value = WavePhase.Preparation;
            ServerClearProjectiles();
            ServerCollectAllLoot(); // leftovers are auto-collected and split at wave end
            PlayerProgression.ServerAwardAll(); // one skill point per level gained this wave
            RestorePlayersForWave();
            int seconds = GameSession.Instance != null ? GameSession.Instance.WaveInterval : fallbackPrepSeconds;
            phaseEnd.Value = Now + seconds;
            Checkpoint(wave.Value, true);
        }

        bool SpawnOne(bool isBoss)
        {
            // Ranged and flying picks are spread randomly over the wave so groups come mixed; the totals stay exact.
            float roll = Random.value * Mathf.Max(1, toSpawn);
            bool ranged = !isBoss && rangedToSpawn > 0 && roll < rangedToSpawn;
            bool eye = !isBoss && !ranged && eyeToSpawn > 0 && roll < rangedToSpawn + eyeToSpawn;
            EnemyBase pick = ranged ? rangedPrefab : eye ? flyingEyePrefab : prefab;
            if (!SpawnEnemy(pick, isBoss)) return false;
            if (ranged) rangedToSpawn--;
            if (eye) eyeToSpawn--;
            return true;
        }

        bool SpawnEnemy(EnemyBase enemyPrefab, bool isBoss)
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
            EnemyBase enemy = Instantiate(enemyPrefab, origin, Quaternion.identity);
            enemy.Configure(isBoss, waveHealthMul, waveDamageMul, waveBossHealthMul, waveSpeedMul, waveSpeedCap);
            if (!TryEnemyPosition(origin, enemy, out var point))
            {
                Destroy(enemy.gameObject);
                return false;
            }
            enemy.transform.position = point;
            enemy.Arena = this;
            enemy.NetworkObject.Spawn(true);
            live.Add(enemy);
            if (isBoss) boss = enemy;
            return true;
        }

        readonly Collider[] bodyOverlaps = new Collider[48];
        readonly RaycastHit[] pathHits = new RaycastHit[48];

        internal bool TryEnemyPosition(Vector3 requested, EnemyBase enemy, out Vector3 center, bool teleport = false)
        {
            float radius = enemy.Radius;
            if (!TryGround(boundary.ClampPosition(requested, radius), out center, enemy.HalfHeight))
                return false;
            float probeRadius = Mathf.Min(radius, enemy.HalfHeight);
            Vector3 cap = Vector3.up * (enemy.HalfHeight - probeRadius);
            int count = Physics.OverlapCapsuleNonAlloc(center - cap, center + cap, probeRadius, bodyOverlaps,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == bodyOverlaps.Length) return false;
            for (int i = 0; i < count; i++)
                if (BlocksEnemy(bodyOverlaps[i])) return false;
            if (teleport || !enemy.IsSpawned) return true;
            Vector3 start = enemy.transform.position;
            Vector3 travel = center - start;
            if (travel.sqrMagnitude < .0000001f) return false;
            count = Physics.CapsuleCastNonAlloc(start - cap, start + cap, probeRadius,
                travel.normalized, pathHits, travel.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == pathHits.Length) return false;
            for (int i = 0; i < count; i++)
                if (BlocksEnemy(pathHits[i].collider)) return false;
            return true;
        }

        bool BlocksEnemy(Collider obstacle) =>
            obstacle != ground && obstacle.GetComponentInParent<NetworkObject>() == null;

        public bool TryGround(Vector3 position, out Vector3 center) => TryGround(position, out center, .5f);

        public bool TryGround(Vector3 position, out Vector3 center, float halfHeight)
        {
            var bounds = ground.bounds;
            position.y = bounds.max.y + 1;
            if (ground.Raycast(new Ray(position, Vector3.down), out var hit, bounds.size.y + 2))
            {
                center = hit.point + Vector3.up * halfHeight;
                return true;
            }
            center = default;
            return false;
        }
    }
}
