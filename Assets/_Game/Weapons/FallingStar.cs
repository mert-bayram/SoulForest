using UnityEngine;

namespace Walogamejam.Combat
{
    // Local visual of one Stargrimoire star (no NetworkObject; each peer spawns it from KnightCombat.StarFallRpc).
    // Falls on a slant from the sky, leaves a particle trail, then plays the impact burst sized to the damage radius.
    public sealed class FallingStar : MonoBehaviour
    {
        [Tooltip("Spin pivot: the starefect.fbx instance is centred under it (its mesh sits above the FBX pivot).")]
        [SerializeField] Transform model;
        [Tooltip("World-space emitter, child of the star: particles stay behind it as it falls.")]
        [SerializeField] ParticleSystem trail;
        [Tooltip("Short burst prefab played on impact (stop action: Destroy).")]
        [SerializeField] ParticleSystem impactPrefab;
        [SerializeField] float spinDegreesPerSecond = 720;

        Vector3 from, to;
        double start;
        float duration, radius, spin;

        // Same formula on every peer: position from the server time the host sent (no NetworkTransform).
        public void Launch(Vector3 startPoint, Vector3 point, double startTime, float seconds, float impactRadius)
        {
            from = startPoint;
            to = point;
            start = startTime;
            duration = Mathf.Max(.05f, seconds);
            radius = impactRadius;
            transform.SetPositionAndRotation(Position(Progress()), Quaternion.LookRotation(to - from));
            if (trail != null) trail.Play();
        }

        float Progress()
        {
            var nm = Unity.Netcode.NetworkManager.Singleton;
            double now = nm != null && nm.IsListening ? nm.ServerTime.Time : start;
            return Mathf.Clamp01((float)((now - start) / duration));
        }

        Vector3 Position(float t) => Vector3.Lerp(from, to, t * t); // speeds up as it falls

        void Update()
        {
            float t = Progress();
            transform.position = Position(t);
            if (model != null)
            {
                // Flat star: face this peer's camera (local visual only) and spin in that plane.
                spin += spinDegreesPerSecond * Time.deltaTime;
                var cam = Camera.main;
                if (cam == null) foreach (var c in Camera.allCameras) if (c.isActiveAndEnabled) { cam = c; break; }
                var facing = cam != null ? Quaternion.LookRotation(cam.transform.position - model.position) : transform.rotation;
                model.rotation = facing * Quaternion.Euler(0, 0, spin);
            }
            if (t >= 1) Impact();
        }

        void Impact()
        {
            Walogamejam.Audio.AudioManager.Play(Walogamejam.Audio.SoundId.GrimoireStarImpact, to);
            if (impactPrefab != null)
            {
                var burst = Instantiate(impactPrefab, to + Vector3.up * .1f, Quaternion.identity);
                var shape = burst.shape;
                shape.radius = radius * .35f;
                var main = burst.main;
                main.startSpeedMultiplier *= Mathf.Max(.5f, radius / 3f);
                burst.Play();
            }
            if (trail != null)
            {
                // Let the trail's particles fade out instead of vanishing with the star.
                trail.transform.SetParent(null, true);
                trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                Destroy(trail.gameObject, trail.main.startLifetime.constantMax + .1f);
            }
            Destroy(gameObject);
        }
    }
}
