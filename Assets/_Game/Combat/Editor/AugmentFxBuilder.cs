using System.IO;
using UnityEditor;
using UnityEngine;

namespace Walogamejam.Combat.Editor
{
    // Builds the Altın-tier augment effects: Particle System prefabs (Weapons/Effects/Augments), additive particle
    // materials (Materials/Runtime, cloned from StarParticle.mat so the URP particle shader ships in builds) and the
    // AugmentFx asset (Combat/Resources). Safe to re-run: prefabs and materials are rebuilt, AugmentFx tuning is kept.
    internal static class AugmentFxBuilder
    {
        const string PrefabDir = "Assets/_Game/Weapons/Effects/Augments";
        const string MaterialDir = "Assets/_Game/Materials/Runtime";
        const string AssetPath = "Assets/_Game/Combat/Resources/AugmentFx.asset";
        const string SourceMaterial = "Assets/_Game/Materials/Runtime/StarParticle.mat";

        [MenuItem("Walogamejam/Build Augment FX")]
        public static void Build()
        {
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
            var spark = MakeMaterial("AugSpark", Color.white);
            var ring = MakeMaterial("AugLightningRing", new Color(.55f, .85f, 1f, 1f));

            var fx = AssetDatabase.LoadAssetAtPath<AugmentFx>(AssetPath);
            if (fx == null)
            {
                fx = ScriptableObject.CreateInstance<AugmentFx>();
                AssetDatabase.CreateAsset(fx, AssetPath);
            }
            fx.lightningBolt = Save(LightningBolt(spark), "LightningBolt");
            fx.lightningImpact = Save(Burst("LightningImpact", spark, new Color(.8f, .9f, 1f), new Color(1f, .95f, .6f), 45, 3f, 9f, .12f, .22f, 2.6f), "LightningImpact");
            fx.fireball = Save(Fireball(spark), "Fireball");
            fx.tornado = Save(Tornado(spark), "Tornado");
            fx.arrowBlast = Save(Burst("ArrowBlast", spark, new Color(1f, .55f, .15f), new Color(1f, .85f, .3f), 30, 2f, 6f, .12f, .25f, 2.2f), "ArrowBlast");
            fx.ringMaterial = ring;
            EditorUtility.SetDirty(fx);
            AssetDatabase.SaveAssets();
            Debug.Log("Augment FX built: " + AssetPath);
        }

        static Material MakeMaterial(string name, Color color)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(AssetDatabase.LoadAssetAtPath<Material>(SourceMaterial)) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        static GameObject Save(GameObject root, string name)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static ParticleSystem System(Transform parent, string name, Material material, bool loop, float duration)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = loop;
            main.duration = duration;
            main.playOnAwake = true;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = loop || parent != null ? ParticleSystemStopAction.None : ParticleSystemStopAction.Destroy;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        static void Fade(ParticleSystem ps, Color a, Color b)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0), new GradientColorKey(b, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.8f, .5f), new GradientAlphaKey(0, 1) });
            col.color = g;
        }

        static void Shrink(ParticleSystem ps)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
        }

        static void BurstNow(ParticleSystem ps, int count)
        {
            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
        }

        // Tall column of bright flickering particles from the sky to the ground, plus a short ground flash.
        static GameObject LightningBolt(Material material)
        {
            var root = System(null, "LightningBolt", material, false, .3f);
            var main = root.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.12f, .28f);
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(.45f, .9f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.75f, .9f, 1f), Color.white);
            BurstNow(root, 240);
            var shape = root.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(.35f, 16f, .35f);
            shape.position = new Vector3(0, 8f, 0);
            Fade(root, Color.white, new Color(.5f, .7f, 1f));
            var noise = root.noise;
            noise.enabled = true;
            noise.strength = .6f;
            noise.frequency = 3f;

            var flash = System(root.transform, "Flash", material, false, .2f);
            var fm = flash.main;
            fm.startLifetime = .15f;
            fm.startSpeed = 0;
            fm.startSize = 4.5f;
            fm.startColor = new Color(.7f, .85f, 1f, .9f);
            BurstNow(flash, 1);
            var fs = flash.shape;
            fs.enabled = false;
            Fade(flash, Color.white, new Color(.5f, .7f, 1f));
            return root.gameObject;
        }

        static GameObject Burst(string name, Material material, Color a, Color b, int count, float minSpeed, float maxSpeed, float minSize, float maxSize, float flashSize)
        {
            var root = System(null, name, material, false, .6f);
            var main = root.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.3f, .6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.gravityModifier = 1f;
            BurstNow(root, count);
            var shape = root.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = .3f;
            Fade(root, b, a);
            Shrink(root);

            var flash = System(root.transform, "Flash", material, false, .25f);
            var fm = flash.main;
            fm.startLifetime = .2f;
            fm.startSpeed = 0;
            fm.startSize = flashSize;
            fm.startColor = b;
            BurstNow(flash, 1);
            var fs = flash.shape;
            fs.enabled = false;
            flash.transform.localPosition = Vector3.up * .4f;
            Fade(flash, b, a);
            return root.gameObject;
        }

        // Looping flame that leaves a short world-space trail while code moves it around the player.
        static GameObject Fireball(Material material)
        {
            var root = System(null, "Fireball", material, true, 1f);
            var main = root.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.1f, .4f);
            main.startSize = new ParticleSystem.MinMaxCurve(.35f, .6f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .45f, .1f), new Color(1f, .8f, .25f));
            var emission = root.emission;
            emission.rateOverTime = 70;
            var shape = root.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .12f;
            Fade(root, new Color(1f, .85f, .35f), new Color(.8f, .15f, .05f));
            Shrink(root);

            var core = System(root.transform, "Core", material, true, 1f);
            var cm = core.main;
            cm.simulationSpace = ParticleSystemSimulationSpace.Local;
            cm.startLifetime = .15f;
            cm.startSpeed = 0;
            cm.startSize = .55f;
            cm.startColor = new Color(1f, .9f, .5f);
            var ce = core.emission;
            ce.rateOverTime = 25;
            var cs = core.shape;
            cs.enabled = false;
            return root.gameObject;
        }

        // Radius 1 at scale 1: two counter-rotating rings of wind streaks lifting upward (scaled to the tornado radius).
        static GameObject Tornado(Material material)
        {
            var root = System(null, "Tornado", material, true, 3f);
            Swirl(root, 140, 1f, 5f, new Color(.85f, .95f, 1f, .55f));
            var inner = System(root.transform, "Inner", material, true, 3f);
            Swirl(inner, 80, .55f, -7f, new Color(.7f, .85f, .95f, .45f));
            return root.gameObject;
        }

        static void Swirl(ParticleSystem ps, float rate, float radius, float orbit, Color color)
        {
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.8f, 1.3f);
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(.06f, .14f);
            main.startColor = color;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = .15f;
            shape.rotation = new Vector3(90, 0, 0);
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            // Every axis in the same curve mode (Unity logs an error per frame otherwise).
            velocity.orbitalX = new ParticleSystem.MinMaxCurve(0, 0);
            velocity.orbitalY = new ParticleSystem.MinMaxCurve(orbit, orbit);
            velocity.orbitalZ = new ParticleSystem.MinMaxCurve(0, 0);
            velocity.x = new ParticleSystem.MinMaxCurve(0, 0);
            velocity.y = new ParticleSystem.MinMaxCurve(.4f, 1.1f);
            velocity.z = new ParticleSystem.MinMaxCurve(0, 0);
            Fade(ps, color, color);
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = .25f;
            renderer.lengthScale = 2f;
        }
    }
}
