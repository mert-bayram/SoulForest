using UnityEngine;

namespace Walogamejam.Combat
{
    // The FBX static pose is fully drawn. Fire immediately, then draw again for the next shot.
    public sealed class BowVisual : MonoBehaviour
    {
        [SerializeField] WeaponKind kind;
        [SerializeField] AnimationClip hold, release, draw;
        bool holding;

        public static BowVisual Select(Transform grip, WeaponKind selected, bool pickup = false)
        {
            BowVisual active = null;
            foreach (var bow in grip.GetComponentsInChildren<BowVisual>(true))
            {
                bool show = bow.kind == selected;
                bow.gameObject.SetActive(show);
                if (!show) continue;
                active = bow;
                bow.holding = false;
                if (pickup) bow.draw.SampleAnimation(bow.gameObject, 0);
                else bow.Pose(1);
            }
            return active;
        }

        public void Pose(float cycle)
        {
            if (cycle >= 1)
            {
                if (!holding) hold.SampleAnimation(gameObject, 0);
                holding = true;
                return;
            }
            holding = false;
            const float snap = .24f;
            if (cycle < snap) release.SampleAnimation(gameObject, release.length * Mathf.Max(0, cycle) / snap);
            else draw.SampleAnimation(gameObject, draw.length * (cycle - snap) / (1 - snap));
        }
    }
}
