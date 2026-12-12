using UnityEngine;
using Walogamejam.Combat;
using Walogamejam.Player;

namespace Walogamejam.Art
{
    // The gauntlet follows the grip without becoming part of the dropped weapon.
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
        }

        void LateUpdate()
        {
            var grip = combat.IsSpawned && combat.IsOwner && !combat.IsDown && !combat.ThirdPersonActive ? combat.HeldWeapon : null;
            glove.enabled = grip != null && grip.gameObject.activeInHierarchy;
            if (!glove.enabled) return;
            Vector3 wrist = view.TransformPoint(new Vector3(.36f, -.40f, .12f));
            Vector3 hand = grip.position;
            Vector3 axis = hand - wrist;
            transform.SetPositionAndRotation(hand, Quaternion.LookRotation(axis.normalized, view.up));
            transform.localScale = new Vector3(1, 1, axis.magnitude);
        }
    }
}
