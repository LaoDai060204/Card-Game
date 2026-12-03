using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Battle.UI.Editor
{
    internal static class BattleUiKitBuilder
    {
        private const string Kit = "Assets/UI/BattleKit";
        private const string Layouts = Kit + "/Layouts";
        private const string Sprites = Kit + "/Sprites";
        private const string Prefabs = Kit + "/Prefabs";

        [MenuItem("Battle/UI Kit/Create Editable Prefabs")]
        private static void CreatePrefabs()
        {
            if (!AssetDatabase.IsValidFolder(Prefabs))
                AssetDatabase.CreateFolder(Kit, "Prefabs");

            var sources = AssetDatabase.FindAssets("t:TextAsset", new[] { Layouts })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => path, StringComparer.Ordinal);
            var scene = EditorSceneManager.NewPreviewScene();
            var created = 0;
            try
            {
                foreach (var path in sources)
                {
                    var target = Prefabs + "/" + Path.GetFileNameWithoutExtension(path) + ".prefab";
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(target) != null)
                        continue;

                    var source = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                    var root = BattleKitView.Build(source.text, Load<Sprite>, Load<Texture2D>, AddText);
                    SceneManager.MoveGameObjectToScene(root, scene);
                    PrefabUtility.SaveAsPrefabAsset(root, target, out var saved);
                    Object.DestroyImmediate(root);
                    if (!saved)
                        throw new InvalidOperationException("Could not save " + target);
                    created++;
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }

            var folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(Prefabs);
            EditorGUIUtility.PingObject(folder);
            Debug.Log($"Battle UI Kit created {created} editable prefabs in {Prefabs}.");
        }

        private static void AddText(RectTransform node)
        {
            var text = node.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = "";
            text.fontSize = 30;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(.93f, .98f, 1f);
            text.raycastTarget = false;
        }

        private static T Load<T>(string name) where T : Object
        {
            var path = Sprites + "/" + name + ".png";
            return AssetDatabase.LoadAssetAtPath<T>(path) ??
                throw new InvalidOperationException("Missing Unity UI asset " + path);
        }
    }
}
