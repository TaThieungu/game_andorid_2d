using System.IO;
using ForestGuardians;
using UnityEditor;
using UnityEditor.Build;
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
            importer.maxTextureSize = path.Contains("forest-battlefield") || path.Contains("title-screen") ? 2048 : 1024;
            importer.SaveAndReimport();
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
