using UnityEngine;

namespace Walogamejam.Enemies
{
    // Client-only effects. World space and server time keep the warning fixed where the cast began.
    internal sealed class WitchMagic : MonoBehaviour
    {
        static readonly Color Purple = new(.63f, .09f, 1, .92f);
        static readonly Color Lilac = new(.92f, .51f, 1, 1);
        LineRenderer landing, falling, halo;
        ParticleSystem sparks;

        internal static ParticleSystem Motes(Transform parent, float size, float life, float rate, float radius, float speed, Color? low = null, Color? high = null)
        {
            var go = new GameObject("Magic sparks");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = life;
            main.startSize = new ParticleSystem.MinMaxCurve(size * .35f, size);
            main.startSpeed = speed;
            main.startColor = new ParticleSystem.MinMaxGradient(low ?? Purple, high ?? Lilac);
            main.maxParticles = 160;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shrink = ps.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("Witch/Flame");
            ps.Play();
            return ps;
        }

        internal static void Ignite(Transform shot, bool crimson = false)
        {
            var outer = crimson ? new Color(1, .013f, .004f) : Purple;
            var core = crimson ? new Color(1, .22f, .025f) : Lilac;
            Motes(shot, .86f, .23f, 68, .11f, .55f, outer, core);
            Motes(shot, .21f, .43f, 85, .19f, 1.45f, outer, core);
            var trail = shot.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = Resources.Load<Material>("Witch/Arcane");
            trail.time = .24f;
            trail.startWidth = .34f;
            trail.endWidth = 0;
            trail.startColor = outer;
            trail.endColor = crimson ? new Color(.7f, 0, 0, 0) : new Color(.28f, 0, .8f, 0);
        }

        internal static WitchMagic CreateRing(Vector3 center, float radius)
        {
            var fx = new GameObject("Witch landing zone").AddComponent<WitchMagic>();
            fx.transform.position = center + Vector3.up * .07f;
            fx.landing = fx.Circle(radius, .105f, Purple);
            fx.falling = fx.Circle(radius, .105f, Lilac);
            fx.halo = fx.Circle(radius, .27f, new Color(.47f, .015f, 1, .45f));
            fx.sparks = Motes(fx.transform, .38f, .57f, 135, radius, 0);
            var shape = fx.sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.rotation = new Vector3(90, 0, 0);
            shape.radiusThickness = .035f;
            var velocity = fx.sparks.velocityOverLifetime;
            velocity.enabled = true;
            velocity.y = 3f;
            return fx;
        }

        LineRenderer Circle(float r, float width, Color color)
        {
            var line = new GameObject("Rune").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = Resources.Load<Material>("Witch/Arcane");
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 80;
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = color;
            for (int i = 0; i < line.positionCount; i++)
            {
                float a = 2 * Mathf.PI * i / line.positionCount;
                line.SetPosition(i, new Vector3(r * Mathf.Cos(a), 0, r * Mathf.Sin(a)));
            }
            return line;
        }

        internal void SampleRing(float elapsed)
        {
            float t = Mathf.Clamp01(1 + elapsed);
            falling.transform.localPosition = halo.transform.localPosition = Vector3.up * (3.7f * (1 - t*t));
            if (elapsed < 0)
            {
                landing.widthMultiplier = 1 + .45f * Mathf.Sin(t * 19);
                return;
            }
            if (sparks.isPlaying) sparks.Stop();
            float fade = Mathf.Clamp01(elapsed / .23f);
            landing.widthMultiplier = falling.widthMultiplier = halo.widthMultiplier = 2 * (1 - fade);
            transform.localScale = Vector3.one * (1 + .18f * fade);
            if (fade >= 1) Destroy(gameObject);
        }
    }
}
