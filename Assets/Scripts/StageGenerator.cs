using System.Collections.Generic;
using UnityEngine;

public class StageGenerator : MonoBehaviour
{
    [Header("Stage Dimensions")]
    public float stageWidth = 40f;
    public float stageLength = 40f;

    private Material obstacleMat;
    private List<GameObject> spawnedObstacles = new List<GameObject>();
    private List<EnemyController> spawnedEnemies = new List<EnemyController>();

    void Awake()
    {
        obstacleMat = Resources.Load<Material>("Materials/Mat_Obstacle");
    }

    public void BuildStage(GameManager.DifficultySettings diffSettings, Vector3 playerSpawnPos)
    {
        ClearStage();

        if (obstacleMat == null)
        {
            obstacleMat = Resources.Load<Material>("Materials/Mat_Obstacle");
        }

        // ランダムな障害物の生成（白色・淡色Cube）
        CreateRandomObstacles(diffSettings.obstacleCount, playerSpawnPos);

        // 赤いCapsuleの敵を生成
        CreateEnemies(diffSettings, playerSpawnPos);

        // 物理エンジンのコライダー位置を同期
        Physics.SyncTransforms();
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

            float width = Random.Range(1.2f, 3.5f);
            float length = Random.Range(1.2f, 3.5f);
            float height = Random.Range(1.8f, 3.8f);

            GameObject obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obstacle.name = $"Obstacle_{i}";
            obstacle.transform.parent = transform;
            obstacle.transform.position = new Vector3(pos.x, height / 2f, pos.z);
            obstacle.transform.localScale = new Vector3(width, height, length);
            obstacle.transform.rotation = Quaternion.Euler(0, Random.Range(0, 4) * 90f, 0);
            
            if (obstacleMat != null)
            {
                obstacle.GetComponent<Renderer>().sharedMaterial = obstacleMat;
            }

            spawnedObstacles.Add(obstacle);
        }
    }

    void CreateEnemies(GameManager.DifficultySettings diffSettings, Vector3 playerSpawnPos)
    {
        spawnedEnemies.Clear();
        float safeRadius = 8.0f;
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

                if (Vector3.Distance(new Vector3(pos.x, 0, pos.z), new Vector3(playerSpawnPos.x, 0, playerSpawnPos.z)) < safeRadius)
                {
                    continue;
                }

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

            GameObject enemyObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemyObj.name = $"Enemy_{i + 1}";
            enemyObj.transform.position = pos;
            enemyObj.transform.localScale = Vector3.one;

            EnemyController ec = enemyObj.AddComponent<EnemyController>();
            ec.ApplyDifficulty(diffSettings.burstInterval, diffSettings.enemyBulletSpeed);

            spawnedEnemies.Add(ec);
        }
    }

    public void ClearStage()
    {
        foreach (var obj in spawnedObstacles)
        {
            if (obj != null) Destroy(obj);
        }
        spawnedObstacles.Clear();

        EnemyController[] existingEnemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
        foreach (var e in existingEnemies)
        {
            if (e != null) Destroy(e.gameObject);
        }
        spawnedEnemies.Clear();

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
