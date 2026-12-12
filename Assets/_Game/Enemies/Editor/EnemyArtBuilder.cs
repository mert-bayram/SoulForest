using System.Linq;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;

namespace Walogamejam.Enemies.Editor
{
    // Builds the look of Uçan Göz and Süvari Hayalet:
    // - sprite import settings of the hand-drawn eye sprites and the mana icon (Sprite, alpha is transparency, no mipmaps),
    // - materials in Materials/Runtime, cloned from shipped ones so builds keep the URP shaders (no runtime Shader.Find),
    // - Enemies/FlyingEye.prefab (new) and the Visual + charge line of Enemies/EliteEnemy.prefab (the rider made of cubes).
    // Safe to re-run: materials and figures are rebuilt, Inspector tuning on the enemy components is kept.
    internal static class EnemyArtBuilder
    {
        const string EyeArt = "Assets/_Game/Art/Enemies/FlyingEye";
        const string ManaIcon = "Assets/_Game/Art/UI/mana.png";
        const string MaterialDir = "Assets/_Game/Materials/Runtime";
        const string EyePrefab = "Assets/_Game/Enemies/FlyingEye.prefab";
        const string ElitePrefab = "Assets/_Game/Enemies/EliteEnemy.prefab";
        const string SpriteSource = MaterialDir + "/XpOrbSprite.mat";   // URP Unlit, transparent, textured
        const string GhostSource = MaterialDir + "/Ghost.mat";          // URP Unlit, transparent
        const string LineSource = MaterialDir + "/AugLightningRing.mat"; // URP Particles Unlit: vertex colours for lines

        [MenuItem("Walogamejam/Build Enemy Art (Uçan Göz, Süvari Hayalet)")]
        public static void Build()
        {
            ImportSettings();
            var front = SpriteMaterial("FlyingEyeFront", "eyeboss_front");
            var side = SpriteMaterial("FlyingEyeSide", "eyebossLef_rig");
            var back = SpriteMaterial("FlyingEyeBack", "eyeboss_back");
            var line = Clone("EnemyIndicator", LineSource, Color.white);
            line.SetFloat("_Cull", 0); // double sided: the rider's charge line lies flat on the ground
            line.SetFloat("_Blend", 0); // alpha blend: red stays red on the dark ground (the source ring is additive)
            line.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            line.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            var ghost = Clone("SpectralRider", GhostSource, new Color(.09f, .07f, .14f, .62f));
            var ghostDark = Clone("SpectralRiderDark", GhostSource, new Color(.03f, .02f, .05f, .8f));
            var ghostGlow = Clone("SpectralRiderEyes", GhostSource, new Color(.85f, .2f, .25f, .9f));
            BuildEye(front, side, back, line);
            BuildRider(ghost, ghostDark, ghostGlow, line);
            RegisterNetworkPrefab(EyePrefab);
            AssetDatabase.SaveAssets();
            Debug.Log("Enemy art built: FlyingEye.prefab, EliteEnemy.prefab (Süvari Hayalet), materials in " + MaterialDir);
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

        // ---------- Süvari Hayalet ----------

        static void BuildRider(Material ghost, Material dark, Material eyes, Material line)
        {
            var root = PrefabUtility.LoadPrefabContents(ElitePrefab);
            var visual = Fresh(root.transform, "Visual");
            // Local units under the root (scale 1.5); y -0.75 is the ground before the hover lift. Forward is +z.
            Cube(visual, "Steed body", ghost, new Vector3(0, -.12f, 0), new Vector3(.7f, .55f, 1.5f));
            Cube(visual, "Steed chest", ghost, new Vector3(0, -.02f, .62f), new Vector3(.62f, .6f, .4f), new Vector3(-12, 0, 0));
            Cube(visual, "Steed neck", ghost, new Vector3(0, .32f, .8f), new Vector3(.32f, .65f, .32f), new Vector3(30, 0, 0));
            Cube(visual, "Steed head", ghost, new Vector3(0, .58f, 1.06f), new Vector3(.3f, .28f, .55f), new Vector3(18, 0, 0));
            Cube(visual, "Steed eyes", eyes, new Vector3(0, .63f, 1.15f), new Vector3(.34f, .06f, .08f), new Vector3(18, 0, 0));
            Cube(visual, "Mane", dark, new Vector3(0, .5f, .72f), new Vector3(.12f, .5f, .3f), new Vector3(30, 0, 0));
            // Legs fade into wisps: short, tilted back like a gallop frozen in mid-air.
            Cube(visual, "Fore wisp L", ghost, new Vector3(-.22f, -.52f, .5f), new Vector3(.16f, .4f, .16f), new Vector3(-25, 0, 0));
            Cube(visual, "Fore wisp R", ghost, new Vector3(.22f, -.5f, .35f), new Vector3(.16f, .36f, .16f), new Vector3(20, 0, 0));
            Cube(visual, "Hind wisp L", ghost, new Vector3(-.22f, -.5f, -.5f), new Vector3(.16f, .38f, .16f), new Vector3(35, 0, 0));
            Cube(visual, "Hind wisp R", ghost, new Vector3(.22f, -.5f, -.62f), new Vector3(.16f, .34f, .16f), new Vector3(-20, 0, 0));
            Cube(visual, "Tail", dark, new Vector3(0, .02f, -.85f), new Vector3(.12f, .14f, .5f), new Vector3(-35, 0, 0));
            // Rider: torso, head, lance on the right, shield on the left.
            Cube(visual, "Rider torso", dark, new Vector3(0, .42f, -.05f), new Vector3(.46f, .55f, .3f), new Vector3(-8, 0, 0));
            Cube(visual, "Rider head", dark, new Vector3(0, .8f, .0f), new Vector3(.26f, .28f, .26f));
            Cube(visual, "Rider eyes", eyes, new Vector3(0, .82f, .13f), new Vector3(.2f, .05f, .03f));
            Cube(visual, "Helm crest", ghost, new Vector3(0, .98f, -.05f), new Vector3(.05f, .14f, .34f));
            Cube(visual, "Lance", dark, new Vector3(.34f, .45f, .55f), new Vector3(.07f, .07f, 2.1f), new Vector3(4, 0, 0));
            Cube(visual, "Lance guard", ghost, new Vector3(.34f, .42f, -.05f), new Vector3(.2f, .2f, .12f));
            Cube(visual, "Shield", ghost, new Vector3(-.34f, .35f, .08f), new Vector3(.06f, .5f, .4f));
            Cube(visual, "Shield boss", eyes, new Vector3(-.38f, .37f, .08f), new Vector3(.04f, .1f, .1f));
            Cube(visual, "Cloak", ghost, new Vector3(0, .32f, -.32f), new Vector3(.5f, .55f, .1f), new Vector3(25, 0, 0));
            var chargeLine = Line(root.transform, "ChargeLine", line, .07f, false);
            chargeLine.alignment = LineAlignment.TransformZ; // flat on the ground
            chargeLine.transform.rotation = Quaternion.Euler(90, 0, 0);

            var elite = root.GetComponent<EliteEnemy>();
            var so = new SerializedObject(elite);
            so.FindProperty("passThroughPlayers").boolValue = true;
            so.FindProperty("visual").objectReferenceValue = visual;
            so.FindProperty("chargeLine").objectReferenceValue = chargeLine;
            so.FindProperty("bodySize").vector2Value = new Vector2(1.1f, 1.5f);
            so.ApplyModifiedPropertiesWithoutUndo();
            var box = root.GetComponent<BoxCollider>();
            if (box != null) { box.center = Vector3.zero; box.size = new Vector3(.75f, 1.5f, 1.6f); }

            PrefabUtility.SaveAsPrefabAsset(root, ElitePrefab);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static void Cube(Transform parent, string name, Material material, Vector3 position, Vector3 scale, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
