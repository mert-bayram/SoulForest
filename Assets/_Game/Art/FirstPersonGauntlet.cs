using UnityEngine;
using Walogamejam.Combat;
using Walogamejam.Player;

namespace Walogamejam.Art
{
    // Owner, first person: the only visible part of the own body. Its fist closes around the held weapon's hand point
    // (PlayerBodyRig.HandPoint); it is not part of the weapon, so a dropped weapon leaves it behind.
    public sealed class FirstPersonGauntlet : MonoBehaviour
    {
        KnightCombat combat;
        Transform view;
        MeshRenderer glove;

        void Awake()
        {
            combat = GetComponentInParent<KnightCombat>();
            view = combat.GetComponent<PlayerLook>().PlayerCamera.transform;
            glove = GetComponent<MeshRenderer>();
            glove.enabled = false;
            glove.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // the body figure casts the arm's shadow
        }

        void LateUpdate()
        {
            var grip = combat.IsSpawned && combat.IsOwner && !combat.IsDown && !combat.ThirdPersonActive ? combat.HeldWeapon : null;
            glove.enabled = grip != null && grip.gameObject.activeInHierarchy;
            if (!glove.enabled) return;
            Vector3 wrist = view.TransformPoint(new Vector3(.36f, -.40f, .12f));
            Vector3 hand = PlayerBodyRig.HandPoint(combat); // where this weapon is held (not always the grip origin)
            Vector3 axis = hand - wrist;
            transform.SetPositionAndRotation(hand, Quaternion.LookRotation(axis.normalized, view.up));
            transform.localScale = new Vector3(1, 1, axis.magnitude);
        }
    }
}
