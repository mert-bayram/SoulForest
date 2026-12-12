using Unity.Netcode;
using UnityEngine;

namespace Walogamejam.Combat
{
    // Local visual of one katana slash wave (no NetworkObject; each peer spawns it from KnightCombat.SlashWaveRpc).
    // A 3D beveled glowing crescent that skims over terrain from the server start time and fades out at its range.
    // Damage is applied on the host only (KnightCombat.TickKatana).
    public sealed class KatanaSlashWave : MonoBehaviour
    {
        const float FadeIn = .05f, FadeOutShare = .28f, ArcHalfAngle = 68f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color Core = new Color(.94f, .99f, 1f, .95f);
        static readonly Color Glow = new Color(.22f, .76f, 1f, .52f);
        static Mesh crescent;

        Vector3 origin, direction;
        double start;
        float range, speed, height, currentY;
        MeshRenderer coreRenderer, glowRenderer;
        MaterialPropertyBlock block;

        public static void Spawn(Material material, Vector3 origin, Vector3 direction, float range, float speed,
            float halfWidth, float height, float charge, double started)
        {
            if (material == null) return;
            var wave = new GameObject("Katana slash wave").AddComponent<KatanaSlashWave>();
            wave.Launch(material, origin, direction, range, speed, halfWidth, height, charge, started);
        }

        // Highest walkable environment surface near this horizontal point (ignores enemies, players and pickups).
        public static bool TrySampleGround(Vector3 around, out float groundY)
        {
            groundY = around.y;
            float best = float.NegativeInfinity;
            var rayStart = new Vector3(around.x, around.y + 5f, around.z);
            foreach (var hit in Physics.RaycastAll(rayStart, Vector3.down, 14f,
                         Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.normal.y < .5f) continue;
                if (hit.collider.GetComponentInParent<IKnightDamageTarget>() != null) continue;
                if (hit.collider.GetComponentInParent<NetworkObject>() != null) continue;
                if (hit.point.y > best) best = hit.point.y;
            }
            if (best > float.NegativeInfinity) { groundY = best; return true; }
            return false;
        }

        void Launch(Material material, Vector3 from, Vector3 forward, float maxRange, float metresPerSecond,
            float halfWidth, float waveHeight, float charge, double started)
        {
            origin = from;
            direction = forward;
            range = Mathf.Max(.2f, maxRange);
            speed = Mathf.Max(.1f, metresPerSecond);
            height = waveHeight;
            currentY = from.y;
            start = started;
            block = new MaterialPropertyBlock();

            float boost = Mathf.Lerp(.88f, 1.15f, Mathf.Clamp01(charge));
            float widthRadius = (halfWidth / Mathf.Sin(ArcHalfAngle * Mathf.Deg2Rad)) * boost;
            float thicknessScale = Mathf.Clamp(widthRadius * .36f, .85f, 1.45f);
            float depthScale = widthRadius * .52f;
            // Slightly diagonal right-to-lower-left slash angle matching the charged katana sweep.
            transform.SetPositionAndRotation(origin, Quaternion.LookRotation(direction) * Quaternion.Euler(0, 0, 11f));
            coreRenderer = Layer("Core", material, new Vector3(widthRadius * .96f, thicknessScale * .72f, depthScale * .90f));
            glowRenderer = Layer("Glow", material, new Vector3(widthRadius * 1.08f, thicknessScale * 1.22f, depthScale * 1.15f));
            Update();
        }

        MeshRenderer Layer(string layerName, Material material, Vector3 scale)
        {
            var layer = new GameObject(layerName);
            layer.transform.SetParent(transform, false);
            layer.transform.localScale = scale;
            layer.AddComponent<MeshFilter>().sharedMesh = Crescent();
            var renderer = layer.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        void Update()
        {
            var nm = NetworkManager.Singleton;
            double now = nm != null && nm.IsListening ? nm.ServerTime.Time : start;
            float elapsed = Mathf.Max(0, (float)(now - start));
            float travelled = elapsed * speed;
            var pos = origin + direction * Mathf.Min(travelled, range);
            pos.y = currentY;
            if (TrySampleGround(pos, out float groundY))
                currentY = pos.y = groundY + height;
            transform.position = pos;

            float progress = travelled / range;
            float fadeIn = Mathf.Lerp(.45f, 1f, Mathf.Clamp01(elapsed / FadeIn));
            float fadeOut = Mathf.Clamp01((1f - progress) / FadeOutShare);
            float alpha = fadeIn * fadeOut;
            Paint(coreRenderer, Core, alpha);
            Paint(glowRenderer, Glow, alpha);
            if (progress >= 1f) Destroy(gameObject);
        }

        void Paint(MeshRenderer target, Color color, float alpha)
        {
            color.a *= alpha;
            block.SetColor(BaseColor, color);
            target.SetPropertyBlock(block);
        }

        // 3D diamond-section crescent bowed toward +Z: sharp leading edge at z = 0, upper and lower glowing ridges
        // for visibility from eye level, tapering to sharp points at both tips. Radius 1.
        static Mesh Crescent()
        {
            if (crescent != null) return crescent;
            const int segments = 28;
            var vertices = new Vector3[(segments + 1) * 4];
            var triangles = new int[segments * 24];
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float angle = Mathf.Lerp(-ArcHalfAngle, ArcHalfAngle, t) * Mathf.Deg2Rad;
                // Clamp sin to >= 0 so float rounding at t = 1 never feeds a negative value into Pow.
                float profile = Mathf.Clamp01(Mathf.Sin(t * Mathf.PI));
                float depth = .42f * Mathf.Pow(profile, .75f);
                float halfThickness = .13f * Mathf.Pow(profile, .75f);
                var along = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                int v = i * 4;
                vertices[v]     = along - Vector3.forward;                                                    // 0: leading edge
                vertices[v + 1] = along * (1f - depth * .32f) - Vector3.forward + Vector3.up * halfThickness; // 1: top ridge
                vertices[v + 2] = along * (1f - depth) - Vector3.forward;                                     // 2: trailing edge
                vertices[v + 3] = along * (1f - depth * .32f) - Vector3.forward - Vector3.up * halfThickness; // 3: bottom ridge
                if (i == segments) break;
                int k = i * 24;
                for (int s = 0; s < 4; s++)
                {
                    int a = v + s, b = v + ((s + 1) & 3);
                    int c = a + 4, d = b + 4;
                    triangles[k++] = a; triangles[k++] = c; triangles[k++] = b;
                    triangles[k++] = b; triangles[k++] = c; triangles[k++] = d;
                }
            }
            crescent = new Mesh { name = "Katana slash crescent", vertices = vertices, triangles = triangles };
            crescent.RecalculateNormals();
            crescent.RecalculateBounds();
            return crescent;
        }
    }
}
