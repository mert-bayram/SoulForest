using UnityEngine;

namespace Walogamejam.Combat
{
    // Anything enemies may pick as a target and damage (host): standing players and working turrets.
    // transform.position is the feet / base on the ground.
    public interface IEnemyTarget
    {
        Transform transform { get; }
        bool IsTargetable { get; }
        // Height above the feet that ranged enemies aim at.
        float AimHeight { get; }
        // Projectiles pass through (dashing player).
        bool Dodging { get; }
        void TakeEnemyDamage(float amount);
    }
}
