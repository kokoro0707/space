
using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("敵Prefab")]
    public GameObject enemyPrefab;

    [Header("プレイヤー")]
    public Transform player;

    [Header("敵基地")]
    public EnemyBaseHealth enemyBase;

    [Header("出撃地点")]
    public bool useSpawnPoints = false;
    public Transform[] spawnPoints;

    [Header("基地周辺の出現位置")]
    public float minSpawnDistance = 30f;
    public float maxSpawnDistance = 45f;
    public float spawnHeightRange = 8f;

    [Header("基地の防衛範囲")]
    public float activationDistance = 180f;

    [Header("一度起動したら出撃を継続")]
    public bool stayActiveAfterTriggered = true;

    [Header("初期出撃数")]
    [Min(1)]
    public int initialEnemyCount = 3;

    [Header("同時出撃数")]
    [Min(1)]
    public int maxAliveEnemies = 3;

    [Header("補充間隔")]
    public float spawnInterval = 2f;

    [Header("増援設定")]
    public bool unlimitedReinforcements = true;

    [Min(1)]
    public int totalEnemies = 10;

    private readonly List<GameObject> aliveEnemies =
        new List<GameObject>();

    private int spawnedCount;
    private float spawnTimer;

    private bool activated;

    public int AliveEnemyCount => aliveEnemies.Count;
    public int SpawnedCount => spawnedCount;

    void Start()
    {
        if (player == null)
        {
            Debug.LogError(
                "EnemySpawner: Playerが未設定です",
                this
            );
        }

        if (enemyBase == null)
        {
            Debug.LogError(
                "EnemySpawner: Enemy Baseが未設定です",
                this
            );
        }

        // 撃墜ミッションの場合のみ総数を設定
        if (GameManager.Instance != null &&
            GameManager.Instance.missionGoal ==
            GameManager.MissionGoal.DefeatEnemies)
        {
            GameManager.Instance.ConfigureMission(
                totalEnemies
            );
        }
    }

    void Update()
    {
        if (GameManager.Instance != null &&
            GameManager.Instance.IsFinished)
            return;

        if (player == null ||
            enemyBase == null ||
            enemyPrefab == null)
            return;

        // 破壊された敵を除外
        aliveEnemies.RemoveAll(
            enemy => enemy == null
        );

        float distance = Vector3.Distance(
            player.position,
            enemyBase.transform.position
        );

        bool inRange =
            distance <= activationDistance;

        // =================================
        // 初めて基地の防衛範囲に入った
        // =================================
        if (!activated && inRange)
        {
            activated = true;

            Debug.Log(
                "敵基地の防衛システム起動！",
                this
            );

            SpawnInitialEnemies();
            spawnTimer = 0f;
        }

        if (!activated)
            return;

        // 防衛範囲から離れたら補充を止める設定
        if (!stayActiveAfterTriggered && !inRange)
        {
            spawnTimer = 0f;
            return;
        }

        // 出現上限
        if (!unlimitedReinforcements &&
            spawnedCount >= Mathf.Max(1, totalEnemies))
            return;

        // 生存数の上限
        if (aliveEnemies.Count >=
            Mathf.Max(1, maxAliveEnemies))
        {
            spawnTimer = 0f;
            return;
        }

        // 敵が減ったら補充タイマーを進める
        spawnTimer += Time.deltaTime;

        if (spawnTimer >= Mathf.Max(0.1f, spawnInterval))
        {
            if (SpawnEnemy())
            {
                spawnTimer = 0f;
            }
        }
    }

    // =================================
    // 最初の敵をまとめて出撃
    // =================================
    void SpawnInitialEnemies()
    {
        int count = Mathf.Clamp(
            initialEnemyCount,
            1,
            Mathf.Max(1, maxAliveEnemies)
        );

        for (int i = 0; i < count; i++)
        {
            if (!SpawnEnemy())
                break;
        }
    }

    // =================================
    // 敵を1機出撃させる
    // =================================
    bool SpawnEnemy()
    {
        if (enemyPrefab == null ||
            player == null ||
            enemyBase == null)
            return false;

        if (aliveEnemies.Count >=
            Mathf.Max(1, maxAliveEnemies))
            return false;

        if (!unlimitedReinforcements &&
            spawnedCount >= Mathf.Max(1, totalEnemies))
            return false;

        Vector3 spawnPosition;
        Quaternion spawnRotation;

        // =================================
        // 手動で配置した出撃地点を使用
        // =================================
        if (useSpawnPoints)
        {
            if (spawnPoints == null ||
                spawnPoints.Length == 0)
            {
                Debug.LogWarning(
                    "Spawn Pointsが設定されていません",
                    this
                );

                return false;
            }

            Transform point = null;

            // nullでない出撃地点を探す
            int startIndex = Random.Range(
                0, spawnPoints.Length
            );

            for (int i = 0; i < spawnPoints.Length; i++)
            {
                Transform candidate = spawnPoints[
                    (startIndex + i) % spawnPoints.Length
                ];

                if (candidate != null)
                {
                    point = candidate;
                    break;
                }
            }

            if (point == null)
                return false;

            spawnPosition = point.position;
            spawnRotation = point.rotation;
        }
        else
        {
            // =================================
            // 基地の周囲にランダム出現
            // =================================
            float angle = Random.Range(
                0f,
                Mathf.PI * 2f
            );

            float minDistance = Mathf.Max(
                1f, minSpawnDistance
            );

            float maxDistance = Mathf.Max(
                minDistance, maxSpawnDistance
            );

            float distance = Random.Range(
                minDistance,
                maxDistance
            );

            Vector3 offset = new Vector3(
                Mathf.Cos(angle) * distance,
                Random.Range(
                    -Mathf.Abs(spawnHeightRange),
                    Mathf.Abs(spawnHeightRange)
                ),
                Mathf.Sin(angle) * distance
            );

            spawnPosition =
                enemyBase.transform.position + offset;

            Vector3 direction =
                player.position - spawnPosition;

            spawnRotation =
                direction.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(
                    direction.normalized
                )
                : Quaternion.identity;
        }

        // =================================
        // 敵の生成
        // =================================
        GameObject enemy = Instantiate(
            enemyPrefab,
            spawnPosition,
            spawnRotation
        );

        EnemyAI ai =
            enemy.GetComponent<EnemyAI>();

        if (ai != null)
        {
            ai.SetPlayer(player);
        }
        else
        {
            Debug.LogWarning(
                "Enemy PrefabのルートにEnemyAIがありません",
                enemy
            );
        }

        aliveEnemies.Add(enemy);
        spawnedCount++;

        Debug.Log(
            $"敵出撃！ 生存:{aliveEnemies.Count}/" +
            $"{maxAliveEnemies} 累計:{spawnedCount}",
            this
        );

        return true;
    }

    // =================================
    // Sceneビューで出撃範囲表示
    // =================================
    void OnDrawGizmosSelected()
    {
        if (enemyBase == null)
            return;

        Vector3 center =
            enemyBase.transform.position;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(
            center,
            activationDistance
        );

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            center,
            minSpawnDistance
        );

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(
            center,
            maxSpawnDistance
        );
    }
}
