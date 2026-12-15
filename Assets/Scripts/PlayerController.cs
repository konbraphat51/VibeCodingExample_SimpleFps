using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 8f;
    public float gravity = 20f;
    public float jumpHeight = 1.6f;

    [Header("Mouse Look Settings")]
    public float mouseSensitivity = 2.5f;
    public Transform playerCamera;

    [Header("Combat Settings")]
    public float fireRate = 0.15f;
    public float bulletSpeed = 40f;
    public int maxHealth = 3;
    public float invincibilityDuration = 1.5f;

    private int currentHealth;
    private float invincibilityTimer = 0f;
    private float lastFireTime = -1f;
    private CharacterController controller;
    private Vector3 moveVelocity = Vector3.zero;
    private float verticalVelocity = 0f;
    private float cameraPitch = 0f;
    private Material playerBulletMat;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsInvincible => invincibilityTimer > 0f;
    public float InvincibilityRemaining => Mathf.Max(0f, invincibilityTimer);

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        currentHealth = maxHealth;
        gameObject.tag = "Player";
    }

    void Start()
    {
        // マウスカーソルをロック
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // 弾用マテリアル（視認性の高い黄色・発光）
        playerBulletMat = new Material(Shader.Find("Standard"));
        playerBulletMat.color = new Color(1f, 0.9f, 0.1f);
        playerBulletMat.EnableKeyword("_EMISSION");
        playerBulletMat.SetColor("_EmissionColor", new Color(1f, 0.9f, 0.2f) * 2f);

        // カメラが未設定なら子オブジェクトから探す
        if (playerCamera == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null)
            {
                playerCamera = cam.transform;
            }
        }
    }

    void Update()
    {
        // 無敵タイマー更新
        if (invincibilityTimer > 0f)
        {
            invincibilityTimer -= Time.deltaTime;
        }

        // カーソルロック切り替え（ESCで解除、画面クリックで復帰）
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // ゲーム中のみ操作可能
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
        {
            return;
        }

        HandleLook();
        HandleMovement();
        HandleShooting();
    }

    void HandleLook()
    {
        if (Cursor.lockState != CursorLockMode.Locked) return;

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        // 左右回転（プレイヤー本体）
        transform.Rotate(Vector3.up * mouseX);

        // 上下回転（カメラ）
        if (playerCamera != null)
        {
            cameraPitch -= mouseY;
            cameraPitch = Mathf.Clamp(cameraPitch, -85f, 85f);
            playerCamera.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }
    }

    void HandleMovement()
    {
        float inputX = Input.GetAxisRaw("Horizontal");
        float inputZ = Input.GetAxisRaw("Vertical");

        Vector3 moveDir = (transform.right * inputX + transform.forward * inputZ).normalized;

        if (controller.isGrounded)
        {
            verticalVelocity = -1f; // 接地維持用の微小重力
            if (Input.GetButtonDown("Jump"))
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * 2f * gravity);
            }
        }
        else
        {
            verticalVelocity -= gravity * Time.deltaTime;
        }

        moveVelocity = moveDir * moveSpeed;
        moveVelocity.y = verticalVelocity;

        controller.Move(moveVelocity * Time.deltaTime);
    }

    void HandleShooting()
    {
        if (Cursor.lockState != CursorLockMode.Locked) return;

        if (Input.GetMouseButton(0) && Time.time >= lastFireTime + fireRate)
        {
            Shoot();
            lastFireTime = Time.time;
        }
    }

    void Shoot()
    {
        if (playerCamera == null) return;

        // カメラ位置より少し前方から弾を発射
        Vector3 spawnPos = playerCamera.position + playerCamera.forward * 0.8f;
        Vector3 shootDir = playerCamera.forward;

        GameObject bulletObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bulletObj.name = "PlayerBullet";
        bulletObj.transform.position = spawnPos;
        bulletObj.transform.rotation = Quaternion.LookRotation(shootDir);
        bulletObj.transform.localScale = Vector3.one * 0.22f;

        Renderer rend = bulletObj.GetComponent<Renderer>();
        if (rend != null && playerBulletMat != null)
        {
            rend.material = playerBulletMat;
        }

        Bullet bullet = bulletObj.AddComponent<Bullet>();
        bullet.isPlayerBullet = true;
        bullet.speed = bulletSpeed;
        bullet.lifeTime = 3.5f;

        // プレイヤー自身との当たり判定を無視
        Collider pCol = GetComponent<Collider>();
        Collider bCol = bulletObj.GetComponent<Collider>();
        if (pCol != null && bCol != null)
        {
            Physics.IgnoreCollision(pCol, bCol);
        }
    }

    public void TakeDamage(int damage = 1)
    {
        if (IsInvincible) return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing) return;

        currentHealth -= damage;
        invincibilityTimer = invincibilityDuration;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPlayerDamaged();
        }

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnPlayerDied();
            }
        }
    }

    public void ResetPlayer(Vector3 spawnPosition)
    {
        controller.enabled = false;
        transform.position = spawnPosition;
        transform.rotation = Quaternion.identity;
        if (playerCamera != null)
        {
            cameraPitch = 0f;
            playerCamera.localRotation = Quaternion.identity;
        }
        controller.enabled = true;

        currentHealth = maxHealth;
        invincibilityTimer = 0f;
        verticalVelocity = 0f;
    }
}
