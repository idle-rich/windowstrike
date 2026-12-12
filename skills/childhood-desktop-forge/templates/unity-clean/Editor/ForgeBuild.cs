using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChildhoodForge.EditorTools
{
    /// <summary>
    /// Batch-mode macOS and Windows builds for the generated slice.
    /// </summary>
    public static class ForgeBuild
    {
        [MenuItem("Forge/Build macOS")]
        public static void BuildMac()
        {
            Build(BuildTarget.StandaloneOSX, "Builds/macOS/ForgeGame.app");
        }

        [MenuItem("Forge/Build Windows")]
        public static void BuildWindows()
        {
            Build(BuildTarget.StandaloneWindows64, "Builds/Windows/ForgeGame.exe");
        }

        private static void Build(BuildTarget target, string path)
        {
            var entry = ForgeSceneBuilder.EntryType();
            ApplyIdentity();
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = false;
            PlayerSettings.runInBackground = true;
            PlayerSettings.preserveFramebufferAlpha = true;

            if (!File.Exists(ForgeSceneBuilder.ScenePath))
            {
                ForgeSceneBuilder.Rebuild();
            }

            if (EditorUserBuildSettings.activeBuildTarget != target)
            {
                var group = BuildPipeline.GetBuildTargetGroup(target);
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(group, target))
                {
                    throw new InvalidOperationException(
                        $"Could not switch build target to {target}. " +
                        "Install the matching Unity build-support module.");
                }
            }

            // Inspect the saved scene, not unsaved objects in the current editor.
            var preview = SceneManager.GetSceneByPath(ForgeSceneBuilder.ScenePath);
            var opened = !preview.isLoaded;
            if (opened)
            {
                preview = EditorSceneManager.OpenScene(ForgeSceneBuilder.ScenePath, OpenSceneMode.Additive);
            }
            else if (preview.isDirty)
            {
                throw new InvalidOperationException("Save the generated scene before building.");
            }
            try
            {
                var count = 0;
                foreach (var root in preview.GetRootGameObjects())
                {
                    foreach (var component in root.GetComponentsInChildren(entry, true))
                    {
                        if (component is Behaviour behaviour && behaviour.enabled
                            && behaviour.gameObject.activeInHierarchy)
                        {
                            count++;
                        }
                    }
                }

                if (count != 1)
                {
                    throw new InvalidOperationException(
                        $"Expected one active ForgeGame in the saved scene, found {count}. Rebuild the scene.");
                }

                ValidateDesktopCameras(preview);
            }
            finally
            {
                if (opened)
                {
                    EditorSceneManager.CloseScene(preview, true);
                }
            }

            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ForgeSceneBuilder.ScenePath },
                locationPathName = path,
                target = target,
                options = BuildOptions.None
            });

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Build failed: {report.summary.result} " +
                    $"({report.summary.totalErrors} errors). See the Unity log.");
            }

            var guid = report.summary.guid;
            File.WriteAllText(path + ".build.txt",
                $"{guid} {target} {DateTime.UtcNow:O} {PlayerSettings.productName}\n");
            Debug.Log($"Built {path} [{guid}]");
        }

        internal static void ValidateDesktopCameras(Scene scene)
        {
            // Check only this scene. Camera.main can belong to another open scene.
            var hasMainCamera = false;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var camera in root.GetComponentsInChildren<Camera>())
                {
                    if (!camera.isActiveAndEnabled || camera.targetTexture != null)
                    {
                        continue;
                    }

                    var isMain = camera.CompareTag("MainCamera");
                    hasMainCamera |= isMain && camera.targetDisplay == 0;
                    if (!isMain && (camera.clearFlags == CameraClearFlags.Depth
                        || camera.clearFlags == CameraClearFlags.Nothing))
                    {
                        continue;
                    }

                    if (camera.clearFlags != CameraClearFlags.SolidColor || camera.backgroundColor.a != 0f)
                    {
                        throw new InvalidOperationException(
                            $"Camera '{camera.name}' must clear to Solid Color with background alpha 0.");
                    }
                }
            }

            if (!hasMainCamera)
            {
                throw new InvalidOperationException(
                    "Add an active MainCamera targeting Display 1 without a RenderTexture.");
            }
        }

        private static void ApplyIdentity()
        {
            var productName = GetArgument("-forgeName");
            if (!string.IsNullOrEmpty(productName))
            {
                PlayerSettings.productName = productName;
            }

            var companyName = GetArgument("-forgeCompany");
            if (!string.IsNullOrEmpty(companyName))
            {
                PlayerSettings.companyName = companyName;
            }
        }

        private static string GetArgument(string flag)
        {
            var arguments = Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length - 1; index++)
            {
                if (string.Equals(
                        arguments[index],
                        flag,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return arguments[index + 1];
                }
            }

            return null;
        }
    }
}
