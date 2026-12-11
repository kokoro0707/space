
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance
    {
        get;
        private set;
    }

    public enum MissionGoal
    {
        DestroyBase,
        DefeatEnemies
    }

    [Header("ミッション設定")]
    public MissionGoal missionGoal =
        MissionGoal.DestroyBase;

    [Header("プレイヤー")]
    public ShipHealth playerHealth;

    [Header("攻略対象の基地")]
    public EnemyBaseHealth[] enemyBases;

    // 旧バージョンとの互換性用
    [HideInInspector]
    public EnemyBaseHealth enemyBase;

    private readonly List<EnemyBaseHealth> missionBases =
        new List<EnemyBaseHealth>();

    private readonly HashSet<EnemyBaseHealth> remainingBases =
        new HashSet<EnemyBaseHealth>();

    public IReadOnlyList<EnemyBaseHealth> MissionBases =>
        missionBases;

    public int TotalBases => missionBases.Count;
    public int RemainingBases => remainingBases.Count;

    public int DestroyedBases =>
        TotalBases - RemainingBases;

    private int totalEnemies = 10;
    private int defeatedEnemies;

    public bool IsFinished { get; private set; }

    private bool isClear;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Time.timeScale = 1f;

        InitializeBases();
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // ==================================
    // 攻略対象の基地を登録
    // ==================================
    void InitializeBases()
    {
        missionBases.Clear();
        remainingBases.Clear();

        if (enemyBases != null)
        {
            foreach (EnemyBaseHealth target in enemyBases)
            {
                RegisterBase(target);
            }
        }

        // 以前の単一基地設定にも対応
        if (missionBases.Count == 0)
        {
            RegisterBase(enemyBase);
        }

        if (missionGoal == MissionGoal.DestroyBase &&
            missionBases.Count == 0)
        {
            Debug.LogError(
                "攻略対象の基地が登録されていません",
                this
            );
        }
    }

    void RegisterBase(EnemyBaseHealth target)
    {
        if (target == null)
            return;

        // 重複登録を防止
        if (remainingBases.Add(target))
        {
            missionBases.Add(target);
        }
    }

    // ==================================
    // 敵機撃破ミッション
    // ==================================
    public void ConfigureMission(int enemyCount)
    {
        totalEnemies = Mathf.Max(1, enemyCount);
    }

    public void EnemyDefeated()
    {
        if (IsFinished)
            return;

        defeatedEnemies++;

        if (missionGoal == MissionGoal.DefeatEnemies &&
            defeatedEnemies >= totalEnemies)
        {
            FinishGame(true);
        }
    }

    // ==================================
    // 基地撃破
    // ==================================
    public void BaseDestroyed(EnemyBaseHealth target)
    {
        if (IsFinished || target == null)
            return;

        // 登録外・撃破済みの基地はカウントしない
        if (!remainingBases.Remove(target))
            return;

        Debug.Log(
            $"基地撃破: {target.baseName} " +
            $"({DestroyedBases}/{TotalBases})"
        );

        // 全基地を破壊したらクリア
        if (missionGoal == MissionGoal.DestroyBase &&
            RemainingBases == 0)
        {
            FinishGame(true);
        }
    }

    // ==================================
    // プレイヤー撃破
    // ==================================
    public void PlayerDefeated()
    {
        if (IsFinished)
            return;

        FinishGame(false);
    }

    void FinishGame(bool clear)
    {
        IsFinished = true;
        isClear = clear;

        Time.timeScale = 0f;
    }

    void Update()
    {
        if (IsFinished &&
            Input.GetKeyDown(KeyCode.R))
        {
            Time.timeScale = 1f;

            SceneManager.LoadScene(
                SceneManager.GetActiveScene().buildIndex
            );
        }
    }

    // ==================================
    // HUD
    // ==================================
    void OnGUI()
    {
        GUIStyle hudStyle =
            new GUIStyle(GUI.skin.label);

        hudStyle.fontSize = 24;

        float y = 20f;

        if (playerHealth != null &&
            !PlayerFlightHUD.HasVitalsHUD)
        {
            DrawLabel(
                ref y,
                $"HP: {playerHealth.CurrentHP} / " +
                $"{playerHealth.MaxHP}",
                hudStyle,
                Color.white
            );

            DrawLabel(
                ref y,
                $"SHIELD: {playerHealth.CurrentShield} / " +
                $"{playerHealth.MaxShield}",
                hudStyle,
                Color.cyan
            );

            PlayerController controller =
                playerHealth.GetComponent<
                    PlayerController>();

            if (controller != null)
            {
                string dodgeText =
                    controller.DodgeCooldownRemaining <= 0f
                    ? "DODGE: READY"
                    : $"DODGE: " +
                      $"{controller.DodgeCooldownRemaining:F1}s";

                DrawLabel(
                    ref y,
                    dodgeText,
                    hudStyle,
                    Color.white
                );
            }
        }

        if (missionGoal == MissionGoal.DestroyBase)
        {
            DrawLabel(
                ref y,
                $"BASES DESTROYED: " +
                $"{DestroyedBases}/{TotalBases}",
                hudStyle,
                new Color(1f, 0.65f, 0.15f)
            );

            // 残っている基地の状況を表示
            foreach (EnemyBaseHealth target in missionBases)
            {
                if (target == null || target.IsDestroyed)
                    continue;

                string status = target.IsShielded
                    ? "SHIELDED"
                    : $"{target.CurrentHP}/{target.MaxHP}";

                Color color = target.IsShielded
                    ? Color.cyan
                    : Color.white;

                DrawLabel(
                    ref y,
                    $"{target.baseName}: {status}",
                    hudStyle,
                    color
                );
            }

            DrawLabel(
                ref y,
                $"ENEMIES DESTROYED: {defeatedEnemies}",
                hudStyle,
                Color.white
            );
        }
        else
        {
            DrawLabel(
                ref y,
                $"DESTROYED: {defeatedEnemies}/{totalEnemies}",
                hudStyle,
                Color.white
            );
        }

        // ゲーム終了表示
        if (!IsFinished)
            return;

        GUIStyle centerStyle =
            new GUIStyle(GUI.skin.label);

        centerStyle.alignment =
            TextAnchor.MiddleCenter;

        centerStyle.fontSize = 48;

        GUI.Label(
            new Rect(
                0,
                Screen.height / 2f - 80,
                Screen.width,
                100
            ),
            isClear
                ? "MISSION CLEAR"
                : "GAME OVER",
            centerStyle
        );

        centerStyle.fontSize = 24;

        GUI.Label(
            new Rect(
                0,
                Screen.height / 2f + 30,
                Screen.width,
                60
            ),
            "Press R to Restart",
            centerStyle
        );
    }

    void DrawLabel(
        ref float y,
        string text,
        GUIStyle style,
        Color color)
    {
        style.normal.textColor = color;

        GUI.Label(
            new Rect(20, y, 600, 35),
            text,
            style
        );

        y += 35f;
    }
}
