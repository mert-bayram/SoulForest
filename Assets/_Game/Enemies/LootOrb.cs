using UnityEngine;

namespace Walogamejam.Enemies
{
    // Local-only loot visual, no collider: gold and XP are textured quads facing this peer's camera. Host decides pickups; this only animates.
    public sealed class LootOrb : MonoBehaviour
    {
        const float ScatterTime = .45f, ArcHeight = 1.2f, FlyTimeout = 1.5f;

        Vector3 origin, landing;
        Transform target;
        float born, flyStart, speed;
        bool flying;
        LootKind kind;
        static Camera viewer;
        static int viewerFrame = -1;

        // The camera this peer renders with: owner player camera or ghost camera, whichever is enabled.
        internal static Camera Viewer()
        {
            if (viewerFrame == Time.frameCount) return viewer;
            viewerFrame = Time.frameCount;
            if (viewer != null && viewer.isActiveAndEnabled) return viewer;
            viewer = Camera.main;
            if (viewer != null && viewer.isActiveAndEnabled) return viewer;
            viewer = null;
            foreach (var cam in Camera.allCameras)
                if (cam.cameraType == CameraType.Game && (viewer == null || cam.depth > viewer.depth)) viewer = cam;
            return viewer;
        }

        void LateUpdate()
        {
            var cam = Viewer();
            if (cam != null) transform.rotation = cam.transform.rotation;
        }

        // material: asset assigned on WaveDirector (Assets/_Game/Materials/Runtime) so its shader ships in the build.
        // A quad of size that faces this peer's own camera every frame (full rotation, not only yaw).
        public static LootOrb Create(LootKind kind, Material material, Vector3 origin, Vector3 landing, float size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = kind == LootKind.Xp ? "XP orb" : "Gold orb";
            Destroy(go.GetComponent<Collider>());
            go.transform.localScale = Vector3.one * size;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.sharedMaterial = material;
            renderer.receiveShadows = false;
            var orb = go.AddComponent<LootOrb>();
            orb.kind = kind;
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
                if ((transform.position - goal).sqrMagnitude < .09f)
                {
                    Walogamejam.Audio.AudioManager.Play(kind == LootKind.Gold ? Walogamejam.Audio.SoundId.GoldPickup : Walogamejam.Audio.SoundId.XpPickup, goal);
                    Destroy(gameObject);
                }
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
