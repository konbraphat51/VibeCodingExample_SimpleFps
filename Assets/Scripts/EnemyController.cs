using System.Collections;
using UnityEngine;

public class EnemyController : MonoBehaviour
{
    [Header("Enemy Settings")]
    public float burstInterval = 1.8f;      // バースト間のクールダウン
    public float bulletSpeed = 16f;          // 敵の弾速
    public float burstBulletDelay = 0.12f;   // 3点バースト内の1発ごとの間隔
    public int bulletsPerBurst = 3;

    private Transform playerTransform;
    private bool isAlive = true;
    private Material redMat;
    private Material bulletMat;

    void Start()
    {
        gameObject.tag = "Enemy";

        // 赤いマテリアルの設定
        Renderer rend = GetComponent<Renderer>();
        if (rend != null)
        {
            redMat = new Material(Shader.Find("Standard"));
            redMat.color = new Color(0.9f, 0.1f, 0.1f);
            redMat.EnableKeyword("_EMISSION");
            redMat.SetColor("_EmissionColor", new Color(0.4f, 0.05f, 0.05f));
            rend.material = redMat;
        }

        bulletMat = new Material(Shader.Find("Standard"));
        bulletMat.color = new Color(1f, 0.2f, 0.1f);
        bulletMat.EnableKeyword("_EMISSION");
        bulletMat.SetColor("_EmissionColor", new Color(1f, 0.3f, 0.1f) * 2f);

        FindPlayer();
        StartCoroutine(BurstFireRoutine());
    }

    void Update()
    {
        if (!isAlive) return;

        if (playerTransform == null)
        {
            FindPlayer();
            if (playerTransform == null) return;
        }

        // プレイヤーの方を向く（Y軸中心に水平回転、少し上下ピッチ）
        Vector3 targetPos = playerTransform.position;
        Vector3 lookDir = (targetPos - transform.position).normalized;
        if (lookDir != Vector3.zero)
        {
            Quaternion targetRot = Quaternion.LookRotation(lookDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 6f);
        }
    }

    void FindPlayer()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }
    }

    public void ApplyDifficulty(float interval, float speed)
    {
        burstInterval = interval;
        bulletSpeed = speed;
    }

    IEnumerator BurstFireRoutine()
    {
        // 開始直後のランダムディレイ（敵全員が一斉に同じ瞬間に撃たないようにする）
        yield return new WaitForSeconds(Random.Range(0.5f, 2.0f));

        while (isAlive)
        {
            if (playerTransform != null)
            {
                // 3点バースト射撃
                for (int i = 0; i < bulletsPerBurst; i++)
                {
                    if (!isAlive) yield break;
                    FireSingleBullet();
                    yield return new WaitForSeconds(burstBulletDelay);
                }
            }

            // バースト間のクールダウン
            yield return new WaitForSeconds(burstInterval);
        }
    }

    void FireSingleBullet()
    {
        if (playerTransform == null) return;

        // 弾の発射位置（敵のカプセル中心より少し前・上）
        Vector3 spawnPos = transform.position + transform.forward * 0.7f + Vector3.up * 0.2f;
        
        // プレイヤーの胸の高さ（Y+1.0）を狙う
        Vector3 aimTarget = playerTransform.position + Vector3.up * 1.0f;
        
        // わずかな弾ブレ（人間味のある射撃）
        Vector3 aimDir = (aimTarget - spawnPos).normalized;
        aimDir += Random.insideUnitSphere * 0.04f;
        aimDir.Normalize();

        GameObject bulletObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bulletObj.name = "EnemyBullet";
        bulletObj.transform.position = spawnPos;
        bulletObj.transform.rotation = Quaternion.LookRotation(aimDir);
        bulletObj.transform.localScale = Vector3.one * 0.25f;

        Renderer bRend = bulletObj.GetComponent<Renderer>();
        if (bRend != null && bulletMat != null)
        {
            bRend.material = bulletMat;
        }

        Bullet bScript = bulletObj.AddComponent<Bullet>();
        bScript.isPlayerBullet = false;
        bScript.speed = bulletSpeed;
        bScript.lifeTime = 4f;

        // 敵自身と弾の当たり判定を無視
        Collider enemyCol = GetComponent<Collider>();
        Collider bulletCol = bulletObj.GetComponent<Collider>();
        if (enemyCol != null && bulletCol != null)
        {
            Physics.IgnoreCollision(enemyCol, bulletCol);
        }
    }

    public void TakeHit()
    {
        if (!isAlive) return;
        isAlive = true; // 判定ロック
        isAlive = false;

        // 撃破演出：赤い破片が四方八方に爆散
        SpawnDeathEffect();

        // GameManagerに通知
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnEnemyKilled(this);
        }

        Destroy(gameObject);
    }

    void SpawnDeathEffect()
    {
        int shardCount = 8;
        for (int i = 0; i < shardCount; i++)
        {
            GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shard.transform.position = transform.position + Random.insideUnitSphere * 0.4f;
            shard.transform.localScale = Vector3.one * Random.Range(0.15f, 0.3f);
            
            Renderer rend = shard.GetComponent<Renderer>();
            if (rend != null)
            {
                Material m = new Material(Shader.Find("Standard"));
                m.color = new Color(1f, 0.1f, 0.1f);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(0.8f, 0.1f, 0.1f));
                rend.material = m;
            }

            Rigidbody srb = shard.AddComponent<Rigidbody>();
            Vector3 forceDir = (Random.insideUnitSphere + Vector3.up * 1.0f).normalized;
            srb.linearVelocity = forceDir * Random.Range(5f, 10f);
            srb.angularVelocity = Random.insideUnitSphere * 15f;

            Destroy(shard, 1.2f);
        }
    }
}
