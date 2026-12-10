using UnityEngine;

namespace Walogamejam.Enemies
{
    // Local-only visual for a gold/XP orb (primitive sphere, no collider). Host decides pickups; this only animates.
    public sealed class LootOrb : MonoBehaviour
    {
        const float ScatterTime = .45f, ArcHeight = 1.2f, FlyTimeout = 1.5f;
        static readonly Color GoldColor = new(1f, .8f, .1f), XpColor = new(.2f, .85f, 1f);

        Vector3 origin, landing;
        Transform target;
        float born, flyStart, speed;
        bool flying;

        public static LootOrb Create(LootKind kind, Vector3 origin, Vector3 landing)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = kind == LootKind.Gold ? "Gold orb" : "XP orb";
            Destroy(go.GetComponent<Collider>());
            go.transform.localScale = Vector3.one * (kind == LootKind.Gold ? .28f : .22f);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var color = kind == LootKind.Gold ? GoldColor : XpColor;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_EmissionColor", color);
            renderer.SetPropertyBlock(block);
            var orb = go.AddComponent<LootOrb>();
            orb.origin = origin + Vector3.up * .5f;
            orb.landing = landing;
            orb.born = Time.time;
            go.transform.position = orb.origin;
            return orb;
        }

        // Null target (player left): the orb just vanishes.
        public void FlyTo(Transform player)
        {
            if (player == null)
            {
                Destroy(gameObject);
                return;
            }
            target = player;
            flying = true;
            flyStart = Time.time;
            speed = 4f;
        }

        void Update()
        {
            if (flying)
            {
                if (target == null || Time.time - flyStart > FlyTimeout)
                {
                    Destroy(gameObject);
                    return;
                }
                speed += 30f * Time.deltaTime;
                var goal = target.position + Vector3.up;
                transform.position = Vector3.MoveTowards(transform.position, goal, speed * Time.deltaTime);
                if ((transform.position - goal).sqrMagnitude < .09f) Destroy(gameObject);
                return;
            }
            float t = (Time.time - born) / ScatterTime;
            if (t < 1)
            {
                var p = Vector3.Lerp(origin, landing, t);
                p.y += Mathf.Sin(t * Mathf.PI) * ArcHeight;
                transform.position = p;
            }
            else transform.position = landing + Vector3.up * (.1f + Mathf.Sin((Time.time - born) * 4f) * .08f);
        }
    }
}
