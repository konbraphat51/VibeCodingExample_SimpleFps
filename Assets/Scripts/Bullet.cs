using UnityEngine;

public class Bullet : MonoBehaviour
{
    public bool isPlayerBullet = true;
    public float speed = 35f;
    public float lifeTime = 4f;

    private float timer = 0f;
    private Rigidbody rb;
    private static Material yellowMat;
    private static Material redMat;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        if (rb != null)
        {
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        if (yellowMat == null) yellowMat = Resources.Load<Material>("Materials/Mat_PlayerBullet");
        if (redMat == null) redMat = Resources.Load<Material>("Materials/Mat_EnemyBullet");
    }

    void Start()
    {
        if (rb != null)
        {
            rb.linearVelocity = transform.forward * speed;
        }
    }

    void Update()
    {
        // Rigidbodyが無い場合のフォールバック移動
        if (rb == null)
        {
            transform.position += transform.forward * speed * Time.deltaTime;
        }

        timer += Time.deltaTime;
        if (timer >= lifeTime)
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (isPlayerBullet)
        {
            if (other.GetComponent<PlayerController>() != null || other.CompareTag("Player"))
            {
                return;
            }

            EnemyController enemy = other.GetComponentInParent<EnemyController>();
            if (enemy != null)
            {
                enemy.TakeHit();
                SpawnHitSpark(transform.position, yellowMat);
                Destroy(gameObject);
                return;
            }
        }
        else
        {
            if (other.GetComponentInParent<EnemyController>() != null || other.CompareTag("Enemy"))
            {
                return;
            }

            PlayerController player = other.GetComponent<PlayerController>() ?? other.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                player.TakeDamage(1);
                SpawnHitSpark(transform.position, redMat);
                Destroy(gameObject);
                return;
            }
        }

        if (!other.isTrigger)
        {
            SpawnHitSpark(transform.position, isPlayerBullet ? yellowMat : redMat);
            Destroy(gameObject);
        }
    }

    void SpawnHitSpark(Vector3 pos, Material mat)
    {
        for (int i = 0; i < 3; i++)
        {
            GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spark.transform.position = pos;
            spark.transform.localScale = Vector3.one * 0.1f;
            
            if (mat != null)
            {
                Renderer rend = spark.GetComponent<Renderer>();
                if (rend != null) rend.sharedMaterial = mat;
            }

            Rigidbody srb = spark.AddComponent<Rigidbody>();
            if (srb != null)
            {
                srb.linearVelocity = (Random.insideUnitSphere + Vector3.up * 0.5f) * 4f;
            }
            Destroy(spark, 0.35f);
        }
    }
}
