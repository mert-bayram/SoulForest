using UnityEngine;

namespace Walogamejam.Enemies
{
    // Place on empty objects around the arena edge. If none exist, WaveDirector spawns on the ArenaBoundary ring.
    public sealed class EnemySpawnPoint : MonoBehaviour
    {
        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, .3f, .2f, .8f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * .5f, .5f);
        }
    }
}
