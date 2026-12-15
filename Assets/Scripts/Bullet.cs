using UnityEngine;

public class Bullet : MonoBehaviour
{
    public bool isPlayerBullet = true;
    public float speed = 35f;
    public float lifeTime = 4f;

    private float timer = 0f;
    private Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    void Start()
    {
        rb.linearVelocity = transform.forward * speed;
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= lifeTime)
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        // プレイヤーの弾
        if (isPlayerBullet)
        {
            if (other.CompareTag("Player") || other.GetComponent<PlayerController>() != null)
            {
                return; // 自機には当たらない
            }

            EnemyController enemy = other.GetComponentInParent<EnemyController>();
            if (enemy != null)
            {
                enemy.TakeHit();
                SpawnHitSpark(transform.position, Color.yellow);
                Destroy(gameObject);
                return;
            }
        }
        // 敵の弾
        else
        {
            if (other.CompareTag("Enemy") || other.GetComponentInParent<EnemyController>() != null)
            {
                return; // 敵同士には当たらない
            }

            PlayerController player = other.GetComponent<PlayerController>() ?? other.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                player.TakeDamage(1);
                SpawnHitSpark(transform.position, Color.red);
                Destroy(gameObject);
                return;
            }
        }

        // 壁・床・障害物への着弾
        if (!other.isTrigger)
        {
            SpawnHitSpark(transform.position, isPlayerBullet ? Color.cyan : Color.red);
            Destroy(gameObject);
        }
    }

    void SpawnHitSpark(Vector3 pos, Color color)
    {
        // 外部アセットを使わないプリミティブな火花・破片エフェクト
        for (int i = 0; i < 3; i++)
        {
            GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spark.transform.position = pos;
            spark.transform.localScale = Vector3.one * 0.1f;
            
            Renderer rend = spark.GetComponent<Renderer>();
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = color;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 1.5f);
            rend.material = mat;

            Rigidbody srb = spark.AddComponent<Rigidbody>();
            srb.linearVelocity = (Random.insideUnitSphere + Vector3.up * 0.5f) * 4f;
            Destroy(spark, 0.4f);
        }
    }
}
