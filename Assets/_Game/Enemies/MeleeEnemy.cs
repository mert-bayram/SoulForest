using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using Walogamejam.Combat;

namespace Walogamejam.Enemies
{
    // Host-simulated melee enemy: chases the nearest standing player and hits on a cooldown.
    [RequireComponent(typeof(NetworkObject), typeof(NetworkTransform))]
    public sealed class MeleeEnemy : NetworkBehaviour, IKnightDamageTarget
    {
        [Header("Prototype tuning (balance TBD)")]
        [SerializeField, Min(.1f)] float speed = 3.5f;
        [SerializeField, Min(1)] float health = 50;
        [SerializeField, Min(0)] float damage = 10;
        [SerializeField, Min(.1f)] float stopDistance = 1.1f, attackRange = 1.6f, attackCooldown = 1.2f;

        public WaveDirector Arena { private get; set; }
        MeshRenderer surface;
        MaterialPropertyBlock tint;
        float flashEnd, nextAttack;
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
            var target = NearestStanding(out float distance);
            if (target == null) return;
            Vector3 here = transform.position;
            Vector3 goal = target.transform.position;
            goal.y = here.y;
            if (distance > .01f) transform.rotation = Quaternion.LookRotation(goal - here);
            if (distance <= attackRange && Time.time >= nextAttack)
            {
                nextAttack = Time.time + attackCooldown;
                target.TakeDamage(damage);
                FlashRpc(new Color(1f, .55f, 0f));
            }
            if (distance <= stopDistance) return;
            float step = Mathf.Min(speed * Time.fixedDeltaTime, distance - stopDistance);
            if (Arena.TryGround(Vector3.MoveTowards(here, goal, step), out var grounded))
                transform.position = grounded;
        }

        KnightCombat NearestStanding(out float distance)
        {
            KnightCombat best = null;
            float bestSqr = float.PositiveInfinity;
            Vector3 here = transform.position;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                var knight = client.PlayerObject.GetComponent<KnightCombat>();
                if (knight == null || knight.IsDown) continue;
                var pos = knight.transform.position;
                pos.y = here.y;
                float sqr = (pos - here).sqrMagnitude;
                if (sqr >= bestSqr) continue;
                best = knight;
                bestSqr = sqr;
            }
            distance = best == null ? 0 : Mathf.Sqrt(bestSqr);
            return best;
        }

        public void ReceiveKnightHit(float amount, ulong attacker)
        {
            if (!IsSpawned || !IsServer || amount <= 0) return;
            MatchResults.AddDamage(attacker, Mathf.Min(amount, health)); // real health removed
            health -= amount;
            if (health <= 0) NetworkObject.Despawn();
            else FlashRpc(Color.red);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void FlashRpc(Color color)
        {
            tint.SetColor("_BaseColor", color);
            tint.SetColor("_EmissionColor", color);
            surface.SetPropertyBlock(tint);
            flashEnd = Time.time + .16f;
            flashing = true;
        }
    }
}
