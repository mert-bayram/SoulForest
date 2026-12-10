using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Walogamejam.Environment;

namespace Walogamejam.Enemies
{
    public sealed class ForestTargetSpawner : MonoBehaviour
    {
        [SerializeField] ArenaBoundary boundary;
        [SerializeField] MeshCollider ground;
        [SerializeField] PracticeCube prefab;
        [SerializeField, Min(1)] int maxTargets = 4;
        [SerializeField, Min(.1f)] float spawnInterval = 2f;
        readonly List<PracticeCube> live = new();
        float nextSpawn;

        void Update()
        {
            var manager = NetworkManager.Singleton;
            if (manager == null || !manager.IsListening || !manager.IsServer || Time.time < nextSpawn) return;
            nextSpawn = Time.time + spawnInterval;
            live.RemoveAll(cube => cube == null || !cube.IsSpawned);
            if (live.Count >= maxTargets) return;
            foreach (var client in manager.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                float angle = Random.value * Mathf.PI * 2;
                var edge = boundary.center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * boundary.radius;
                if (!TryGround(new Vector3(edge.x, 0, edge.y), out var point)) return;
                var cube = Instantiate(prefab, point, Quaternion.identity);
                cube.Arena = this;
                cube.NetworkObject.Spawn(true);
                live.Add(cube);
                return;
            }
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
