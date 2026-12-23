using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MisrPetroleum.Core;

namespace MisrPetroleum.Editor
{
    public static class BuildScript
    {
        private const string ScenePath = "Assets/Scenes/MainStation.unity";

        public static void EnsureMainScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            GameObject bootstrap = new GameObject("MisrPetroleumBootstrap");
            bootstrap.AddComponent<RuntimeBootstrap>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        public static void BuildAndroidAPK()
        {
            EnsureMainScene();

            PlayerSettings.companyName = "AllashyGames";
            PlayerSettings.productName = "محطة مصر للبترول";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.allashy.misrpetroleum");
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            EditorUserBuildSettings.buildAppBundle = false;

            string outDir = "build/Android";
            Directory.CreateDirectory(outDir);
            string apkPath = Path.Combine(outDir, "MisrPetroleumStation.apk");

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                throw new Exception("Android APK build failed: " + report.summary.result);
            }
            Debug.Log("APK built successfully at: " + apkPath);
        }
    }
}
