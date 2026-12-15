using System.Collections;
using UnityEngine;

public class EnemyController : MonoBehaviour
{
    [Header("Enemy Settings")]
    public float burstInterval = 1.8f;
    public float bulletSpeed = 16f;
    public float burstBulletDelay = 0.12f;
    public int bulletsPerBurst = 3;

    private Transform playerTransform;
    private bool isAlive = true;
    private Material redMat;
    private Material bulletMat;

    void Awake()
    {
        redMat = Resources.Load<Material>("Materials/Mat_Enemy");
        bulletMat = Resources.Load<Material>("Materials/Mat_EnemyBullet");
    }

    void Start()
    {
        try { gameObject.tag = "Enemy"; } catch {}

        Renderer rend = GetComponent<Renderer>();
        if (rend != null)
        {
            if (redMat == null) redMat = Resources.Load<Material>("Materials/Mat_Enemy");
            if (redMat != null) rend.sharedMaterial = redMat;
        }

        if (bulletMat == null) bulletMat = Resources.Load<Material>("Materials/Mat_EnemyBullet");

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

        Vector3 targetPos = playerTransform.position;
        Vector3 lookDir = (targetPos - transform.position).normalized;
        lookDir.y = 0; // 水平回転
        if (lookDir != Vector3.zero)
        {
            Quaternion targetRot = Quaternion.LookRotation(lookDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 6f);
        }
    }

    void FindPlayer()
    {
        PlayerController pc = FindFirstObjectByType<PlayerController>();
        if (pc != null)
        {
            playerTransform = pc.transform;
        }
    }

    public void ApplyDifficulty(float interval, float speed)
    {
        burstInterval = interval;
        bulletSpeed = speed;
    }

    IEnumerator BurstFireRoutine()
    {
        yield return new WaitForSeconds(Random.Range(0.5f, 2.0f));

        while (isAlive)
        {
            if (playerTransform != null)
            {
                for (int i = 0; i < bulletsPerBurst; i++)
                {
                    if (!isAlive) yield break;
                    FireSingleBullet();
                    yield return new WaitForSeconds(burstBulletDelay);
                }
            }

            yield return new WaitForSeconds(burstInterval);
        }
    }

    void FireSingleBullet()
    {
        if (playerTransform == null) return;

        Vector3 spawnPos = transform.position + transform.forward * 0.7f + Vector3.up * 0.2f;
        Vector3 aimTarget = playerTransform.position + Vector3.up * 1.0f;
        
        Vector3 aimDir = (aimTarget - spawnPos).normalized;
        aimDir += Random.insideUnitSphere * 0.04f;
        aimDir.Normalize();

        GameObject bulletObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bulletObj.name = "EnemyBullet";
        bulletObj.transform.position = spawnPos;
        bulletObj.transform.rotation = Quaternion.LookRotation(aimDir);
        bulletObj.transform.localScale = Vector3.one * 0.28f;

        Renderer bRend = bulletObj.GetComponent<Renderer>();
        if (bRend != null && bulletMat != null)
        {
            bRend.sharedMaterial = bulletMat;
        }

        Bullet bScript = bulletObj.AddComponent<Bullet>();
        bScript.isPlayerBullet = false;
        bScript.speed = bulletSpeed;
        bScript.lifeTime = 4f;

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
        isAlive = false;

        SpawnDeathEffect();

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
            if (rend != null && redMat != null)
            {
                rend.sharedMaterial = redMat;
            }

            Rigidbody srb = shard.AddComponent<Rigidbody>();
            if (srb != null)
            {
                Vector3 forceDir = (Random.insideUnitSphere + Vector3.up * 1.0f).normalized;
                srb.linearVelocity = forceDir * Random.Range(5f, 10f);
                srb.angularVelocity = Random.insideUnitSphere * 15f;
            }

            Destroy(shard, 1.2f);
        }
    }
}
