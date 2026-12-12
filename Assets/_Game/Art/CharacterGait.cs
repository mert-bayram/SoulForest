using UnityEngine;
using Walogamejam.Combat;
using Walogamejam.Enemies;
using Walogamejam.Player;

namespace Walogamejam.Art
{
    // Pose the visual pivots from replicated movement; never move a gameplay collider.
    public sealed class CharacterGait : MonoBehaviour
    {
        Transform leftArm, rightArm, leftLeg, rightLeg, actor;
        PlayerAnimationState player;
        KnightCombat combat;
        EnemyBase enemy;
        Vector3 last, rest;
        float phase, amplitude, breath, attack;

        void Awake()
        {
            enemy = GetComponentInParent<EnemyBase>();
            player = GetComponentInParent<PlayerAnimationState>();
            combat = GetComponentInParent<KnightCombat>();
            actor = enemy != null ? enemy.transform : player.transform;
            leftArm = transform.Find("Left arm");
            rightArm = transform.Find("Right arm");
            leftLeg = transform.Find("Left leg");
            rightLeg = transform.Find("Right leg");
            rest = transform.localPosition;
            breath = Mathf.Repeat((GetEntityId().GetHashCode() & 1023) * .37f, 6.28f);
        }

        void OnEnable() => last = actor.position;

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            Vector3 delta = actor.position - last;
            last = actor.position;
            delta.y = 0;
            float distance = Mathf.Min(delta.magnitude, 12 * dt);
            bool down = combat != null && combat.IsDown;
            bool air = player != null && !player.IsGrounded && !down;
            float target = down || air ? 0 : Mathf.Clamp01(distance / (dt * 2.5f));
            amplitude = Mathf.MoveTowards(amplitude, target, dt * 9);
            float direction = Vector3.Dot(delta, actor.forward) < 0 ? -1 : 1;
            phase += direction * distance * (player != null ? 3.2f : 5);
            float swing = Mathf.Sin(phase) * amplitude;
            attack = Mathf.MoveTowards(attack, enemy != null && enemy.PreparingStrike ? 1 : 0, dt * 8);
            leftLeg.localRotation = Quaternion.Euler(air ? -24 : -32 * swing, 0, 0);
            rightLeg.localRotation = Quaternion.Euler(air ? 12 : 32 * swing, 0, 0);
            leftArm.localRotation = Quaternion.Euler(28 * swing - 28 * attack, 0, 0);
            rightArm.localRotation = Quaternion.Euler(-28 * swing - 65 * attack, 0, 0);
            float idle = down ? 0 : .009f * Mathf.Sin(Time.time * 2 + breath);
            transform.localPosition = rest + Vector3.up * (idle + Mathf.Abs(swing) * .026f);
        }
    }
}
