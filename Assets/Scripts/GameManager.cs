using System;
using System.Collections;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum GameState
    {
        Playing,
        GameOver,
        Victory
    }

    public enum Difficulty
    {
        Easy,
        Normal,
        Hard
    }

    [System.Serializable]
    public struct DifficultySettings
    {
        public int enemyCount;
        public float burstInterval;
        public float enemyBulletSpeed;
        public int obstacleCount;

        public DifficultySettings(int enemyCount, float burstInterval, float enemyBulletSpeed, int obstacleCount)
        {
            this.enemyCount = enemyCount;
            this.burstInterval = burstInterval;
            this.enemyBulletSpeed = enemyBulletSpeed;
            this.obstacleCount = obstacleCount;
        }
    }

    [Header("Current Settings")]
    public Difficulty currentDifficulty = Difficulty.Normal;
    public GameState CurrentState { get; private set; } = GameState.Playing;

    [Header("References")]
    public PlayerController player;
    public StageGenerator stageGenerator;

    private int totalEnemies;
    private int remainingEnemies;
    private float damageFlashAlpha = 0f;
    private Texture2D whiteTexture;
    private GUIStyle headerStyle;
    private GUIStyle subHeaderStyle;
    private GUIStyle hudStyle;
    private GUIStyle buttonStyle;
    private Vector3 initialPlayerPosition = new Vector3(0, 1f, -14f);

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // GUI用の単色テクスチャを作成
        whiteTexture = new Texture2D(1, 1);
        whiteTexture.SetPixel(0, 0, Color.white);
        whiteTexture.Apply();
    }

    void Start()
    {
        StartGameWithDifficulty(currentDifficulty);
    }

    void Update()
    {
        // 被弾フラッシュの減衰
        if (damageFlashAlpha > 0f)
        {
            damageFlashAlpha -= Time.deltaTime * 2.5f;
            if (damageFlashAlpha < 0f) damageFlashAlpha = 0f;
        }

        // リスタート [R] キー
        if (Input.GetKeyDown(KeyCode.R))
        {
            RestartGame();
        }

        // 難易度クイック変更 [1] Easy, [2] Normal, [3] Hard
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            SetDifficulty(Difficulty.Easy);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            SetDifficulty(Difficulty.Normal);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            SetDifficulty(Difficulty.Hard);
        }
    }

    public DifficultySettings GetSettings(Difficulty diff)
    {
        switch (diff)
        {
            case Difficulty.Easy:
                return new DifficultySettings(5, 2.5f, 12f, 32);
            case Difficulty.Hard:
                return new DifficultySettings(14, 1.2f, 22f, 18);
            case Difficulty.Normal:
            default:
                return new DifficultySettings(8, 1.8f, 16f, 24);
        }
    }

    public void SetDifficulty(Difficulty diff)
    {
        currentDifficulty = diff;
        RestartGame();
    }

    public void RestartGame()
    {
        StartGameWithDifficulty(currentDifficulty);
    }

    public void StartGameWithDifficulty(Difficulty diff)
    {
        currentDifficulty = diff;
        CurrentState = GameState.Playing;
        damageFlashAlpha = 0f;

        DifficultySettings settings = GetSettings(diff);
        totalEnemies = settings.enemyCount;
        remainingEnemies = totalEnemies;

        // プレイヤー初期化
        if (player != null)
        {
            player.ResetPlayer(initialPlayerPosition);
        }

        // ステージと敵の生成
        if (stageGenerator != null)
        {
            stageGenerator.BuildStage(settings, initialPlayerPosition);
        }

        // カーソルロック
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void OnEnemyKilled(EnemyController enemy)
    {
        if (CurrentState != GameState.Playing) return;

        remainingEnemies--;
        if (remainingEnemies <= 0)
        {
            remainingEnemies = 0;
            TriggerVictory();
        }
    }

    public void OnPlayerDamaged()
    {
        damageFlashAlpha = 0.6f;
    }

    public void OnPlayerDied()
    {
        if (CurrentState != GameState.Playing) return;

        CurrentState = GameState.GameOver;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void TriggerVictory()
    {
        CurrentState = GameState.Victory;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void InitStyles()
    {
        if (headerStyle == null)
        {
            headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 38,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            headerStyle.normal.textColor = Color.white;

            subHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                alignment = TextAnchor.MiddleCenter
            };
            subHeaderStyle.normal.textColor = Color.yellow;

            hudStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold
            };
            hudStyle.normal.textColor = Color.white;

            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold
            };
        }
    }

    void OnGUI()
    {
        InitStyles();

        // 1. 被弾時の画面赤フラッシュ
        if (damageFlashAlpha > 0f)
        {
            GUI.color = new Color(1f, 0f, 0f, damageFlashAlpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), whiteTexture);
            GUI.color = Color.white;
        }

        // 2. クロスヘア（レティクル）
        if (CurrentState == GameState.Playing && Cursor.lockState == CursorLockMode.Locked)
        {
            DrawCrosshair();
        }

        // 3. 画面左上：HPバー＆無敵インジケーター
        DrawPlayerHUD();

        // 4. 画面右上：残敵数＆難易度
        DrawEnemyHUD();

        // 5. 画面下部：操作説明
        DrawControlGuide();

        // 6. 勝敗オーバーレイ表示
        if (CurrentState == GameState.GameOver)
        {
            DrawGameOverScreen();
        }
        else if (CurrentState == GameState.Victory)
        {
            DrawVictoryScreen();
        }
    }

    void DrawCrosshair()
    {
        float cx = Screen.width / 2f;
        float cy = Screen.height / 2f;
        float size = 10f;
        float thick = 2f;

        GUI.color = new Color(1f, 1f, 1f, 0.85f);
        // 水平線
        GUI.DrawTexture(new Rect(cx - size - 2, cy - thick / 2, size, thick), whiteTexture);
        GUI.DrawTexture(new Rect(cx + 2, cy - thick / 2, size, thick), whiteTexture);
        // 垂直線
        GUI.DrawTexture(new Rect(cx - thick / 2, cy - size - 2, thick, size), whiteTexture);
        GUI.DrawTexture(new Rect(cx - thick / 2, cy + 2, thick, size), whiteTexture);
        // 中心ドット
        GUI.DrawTexture(new Rect(cx - 1, cy - 1, 2, 2), whiteTexture);
        GUI.color = Color.white;
    }

    void DrawPlayerHUD()
    {
        // 背景パネル
        GUI.color = new Color(0, 0, 0, 0.6f);
        GUI.DrawTexture(new Rect(15, 15, 230, 80), whiteTexture);
        GUI.color = Color.white;

        int hp = player != null ? player.CurrentHealth : 0;
        int maxHp = player != null ? player.MaxHealth : 3;

        GUI.Label(new Rect(25, 20, 200, 25), "PLAYER HEALTH", hudStyle);

        // HPブロック描画（最大3機）
        for (int i = 0; i < maxHp; i++)
        {
            Rect blockRect = new Rect(25 + i * 65, 48, 55, 20);
            if (i < hp)
            {
                // 点滅（無敵時間中）
                if (player != null && player.IsInvincible && Mathf.Sin(Time.time * 25f) > 0)
                {
                    GUI.color = Color.yellow;
                }
                else
                {
                    GUI.color = new Color(0.1f, 0.9f, 0.3f); // 緑
                }
            }
            else
            {
                GUI.color = new Color(0.3f, 0.3f, 0.3f, 0.7f); // 暗いグレー
            }

            GUI.DrawTexture(blockRect, whiteTexture);
        }
        GUI.color = Color.white;

        if (player != null && player.IsInvincible)
        {
            GUI.color = Color.yellow;
            GUI.Label(new Rect(25, 70, 200, 20), $"★ INVINCIBLE ({player.InvincibilityRemaining:0.0}s)");
            GUI.color = Color.white;
        }
    }

    void DrawEnemyHUD()
    {
        float panelW = 240f;
        float panelX = Screen.width - panelW - 15;

        GUI.color = new Color(0, 0, 0, 0.6f);
        GUI.DrawTexture(new Rect(panelX, 15, panelW, 80), whiteTexture);
        GUI.color = Color.white;

        GUI.Label(new Rect(panelX + 15, 20, panelW - 30, 25), "TARGETS (ENEMIES)", hudStyle);

        GUI.color = Color.red;
        GUI.Label(new Rect(panelX + 15, 45, panelW - 30, 30), $"REMAINING: {remainingEnemies} / {totalEnemies}", headerStyle);
        GUI.color = Color.white;

        // 難易度バッジ
        string diffStr = $"DIFFICULTY: {currentDifficulty.ToString().ToUpper()}";
        GUI.Label(new Rect(panelX + 15, 70, panelW - 30, 20), diffStr);
    }

    void DrawControlGuide()
    {
        float barW = 680f;
        float barH = 28f;
        float barX = (Screen.width - barW) / 2f;
        float barY = Screen.height - barH - 8f;

        GUI.color = new Color(0, 0, 0, 0.5f);
        GUI.DrawTexture(new Rect(barX, barY, barW, barH), whiteTexture);
        GUI.color = Color.white;

        GUIStyle guideStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            alignment = TextAnchor.MiddleCenter
        };
        guideStyle.normal.textColor = new Color(0.9f, 0.9f, 0.9f);

        GUI.Label(new Rect(barX, barY, barW, barH), 
            "[WASD] Move  |  [Mouse] Aim  |  [LMB] Shoot  |  [Space] Jump  |  [1/2/3] Diff  |  [R] Restart  |  [Esc] Cursor", guideStyle);
    }

    void DrawGameOverScreen()
    {
        // 全面暗転
        GUI.color = new Color(0f, 0f, 0f, 0.75f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), whiteTexture);
        GUI.color = Color.white;

        float cx = Screen.width / 2f;
        float cy = Screen.height / 2f;

        GUI.color = Color.red;
        GUI.Label(new Rect(cx - 300, cy - 110, 600, 60), "MISSION FAILED", headerStyle);
        GUI.color = Color.white;

        GUI.Label(new Rect(cx - 300, cy - 50, 600, 30), "You were eliminated by enemy fire.", subHeaderStyle);

        DrawDifficultyButtons(cx, cy + 10);
    }

    void DrawVictoryScreen()
    {
        // 全面オーバーレイ
        GUI.color = new Color(0.05f, 0.15f, 0.05f, 0.8f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), whiteTexture);
        GUI.color = Color.white;

        float cx = Screen.width / 2f;
        float cy = Screen.height / 2f;

        GUI.color = new Color(0.2f, 1f, 0.3f);
        GUI.Label(new Rect(cx - 300, cy - 110, 600, 60), "STAGE CLEAR!", headerStyle);
        GUI.color = Color.white;

        GUI.Label(new Rect(cx - 300, cy - 50, 600, 30), $"All {totalEnemies} hostile targets destroyed on {currentDifficulty} mode!", subHeaderStyle);

        DrawDifficultyButtons(cx, cy + 10);
    }

    void DrawDifficultyButtons(float cx, float cy)
    {
        float btnW = 140f;
        float btnH = 40f;
        float gap = 20f;

        if (GUI.Button(new Rect(cx - (btnW * 1.5f + gap), cy, btnW, btnH), "EASY (1)", buttonStyle))
        {
            SetDifficulty(Difficulty.Easy);
        }
        if (GUI.Button(new Rect(cx - btnW / 2f, cy, btnW, btnH), "NORMAL (2)", buttonStyle))
        {
            SetDifficulty(Difficulty.Normal);
        }
        if (GUI.Button(new Rect(cx + btnW / 2f + gap, cy, btnW, btnH), "HARD (3)", buttonStyle))
        {
            SetDifficulty(Difficulty.Hard);
        }

        if (GUI.Button(new Rect(cx - 100, cy + btnH + 15, 200, 36), "RETRY [R]", buttonStyle))
        {
            RestartGame();
        }
    }
}
