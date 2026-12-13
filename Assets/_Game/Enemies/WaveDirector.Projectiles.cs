using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Walogamejam.Combat;

namespace Walogamejam.Enemies
{
    // Enemy projectiles: simulated on the host (no NetworkObject), every peer moves a local visual copy.
    // Slow and visible on purpose; a dashing or downed player is not hit (KnightCombat dash immunity).
    public sealed partial class WaveDirector
    {
        [Header("Enemy projectiles")]
        [Tooltip("Local visual only (no collider, no NetworkObject). Material from Assets/_Game/Materials/Runtime.")]
        [SerializeField] GameObject enemyProjectilePrefab;
        [Tooltip("Hit radius of an enemy projectile against a player body.")]
        [SerializeField, Min(.05f)] float projectileRadius = .25f;

        struct Shot { public int Id; public Vector3 Position, Direction; public float Speed, Remaining, Damage; }
        sealed class ShotView { public Transform Body; public Vector3 Direction; public float Speed, Remaining; }

        readonly List<Shot> shots = new();                       // host
        readonly Dictionary<int, ShotView> shotViews = new();    // every peer
        readonly List<int> finishedShots = new();
        int nextShotId;

        // Host: fire a projectile (RangedEnemy). damage already includes the wave multiplier.
        public void ServerFireProjectile(Vector3 origin, Vector3 direction, float speed, float range, float damage)
        {
            if (!IsServer || phase.Value == WavePhase.Defeat || direction.sqrMagnitude < .0001f) return;
            var shot = new Shot { Id = nextShotId++, Position = origin, Direction = direction.normalized, Speed = speed, Remaining = range, Damage = damage };
            shots.Add(shot);
            LaunchShotRpc(shot.Id, origin, shot.Direction, speed, range, Now);
        }

        void TickProjectiles(float dt)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var shot = shots[i];
                float step = Mathf.Min(shot.Speed * dt, shot.Remaining);
                var next = shot.Position + shot.Direction * step;
                bool stop = HitScenery(shot.Position, shot.Direction, step) || HitPlayer(shot.Position, next, shot.Damage);
                shot.Position = next;
                shot.Remaining -= step;
                if (stop || shot.Remaining <= 0)
                {
                    shots.RemoveAt(i);
                    StopShotRpc(shot.Id);
                }
                else shots[i] = shot;
            }
        }

        // Player body = vertical segment (feet + 0.3 .. feet + 1.5 m), radius 0.4 m.
        bool HitPlayer(Vector3 from, Vector3 to, float damage)
        {
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                var knight = client.PlayerObject != null ? client.PlayerObject.GetComponent<KnightCombat>() : null;
                if (knight == null || knight.IsDown) continue;
                var feet = knight.transform.position;
                if (SegmentDistance(from, to, feet + Vector3.up * .3f, feet + Vector3.up * 1.5f) > .4f + projectileRadius) continue;
                var movement = knight.GetComponent<Walogamejam.Player.PlayerMovement>();
                if (movement != null && movement.IsDashing) continue; // dashed through it
                knight.TakeDamage(damage);
                return true;
            }
            // Working turrets: vertical segment (base + 0.2 .. base + 1.4 m), radius 0.5 m.
            foreach (var turret in Turrets)
            {
                if (turret == null || !turret.IsTargetable) continue;
                var foot = turret.transform.position;
                if (SegmentDistance(from, to, foot + Vector3.up * .2f, foot + Vector3.up * 1.4f) > .5f + projectileRadius) continue;
                turret.TakeEnemyDamage(damage);
                return true;
            }
            return false;
        }

        static bool HitScenery(Vector3 from, Vector3 direction, float step)
        {
            foreach (var hit in Physics.RaycastAll(from, direction, step, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<EnemyBase>() == null && hit.collider.GetComponentInParent<KnightCombat>() == null && hit.collider.GetComponentInParent<Walogamejam.Turrets.Turret>() == null)
                    return true;
            return false;
        }

        // Closest distance between segments ab and cd (sampled along ab; steps are short).
        static float SegmentDistance(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            float best = float.PositiveInfinity;
            for (int i = 0; i <= 4; i++)
            {
                var p = Vector3.Lerp(a, b, i / 4f);
                var cd = d - c;
                float t = Mathf.Clamp01(Vector3.Dot(p - c, cd) / cd.sqrMagnitude);
                best = Mathf.Min(best, Vector3.Distance(p, c + cd * t));
            }
            return best;
        }

        void ServerClearProjectiles()
        {
            shots.Clear();
            ClearShotsRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        void LaunchShotRpc(int id, Vector3 origin, Vector3 direction, float speed, float range, double started)
        {
            if (enemyProjectilePrefab == null) return;
            float travelled = Mathf.Min(range, speed * Mathf.Max(0, (float)(Now - started)));
            var view = new ShotView
            {
                Body = Instantiate(enemyProjectilePrefab, origin + direction * travelled, Quaternion.LookRotation(direction)).transform,
                Direction = direction,
                Speed = speed,
                Remaining = range - travelled,
            };
            view.Body.name = "Witch fireball";
            WitchMagic.Ignite(view.Body);
            shotViews[id] = view;
        }

        [Rpc(SendTo.ClientsAndHost)]
        void StopShotRpc(int id)
        {
            if (!shotViews.TryGetValue(id, out var view)) return;
            if (view.Body != null) Destroy(view.Body.gameObject);
            shotViews.Remove(id);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ClearShotsRpc() => ClearShotViews();

        void ClearShotViews()
        {
            foreach (var view in shotViews.Values)
                if (view.Body != null) Destroy(view.Body.gameObject);
            shotViews.Clear();
        }

        void MoveShotViews(float dt)
        {
            if (shotViews.Count == 0) return;
            finishedShots.Clear();
            foreach (var pair in shotViews)
            {
                var view = pair.Value;
                if (view.Body == null) { finishedShots.Add(pair.Key); continue; }
                float step = Mathf.Min(view.Speed * dt, view.Remaining);
                view.Body.position += view.Direction * step;
                view.Remaining -= step;
                if (view.Remaining <= 0) finishedShots.Add(pair.Key);
            }
            foreach (var id in finishedShots)
            {
                if (shotViews[id].Body != null) Destroy(shotViews[id].Body.gameObject);
                shotViews.Remove(id);
            }
        }
    }
}
