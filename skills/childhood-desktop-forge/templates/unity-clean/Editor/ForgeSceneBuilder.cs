using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WindowStrike.RuntimeDesktop;

namespace ChildhoodForge.EditorTools
{
    /// <summary>
    /// Creates the minimum scene the WindowStrike desktop runtime expects:
    /// a camera and a scene named DesktopPrototype.
    /// </summary>
    public static class ForgeSceneBuilder
    {
        public const string ScenePath = "Assets/Forge/Scenes/DesktopPrototype.unity";

        private const string EntryPath = "Assets/Forge/Runtime/ForgeGame.cs";

        internal static Type EntryType()
        {
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(EntryPath);
            var entry = script != null ? script.GetClass() : null;
            if (entry == null || entry.IsAbstract || !typeof(MonoBehaviour).IsAssignableFrom(entry))
            {
                throw new InvalidOperationException(
                    $"Implement the playable loop in {EntryPath} as a concrete ForgeGame MonoBehaviour first.");
            }

            return entry;
        }

        [MenuItem("Forge/Rebuild Desktop Prototype Scene")]
        public static void Rebuild()
        {
            var entry = EntryType();
            if (DesktopRuntimeProfile.UsesColliders)
            {
                EnsureLayer("Ground");
            }
            Directory.CreateDirectory("Assets/Forge/Scenes");

            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Single);

            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 7.5f;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            // Alpha 0 keeps the player window transparent so the desktop and
            // the real windows remain visible behind the overlay.
            camera.backgroundColor = new Color(0.015f, 0.02f, 0.035f, 0f);
            cameraObject.AddComponent<AudioListener>();
            new GameObject("Game").AddComponent(entry);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException(
                    $"Could not save desktop scene at {ScenePath}");
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Rebuilt {ScenePath}");
        }

        private static void EnsureLayer(string layerName)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(
                "ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
            {
                Debug.LogWarning("Could not read TagManager.asset; Ground layer not ensured.");
                return;
            }

            var tagManager = new SerializedObject(assets[0]);
            var layers = tagManager.FindProperty("layers");
            if (layers == null)
            {
                Debug.LogWarning("TagManager has no layers property; Ground layer not ensured.");
                return;
            }

            for (var index = 0; index < layers.arraySize; index++)
            {
                if (layers.GetArrayElementAtIndex(index).stringValue == layerName)
                {
                    return;
                }
            }

            // 0-7 are Unity's built-in layers; user layers start at 8.
            for (var index = 8; index < layers.arraySize; index++)
            {
                var layer = layers.GetArrayElementAtIndex(index);
                if (string.IsNullOrEmpty(layer.stringValue))
                {
                    layer.stringValue = layerName;
                    tagManager.ApplyModifiedProperties();
                    AssetDatabase.SaveAssets();
                    return;
                }
            }

            Debug.LogWarning(
                $"No free user layer for '{layerName}'. " +
                "Add it in Project Settings > Tags and Layers.");
        }
    }
}
