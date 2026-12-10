using UnityEditor;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Walogamejam.Environment.Editor
{
    [InitializeOnLoad]
    internal static class ForestTreePlacement
    {
        const string Models = "Assets/_Game/Environment/Models/";

        static ForestTreePlacement() => SceneView.duringSceneGui += OnSceneGUI;

        const string Expand = "Tools/Orman/Aralığı genişlet";
        const string Contract = "Tools/Orman/Aralığı daralt";

        [MenuItem(Expand)]
        static void ExpandSpacing() => ChangeSpacing(1.1f);

        [MenuItem(Contract)]
        static void ContractSpacing() => ChangeSpacing(1f / 1.1f);

        static Transform[] SelectedTrees() => Selection.gameObjects
            .Where(o => o.scene == SceneManager.GetActiveScene())
            .Select(PrefabUtility.GetNearestPrefabInstanceRoot)
            .Where(o => o != null && IsTree(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(o)))
            .Distinct().Select(o => o.transform).ToArray();

        static bool IsTree(string path) => path == Models + "smalltree.fbx" ||
            path == Models + "mediumtree.fbx" || path == Models + "largetree.fbx";

        [MenuItem(Expand, true)]
        [MenuItem(Contract, true)]
        static bool CanChangeSpacing() => !Application.isPlaying && SelectedTrees().Length >= 2;

        static void ChangeSpacing(float factor)
        {
            var trees = SelectedTrees();
            if (trees.Length < 2) return;
            var center = Vector3.zero;
            foreach (var tree in trees) center += tree.position;
            center /= trees.Length;
            var ground = Object.FindObjectsByType<MeshCollider>().FirstOrDefault(c =>
                c.gameObject.scene == SceneManager.GetActiveScene() &&
                AssetDatabase.GetAssetPath(c.sharedMesh) == Models + "plane.fbx");
            Undo.RecordObjects(trees, "Ağaç aralığını değiştir");
            foreach (var tree in trees)
            {
                var pos = center + (tree.position - center) * factor;
                pos.y = tree.position.y;
                if (ground != null)
                {
                    var bounds = ground.bounds;
                    var ray = new Ray(new Vector3(pos.x, bounds.max.y + 1f, pos.z), Vector3.down);
                    var parts = tree.GetComponentsInChildren<Renderer>();
                    if (parts.Length > 0 && ground.Raycast(ray, out var hit, bounds.size.y + 2f))
                        pos.y += hit.point.y - parts.Min(r => r.bounds.min.y);
                }
                tree.position = pos;
                PrefabUtility.RecordPrefabInstancePropertyModifications(tree);
            }
        }

        static void OnSceneGUI(SceneView view)
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != "ForestArena" || Application.isPlaying) return;
            var e = Event.current;
            if (e.type == EventType.Repaint)
            {
                var boundary = Resources.Load<ArenaBoundary>("ForestArenaBoundary");
                if (boundary != null)
                {
                    using (new Handles.DrawingScope(Color.cyan))
                        Handles.DrawWireDisc(new Vector3(boundary.center.x, 0, boundary.center.y), Vector3.up, boundary.radius);
                }
                return;
            }
            if (e.type != EventType.DragUpdated && e.type != EventType.DragPerform) return;
            var items = DragAndDrop.objectReferences;
            if (items.Length != 1 || !(items[0] is GameObject model)) return;
            string path = AssetDatabase.GetAssetPath(model);
            if (!IsTree(path)) return;
            Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            foreach (var hit in Physics.RaycastAll(ray))
            {
                if (hit.collider.gameObject.scene != scene ||
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(hit.collider.gameObject) != Models + "plane.fbx") continue;
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                if (e.type == EventType.DragPerform)
                {
                    DragAndDrop.AcceptDrag();
                    var tree = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
                    tree.transform.position = hit.point;
                    float bottom = float.PositiveInfinity;
                    foreach (var part in tree.GetComponentsInChildren<Renderer>())
                        bottom = Mathf.Min(bottom, part.bounds.min.y);
                    if (!float.IsInfinity(bottom)) tree.transform.position += Vector3.up * (hit.point.y - bottom);
                    Undo.RegisterCreatedObjectUndo(tree, "Place forest tree");
                    Selection.activeGameObject = tree;
                }
                e.Use();
                return;
            }
        }
    }
}
