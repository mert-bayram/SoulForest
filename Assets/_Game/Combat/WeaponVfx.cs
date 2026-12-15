using UnityEngine;
using SoulForest.Enemies;

namespace SoulForest.Combat
{
    // Cosmetic only. No physics components or per-frame network traffic.
    internal sealed class WeaponVfx : MonoBehaviour
    {
        static readonly Color Ruby = new(1,.016f,.006f);
        static readonly Color Frost = new(.29f,.78f,1,.8f);
        static Material Arc => Resources.Load<Material>("Witch/Arcane");
        enum Motion { Spin, Rain, Meteor, Vortex }
        Motion motion;
        Transform[] drops;
        Vector3 destination;
        float age, duration, size;

        static LineRenderer Ring(Transform root, float radius, float width, Color tint)
        {
            var line = new GameObject("Orbit").AddComponent<LineRenderer>();
            line.transform.SetParent(root,false);
            line.sharedMaterial = Arc;
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 48;
            line.startColor = line.endColor = tint;
            line.startWidth = line.endWidth = width;
            for (int i=0; i<48; i++)
            {
                float a = Mathf.PI * i / 24;
                line.SetPosition(i,new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius);
            }
            return line;
        }

        static void Tail(Transform t, Color color, float width, float seconds)
        {
            var trail = t.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = Arc;
            trail.startColor = color;
            color.a = 0;
            trail.endColor = color;
            trail.startWidth = width;
            trail.endWidth = 0;
            trail.time = seconds;
            trail.minVertexDistance = .04f;
        }

        internal static void VoidTrail(Transform arrow, bool big)
        {
            Tail(arrow,new Color(.72f,.15f,1,big ? 1 : .5f),big ? .21f : .055f,.16f);
            if (big) WitchMagic.Motes(arrow,.13f,.23f,75,.08f,.35f);
        }

        internal static GameObject Glow(MeshRenderer blade, bool enabled)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_EmissionColor", Ruby * 2.4f);
            block.SetColor("_BaseColor", new Color(1,.075f,.025f));
            var materials = blade.sharedMaterials;
            for (int i=0; i<materials.Length; i++)
                if (materials[i] && materials[i].name != "sap") blade.SetPropertyBlock(enabled ? block : null,i);
            if (!enabled) return null;

            // FBX is authored in centimetres, with the cutting edge in the local XZ plane.
            var sparks = new GameObject("Harvest sparks");
            sparks.transform.SetParent(blade.transform,false);
            sparks.transform.localScale = Vector3.one * .01f;
            for (int i=0; i<5; ++i)
            {
                float x = (i-2)*.235f;
                var p = WitchMagic.Motes(sparks.transform,.06f,.22f,22,.07f,.35f,Ruby,new Color(1,.19f,.04f));
                p.transform.localPosition = new Vector3(x,0,1.89f - x*x*.78f - x*.14f);
            }
            return sparks;
        }

        internal static Transform Scythe(MeshRenderer template, Vector3 origin, Vector3 direction, float scale)
        {
            var root = new GameObject("Death Scythe projectile").transform;
            root.SetPositionAndRotation(origin, Quaternion.LookRotation(direction)*Quaternion.Euler(16,0,0));
            var spinner = root.gameObject.AddComponent<WeaponVfx>();
            spinner.motion = Motion.Spin;
            var t = new GameObject("Revolving blade").transform;
            t.SetParent(root,false);
            t.localPosition = Vector3.back;
            t.localScale = template.transform.localScale;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = template.GetComponent<MeshFilter>().sharedMesh;
            var blade = t.gameObject.AddComponent<MeshRenderer>();
            blade.sharedMaterials = template.sharedMaterials;
            var sparks = Glow(blade,true);
            Tail(sparks.transform.GetChild(0),Ruby,.17f,.14f);
            Tail(sparks.transform.GetChild(4),Ruby,.09f,.12f);
            root.localScale = Vector3.one * scale;
            return root;
        }

        internal static void Rain(Vector3 point, float radius, float elapsed, GameObject arrow)
        {
            if (!arrow || elapsed >= 1.92f) return;
            var fx = new GameObject("Ice Bow rain").AddComponent<WeaponVfx>();
            fx.transform.position = point;
            fx.motion = Motion.Rain;
            fx.age = Mathf.Max(0,elapsed);
            Ring(fx.transform,radius,.07f,Frost);
            fx.drops = new Transform[18];
            for (int i=0; i<fx.drops.Length; i++)
            {
                float a = i * 2.4f;
                Vector3 offset = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius*Mathf.Sqrt((i+.5f)/fx.drops.Length);
                var t = Instantiate(arrow,point+offset+Vector3.up*12,Quaternion.LookRotation(Vector3.down,Vector3.forward),fx.transform).transform;
                Tail(t,Frost,.07f,.11f);
                fx.drops[i] = t;
            }
            Destroy(fx.gameObject,1.92f-fx.age);
        }

        internal static void Meteor(Vector3 point, float elapsed)
        {
            if (elapsed >= .85f) return;
            var shot = MageVfx.Projectile(point + new Vector3(-6,16,1), Vector3.down, true, 2.1f);
            var fx = shot.gameObject.AddComponent<WeaponVfx>();
            fx.motion = Motion.Meteor;
            fx.age = Mathf.Max(0,elapsed);
            fx.destination = point;
            Destroy(shot.gameObject,.85f-fx.age);
        }

        internal static void Vortex(Vector3 point, bool big, float seconds)
        {
            if (seconds <= 0) return;
            var fx = new GameObject("Void Bow vortex").AddComponent<WeaponVfx>();
            fx.motion = Motion.Vortex;
            fx.transform.position = point + Vector3.up * (big ? .85f : .19f);
            fx.duration = seconds;
            fx.size = big ? 1.4f : .23f;
            fx.transform.localScale = Vector3.one * .01f;
            var tint = new Color(.58f,.13f,1,big ? .9f : .35f);
            for (int i=0; i<3; i++)
            {
                var ring = Ring(fx.transform,1+i*.11f,fx.size*(.085f-i*.018f),tint);
                ring.transform.localRotation = Quaternion.Euler(33+i*25,i*60,0);
            }
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.transform.SetParent(fx.transform,false);
            core.transform.localScale = Vector3.one*1.65f;
            core.GetComponent<Collider>().enabled = false;
            Destroy(core.GetComponent<Collider>());
            var renderer = core.GetComponent<Renderer>();
            renderer.sharedMaterial = Resources.Load<Material>("VoidCore");
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor",new Color(.007f,.001f,.02f,big ? .89f : .42f));
            renderer.SetPropertyBlock(block);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var pull = WitchMagic.Motes(fx.transform,fx.size*.12f,.38f,big ? 95 : 17,fx.size*1.8f,-fx.size*4,tint,tint);
            pull.Emit(big ? 24 : 4);
            Destroy(fx.gameObject,seconds);
        }

        void Update()
        {
            age += Time.deltaTime;
            switch (motion)
            {
                case Motion.Spin:
                    transform.Rotate(0,880*Time.deltaTime,0);
                    break;
                case Motion.Meteor:
                    transform.position = destination + new Vector3(-6,16,1)*Mathf.Clamp01(1-age/.85f);
                    break;
                case Motion.Vortex:
                    transform.Rotate(0,230*Time.deltaTime,0);
                    float envelope = Mathf.Clamp01(Mathf.Min(age, duration-age)*8);
                    transform.localScale = Vector3.one * (size*envelope*(1+.05f*Mathf.Sin(age*11)));
                    break;
                case Motion.Rain:
                    for (int i=0; i<drops.Length; ++i)
                    {
                        var t = drops[i];
                        float time = age - i*.007f;
                        var pos = t.localPosition;
                        bool ended = time >= 1.65f;
                        float y = ended ? -.1f : Mathf.Max(0, (.55f - Mathf.Repeat(Mathf.Max(0,time),.55f))*26-1.1f);
                        if (y > pos.y) t.GetComponent<TrailRenderer>().Clear();
                        pos.y = y;
                        t.localPosition = pos;
                    }
                    break;
            }
        }
    }
}
