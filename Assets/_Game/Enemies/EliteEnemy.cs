using System.Collections.Generic;
using UnityEngine;
using Walogamejam.Combat;

namespace Walogamejam.Enemies
{
    // Elite (own type, not a scaled normal): walks to charge range, winds up with the warning tint (direction locked),
    // then dashes in a straight line and stops on the first standing player it rams (damage), standing still for a moment after.
    // On death it drops a random class's starter weapon as a pickup (GAME_DESIGN "Silahlar ve özel drop'lar").
    public sealed class EliteEnemy : EnemyBase
    {
        [Header("Elite charge (balance TBD)")]
        [SerializeField, Min(.5f)] float chargeRange = 7f;
        [SerializeField, Min(.1f)] float chargeWindup = .7f;
        [SerializeField, Min(1)] float chargeSpeed = 16f, chargeDistance = 9f;
        [Tooltip("Players this close to the elite's path during the charge are hit (on top of the body radius).")]
        [SerializeField, Min(0)] float chargeHitPadding = .5f;
        [Tooltip("Standing still after a charge (the opening to punish it).")]
        [SerializeField, Min(0)] float recoverSeconds = 1f;
        [SerializeField, Min(0)] float chargeCooldown = 2.5f;

        [Header("Weapon drop")]
        [Tooltip("Assets/_Game/Weapons/WeaponPickup.prefab (in DefaultNetworkPrefabs).")]
        [SerializeField] GameObject weaponPickupPrefab;

        enum State { Chase, Windup, Charge, Recover }
        State state;
        Vector3 chargeDir;
        float chargeLeft, stateEnd, nextCharge;
        readonly HashSet<IEnemyTarget> struck = new();

        protected override float WarningSeconds => chargeWindup;

        protected override void Think(Vector3 here, Vector3 push)
        {
            switch (state)
            {
                case State.Windup:
                    if (Now < strikeAt.Value) return;
                    strikeAt.Value = 0;
                    state = State.Charge;
                    chargeLeft = chargeDistance;
                    struck.Clear();
                    return;
                case State.Charge:
                    Charge(here);
                    return;
                case State.Recover:
                    if (Time.time >= stateEnd) state = State.Chase;
                    else if (push != Vector3.zero) MoveTo(here + push);
                    return;
            }

            var target = NearestTarget(out float distance);
            if (target == null)
            {
                if (push != Vector3.zero) MoveTo(here + push);
                return;
            }
            Vector3 goal = target.transform.position;
            goal.y = here.y;
            if (distance > .01f) transform.rotation = Quaternion.LookRotation(goal - here);
            if (distance <= chargeRange && Time.time >= nextCharge)
            {
                chargeDir = distance > .01f ? (goal - here) / distance : transform.forward;
                state = State.Windup;
                strikeAt.Value = Now + WarningSeconds; // warning tint on every peer
                return;
            }
            float step = Mathf.Min(moveSpeed * Time.fixedDeltaTime, Mathf.Max(0, distance - Radius - .6f));
            MoveTo(Vector3.MoveTowards(here, goal, step) + push);
        }

        void Charge(Vector3 here)
        {
            float step = Mathf.Min(chargeSpeed * Time.fixedDeltaTime, chargeLeft);
            chargeLeft -= step;
            // Off the arena ground (edge) ends the charge early; enemies are not pushed by separation mid-charge.
            if (!MoveTo(here + chargeDir * step, false)) chargeLeft = 0;
            // A ram: the charge stops on the first player it hits instead of carrying them along.
            if (HitAlongPath()) chargeLeft = 0;
            if (chargeLeft > 0) return;
            state = State.Recover;
            stateEnd = Time.time + recoverSeconds;
            nextCharge = stateEnd + chargeCooldown;
        }

        bool HitAlongPath()
        {
            bool hit = false;
            Vector3 here = transform.position;
            float reach = Radius + chargeHitPadding;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                var knight = client.PlayerObject != null ? client.PlayerObject.GetComponent<KnightCombat>() : null;
                if (knight == null || knight.IsDown || struck.Contains(knight)) continue;
                var feet = knight.transform.position;
                if (new Vector2(feet.x - here.x, feet.z - here.z).sqrMagnitude > reach * reach) continue;
                if (Mathf.Abs(feet.y - (here.y - HalfHeight)) > 1.8f) continue;
                struck.Add(knight);
                knight.TakeDamage(hitDamage);
                hit = true;
            }
            // Working turrets in the path are rammed too (no collider, same footprint test).
            if (Arena != null)
                foreach (var turret in Arena.Turrets)
                {
                    if (!IsAlive(turret) || struck.Contains(turret)) continue;
                    var foot = turret.transform.position;
                    if (new Vector2(foot.x - here.x, foot.z - here.z).sqrMagnitude > (reach + .3f) * (reach + .3f)) continue;
                    struck.Add(turret);
                    turret.TakeEnemyDamage(hitDamage);
                    hit = true;
                }
            return hit;
        }

        // Host: a random class's starter weapon pops out of the body.
        protected override void OnKilled(ulong attacker)
        {
            var kinds = new[] { WeaponKind.Broadsword, WeaponKind.Shortbow, WeaponKind.Wand };
            var kind = kinds[Random.Range(0, kinds.Length)];
            var toss = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward;
            WeaponPickup.ServerSpawn(weaponPickupPrefab, kind, 0, transform.position + Vector3.up * .5f,
                Quaternion.LookRotation(toss), toss * 1.5f + Vector3.up * 4f, Random.onUnitSphere * 4f);
        }
    }
}
