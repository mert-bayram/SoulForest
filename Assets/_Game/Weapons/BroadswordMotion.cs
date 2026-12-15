using UnityEngine;

namespace SoulForest.Combat
{
    // Slam = Greatsword's overhead area slam; KatanaSlash = Katana's right-cocked diagonal snap slash.
    public enum SwordStrike : byte { LeftCut, RightCut, Thrust, Slam, KatanaSlash }

    // Drives the Knight weapon grip (Greatsword starter & shop Katana share this grip; class name kept for contract).
    public sealed class BroadswordMotion : MonoBehaviour
    {
        public const float SwingImpact = 0.16f;
        public const float SlamWindup = 0.26f;
        public const float SlamImpact = 0.38f;
        public const float KatanaWindup = 0.24f;
        public const float KatanaImpact = 0.32f;

        static readonly Vector3 Rest = new Vector3(35.939f, -15.243f, -7.807f);
        static readonly Vector3 RestPosition = new Vector3(.06f, -.09f, .05f);
        const float KatanaRoll = 33f;
        static readonly Vector3 KatanaRaised = new Vector3(14, 24, -64);
        static readonly Vector3 KatanaLift = new Vector3(0.06f, 0.05f, 0.05f);

        // Blade axis points along the grip's local Y.
        static Quaternion GripRotation(Vector3 angles, float bladeRoll) =>
            Quaternion.Euler(angles) * Quaternion.AngleAxis(bladeRoll, Vector3.up);

        // Grip the curved shaft 1.28 m up the imported mesh. The camera socket
        // moves the palm, and the head swings around it at the FBX's own radius.
        public static readonly Vector3 ScytheHand = new(.18f, .28f, 0);
        public const float ScytheImpact = .22f;
        public const float ScytheEnd = .54f;
        static readonly Vector3 ScytheRest = new(.055f, .045f, .335f);
        static readonly Vector3 RestShaft = new(.52f, .69f, .55f);
        static readonly Quaternion ScytheIdle = Quaternion.LookRotation(
            Vector3.Cross(new Vector3(.79f, -.19f, -.57f), RestShaft), RestShaft);

        public void SampleScythe(SwordStrike cut, float elapsed)
        {
            const float windup = .10f, follow = 2f * ScytheImpact - windup;
            if (elapsed <= 0 || elapsed >= ScytheEnd)
            {
                transform.SetLocalPositionAndRotation(ScytheRest, ScytheIdle);
                return;
            }

            // A diagonal pull followed by a flatter backhand. Use a circular wrist
            // turn and a short elbow pull so the hand never follows the tip off screen.
            bool backhand = cut == SwordStrike.RightCut;
            float side = backhand ? 1f : -1f;
            var across = new Vector3(side, backhand ? -.15f : -.42f, 0);
            var palm = new Vector3(side * .17f, -.20f, .51f);
            var edge = new Vector3(0, .82f, 0) - ScytheHand;
            var radius = new Vector3(-palm.x, -palm.y, Mathf.Sqrt(edge.sqrMagnitude - palm.x*palm.x - palm.y*palm.y));
            var axis = Vector3.Cross(radius, across).normalized;
            var impact = Quaternion.LookRotation(axis, radius)
                * Quaternion.AngleAxis(Mathf.Atan2(edge.x, edge.y) * Mathf.Rad2Deg, Vector3.forward);

            float t = -Mathf.Cos(Mathf.PI * Mathf.InverseLerp(windup, follow, elapsed));
            var rotation = Quaternion.AngleAxis(33f * t, axis) * impact;
            palm += new Vector3(side * .27f * (t - .36f*t*t), -.08f*t*(1+t), -.25f*t);
            var grip = palm - transform.parent.localPosition;
            if (elapsed < windup)
            {
                float u = Mathf.SmoothStep(0, 1, elapsed / windup);
                grip = Vector3.Lerp(ScytheRest, grip, u) + Vector3.down * ((backhand ? .23f : .07f) * Mathf.Sin(Mathf.PI*u));
                rotation = Quaternion.Slerp(ScytheIdle, rotation, u);
            }
            else if (elapsed > follow)
            {
                float u = Mathf.SmoothStep(0, 1, (elapsed - follow) / (ScytheEnd - follow));
                // Bring the fist back underneath the reticle before lifting the blade.
                grip = Vector3.Lerp(grip, ScytheRest, u) + Vector3.down * (.18f * Mathf.Sin(Mathf.PI*u));
                rotation = Quaternion.Slerp(rotation, ScytheIdle, u);
            }
            transform.SetLocalPositionAndRotation(grip, rotation);
        }

        public void Sample(SwordStrike strikeType, float elapsed)
        {
            bool slam = strikeType == SwordStrike.Slam;
            bool katanaSlash = strikeType == SwordStrike.KatanaSlash;
            float windup = katanaSlash ? KatanaWindup : slam ? SlamWindup : 0.07f;
            float impact = katanaSlash ? KatanaImpact : slam ? SlamImpact : SwingImpact;
            float end = katanaSlash ? 0.84f : slam ? 0.95f : 0.44f;
            Vector3 raised, follow, lift, strike;
            switch (strikeType)
            {
                case SwordStrike.RightCut:
                    raised = new Vector3(10, -15, 64);
                    follow = new Vector3(54, 22, -64);
                    lift = new Vector3(-0.30f, 0.08f, 0.03f);
                    strike = new Vector3(0.11f, -0.01f, 0.14f);
                    break;
                case SwordStrike.Thrust:
                    // Grip-local Y is the blade axis. Aim it down the camera's forward axis.
                    raised = new Vector3(78, -12, 0);
                    follow = new Vector3(90, -9, 0);
                    lift = new Vector3(-0.14f, -0.04f, -0.12f);
                    strike = new Vector3(-0.22f, 0.09f, 0.46f);
                    break;
                case SwordStrike.Slam: // Greatsword overhead heavy slam
                    raised = new Vector3(-60, 0, 12);
                    follow = new Vector3(107, -8, 6);
                    lift = new Vector3(-0.12f, 0.25f, 0.05f);
                    strike = new Vector3(-0.12f, -0.12f, 0.20f);
                    break;
                case SwordStrike.KatanaSlash: // Katana right-cocked diagonal snap slash
                    raised = KatanaRaised;
                    follow = new Vector3(72, -34, 84);
                    lift = KatanaLift;
                    strike = new Vector3(-0.42f, -0.17f, 0.18f);
                    break;
                default: // Left cut
                    raised = new Vector3(0, 15, -60);
                    follow = new Vector3(58, -25, 65);
                    lift = new Vector3(0.045f, 0.035f, 0);
                    strike = new Vector3(-0.32f, 0.02f, 0.13f);
                    break;
            }
            var restRotation = GripRotation(Rest, 68f);
            float attackRoll = slam ? 87f : katanaSlash ? KatanaRoll : 33f;
            var raisedRotation = GripRotation(raised, attackRoll);
            var followRotation = GripRotation(follow, attackRoll);
            bool idle = elapsed < 0 || elapsed >= end;
            if (idle)
            {
                transform.SetLocalPositionAndRotation(RestPosition, restRotation);
                return;
            }
            if (elapsed < windup) Blend(RestPosition, lift, restRotation, raisedRotation, elapsed / windup);
            else if (elapsed < impact)
            {
                float t = Mathf.Clamp01((elapsed - windup) / (impact - windup));
                // Charged katana slash snaps across fast; other strikes use smoothstep.
                if (katanaSlash) BlendRaw(lift, strike, raisedRotation, followRotation, 1f - (1f - t) * (1f - t) * (1f - t));
                else Blend(lift, strike, raisedRotation, followRotation, t);
            }
            else Blend(strike, RestPosition, followRotation, restRotation, (elapsed - impact) / (end - impact));
        }

        // Charged katana strike: lay the blade back to the right and hold it; a full charge trembles.
        // Releasing plays KatanaSlash from KatanaWindup (this exact pose).
        public void SampleCharge(float held, float charge)
        {
            var restRotation = GripRotation(Rest, 68f);
            var raisedRotation = GripRotation(KatanaRaised, KatanaRoll);
            if (held < KatanaWindup)
            {
                Blend(RestPosition, KatanaLift, restRotation, raisedRotation, held / KatanaWindup);
                return;
            }
            var shake = charge >= 1f ? new Vector3(Mathf.Sin(held * 71f), Mathf.Sin(held * 53f), 0) * .0035f : Vector3.zero;
            transform.SetLocalPositionAndRotation(KatanaLift + shake, raisedRotation);
        }

        void Blend(Vector3 from, Vector3 to, Quaternion fromRotation, Quaternion toRotation, float t) =>
            BlendRaw(from, to, fromRotation, toRotation, Mathf.SmoothStep(0, 1, t));

        void BlendRaw(Vector3 from, Vector3 to, Quaternion fromRotation, Quaternion toRotation, float t) =>
            transform.SetLocalPositionAndRotation(Vector3.Lerp(from, to, t), Quaternion.Slerp(fromRotation, toRotation, t));
    }
}
