using UnityEngine;
using SoulForest.Enemies;

namespace SoulForest.Combat
{
    // Local, cosmetic only. Hit detection and ricochets run on the host.
    internal sealed class MageVfx : MonoBehaviour
    {
        static readonly Color Gold = new(1f,.73f,.14f);
        static readonly Color Ice = new(.15f,.72f,1f);
        static readonly Color Ember = new(1,.035f,.005f);
        static Material Arc => Resources.Load<Material>("Witch/Arcane");

        Transform[] orbit;
        float elapsed;

        static Transform Star(Transform parent, float radius)
        {
            var star = new GameObject("Starlight").transform;
            star.SetParent(parent, false);
            var line = star.gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = Arc;
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 10;
            line.numCornerVertices = 3;
            line.startWidth = line.endWidth = .19f * radius;
            line.startColor = line.endColor = Gold;
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI / 5;
                line.SetPosition(i, new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0) * (i%2 == 0 ? radius : radius*.42f));
            }
            return star;
        }

        internal static Transform Projectile(Vector3 at, Vector3 direction, bool fire, float size)
        {
            var body = new GameObject(fire ? "Crimson fireball" : "Ricochet star").transform;
            body.SetPositionAndRotation(at, Quaternion.LookRotation(direction));
            if (fire)
            {
                WitchMagic.Ignite(body, true);
                var core = WitchMagic.Motes(body,.38f,.075f,100,.03f,.2f,Ember,new Color(1,.38f,.055f));
                core.Emit(5);
            }
            else
            {
                Star(body, .32f);
                body.gameObject.AddComponent<MageVfx>();
                WitchMagic.Motes(body,.19f,.25f,105,.11f,.65f,Ice,Gold).Emit(6);
                var tail = body.gameObject.AddComponent<TrailRenderer>();
                tail.sharedMaterial = Arc;
                tail.startColor = Ice;
                tail.endColor = new Color(.3f,.1f,1,0);
                tail.startWidth = .145f;
                tail.endWidth = 0;
                tail.time = .13f;
            }
            body.localScale = Vector3.one * size;
            foreach (var ps in body.GetComponentsInChildren<ParticleSystem>())
            {
                var main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            if (body.TryGetComponent<TrailRenderer>(out var trail)) trail.widthMultiplier *= size;
            return body;
        }

        internal static GameObject Gather(Vector3 at, float duration)
        {
            var go = new GameObject("Ruby charge");
            go.transform.position = at;
            var ps = WitchMagic.Motes(go.transform, .05f, duration, 0, .01f, 0, Ember, new Color(1,.28f,.02f));
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var shrink = ps.sizeOverLifetime;
            shrink.enabled = false;
            for (int i = 0; i < 30; i++)
            {
                float a = i * 2.4f;
                var p = new Vector3(Mathf.Cos(a), Mathf.Sin(a), Mathf.Sin(a*3)*.5f) * (.16f+.03f*(i%5));
                ps.Emit(new ParticleSystem.EmitParams { position = p, velocity = -p/duration },1);
            }
            var glow = WitchMagic.Motes(go.transform,.14f,.09f,90,.04f,.1f,Ember,Ember);
            var local = glow.main;
            local.simulationSpace = ParticleSystemSimulationSpace.Local;
            glow.Emit(5);
            Destroy(go,duration);
            return go;
        }

        internal static void Burst(Vector3 at, bool fire)
        {
            var go = new GameObject("Spell impact");
            go.transform.position = at;
            var ps = WitchMagic.Motes(go.transform,fire ? .32f : .18f,.32f,0,.1f,fire ? 6f : 3f,
                fire ? Ember : Ice, fire ? new Color(1,.33f,.02f) : Gold);
            ps.Emit(fire ? 42 : 20);
            Destroy(go,.4f);
        }

        internal static void Constellation(Transform grip)
        {
            var fx = new GameObject("Constellation").AddComponent<MageVfx>();
            fx.transform.SetParent(grip,false);
            fx.transform.localPosition = Vector3.up*.82f;
            fx.orbit = new Transform[3];
            for (int i=0;i<3;i++) fx.orbit[i] = Star(fx.transform,.062f);
            Destroy(fx.gameObject,1);
        }

        void Update()
        {
            if (orbit == null) { transform.Rotate(0,0,540*Time.deltaTime); return; }
            elapsed += Time.deltaTime;
            for(int i=0;i<3;i++)
            {
                float a = elapsed*6 + i*2*Mathf.PI/3;
                orbit[i].localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a),0)*.19f;
                orbit[i].localRotation = Quaternion.Euler(-45f, 0, elapsed*180f);
                if (elapsed > .25f+i*.26f) orbit[i].gameObject.SetActive(false);
            }
        }
    }
}
