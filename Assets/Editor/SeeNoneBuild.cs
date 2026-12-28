using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace SeeNone
{
    public static class SeeNoneBuild
    {
        private const string IslandScene = "Assets/Scenes/GelgitAdasi.unity";

        [MenuItem("SeeNone/Gelgit Adası sahnesini aç")]
        public static void OpenIsland()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(IslandScene);
        }

        [MenuItem("SeeNone/Android test APK oluştur")]
        public static void AndroidApk() => AndroidBuild(false);

        [MenuItem("SeeNone/Android imzalı AAB oluştur")]
        public static void AndroidBundle() => AndroidBuild(true);

        private static void AndroidBuild(bool bundle)
        {
            const BuildTarget target = BuildTarget.Android;
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, target))
                throw new BuildFailedException("Bu Unity kurulumu için Android Build Support, SDK, NDK ve OpenJDK gerekli.");

            if (EditorUserBuildSettings.activeBuildTarget != target)
                throw new BuildFailedException("File > Build Profiles üzerinden Android profilini etkinleştir ve tekrar dene.");

            if (bundle && (!PlayerSettings.Android.useCustomKeystore
                || string.IsNullOrWhiteSpace(PlayerSettings.Android.keystoreName)
                || string.IsNullOrWhiteSpace(PlayerSettings.Android.keyaliasName)
                || string.IsNullOrWhiteSpace(PlayerSettings.Android.keystorePass)
                || string.IsNullOrWhiteSpace(PlayerSettings.Android.keyaliasPass)))
                throw new BuildFailedException("Player Settings > Publishing Settings bölümünde yükleme anahtarını ve parolalarını seç.");

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.seenone.gelgitadasi");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
            PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
            PlayerSettings.SetGraphicsAPIs(target, new[] { GraphicsDeviceType.OpenGLES3 });
            bool previousBundle = EditorUserBuildSettings.buildAppBundle;
            bool previousKeystore = PlayerSettings.Android.useCustomKeystore;
            string directory = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Android");
            Directory.CreateDirectory(directory);
            string extension = bundle ? "aab" : "apk";
            string destination = Path.Combine(directory, $"SeeNone-{PlayerSettings.bundleVersion}.{extension}");
            try
            {
                EditorUserBuildSettings.buildAppBundle = bundle;
                PlayerSettings.Android.useCustomKeystore = bundle;
                BuildReport result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { IslandScene },
                    locationPathName = destination,
                    target = target,
                    options = BuildOptions.None
                });
                if (result.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("SeeNone Android derlemesi tamamlanamadı. Console günlüğünü kontrol et.");
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = previousBundle;
                PlayerSettings.Android.useCustomKeystore = previousKeystore;
            }

            Debug.Log("SeeNone Android çıktısı " + destination);
        }
    }
}
