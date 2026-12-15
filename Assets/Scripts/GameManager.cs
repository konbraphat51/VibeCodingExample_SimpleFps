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
    private GUIStyle counterStyle;
    private Vector3 initialPlayerPosition = new Vector3(0, 1.2f, -14f);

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
        if (damageFlashAlpha > 0f)
        {
            damageFlashAlpha -= Time.deltaTime * 2.5f;
            if (damageFlashAlpha < 0f) damageFlashAlpha = 0f;
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            RestartGame();
        }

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

        if (player != null)
        {
            player.ResetPlayer(initialPlayerPosition);
        }

        if (stageGenerator != null)
        {
            stageGenerator.BuildStage(settings, initialPlayerPosition);
        }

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
                fontSize = 17,
                fontStyle = FontStyle.Bold
            };
            hudStyle.normal.textColor = Color.white;

            counterStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            counterStyle.normal.textColor = new Color(1f, 0.3f, 0.3f);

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
        GUI.DrawTexture(new Rect(cx - size - 2, cy - thick / 2, size, thick), whiteTexture);
        GUI.DrawTexture(new Rect(cx + 2, cy - thick / 2, size, thick), whiteTexture);
        GUI.DrawTexture(new Rect(cx - thick / 2, cy - size - 2, thick, size), whiteTexture);
        GUI.DrawTexture(new Rect(cx - thick / 2, cy + 2, thick, size), whiteTexture);
        GUI.DrawTexture(new Rect(cx - 1, cy - 1, 2, 2), whiteTexture);
        GUI.color = Color.white;
    }

    void DrawPlayerHUD()
    {
        GUI.color = new Color(0, 0, 0, 0.65f);
        GUI.DrawTexture(new Rect(15, 15, 230, 85), whiteTexture);
        GUI.color = Color.white;

        int hp = player != null ? player.CurrentHealth : 0;
        int maxHp = player != null ? player.MaxHealth : 3;

        GUI.Label(new Rect(25, 18, 200, 22), "PLAYER HEALTH", hudStyle);

        for (int i = 0; i < maxHp; i++)
        {
            Rect blockRect = new Rect(25 + i * 65, 45, 55, 20);
            if (i < hp)
            {
                if (player != null && player.IsInvincible && Mathf.Sin(Time.time * 25f) > 0)
                {
                    GUI.color = Color.yellow;
                }
                else
                {
                    GUI.color = new Color(0.1f, 0.9f, 0.3f);
                }
            }
            else
            {
                GUI.color = new Color(0.3f, 0.3f, 0.3f, 0.7f);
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
        float panelW = 250f;
        float panelH = 90f;
        float panelX = Screen.width - panelW - 15;

        GUI.color = new Color(0, 0, 0, 0.65f);
        GUI.DrawTexture(new Rect(panelX, 15, panelW, panelH), whiteTexture);
        GUI.color = Color.white;

        GUI.Label(new Rect(panelX + 15, 18, panelW - 30, 22), "TARGETS (ENEMIES)", hudStyle);

        GUI.Label(new Rect(panelX + 15, 42, panelW - 30, 26), $"REMAINING: {remainingEnemies} / {totalEnemies}", counterStyle);

        string diffStr = $"DIFFICULTY: {currentDifficulty.ToString().ToUpper()}";
        GUI.Label(new Rect(panelX + 15, 68, panelW - 30, 20), diffStr);
    }

    void DrawControlGuide()
    {
        float barW = 680f;
        float barH = 28f;
        float barX = (Screen.width - barW) / 2f;
        float barY = Screen.height - barH - 8f;

        GUI.color = new Color(0, 0, 0, 0.55f);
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
        GUI.color = new Color(0f, 0f, 0f, 0.8f);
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
        GUI.color = new Color(0.05f, 0.15f, 0.05f, 0.85f);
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
