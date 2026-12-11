using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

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
            ApplyIdentity();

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

            Debug.Log($"Built {path}");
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
