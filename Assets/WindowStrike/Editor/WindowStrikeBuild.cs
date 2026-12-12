using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;

namespace WindowStrike.EditorTools
{
    public static class WindowStrikeBuild
    {
        private const string TitleScenePath = "Assets/Scenes/Title.unity";
        private const string DesktopScenePath = "Assets/WindowStrike/Scenes/DesktopPrototype.unity";
        private const string AppIconPath =
            "Assets/WindowStrike/Art/WindowStrikeAppIcon.png";
        private const string ApplicationIdentifier = "dev.windowstrike.prototype";
        private const string DefaultBuildVersion = "1.0.0";
        private const string VersionArgument = "-windowstrikeVersion";
        private const string ReleaseArgument = "-windowstrikeRelease";
        private const string MacBuildPath = "Builds/macOS/WindowStrike.app";
        private const string WindowsBuildPath = "Builds/Windows/WindowStrike.exe";

        [MenuItem("WindowStrike/Open Contra Baseline")]
        public static void OpenPlayablePrototype()
        {
            EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScenePath);
        }

        [MenuItem("WindowStrike/Build macOS Contra Baseline")]
        public static void BuildMacPrototype()
        {
            if (!EnsureActiveBuildTarget(BuildTarget.StandaloneOSX))
            {
                return;
            }

            CleanBuildOutput(Path.GetDirectoryName(MacBuildPath));
            ConfigurePlayer();
            DesktopPrototypeSceneBuilder.Rebuild();
            Directory.CreateDirectory(Path.GetDirectoryName(MacBuildPath));

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { TitleScenePath, DesktopScenePath },
                locationPathName = MacBuildPath,
                target = BuildTarget.StandaloneOSX,
                options = ResolveBuildOptions()
            });

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"WindowStrike macOS build failed: {report.summary.result} " +
                    $"({report.summary.totalErrors} errors)");
            }

            SignMacOsPlayer(MacBuildPath);
            ValidateAddressables(
                Path.Combine(
                    MacBuildPath,
                    "Contents/Resources/Data/StreamingAssets/aa"),
                "StandaloneOSX",
                "StandaloneWindows64");

            UnityEngine.Debug.Log(
                $"WindowStrike macOS prototype built at {Path.GetFullPath(MacBuildPath)}");
        }

        [MenuItem("WindowStrike/Build Windows Contra Baseline")]
        public static void BuildWindowsPrototype()
        {
            if (!EnsureActiveBuildTarget(BuildTarget.StandaloneWindows64))
            {
                return;
            }

            CleanBuildOutput(Path.GetDirectoryName(WindowsBuildPath));
            ConfigurePlayer();
            ConfigureWindowsPlayer();
            DesktopPrototypeSceneBuilder.Rebuild();
            Directory.CreateDirectory(Path.GetDirectoryName(WindowsBuildPath));

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { TitleScenePath, DesktopScenePath },
                locationPathName = WindowsBuildPath,
                target = BuildTarget.StandaloneWindows64,
                options = ResolveBuildOptions()
            });

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"WindowStrike Windows x64 build failed: " +
                    $"{report.summary.result} ({report.summary.totalErrors} errors). " +
                    "Confirm that Unity Windows Build Support is installed.");
            }

            ValidateAddressables(
                Path.Combine(
                    Path.GetDirectoryName(WindowsBuildPath),
                    "WindowStrike_Data/StreamingAssets/aa"),
                "StandaloneWindows64",
                "StandaloneOSX");

            UnityEngine.Debug.Log(
                $"WindowStrike Windows prototype built at " +
                $"{Path.GetFullPath(WindowsBuildPath)}");
        }

        private static bool EnsureActiveBuildTarget(BuildTarget expectedTarget)
        {
            var activeTarget = EditorUserBuildSettings.activeBuildTarget;
            if (activeTarget == expectedTarget)
            {
                return true;
            }

            if (UnityEngine.Application.isBatchMode)
            {
                throw new InvalidOperationException(
                    $"WindowStrike refused to build {expectedTarget} while Unity's " +
                    $"active target is {activeTarget}. Relaunch Unity with " +
                    $"-buildTarget {expectedTarget}; Addressables compile shaders for " +
                    "the active target, not BuildPlayerOptions.target.");
            }

            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(
                    BuildTargetGroup.Standalone,
                    expectedTarget))
            {
                throw new InvalidOperationException(
                    $"Could not switch Unity's active build target to {expectedTarget}. " +
                    "Install the matching Standalone Build Support module and try again.");
            }

            if (EditorUserBuildSettings.activeBuildTarget != expectedTarget)
            {
                UnityEngine.Debug.Log(
                    $"Switching Unity's active target to {expectedTarget}. " +
                    "Run the build command again after asset import finishes.");
                return false;
            }

            return true;
        }

        private static void CleanBuildOutput(string relativeOutputDirectory)
        {
            var buildsRoot = Path.GetFullPath("Builds")
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var outputDirectory = Path.GetFullPath(relativeOutputDirectory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var expectedPrefix = buildsRoot + Path.DirectorySeparatorChar;

            if (!outputDirectory.StartsWith(
                    expectedPrefix,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Refusing to clean build output outside {buildsRoot}: " +
                    outputDirectory);
            }

            if (Directory.Exists(outputDirectory))
            {
                Directory.Delete(outputDirectory, true);
            }
        }

        private static void ValidateAddressables(
            string relativeAddressablesRoot,
            string expectedTargetDirectory,
            string forbiddenTargetDirectory)
        {
            var addressablesRoot = Path.GetFullPath(relativeAddressablesRoot);
            var expectedDirectory = Path.Combine(
                addressablesRoot,
                expectedTargetDirectory);
            var forbiddenDirectory = Path.Combine(
                addressablesRoot,
                forbiddenTargetDirectory);

            if (!Directory.Exists(expectedDirectory))
            {
                throw new InvalidOperationException(
                    $"Build completed without {expectedTargetDirectory} Addressables at " +
                    $"{expectedDirectory}. The package is not safe to distribute.");
            }

            if (Directory.Exists(forbiddenDirectory))
            {
                throw new InvalidOperationException(
                    $"Build contains {forbiddenTargetDirectory} Addressables at " +
                    $"{forbiddenDirectory}. This would render shaders as purple blocks.");
            }

            var shaderBundles = Directory.GetFiles(
                expectedDirectory,
                "*unitybuiltinshaders*.bundle",
                SearchOption.AllDirectories);
            if (shaderBundles.Length == 0)
            {
                throw new InvalidOperationException(
                    $"No built-in shader bundle was found for {expectedTargetDirectory} " +
                    $"under {expectedDirectory}.");
            }
        }

        private static void SignMacOsPlayer(
            string relativeAppPath)
        {
#if UNITY_EDITOR_OSX
            var appPath = Path.GetFullPath(relativeAppPath);
            // A fingerprint selects a Keychain identity, never a private key in the repository.
            // Do not accept a name prefix: codesign could silently select a different certificate.
            var identity = Environment.GetEnvironmentVariable("WINDOWSTRIKE_MAC_SIGN_IDENTITY")?.Trim();
            if (string.IsNullOrEmpty(identity))
            {
                if (Environment.GetEnvironmentVariable("WINDOWSTRIKE_REQUIRE_MAC_SIGNING") == "1")
                    throw new InvalidOperationException("Configure WINDOWSTRIKE_MAC_SIGN_IDENTITY for distribution.");

                identity = "-";
                UnityEngine.Debug.LogWarning("WindowStrike: ad-hoc signed build. " +
                    "See docs/building.md for release signing.");
            }
            else if (identity.Length != 40 || !Array.TrueForAll(identity.ToCharArray(), Uri.IsHexDigit))
                throw new InvalidOperationException(
                    "WINDOWSTRIKE_MAC_SIGN_IDENTITY must be the full 40-hex codesigning identity fingerprint.");

            var sign = "--force --sign " + identity + " ";
            var nestedCode = new List<string>();
            nestedCode.AddRange(Directory.GetFiles(
                appPath,
                "*.dylib",
                SearchOption.AllDirectories));

            var nestedDirectoryPatterns = new[]
            {
                "*.bundle",
                "*.framework",
                "*.app",
                "*.xpc"
            };
            for (var patternIndex = 0;
                 patternIndex < nestedDirectoryPatterns.Length;
                 patternIndex++)
            {
                nestedCode.AddRange(Directory.GetDirectories(
                    appPath,
                    nestedDirectoryPatterns[patternIndex],
                    SearchOption.AllDirectories));
            }

            // Seal from the inside out. Let codesign derive the requirement from
            // the signing certificate and bundle ID, not just a spoofable string.
            nestedCode.Sort((left, right) => right.Length.CompareTo(left.Length));
            for (var codeIndex = 0; codeIndex < nestedCode.Count; codeIndex++)
            {
                RunCodeSign(
                    sign + QuoteProcessArgument(nestedCode[codeIndex]));
            }

            RunCodeSign(sign + QuoteProcessArgument(appPath));
            RunCodeSign("--verify --deep --strict --all-architectures " + QuoteProcessArgument(appPath));
            if (identity != "-")
            {
                // Fail the build on an unexpected signer or bundle ID, before archiving.
                var requirement = $"=identifier \"{ApplicationIdentifier}\" and certificate leaf = H\"{identity}\"";
                RunCodeSign("--verify --all-architectures -R " + QuoteProcessArgument(requirement)
                    + " " + QuoteProcessArgument(appPath));
                UnityEngine.Debug.Log("WindowStrike: verified certificate-backed macOS signature.");
            }
#endif
        }

        private static void RunCodeSign(string arguments)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "/usr/bin/codesign",
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using (var process = Process.Start(startInfo))
            {
                if (process == null)
                {
                    throw new InvalidOperationException(
                        "Could not start /usr/bin/codesign.");
                }

                var standardOutput = process.StandardOutput.ReadToEnd();
                var standardError = process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    throw new InvalidOperationException(
                        $"codesign failed ({process.ExitCode}).\n" +
                        standardOutput + standardError);
                }
            }
        }

        private static string QuoteProcessArgument(string value)
        {
            return "\"" + value
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"") + "\"";
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "WindowStrike Learning Project";
            PlayerSettings.productName = "WindowStrike";
            PlayerSettings.bundleVersion = ResolveBuildVersion();
            PlayerSettings.SetApplicationIdentifier(
                BuildTargetGroup.Standalone,
                ApplicationIdentifier);
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            // A normal same-Space window is converted to a borderless overlay
            // at runtime. Unity's FullScreenWindow creates an isolated macOS
            // Space where CoreGraphics cannot see the user's desktop windows.
            PlayerSettings.fullScreenMode = UnityEngine.FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = false;
            PlayerSettings.runInBackground = true;
            PlayerSettings.preserveFramebufferAlpha = true;
            ConfigureStandaloneIcons();
        }

        private static string ResolveBuildVersion()
        {
            var arguments = Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length - 1; index++)
            {
                if (!string.Equals(
                        arguments[index],
                        VersionArgument,
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var version = arguments[index + 1].Trim();
                if (Version.TryParse(version, out _))
                {
                    return version;
                }

                throw new InvalidOperationException(
                    $"Invalid WindowStrike build version '{version}'. " +
                    "Use a numeric version such as 1.0.0.");
            }

            return DefaultBuildVersion;
        }

        private static BuildOptions ResolveBuildOptions()
        {
            var arguments = Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length; index++)
            {
                if (string.Equals(
                        arguments[index],
                        ReleaseArgument,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return BuildOptions.None;
                }
            }

            return BuildOptions.Development;
        }

        private static void ConfigureStandaloneIcons()
        {
            var appIcon = AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(
                AppIconPath);
            if (appIcon == null)
            {
                throw new InvalidOperationException(
                    $"WindowStrike app icon is missing at {AppIconPath}");
            }

            var iconSizes = PlayerSettings.GetIconSizesForTargetGroup(
                BuildTargetGroup.Standalone);
            var icons = new UnityEngine.Texture2D[iconSizes.Length];
            for (var index = 0; index < icons.Length; index++)
            {
                icons[index] = appIcon;
            }

            PlayerSettings.SetIconsForTargetGroup(
                BuildTargetGroup.Standalone,
                icons);
        }

        private static void ConfigureWindowsPlayer()
        {
            // The native transparent overlay is verified against D3D11 first.
            // Keeping one graphics API removes a D3D11/D3D12 launch-time
            // behavior difference from the initial Windows acceptance pass.
            PlayerSettings.SetUseDefaultGraphicsAPIs(
                BuildTarget.StandaloneWindows64,
                false);
            PlayerSettings.SetGraphicsAPIs(
                BuildTarget.StandaloneWindows64,
                new[] { GraphicsDeviceType.Direct3D11 });
        }
    }
}
