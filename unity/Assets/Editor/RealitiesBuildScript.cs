using System;
using System.IO;
using Realities.Unity.Duel;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Realities.Unity.Editor
{
    public static class RealitiesBuildScript
    {
        private const string ScenesFolder = "Assets/Scenes";
        private const string DefaultScenePath = "Assets/Scenes/HideoutDuel.unity";
        private const string DefaultOutputPath = "Builds/Windows64/Realities.exe";

        [MenuItem("Realities/Scena/Crea o Aggiorna Scena Covo Segreto")]
        public static void CreateOrUpdateHideoutSceneMenu()
        {
            CreateOrUpdateHideoutScene();
        }

        [MenuItem("Realities/Build/Build Windows 64-bit (Locale)")]
        public static void BuildWindowsLocal()
        {
            BuildWindowsPlayer(DefaultOutputPath);
        }

        public static void BuildFromCi()
        {
            var customPath = GetCommandLineArg("-customBuildPath");
            var outputPath = string.IsNullOrWhiteSpace(customPath) ? DefaultOutputPath : customPath;
            BuildWindowsPlayer(outputPath);
        }

        public static string CreateOrUpdateHideoutScene()
        {
            if (!AssetDatabase.IsValidFolder(ScenesFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var cam = cameraGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.010f, 0.013f, 0.024f, 1f);
            cameraGo.AddComponent<AudioListener>();
            cameraGo.transform.position = new Vector3(0f, 1.56f, -1.72f);
            cameraGo.transform.LookAt(new Vector3(0f, 0.84f, 0.10f));

            var root = new GameObject("RealitiesDuelPrototype");
            root.AddComponent<DuelSessionController>();

            EditorSceneManager.SaveScene(scene, DefaultScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(DefaultScenePath, true),
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Realities: scena Vorton Hub salvata in " + DefaultScenePath);
            return DefaultScenePath;
        }

        private static void BuildWindowsPlayer(string outputPath)
        {
            UrpAutoConfigurator.EnsureUrpConfigured(false);

            if (!File.Exists(DefaultScenePath))
            {
                CreateOrUpdateHideoutScene();
            }
            else
            {
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(DefaultScenePath, true),
                };
            }

            var outputDir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { DefaultScenePath },
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception("Build Windows 64-bit fallita: " + report.summary.result);
            }

            Debug.Log(
                "Realities: build Windows 64-bit completata in "
                    + outputPath
                    + " ("
                    + report.summary.totalSize
                    + " byte)."
            );
        }

        private static string GetCommandLineArg(string argName)
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], argName, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }

            return string.Empty;
        }
    }
}
