using UnityEngine;

namespace SoulForest.Combat
{
    internal static class SampledAnimation
    {
        // Non-legacy SampleAnimation needs an Animator on the exact sampling root
        // in a player build, even when the Editor can sample the same FBX without it.
        internal static void Prepare(GameObject root)
        {
            if (!root.TryGetComponent<Animator>(out var animator))
                animator = root.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.enabled = true;
        }
    }
}
