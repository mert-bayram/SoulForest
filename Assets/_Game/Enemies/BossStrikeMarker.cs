using UnityEngine;
using UnityEngine.Rendering;

namespace SoulForest.Enemies
{
    // Local projection of the host's strike deadline. No collider or additional network object.
    internal sealed class BossStrikeMarker
    {
        const int Segments = 48;
        const int Bands = 4;
        const int Stride = Segments + 1;
        readonly GameObject root = new("Boss strike area");
        readonly Mesh mesh = new() { name = "Boss strike area" };
        readonly Vector3[] vertices = new Vector3[Stride * (Bands + 1)];
        readonly Color32[] colors = new Color32[Stride * (Bands + 1)];
        Vector3 lastCenter, lastFacing;
        float lastRadius;
        bool circle;

        public BossStrikeMarker()
        {
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("Witch/Arcane");
            renderer.receiveShadows = false;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var indices = new int[Segments * Bands * 6];
            int cursor = 0;
            for (int row = 0; row < Bands; row++)
            for (int i = 0; i < Segments; i++)
            {
                int a = row * Stride + i, b = a + Stride;
                indices[cursor++] = a;
                indices[cursor++] = b;
                indices[cursor++] = b + 1;
                indices[cursor++] = a;
                indices[cursor++] = b + 1;
                indices[cursor++] = a + 1;
            }
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.triangles = indices;
        }

        public void Show(WaveDirector arena, Vector3 center, Vector3 forward, float radius, bool full, float progress)
        {
            if (!root.activeSelf) root.SetActive(true);
            if (lastCenter != center || lastRadius != radius || circle != full || (!full && lastFacing != forward))
            {
                lastCenter = root.transform.position = center;
                lastFacing = forward;
                lastRadius = radius;
                circle = full;
                for (int i = 0; i <= Segments; i++)
                {
                    float angle = (i / (float)Segments - .5f) * (full ? 360 : 180);
                    Vector3 ray = Quaternion.Euler(0, angle, 0) * (full ? Vector3.forward : forward);
                    for (int row = 0; row <= Bands; row++)
                    {
                        float distance = row == Bands ? radius : (radius - .10f) * row / (Bands - 1);
                        Vector3 offset = ray * distance;
                        if (row > 0 && arena && arena.TryGround(center + offset, out var point, 0))
                            offset.y = point.y - center.y;
                        vertices[row * Stride + i] = offset + Vector3.up * .048f;
                    }
                }
                mesh.vertices = vertices;
                mesh.RecalculateBounds();
            }
            var fill = new Color32(255, 32, 12, (byte)(28 + 76 * progress * progress));
            var rim = new Color32(255, (byte)(68 + 88 * progress), 24, 245);
            for (int j = 0; j < colors.Length; j++)
                colors[j] = j >= Bands * Stride || (!full && (j % Stride == 0 || j % Stride == Segments)) ? rim : fill;
            mesh.colors32 = colors;
        }

        public void Hide()
        {
            if (root.activeSelf) root.SetActive(false);
        }

        public void Dispose()
        {
            Object.Destroy(root);
            Object.Destroy(mesh);
        }
    }
}
