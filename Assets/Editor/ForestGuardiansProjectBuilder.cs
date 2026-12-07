using System.IO;
using ForestGuardians;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Android;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ForestGuardiansProjectBuilder
{
    [MenuItem("Forest Guardians/Build Project Scene")]
    public static void BuildProjectScene()
    {
        const string sceneFolder = "Assets/Scenes";
        const string scenePath = sceneFolder + "/Main.unity";
        if (!Directory.Exists(sceneFolder)) Directory.CreateDirectory(sceneFolder);

        ConfigureTextures();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("Forest Guardians Game");
        root.AddComponent<ForestGameController>();
        EditorSceneManager.SaveScene(scene, scenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };

        PlayerSettings.productName = "Forest Guardians";
        PlayerSettings.companyName = "Elaria Studio";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.elaria.forestguardians");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.runInBackground = true;
        PlayerSettings.forceSingleInstance = false;
        PlayerSettings.resizableWindow = true;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("FOREST_GUARDIANS_SETUP_COMPLETE: " + scenePath);
    }

    private static void ConfigureTextures()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Art" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.SaveAndReimport();
        }
    }

    [MenuItem("Forest Guardians/Build Android APK")]
    public static void BuildAndroidApk()
    {
        NamedBuildTarget android = NamedBuildTarget.Android;
        ScriptingImplementation oldBackend = PlayerSettings.GetScriptingBackend(android);
        AndroidArchitecture oldArchitectures = PlayerSettings.Android.targetArchitectures;
        AndroidSdkVersions oldTargetSdk = PlayerSettings.Android.targetSdkVersion;
        bool oldBundle = EditorUserBuildSettings.buildAppBundle;
        bool oldKeystore = PlayerSettings.Android.useCustomKeystore;
        string oldSdk = AndroidExternalToolsSettings.sdkRootPath;
        string oldNdk = AndroidExternalToolsSettings.ndkRootPath;
        string oldJdk = AndroidExternalToolsSettings.jdkRootPath;
        try
        {
            string sdk = System.Environment.GetEnvironmentVariable("ANDROID_HOME");
            string jdk = System.Environment.GetEnvironmentVariable("JAVA_HOME");
            if (!Directory.Exists(sdk) || !Directory.Exists(jdk))
                throw new BuildFailedException("ANDROID_HOME and JAVA_HOME must point to installed Android SDK and JDK 17.");
            AndroidExternalToolsSettings.sdkRootPath = sdk;
            AndroidExternalToolsSettings.ndkRootPath = System.Environment.GetEnvironmentVariable("ANDROID_NDK_HOME")
                ?? Path.Combine(sdk, "ndk/27.2.12479018");
            AndroidExternalToolsSettings.jdkRootPath = jdk;
            BuildProjectScene();
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
            PlayerSettings.Android.useCustomKeystore = false;
            EditorUserBuildSettings.buildAppBundle = false;
            const string output = "Builds/Android/ForestGuardians.apk";
            Directory.CreateDirectory("Builds/Android");
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Android APK build failed: " + report.summary.result);
            Debug.Log("FOREST_GUARDIANS_ANDROID_BUILD_COMPLETE: " + Path.GetFullPath(output));
        }
        finally
        {
            PlayerSettings.SetScriptingBackend(android, oldBackend);
            PlayerSettings.Android.targetArchitectures = oldArchitectures;
            PlayerSettings.Android.targetSdkVersion = oldTargetSdk;
            PlayerSettings.Android.useCustomKeystore = oldKeystore;
            EditorUserBuildSettings.buildAppBundle = oldBundle;
            // Keep newly configured tools if the previous bundled installation was missing.
            if (Directory.Exists(oldSdk)) AndroidExternalToolsSettings.sdkRootPath = oldSdk;
            if (Directory.Exists(oldNdk)) AndroidExternalToolsSettings.ndkRootPath = oldNdk;
            if (Directory.Exists(oldJdk)) AndroidExternalToolsSettings.jdkRootPath = oldJdk;
            AssetDatabase.SaveAssets();
        }
    }

    public static void BuildWindowsTest()
    {
        BuildProjectScene();
        const string output = "Builds/Windows/ForestGuardians.exe";
        Directory.CreateDirectory("Builds/Windows");
        BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        Debug.Log("FOREST_GUARDIANS_WINDOWS_BUILD_COMPLETE: " + output);
    }
}
