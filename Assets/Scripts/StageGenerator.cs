using System.Collections.Generic;
using UnityEngine;

public class StageGenerator : MonoBehaviour
{
    [Header("Stage Dimensions")]
    public float stageWidth = 40f;
    public float stageLength = 40f;
    public float wallHeight = 4.5f;

    [Header("Prefabs/Materials")]
    private Material whiteMat;
    private Material obstacleMat;

    private List<GameObject> spawnedObstacles = new List<GameObject>();
    private List<EnemyController> spawnedEnemies = new List<EnemyController>();

    void Awake()
    {
        CreateMaterials();
    }

    void CreateMaterials()
    {
        // 白色マテリアル（床・壁）
        whiteMat = new Material(Shader.Find("Standard"));
        whiteMat.color = new Color(0.95f, 0.95f, 0.95f);
        whiteMat.SetFloat("_Glossiness", 0.1f);

        // 障害物用マテリアル（わずかに陰影がつくオフホワイト）
        obstacleMat = new Material(Shader.Find("Standard"));
        obstacleMat.color = new Color(0.85f, 0.88f, 0.92f);
        obstacleMat.SetFloat("_Glossiness", 0.2f);
    }

    public void BuildStage(GameManager.DifficultySettings diffSettings, Vector3 playerSpawnPos)
    {
        ClearStage();

        // 1. 床の生成
        CreateFloor();

        // 2. 外壁の生成
        CreateOuterWalls();

        // 3. ランダムな障害物の生成（白色のCube）
        CreateRandomObstacles(diffSettings.obstacleCount, playerSpawnPos);

        // 4. 赤いCapsuleの敵を生成
        CreateEnemies(diffSettings, playerSpawnPos);
    }

    void CreateFloor()
    {
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.parent = transform;
        floor.transform.position = new Vector3(0, -0.5f, 0);
        floor.transform.localScale = new Vector3(stageWidth, 1f, stageLength);
        floor.GetComponent<Renderer>().material = whiteMat;
        spawnedObstacles.Add(floor);
    }

    void CreateOuterWalls()
    {
        float halfW = stageWidth / 2f;
        float halfL = stageLength / 2f;
        float halfH = wallHeight / 2f;

        // North
        CreateWall(new Vector3(0, halfH, halfL + 0.5f), new Vector3(stageWidth + 2f, wallHeight, 1f), "Wall_North");
        // South
        CreateWall(new Vector3(0, halfH, -halfL - 0.5f), new Vector3(stageWidth + 2f, wallHeight, 1f), "Wall_South");
        // East
        CreateWall(new Vector3(halfW + 0.5f, halfH, 0), new Vector3(1f, wallHeight, stageLength + 2f), "Wall_East");
        // West
        CreateWall(new Vector3(-halfW - 0.5f, halfH, 0), new Vector3(1f, wallHeight, stageLength + 2f), "Wall_West");
    }

    void CreateWall(Vector3 pos, Vector3 scale, string name)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.parent = transform;
        wall.transform.position = pos;
        wall.transform.localScale = scale;
        wall.GetComponent<Renderer>().material = whiteMat;
        spawnedObstacles.Add(wall);
    }

    void CreateRandomObstacles(int count, Vector3 playerSpawnPos)
    {
        float safeRadius = 5.0f; // プレイヤー初期位置周辺の安全地帯
        float spawnRangeX = (stageWidth / 2f) - 3f;
        float spawnRangeZ = (stageLength / 2f) - 3f;

        for (int i = 0; i < count; i++)
        {
            Vector3 pos = Vector3.zero;
            bool valid = false;

            for (int attempt = 0; attempt < 15; attempt++)
            {
                pos = new Vector3(
                    Random.Range(-spawnRangeX, spawnRangeX),
                    0f,
                    Random.Range(-spawnRangeZ, spawnRangeZ)
                );

                if (Vector3.Distance(new Vector3(pos.x, 0, pos.z), new Vector3(playerSpawnPos.x, 0, playerSpawnPos.z)) > safeRadius)
                {
                    valid = true;
                    break;
                }
            }

            if (!valid) continue;

            // ランダムな形状・大きさの白色Cube障害物
            float width = Random.Range(1.2f, 3.5f);
            float length = Random.Range(1.2f, 3.5f);
            float height = Random.Range(1.8f, 3.8f);

            GameObject obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obstacle.name = $"Obstacle_{i}";
            obstacle.transform.parent = transform;
            obstacle.transform.position = new Vector3(pos.x, height / 2f, pos.z);
            obstacle.transform.localScale = new Vector3(width, height, length);
            obstacle.transform.rotation = Quaternion.Euler(0, Random.Range(0, 4) * 90f, 0); // 直角配置で見通しと射線を確保
            obstacle.GetComponent<Renderer>().material = obstacleMat;

            spawnedObstacles.Add(obstacle);
        }
    }

    void CreateEnemies(GameManager.DifficultySettings diffSettings, Vector3 playerSpawnPos)
    {
        spawnedEnemies.Clear();
        float safeRadius = 8.0f; // プレイヤーの目の前には湧かない
        float spawnRangeX = (stageWidth / 2f) - 4f;
        float spawnRangeZ = (stageLength / 2f) - 4f;

        for (int i = 0; i < diffSettings.enemyCount; i++)
        {
            Vector3 pos = Vector3.zero;
            bool valid = false;

            for (int attempt = 0; attempt < 25; attempt++)
            {
                pos = new Vector3(
                    Random.Range(-spawnRangeX, spawnRangeX),
                    1f,
                    Random.Range(-spawnRangeZ, spawnRangeZ)
                );

                // プレイヤーから離れているか
                if (Vector3.Distance(new Vector3(pos.x, 0, pos.z), new Vector3(playerSpawnPos.x, 0, playerSpawnPos.z)) < safeRadius)
                {
                    continue;
                }

                // 他の敵と近すぎないか
                bool tooCloseToOther = false;
                foreach (var enemy in spawnedEnemies)
                {
                    if (enemy != null && Vector3.Distance(pos, enemy.transform.position) < 3.0f)
                    {
                        tooCloseToOther = true;
                        break;
                    }
                }
                if (tooCloseToOther) continue;

                valid = true;
                break;
            }

            if (!valid) pos = new Vector3(Random.Range(-10f, 10f), 1f, 12f + i * 1.5f);

            // 赤いCapsuleの敵
            GameObject enemyObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemyObj.name = $"Enemy_{i + 1}";
            enemyObj.transform.position = pos;
            enemyObj.transform.localScale = new Vector3(1f, 1f, 1f);

            EnemyController ec = enemyObj.AddComponent<EnemyController>();
            ec.ApplyDifficulty(diffSettings.burstInterval, diffSettings.enemyBulletSpeed);

            spawnedEnemies.Add(ec);
        }
    }

    public void ClearStage()
    {
        // 既存の障害物・床・壁を削除
        foreach (var obj in spawnedObstacles)
        {
            if (obj != null) Destroy(obj);
        }
        spawnedObstacles.Clear();

        // 既存の敵を削除
        EnemyController[] existingEnemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
        foreach (var e in existingEnemies)
        {
            if (e != null) Destroy(e.gameObject);
        }
        spawnedEnemies.Clear();

        // 既存の弾丸を削除
        Bullet[] existingBullets = FindObjectsByType<Bullet>(FindObjectsSortMode.None);
        foreach (var b in existingBullets)
        {
            if (b != null) Destroy(b.gameObject);
        }
    }

    public int GetRemainingEnemyCount()
    {
        EnemyController[] enemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
        return enemies.Length;
    }
}
