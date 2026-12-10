using UnityEngine;

namespace Walogamejam.Combat
{
    // Drives the grip only. The imported model keeps its Blender axes and materials.
    public sealed class BroadswordMotion : MonoBehaviour
    {
        public const float SwingImpact = 0.16f;
        public const float SlamImpact = 0.38f;
        static readonly Vector3 Rest = new Vector3(35.939f, -15.243f, -7.807f);

        static readonly Vector3 RestPosition = new Vector3(-0.05f, -0.0571f, 0.06f);

        // FBX local Z (blade length) points along the grip's local Y.
        static Quaternion GripRotation(Vector3 angles, float bladeRoll) =>
            Quaternion.Euler(angles) * Quaternion.AngleAxis(bladeRoll, Vector3.up);

        public void Sample(bool slam, float elapsed)
        {
            float impact = slam ? SlamImpact : SwingImpact;
            float windup = slam ? 0.26f : 0.07f;
            float end = slam ? 0.95f : 0.44f;
            var raised = slam ? new Vector3(-60, 0, 12) : new Vector3(0, 15, -60);
            var follow = slam ? new Vector3(107, -8, 6) : new Vector3(58, -25, 65);
            var lift = slam ? new Vector3(-0.12f, 0.25f, 0.05f) : new Vector3(0.045f, 0.035f, 0);
            var strike = slam ? new Vector3(-0.12f, -0.12f, 0.20f) : new Vector3(-0.32f, 0.02f, 0.13f);
            var restRotation = GripRotation(Rest, 68f);
            float attackRoll = slam ? 87f : 33f;
            var raisedRotation = GripRotation(raised, attackRoll);
            var followRotation = GripRotation(follow, attackRoll);
            bool idle = elapsed < 0 || elapsed >= end;
            if (idle)
            {
                transform.SetLocalPositionAndRotation(RestPosition, restRotation);
                return;
            }
            if (elapsed < windup) Blend(RestPosition, lift, restRotation, raisedRotation, elapsed / windup);
            else if (elapsed < impact) Blend(lift, strike, raisedRotation, followRotation, (elapsed - windup) / (impact - windup));
            else Blend(strike, RestPosition, followRotation, restRotation, (elapsed - impact) / (end - impact));
        }

        void Blend(Vector3 from, Vector3 to, Quaternion fromRotation, Quaternion toRotation, float t)
        {
            t = Mathf.SmoothStep(0, 1, t);
            transform.SetLocalPositionAndRotation(Vector3.Lerp(from,to,t),
                Quaternion.Slerp(fromRotation, toRotation, t));
        }
    }
}
