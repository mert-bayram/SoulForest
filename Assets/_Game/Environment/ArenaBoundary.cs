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
            return ClampPosition(end, player.radius) - player.transform.position;
        }

        public Vector3 ClampPosition(Vector3 end, float bodyRadius)
        {
            Vector2 offset = new Vector2(end.x, end.z) - center;
            Vector2 allowed = Vector2.ClampMagnitude(offset, Mathf.Max(0f, radius - bodyRadius));
            return new Vector3(center.x + allowed.x, end.y, center.y + allowed.y);
        }
    }
}
