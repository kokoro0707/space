
using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    [Header("ターゲット")]
    public Transform player;

    [Header("機体モデル")]
    public Transform visualModel;

    [Header("飛行性能")]
    public float chaseSpeed = 60f;
    public float breakAwaySpeed = 68f;
    public float acceleration = 60f;
    public float turnSpeed = 160f;

    [Header("追跡設定")]
    [Range(0f, 1f)]
    public float chasePrediction = 0.25f;

    [Header("すれ違い時の回避")]
    public float minDistance = 9f;
    public float passDistance = 25f;
    public float breakAwayDuration = 0.85f;

    [Header("機体のロール")]
    public float maxBankAngle = 55f;
    public float bankSmooth = 5f;

    [Header("射撃設定")]
    public GameObject bulletPrefab;
    public Transform muzzle;
    public int bulletDamage = 15;
    public float fireInterval = 0.5f;
    public float fireRange = 110f;
    public float fireAngle = 18f;
    public float bulletSpeed = 120f;

    [Header("予測射撃")]
    public float maxPredictionTime = 2f;
    public float velocitySmooth = 8f;
    public float maxTrackedSpeed = 100f;

    [Header("デバッグ")]
    public bool showAimDebug = false;

    private enum State
    {
        Chase,
        BreakAway
    }

    [SerializeField]
    private State state = State.Chase;

    private float currentSpeed;
    private float fireTimer;
    private float breakTimer;

    private Vector3 breakDirection;

    private Vector3 lastPlayerPosition;
    private Vector3 playerVelocity;
    private bool hasPlayerPosition;

    private Quaternion initialModelRotation;
    private float currentBank;

    void Start()
    {
        state = State.Chase;
        currentSpeed = chaseSpeed;

        fireTimer = Random.Range(
            0f,
            Mathf.Max(0.01f, fireInterval)
        );

        if (visualModel == transform)
        {
            Debug.LogWarning(
                "Visual Modelには子の機体モデルを設定してください",
                this
            );

            visualModel = null;
        }

        if (visualModel != null)
        {
            initialModelRotation =
                visualModel.localRotation;
        }
    }

    // Spawnerからプレイヤーを受け取る
    public void SetPlayer(Transform target)
    {
        player = target;
        hasPlayerPosition = false;
        playerVelocity = Vector3.zero;
    }

    void Update()
    {
        if (player == null || Time.deltaTime <= 0f)
            return;

        UpdatePlayerVelocity();

        fireTimer += Time.deltaTime;

        if (state == State.Chase)
        {
            ChasePlayer();
        }
        else
        {
            BreakAway();
        }
    }

    // ====================================
    // プレイヤーの速度を取得
    // ====================================
    void UpdatePlayerVelocity()
    {
        if (!hasPlayerPosition)
        {
            lastPlayerPosition = player.position;
            hasPlayerPosition = true;
            return;
        }

        Vector3 velocity =
            (player.position - lastPlayerPosition) /
            Time.deltaTime;

        velocity = Vector3.ClampMagnitude(
            velocity,
            maxTrackedSpeed
        );

        float t = 1f - Mathf.Exp(
            -velocitySmooth * Time.deltaTime
        );

        playerVelocity = Vector3.Lerp(
            playerVelocity,
            velocity,
            t
        );

        lastPlayerPosition = player.position;
    }

    // ====================================
    // プレイヤーを積極的に追跡
    // ====================================
    void ChasePlayer()
    {
        Vector3 toPlayer =
            player.position - transform.position;

        float distance = toPlayer.magnitude;

        if (distance < 0.001f)
            return;

        float facing = Vector3.Dot(
            transform.forward,
            toPlayer.normalized
        );

        // 接近しすぎた場合
        bool tooClose = distance <= minDistance;

        // プレイヤーを通り過ぎた場合
        bool passed =
            distance <= passDistance &&
            facing < -0.35f;

        if (tooClose || passed)
        {
            StartBreakAway();
            BreakAway();
            return;
        }

        // 予測地点を少しだけ追跡に利用
        Vector3 predicted =
            PredictAimPoint(transform.position);

        Vector3 chaseTarget = Vector3.Lerp(
            player.position,
            predicted,
            chasePrediction
        );

        FlyTowards(
            chaseTarget - transform.position,
            chaseSpeed
        );

        // 追跡中も射撃する
        TryShoot(distance);
    }

    // ====================================
    // 一時的な離脱開始
    // ====================================
    void StartBreakAway()
    {
        state = State.BreakAway;
        breakTimer = breakAwayDuration;

        Vector3 away =
            transform.position - player.position;

        if (away.sqrMagnitude < 0.001f)
        {
            away = transform.right;
        }

        away.Normalize();

        float side = Random.value < 0.5f
            ? -1f
            : 1f;

        // 前進しながら横方向へ抜ける
        breakDirection = (
            transform.forward * 0.5f +
            away * 1.2f +
            transform.right * side * 0.5f
        ).normalized;

        if (breakDirection.sqrMagnitude < 0.001f)
        {
            breakDirection = away;
        }
    }

    // ====================================
    // 短時間だけ離脱
    // ====================================
    void BreakAway()
    {
        FlyTowards(
            breakDirection,
            breakAwaySpeed
        );

        breakTimer -= Time.deltaTime;

        if (breakTimer <= 0f)
        {
            state = State.Chase;
        }
    }

    // ====================================
    // 戦闘機の飛行
    // ====================================
    void FlyTowards(
        Vector3 direction,
        float targetSpeed)
    {
        if (direction.sqrMagnitude < 0.001f)
            return;

        direction.Normalize();

        // 機体の現在の上方向を基準に旋回
        Vector3 up = transform.up;

        if (Mathf.Abs(Vector3.Dot(
            direction, up)) > 0.98f)
        {
            up = transform.right;
        }

        Quaternion targetRotation =
            Quaternion.LookRotation(
                direction,
                up
            );

        // 急激に回転しない
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            turnSpeed * Time.deltaTime
        );

        // 加速・減速
        currentSpeed = Mathf.MoveTowards(
            currentSpeed,
            targetSpeed,
            acceleration * Time.deltaTime
        );

        // 常に機首方向へ前進
        transform.position +=
            transform.forward *
            currentSpeed *
            Time.deltaTime;

        UpdateBank(direction);
    }

    // ====================================
    // 旋回時のロール
    // ====================================
    void UpdateBank(Vector3 desiredDirection)
    {
        if (visualModel == null)
            return;

        float rightError = Vector3.Dot(
            transform.right,
            desiredDirection
        );

        float targetBank = Mathf.Clamp(
            -rightError * maxBankAngle * 2f,
            -maxBankAngle,
            maxBankAngle
        );

        float t = 1f - Mathf.Exp(
            -bankSmooth * Time.deltaTime
        );

        currentBank = Mathf.Lerp(
            currentBank,
            targetBank,
            t
        );

        visualModel.localRotation =
            initialModelRotation *
            Quaternion.Euler(
                0f,
                0f,
                currentBank
            );
    }

    // ====================================
    // プレイヤーの未来位置を予測
    // ====================================
    Vector3 PredictAimPoint(Vector3 origin)
    {
        float speed = Mathf.Max(1f, bulletSpeed);

        float travelTime =
            Vector3.Distance(
                origin,
                player.position
            ) / speed;

        Vector3 predicted = player.position;

        for (int i = 0; i < 3; i++)
        {
            float time = Mathf.Clamp(
                travelTime,
                0f,
                maxPredictionTime
            );

            predicted =
                player.position + playerVelocity * time;

            travelTime =
                Vector3.Distance(origin, predicted) /
                speed;
        }

        return predicted;
    }

    // ====================================
    // 予測射撃
    // ====================================
    void TryShoot(float distance)
    {
        if (bulletPrefab == null || muzzle == null)
            return;

        if (distance > fireRange)
            return;

        if (fireTimer < Mathf.Max(0.01f, fireInterval))
            return;

        Vector3 target =
            PredictAimPoint(muzzle.position);

        Vector3 direction =
            target - muzzle.position;

        if (direction.sqrMagnitude < 0.001f)
            return;

        direction.Normalize();

        float angle = Vector3.Angle(
            transform.forward,
            direction
        );

        if (showAimDebug)
        {
            Debug.DrawRay(
                muzzle.position,
                direction * distance,
                Color.yellow,
                0.2f
            );
        }

        if (angle > fireAngle)
            return;

        Shoot(direction);
        fireTimer = 0f;
    }

    // ====================================
    // 弾の発射
    // ====================================
    void Shoot(Vector3 direction)
    {
        GameObject bulletObject = Instantiate(
            bulletPrefab,
            muzzle.position,
            Quaternion.LookRotation(
                direction,
                transform.up
            )
        );

        Bullet bullet =
            bulletObject.GetComponent<Bullet>();

        if (bullet != null)
        {
            bullet.speed = bulletSpeed;

            bullet.Initialize(
                ShipTeam.Enemy,
                bulletDamage
            );
        }
        else
        {
            Debug.LogWarning(
                "弾PrefabにBullet.csがありません",
                this
            );
        }
    }

    // ====================================
    // Sceneビューの範囲表示
    // ====================================
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            fireRange
        );

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            minDistance
        );
    }
}
