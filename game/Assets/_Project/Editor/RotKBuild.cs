#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Import settings for the board photo and card scans.</summary>
public sealed class RotKTextureImport : AssetPostprocessor
{
    public override uint GetVersion() => 3; // bump to re-import the assets below

    void OnPreprocessAudio()
    {
        if (!assetPath.Replace('\\', '/').Contains("/Resources/Audio/Scripture/")) return;
        // Speech: mono Vorbis, decompressed as it plays. About 20 minutes of reading in a few MB.
        var ai = (AudioImporter)assetImporter;
        ai.forceToMono = true;
        ai.loadInBackground = true;
        var s = ai.defaultSampleSettings;
        s.loadType = AudioClipLoadType.CompressedInMemory;
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.quality = 0.4f;
        s.preloadAudioData = false;
        ai.defaultSampleSettings = s;
    }

    void OnPreprocessTexture()
    {
        var ti = (TextureImporter)assetImporter;
        var p = assetPath.Replace('\\', '/');
        if (p.Contains("/Resources/Board/"))
        {
            ti.maxTextureSize = 8192;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 8;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }
        else if (p.Contains("/Resources/Cards/"))
        {
            // Card scans are mostly white paper and handwriting: crunched DXT keeps them small.
            ti.maxTextureSize = 1024;
            ti.mipmapEnabled = false;
            ti.npotScale = TextureImporterNPOTScale.ToNearest;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.crunchedCompression = true;
            ti.compressionQuality = 60;
        }
    }
}

/// <summary>Builds the single scene and the players. Batch: -executeMethod RotKBuild.Prepare / RotKBuild.BuildWindows.</summary>
public static class RotKBuild
{
    const string ScenePath = "Assets/_Project/Scenes/Main.unity";
    const string MatDir = "Assets/_Project/Resources/Materials";

    [MenuItem("RotK/Rebuild Main Scene")]
    public static void BuildScene()
    {
        ApplyProjectSettings();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
        cam.transform.position = new Vector3(0, 8, -6);
        cam.transform.rotation = Quaternion.Euler(58, 0, 0);
        var light = new GameObject("Sun", typeof(Light));
        var l = light.GetComponent<Light>();
        l.type = LightType.Directional;
        l.color = new Color(1f, 0.93f, 0.82f);
        l.intensity = 1.25f;
        l.shadows = LightShadows.Soft;
        light.transform.rotation = Quaternion.Euler(55, -35, 0);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.52f, 0.48f);
        RenderSettings.ambientEquatorColor = new Color(0.38f, 0.32f, 0.27f);
        RenderSettings.ambientGroundColor = new Color(0.18f, 0.14f, 0.11f);
        new GameObject("App").AddComponent<RotK.Game.App>();
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[RotKBuild] Scene saved: " + ScenePath);
    }

    // Materials, player settings and the scene list the code relies on. Safe to run before every build.
    static void ApplyProjectSettings()
    {
        EnsureMaterial("Lit", "Universal Render Pipeline/Lit");
        EnsureMaterial("Unlit", "Universal Render Pipeline/Unlit");
        PlayerSettings.companyName = "Fountain Family Games";
        PlayerSettings.productName = "Rewards of the Kingdom";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    static void EnsureMaterial(string name, string shader)
    {
        Directory.CreateDirectory(MatDir);
        var path = $"{MatDir}/{name}.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
        var s = Shader.Find(shader);
        if (s == null) { Debug.LogError("[RotKBuild] Shader not found: " + shader); return; }
        AssetDatabase.CreateAsset(new Material(s), path);
    }

    public static void Prepare() => BuildScene();

    public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "../dist/windows/RotK.exe");

    public static void BuildAndroid()
    {
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        Build(BuildTarget.Android, "../dist/RotK-Christmas.apk");
    }

    static void Build(BuildTarget target, string output)
    {
        // The render pipeline asset and other per-platform settings come from the active platform,
        // so building for another platform than the active one gives a player with the wrong settings.
        if (EditorUserBuildSettings.activeBuildTarget != target)
        {
            if (!Application.isBatchMode)
            {
                Debug.LogError($"[RotKBuild] Switch the platform to {target} first (File > Build Profiles), then build again.");
                return;
            }
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(target), target);
        }
        // Rebuilding the scene gives every object new IDs, so only do it when the scene is missing.
        if (File.Exists(ScenePath)) ApplyProjectSettings(); else BuildScene();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = output,
            target = target,
            options = BuildOptions.None,
        });
        Debug.Log($"[RotKBuild] {report.summary.result}: {report.summary.totalErrors} errors, {report.summary.totalSize / (1024 * 1024)} MB -> {output}");
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
#endif
