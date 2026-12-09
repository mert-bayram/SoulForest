using System.Collections.Generic;
using UnityEngine;

namespace Walogamejam.Player
{
    /// <summary>Marks a player spawn position in the scene. Players pick one by client id.</summary>
    public class PlayerSpawnPoint : MonoBehaviour
    {
        static readonly List<PlayerSpawnPoint> All = new();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public static Transform Get(ulong clientId)
        {
            if (All.Count == 0)
                return null;
            All.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return All[(int)(clientId % (ulong)All.Count)].transform;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position + Vector3.up, 0.5f);
            Gizmos.DrawRay(transform.position + Vector3.up, transform.forward);
        }
    }
}
