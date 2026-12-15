using UnityEngine;
using SoulForest.Combat;

namespace SoulForest.Player
{
    // Bone order follows MaviSkin: hips, chest, head, then arm/elbow/hand and leg/knee/foot per side.
    internal sealed class MaviMotion
    {
        readonly Transform[] bones;
        readonly Transform root;
        readonly Vector3 pelvis;
        float phase, stride, airborne, dash, lean;

        internal MaviMotion(SkinnedMeshRenderer skin)
        {
            bones = skin.bones;
            root = skin.transform;
            pelvis = bones[0].localPosition;
        }

        internal Vector3 Hand => bones[11].position;

        internal void Pose(PlayerAnimationState state, KnightCombat combat, float pitch)
        {
            float dt = Time.deltaTime;
            var speed = state.Speed;
            bool down = combat.IsDown;
            bool spin = combat.Spinning;
            bool armed = combat.HeldWeapon && !down;
            float run = Mathf.InverseLerp(3, 8, speed);
            float time = Time.time;
            float breathe = Mathf.Sin(time * 2.6f);
            float strike = armed ? combat.BodyStrike : 0;
            bool bow = armed && combat.IsArcher;
            float weight = 1 - Mathf.Exp(-16 * dt);
            lean = Mathf.Lerp(lean, Mathf.Clamp(state.LocalVelocity.x / 8, -1, 1), weight);
            dash = Mathf.Lerp(dash, state.IsDashing ? 1 : 0, weight);
            airborne = Mathf.Lerp(airborne, state.IsGrounded ? 0 : 1, weight);
            stride = Mathf.Lerp(stride, Mathf.Clamp01(speed / 2.4f) * (1-airborne) * (1-dash), weight);
            phase += (state.LocalVelocity.z < -.3f ? -1 : 1) * Mathf.Min(speed*3.45f, 16f)*dt;
            float step = Mathf.Sin(phase) * stride;
            float bob = Mathf.Abs(step) * (.024f + .024f * run);
            bones[0].localPosition = pelvis + Vector3.up * (down ? 0 : bob - .055f*dash);
            // Turn the head sideways so the ponytail lies beside the body instead of propping it up.
            bones[1].localRotation = down ? Quaternion.Euler(14,0,0) : Quaternion.Euler(
                1.4f*breathe + 10*stride*run + 21*dash + 5*strike, -9*step - (combat.IsMage ? 8 : 18)*strike, -8*lean);
            bones[2].localRotation = down ? Quaternion.Euler(0,82,0) : Quaternion.Inverse(bones[1].localRotation) *
                Quaternion.Euler(spin ? 0 : Mathf.Clamp(pitch,-37,37)+breathe, 0, -3*lean);
            for (int side=0; side<2; side++)
            {
                int sign = side == 0 ? -1 : 1;
                int arm = 3 + side*6;
                int leg = arm+3;
                float lift = Mathf.Max(0, -Mathf.Cos(phase)*sign) * stride;
                float thigh = sign*step*(28+run*14) - lift*17 - airborne*(side==0?43:6) - dash*(side==0?28:8);
                float knee = lift*(37+run*32) + airborne*(side==0?33:52) + dash*23;
                bones[leg].localRotation = Quaternion.Euler(down ? 0 : thigh,0,down ? sign*7 : 6*lean);
                bones[leg+1].localRotation = Quaternion.Euler(down ? 0 : knee,0,0);
                bones[leg+2].localRotation = Quaternion.Euler(down ? 0 : -.6f*(thigh+knee),sign*5,0);

                Vector3 reach = new(sign*(.08f+.22f*airborne), -.64f+bob+.12f*run*stride, .08f+sign*.34f*step+.022f*breathe);
                if (down) reach = new Vector3(sign*.27f,-.59f,.09f);
                else if (spin) reach = new Vector3(side==0 ? -.57f : .235f,-.04f,0);
                else if (armed && side==1)
                {
                    reach = bow ? new Vector3(-.1f,-.08f,.63f) :
                        new Vector3(-.045f-.24f*strike,-.24f+.16f*strike,.46f+.13f*strike);
                    if (combat.KatanaCharging) reach = new Vector3(.12f,.14f,.38f);
                    if (combat.IsMage) reach = new Vector3(-.03f,-.19f+.12f*strike,.45f+.15f*strike);
                    reach = Quaternion.Euler(pitch,0,0) * reach;
                }
                else if (bow) reach = Quaternion.Euler(pitch,0,0)*new Vector3(.32f,-.09f,.53f-.30f*combat.BowPull);
                else if (combat.ShieldActive) reach = new Vector3(.16f,-.06f,.39f);
                Bend(arm, reach, new Vector3(sign*.55f,-1,-.65f));
            }
        }

        // Two-link arm solve. Keep both lengths fixed and bend away from the ribcage.
        void Bend(int arm, Vector3 reach, Vector3 pole)
        {
            var upper = bones[arm];
            var lower = bones[arm+1];
            var wrist = bones[arm+2];
            float a = lower.localPosition.magnitude, b = wrist.localPosition.magnitude;
            float d = Mathf.Clamp(reach.magnitude, Mathf.Abs(a-b)+.001f, a+b-.001f);
            var axis = reach.normalized;
            float along = (a*a-b*b+d*d)/(2*d);
            var elbow = axis*along + Vector3.ProjectOnPlane(pole,axis).normalized*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            upper.rotation = root.rotation * Quaternion.FromToRotation(lower.localPosition,elbow);
            lower.rotation = root.rotation * Quaternion.FromToRotation(wrist.localPosition,axis*d-elbow);
        }
    }
}
