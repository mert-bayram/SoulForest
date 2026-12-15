using UnityEngine;

namespace SoulForest.Combat
{
    // The hold clip is fully drawn. The release clip retraces the draw in reverse.
    public sealed class BowVisual : MonoBehaviour
    {
        [SerializeField] WeaponKind kind;
        [SerializeField] AnimationClip hold, release, draw;
        float lastPose = -1f;

        public static BowVisual Select(Transform grip, WeaponKind selected, bool pickup = false)
        {
            BowVisual active = null;
            foreach (var bow in grip.GetComponentsInChildren<BowVisual>(true))
            {
                bool show = bow.kind == selected;
                bow.gameObject.SetActive(show);
                if (!show) continue;
                SampledAnimation.Prepare(bow.gameObject);
                active = bow;
                bow.lastPose = -1f;
                bow.Pose(0f);
            }
            return active;
        }

        public void Pose(float pull)
        {
            pull = Mathf.Clamp01(pull);
            if (pull == lastPose) return;
            lastPose = pull;
            if (pull >= 1f) hold.SampleAnimation(gameObject, 0);
            else draw.SampleAnimation(gameObject, draw.length * pull);
        }

        public void Release(float pull, float elapsed)
        {
            // A short draw starts partway into the return clip, without jumping to full tension.
            lastPose = -1f;
            float t = 1f - pull * (1f - Mathf.Clamp01(elapsed / .13f));
            release.SampleAnimation(gameObject, release.length * t);
        }
    }
}
