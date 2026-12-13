using System.Linq;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;

namespace Walogamejam.Enemies.Editor
{
    // Builds the look of Uçan Göz and Wraith:
    // - sprite import settings of the hand-drawn eye sprites and the mana icon (Sprite, alpha is transparency, no mipmaps),
    // - materials in Materials/Runtime, cloned from shipped ones so builds keep the URP shaders (no runtime Shader.Find),
    // - Enemies/FlyingEye.prefab (new) and the Visual + charge line of Enemies/EliteEnemy.prefab (Wraith).
    // Safe to re-run: materials and figures are rebuilt, Inspector tuning on the enemy components is kept.
    internal static class EnemyArtBuilder
    {
        const string EyeArt = "Assets/_Game/Art/Enemies/FlyingEye";
        const string ManaIcon = "Assets/_Game/Art/UI/mana.png";
        const string MaterialDir = "Assets/_Game/Materials/Runtime";
        const string EyePrefab = "Assets/_Game/Enemies/FlyingEye.prefab";
        const string ElitePrefab = "Assets/_Game/Enemies/EliteEnemy.prefab";
        const string SpriteSource = MaterialDir + "/XpOrbSprite.mat";   // URP Unlit, transparent, textured
        const string LineSource = MaterialDir + "/AugLightningRing.mat"; // URP Particles Unlit: vertex colours for lines

        [MenuItem("Walogamejam/Build Enemy Art (Uçan Göz, Wraith)")]
        public static void Build()
        {
            ImportSettings();
            var front = SpriteMaterial("FlyingEyeFront", "eyeboss_front");
            var side = SpriteMaterial("FlyingEyeSide", "eyebossLef_rig");
            var back = SpriteMaterial("FlyingEyeBack", "eyeboss_back");
            var line = Clone("EnemyIndicator", LineSource, Color.white);
            line.SetFloat("_Cull", 0); // double sided: Wraith's charge line lies flat on the ground
            line.SetFloat("_Blend", 0); // alpha blend: red stays red on the dark ground (the source ring is additive)
            line.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            line.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            BuildEye(front, side, back, line);
            BuildWraith();
            RegisterNetworkPrefab(EyePrefab);
            AssetDatabase.SaveAssets();
            Debug.Log("Enemy art built: FlyingEye.prefab, EliteEnemy.prefab (Wraith), materials in " + MaterialDir);
        }

        static void ImportSettings()
        {
            foreach (var path in new[] { $"{EyeArt}/eyeboss_front.png", $"{EyeArt}/eyebossLef_rig.png", $"{EyeArt}/eyeboss_back.png", ManaIcon })
            {
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer) { Debug.LogWarning("Missing " + path); continue; }
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }

        static Material Clone(string name, string source, Color color)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(AssetDatabase.LoadAssetAtPath<Material>(source)) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material SpriteMaterial(string name, string texture)
        {
            var material = Clone(name, SpriteSource, Color.white);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{EyeArt}/{texture}.png");
            material.SetTexture("_BaseMap", tex);
            material.SetTexture("_MainTex", tex);
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---------- Uçan Göz ----------

        static void BuildEye(Material front, Material side, Material back, Material line)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(EyePrefab);
            var root = existing != null ? PrefabUtility.LoadPrefabContents(EyePrefab) : new GameObject("FlyingEye");
            if (existing == null)
            {
                root.AddComponent<SphereCollider>();
                root.AddComponent<NetworkObject>();
                root.AddComponent<NetworkTransform>();
                root.AddComponent<FlyingEye>();
            }
            var collider = root.GetComponent<SphereCollider>();
            collider.radius = .5f;
            var eye = root.GetComponent<FlyingEye>();
            var visual = Fresh(root.transform, "Visual");
            var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var f = Quad(visual, "Front", quad, front);
            var s = Quad(visual, "Side", quad, side);
            var b = Quad(visual, "Back", quad, back);
            var aim = Line(root.transform, "AimLine", line, .06f, false);
            var circle = Line(root.transform, "GroundCircle", line, .08f, true);

            var so = new SerializedObject(eye);
            if (existing == null)
            {
                so.FindProperty("speed").floatValue = 6.5f;
                so.FindProperty("health").floatValue = 34;
                so.FindProperty("damage").floatValue = 16;
                so.FindProperty("xpDrop").floatValue = 12;
                so.FindProperty("bodySize").vector2Value = new Vector2(1.1f, 1.1f);
            }
            so.FindProperty("passThroughPlayers").boolValue = true;
            so.FindProperty("front").objectReferenceValue = f;
            so.FindProperty("side").objectReferenceValue = s;
            so.FindProperty("back").objectReferenceValue = b;
            so.FindProperty("aimLine").objectReferenceValue = aim;
            so.FindProperty("groundCircle").objectReferenceValue = circle;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, EyePrefab);
            if (existing != null) PrefabUtility.UnloadPrefabContents(root); else Object.DestroyImmediate(root);
        }

        static Transform Quad(Transform parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        static LineRenderer Line(Transform parent, string name, Material material, float width, bool loop)
        {
            var existing = parent.Find(name);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = material;
            lr.useWorldSpace = true;
            lr.loop = loop;
            lr.positionCount = 0;
            lr.startWidth = lr.endWidth = width;
            lr.numCapVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.alignment = LineAlignment.View;
            lr.enabled = false;
            return lr;
        }

        static Transform Fresh(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        // ---------- Wraith ----------

        [MenuItem("Walogamejam/Refresh Wraith Visual")]
        public static void BuildWraith()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Enemies/Wraith/WraithView.prefab");
            if (!model) throw new System.InvalidOperationException("Missing WraithView prefab");
            var root = PrefabUtility.LoadPrefabContents(ElitePrefab);
            try
            {
                // Preserve the network root, charge indicator, collider and hover pivot.
                var visual = root.transform.Find("Visual");
                for (int i = visual.childCount - 1; i >= 0; i--)
                    Object.DestroyImmediate(visual.GetChild(i).gameObject);
                var view = (GameObject)PrefabUtility.InstantiatePrefab(model, visual);
                view.transform.localPosition = Vector3.down * .79f;
                PrefabUtility.SaveAsPrefabAsset(root, ElitePrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void RegisterNetworkPrefab(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/DefaultNetworkPrefabs.asset");
            if (prefab == null || list == null) { Debug.LogWarning("Network prefab list or prefab missing"); return; }
            if (list.PrefabList.Any(p => p.Prefab == prefab)) return;
            list.Add(new NetworkPrefab { Prefab = prefab });
            EditorUtility.SetDirty(list);
        }
    }
}
