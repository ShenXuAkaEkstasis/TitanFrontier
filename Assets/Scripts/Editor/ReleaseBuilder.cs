#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TitanFrontier.Core
{
    /// <summary>
    /// Editor-only release helper. It does not modify gameplay systems or balance.
    /// Builds the tested prototype from Assets/Scenes/Main.unity.
    /// </summary>
    public static class ReleaseBuilder
    {
        private const string MainScene = "Assets/Scenes/Main.unity";
        private const string BuildsRoot = "Builds";

        [MenuItem("Titan Frontier/Build/Validate Release Project")]
        public static void ValidateReleaseProject()
        {
            ValidateOrThrow();
            Debug.Log("Titan Frontier release validation PASSED.");
        }

        [MenuItem("Titan Frontier/Build/Build Current Platform")]
        public static void BuildCurrentPlatform()
        {
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;

            switch (target)
            {
                case BuildTarget.StandaloneOSX:
                    Build(target, Path.Combine(BuildsRoot, "macOS", "Titan Frontier.app"));
                    break;
                case BuildTarget.StandaloneWindows:
                case BuildTarget.StandaloneWindows64:
                    Build(BuildTarget.StandaloneWindows64,
                        Path.Combine(BuildsRoot, "Windows", "TitanFrontier.exe"));
                    break;
                case BuildTarget.StandaloneLinux64:
                    Build(target, Path.Combine(BuildsRoot, "Linux", "TitanFrontier.x86_64"));
                    break;
                default:
                    throw new InvalidOperationException(
                        $"Unsupported active build target: {target}. " +
                        "Use one of the platform-specific Titan Frontier build menu items.");
            }
        }

        [MenuItem("Titan Frontier/Build/Build macOS")]
        public static void BuildMacOS()
        {
            Build(BuildTarget.StandaloneOSX,
                Path.Combine(BuildsRoot, "macOS", "Titan Frontier.app"));
        }

        [MenuItem("Titan Frontier/Build/Build Windows x64")]
        public static void BuildWindows64()
        {
            Build(BuildTarget.StandaloneWindows64,
                Path.Combine(BuildsRoot, "Windows", "TitanFrontier.exe"));
        }

        [MenuItem("Titan Frontier/Build/Build Linux x64")]
        public static void BuildLinux64()
        {
            Build(BuildTarget.StandaloneLinux64,
                Path.Combine(BuildsRoot, "Linux", "TitanFrontier.x86_64"));
        }

        private static void Build(BuildTarget target, string location)
        {
            ValidateOrThrow();

            string directory = Path.GetDirectoryName(location);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            AssetDatabase.SaveAssets();

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { MainScene },
                locationPathName = location,
                target = target,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Titan Frontier build failed: {summary.result} " +
                    $"({summary.totalErrors} errors, {summary.totalWarnings} warnings).");
            }

            Debug.Log(
                $"Titan Frontier build succeeded: {location} | " +
                $"{summary.totalSize / (1024f * 1024f):0.0} MB | " +
                $"{summary.totalTime}");
        }

        private static void ValidateOrThrow()
        {
            if (!File.Exists(MainScene))
            {
                throw new FileNotFoundException(
                    "Main scene is missing.", MainScene);
            }

            GameConfig config =
                AssetDatabase.LoadAssetAtPath<GameConfig>(
                    "Assets/Resources/GameConfig.asset");

            if (config == null)
            {
                throw new InvalidOperationException(
                    "Assets/Resources/GameConfig.asset is missing or invalid.");
            }

            string[] requiredScripts =
            {
                "Assets/Scripts/Core/GameManager.cs",
                "Assets/Scripts/Core/TurnManager.cs",
                "Assets/Scripts/Core/PrototypeBootstrap.cs",
                "Assets/Scripts/UI/PrototypeHUD.cs",
                "Assets/Scripts/Missions/TitanMissionManager.cs"
            };

            for (int i = 0; i < requiredScripts.Length; i++)
            {
                if (!File.Exists(requiredScripts[i]))
                {
                    throw new FileNotFoundException(
                        "Required prototype script is missing.",
                        requiredScripts[i]);
                }
            }
        }
    }
}
#endif
