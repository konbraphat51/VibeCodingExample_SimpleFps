#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneBuilder
{
    private const string MaterialDir = "Assets/Resources/Materials";

    public static void EnsureMaterials()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }
        if (!AssetDatabase.IsValidFolder(MaterialDir))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "Materials");
        }

        Shader stdShader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Mobile/Diffuse") ?? Shader.Find("Diffuse");
        Debug.Log($"Using shader: {stdShader?.name ?? "null"}");

        // 1. Mat_White
        CreateOrUpdateMaterial($"{MaterialDir}/Mat_White.mat", stdShader, new Color(0.95f, 0.95f, 0.95f), Color.black, 0.1f);

        // 2. Mat_Obstacle
        CreateOrUpdateMaterial($"{MaterialDir}/Mat_Obstacle.mat", stdShader, new Color(0.82f, 0.85f, 0.90f), Color.black, 0.2f);

        // 3. Mat_Enemy
        CreateOrUpdateMaterial($"{MaterialDir}/Mat_Enemy.mat", stdShader, new Color(0.92f, 0.12f, 0.12f), new Color(0.5f, 0.05f, 0.05f), 0.3f);

        // 4. Mat_PlayerBullet
        CreateOrUpdateMaterial($"{MaterialDir}/Mat_PlayerBullet.mat", stdShader, new Color(1.0f, 0.92f, 0.15f), new Color(1.0f, 0.92f, 0.2f) * 2f, 0.5f);

        // 5. Mat_EnemyBullet
        CreateOrUpdateMaterial($"{MaterialDir}/Mat_EnemyBullet.mat", stdShader, new Color(1.0f, 0.25f, 0.1f), new Color(1.0f, 0.3f, 0.1f) * 2f, 0.5f);

        AssetDatabase.SaveAssets();
    }

    private static Material CreateOrUpdateMaterial(string path, Shader shader, Color albedo, Color emission, float gloss)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }

        mat.color = albedo;
        mat.SetFloat("_Glossiness", gloss);
        if (emission != Color.black)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    [MenuItem("FPS/Build Scene")]
    public static void CreateAndSetupScene()
    {
        EnsureMaterials();

        // 1. ディレクトリの確認
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
        {
            AssetDatabase.CreateFolder("Assets", "Scenes");
        }

        // 2. 新規シーン作成
        Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // マテリアル取得
        Material matWhite = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/Mat_White.mat");

        // 3. Directional Light
        GameObject lightObj = new GameObject("Directional Light");
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.98f, 0.95f);
        light.intensity = 1.2f;
        lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientLight = new Color(0.45f, 0.48f, 0.52f);

        // 4. 静的な床の配置（厚さ2m、上面 Y=0、すり抜け防止）
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.position = new Vector3(0, -1.0f, 0);
        floor.transform.localScale = new Vector3(40f, 2.0f, 40f);
        if (matWhite != null) floor.GetComponent<Renderer>().sharedMaterial = matWhite;
        floor.isStatic = true;

        // 5. 静的な外壁の配置
        float stageWidth = 40f;
        float stageLength = 40f;
        float wallHeight = 4.5f;
        float halfW = stageWidth / 2f;
        float halfL = stageLength / 2f;
        float halfH = wallHeight / 2f;

        CreateStaticWall("Wall_North", new Vector3(0, halfH, halfL + 0.5f), new Vector3(stageWidth + 2f, wallHeight, 1f), matWhite);
        CreateStaticWall("Wall_South", new Vector3(0, halfH, -halfL - 0.5f), new Vector3(stageWidth + 2f, wallHeight, 1f), matWhite);
        CreateStaticWall("Wall_East", new Vector3(halfW + 0.5f, halfH, 0), new Vector3(1f, wallHeight, stageLength + 2f), matWhite);
        CreateStaticWall("Wall_West", new Vector3(-halfW - 0.5f, halfH, 0), new Vector3(1f, wallHeight, stageLength + 2f), matWhite);

        // 6. プレイヤーの作成（初期Y=1.2fで足元が床のわずか上から安全に着地）
        GameObject playerObj = new GameObject("Player");
        playerObj.tag = "Player";
        playerObj.transform.position = new Vector3(0f, 1.2f, -14f);

        CharacterController cc = playerObj.AddComponent<CharacterController>();
        cc.height = 2f;
        cc.radius = 0.5f;
        cc.center = new Vector3(0f, 1f, 0f);
        cc.stepOffset = 0.4f;
        cc.skinWidth = 0.08f;
        cc.minMoveDistance = 0f;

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

        // 7. ステージジェネレータ（ランダム障害物と敵のみを動的生成）
        GameObject stageGenObj = new GameObject("StageGenerator");
        StageGenerator stageGen = stageGenObj.AddComponent<StageGenerator>();

        // 8. ゲームマネージャー
        GameObject gmObj = new GameObject("GameManager");
        GameManager gm = gmObj.AddComponent<GameManager>();
        gm.player = pc;
        gm.stageGenerator = stageGen;

        // 9. シーンの保存
        string scenePath = "Assets/Scenes/MainScene.unity";
        EditorSceneManager.SaveScene(newScene, scenePath);
        Debug.Log($"Scene successfully created and saved at: {scenePath}");

        // 10. Build Settings に登録
        EditorBuildSettingsScene[] buildScenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene(scenePath, true)
        };
        EditorBuildSettings.scenes = buildScenes;
        Debug.Log("Scene added to EditorBuildSettings!");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static void CreateStaticWall(string name, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.position = pos;
        wall.transform.localScale = scale;
        if (mat != null) wall.GetComponent<Renderer>().sharedMaterial = mat;
        wall.isStatic = true;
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
        PlayerSettings.stripEngineCode = false; // エンジンコード・物理コライダーのストリッピングを防止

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
