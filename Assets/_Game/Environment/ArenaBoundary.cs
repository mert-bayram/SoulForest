using UnityEngine;

namespace Walogamejam.Environment
{
    public sealed class ArenaBoundary : ScriptableObject
    {
        [Tooltip("Arena merkezi (dünya X ve Z koordinatları).")]
        public Vector2 center;
        [Min(1f)] public float radius = 50f;

        public Vector3 LimitMove(CharacterController player, Vector3 motion)
        {
            Vector3 end = player.transform.position + motion;
            Vector2 offset = new Vector2(end.x, end.z) - center;
            Vector2 allowed = Vector2.ClampMagnitude(offset, Mathf.Max(0f, radius - player.radius));
            motion.x += allowed.x - offset.x;
            motion.z += allowed.y - offset.y;
            return motion;
        }
    }
}
