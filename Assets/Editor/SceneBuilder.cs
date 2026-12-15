#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneBuilder
{
    [MenuItem("FPS/Build Scene")]
    public static void CreateAndSetupScene()
    {
        // 1. ディレクトリの確認
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
        {
            AssetDatabase.CreateFolder("Assets", "Scenes");
        }

        // 2. 新規シーン作成
        Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 3. Directional Light
        GameObject lightObj = new GameObject("Directional Light");
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.98f, 0.95f);
        light.intensity = 1.2f;
        lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // 環境光の設定（全体を明るく見やすく）
        RenderSettings.ambientLight = new Color(0.4f, 0.42f, 0.45f);

        // 4. プレイヤーの作成
        GameObject playerObj = new GameObject("Player");
        playerObj.tag = "Player";
        playerObj.transform.position = new Vector3(0f, 1f, -14f);

        CharacterController cc = playerObj.AddComponent<CharacterController>();
        cc.height = 2f;
        cc.radius = 0.5f;
        cc.center = new Vector3(0f, 1f, 0f);
        cc.stepOffset = 0.4f;

        PlayerController pc = playerObj.AddComponent<PlayerController>();

        // プレイヤーのカメラ
        GameObject camObj = new GameObject("PlayerCamera");
        camObj.transform.parent = playerObj.transform;
        camObj.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        camObj.transform.localRotation = Quaternion.identity;

        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = 75f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 1000f;
        camObj.tag = "MainCamera";
        camObj.AddComponent<AudioListener>();

        pc.playerCamera = camObj.transform;

        // 5. ステージジェネレータ
        GameObject stageGenObj = new GameObject("StageGenerator");
        StageGenerator stageGen = stageGenObj.AddComponent<StageGenerator>();

        // 6. ゲームマネージャー
        GameObject gmObj = new GameObject("GameManager");
        GameManager gm = gmObj.AddComponent<GameManager>();
        gm.player = pc;
        gm.stageGenerator = stageGen;

        // 7. シーンの保存
        string scenePath = "Assets/Scenes/MainScene.unity";
        EditorSceneManager.SaveScene(newScene, scenePath);
        Debug.Log($"Scene successfully created and saved at: {scenePath}");

        // 8. Build Settings に登録
        EditorBuildSettingsScene[] buildScenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene(scenePath, true)
        };
        EditorBuildSettings.scenes = buildScenes;
        Debug.Log("Scene added to EditorBuildSettings!");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    [MenuItem("FPS/Build Windows Standalone")]
    public static void BuildStandalonePlayer()
    {
        CreateAndSetupScene();

        string buildDir = "Builds";
        if (!System.IO.Directory.Exists(buildDir))
        {
            System.IO.Directory.CreateDirectory(buildDir);
        }

        string exePath = $"{buildDir}/SampleFpsGame.exe";
        string[] scenes = new string[] { "Assets/Scenes/MainScene.unity" };

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = exePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"Build completed with result: {report.summary.result}, Total Errors: {report.summary.totalErrors}");
        if (report.summary.totalErrors > 0)
        {
            EditorApplication.Exit(1);
        }
        else
        {
            EditorApplication.Exit(0);
        }
    }

    [MenuItem("FPS/Build WebGL for GitHub Pages")]
    public static void BuildWebGLPlayer()
    {
        CreateAndSetupScene();

        string outputDir = "docs";
        if (!System.IO.Directory.Exists(outputDir))
        {
            System.IO.Directory.CreateDirectory(outputDir);
        }

        // GitHub Pages用設定: 圧縮形式をDisabledにして、静的ホスティングで確実に動作させる
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = true;

        string[] scenes = new string[] { "Assets/Scenes/MainScene.unity" };

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"WebGL Build completed with result: {report.summary.result}, Total Errors: {report.summary.totalErrors}");

        // GitHub Pages用 .nojekyll
        string nojekyllPath = System.IO.Path.Combine(outputDir, ".nojekyll");
        System.IO.File.WriteAllText(nojekyllPath, "");

        if (report.summary.totalErrors > 0)
        {
            EditorApplication.Exit(1);
        }
        else
        {
            EditorApplication.Exit(0);
        }
    }
}
#endif
