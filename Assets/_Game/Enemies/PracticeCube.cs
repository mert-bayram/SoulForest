using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using Walogamejam.Combat;

namespace Walogamejam.Enemies
{
    [RequireComponent(typeof(NetworkObject), typeof(NetworkTransform))]
    public sealed class PracticeCube : NetworkBehaviour, IKnightDamageTarget
    {
        [SerializeField, Min(.1f)] float speed = 4;
        [SerializeField, Min(1)] float health = 50;
        public ForestTargetSpawner Arena { private get; set; }
        MeshRenderer surface;
        MaterialPropertyBlock tint;
        float flashEnd;
        bool flashing;

        void Awake()
        {
            surface = GetComponent<MeshRenderer>();
            tint = new MaterialPropertyBlock();
        }

        void Update()
        {
            if (flashing && Time.time >= flashEnd)
            {
                surface.SetPropertyBlock(null);
                flashing = false;
            }
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || Arena == null) return;
            Vector3 here = transform.position;
            Vector3 nearest = here;
            float best = float.PositiveInfinity;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                var pos = client.PlayerObject.transform.position;
                pos.y = here.y;
                float distance = (pos - here).sqrMagnitude;
                if (distance >= best) continue;
                nearest = pos;
                best = distance;
            }
            if (float.IsPositiveInfinity(best) || best <= 1.1f * 1.1f) return;
            float step = Mathf.Min(speed * Time.fixedDeltaTime, Mathf.Sqrt(best) - 1.1f);
            if (Arena.TryGround(Vector3.MoveTowards(here, nearest, step), out var grounded))
                transform.position = grounded;
        }

        public void ReceiveKnightHit(float amount, ulong attacker)
        {
            if (!IsSpawned || !IsServer || amount <= 0) return;
            health -= amount;
            if (health <= 0) NetworkObject.Despawn();
            else FlashRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        void FlashRpc()
        {
            tint.SetColor("_BaseColor", Color.red);
            tint.SetColor("_EmissionColor", Color.red);
            surface.SetPropertyBlock(tint);
            flashEnd = Time.time + .16f;
            flashing = true;
        }
    }
}
