
using UnityEngine;

public class PlayerMissileLauncher : MonoBehaviour
{
    [Header("基本参照")]
    public Camera worldCamera;
    public PlayerShooting playerShooting;

    [Header("ミサイル発射位置")]
    public Transform missileMuzzle;

    [Header("ミサイルの見た目（任意）")]
    public GameObject missileVisualPrefab;
    public Material trailMaterial;

    [Header("ロックオン")]
    public float lockRange = 180f;
    public float lockAngle = 12f;
    public float lockDuration = 0.75f;

    [Header("ミサイル性能")]
    public float missileSpeed = 120f;
    public float missileTurnSpeed = 280f;
    public int missileDamage = 50;
    public float missileLifeTime = 7f;
    public float missileHitRadius = 0.6f;

    [Header("弾薬")]
    [Min(1)]
    public int maxAmmo = 2;

    public float reloadInterval = 30f;
    public float fireCooldown = 20f;

    private int currentAmmo;

    private float reloadTimer;
    private float cooldownTimer;
    private float lockTimer;
    private float searchTimer;

    private ShipHealth currentTarget;
    private ShipHealth[] enemies = new ShipHealth[0];

    public bool IsLocked =>
        currentTarget != null &&
        currentTarget.CurrentHP > 0 &&
        lockTimer >= lockDuration;

    public int CurrentAmmo => currentAmmo;

    public float CooldownRemaining =>
    Mathf.Max(0f, cooldownTimer);

    public float ReloadRemaining =>
        currentAmmo >= maxAmmo
        ? 0f
        : Mathf.Max(
            0f,
            Mathf.Max(0.1f, reloadInterval) - reloadTimer
        );

    public bool HasLockTarget =>
        currentTarget != null &&
        currentTarget.CurrentHP > 0;

    void Awake()
    {
        currentAmmo = Mathf.Max(1, maxAmmo);

        if (worldCamera == null)
        {
            worldCamera = Camera.main;
        }

        if (playerShooting == null)
        {
            playerShooting =
                GetComponent<PlayerShooting>();
        }
    }

    void LateUpdate()
    {
        if (Time.deltaTime <= 0f)
            return;

        if (GameManager.Instance != null &&
            GameManager.Instance.IsFinished)
            return;

        UpdateAmmo();
        UpdateEnemyList();
        UpdateLockOn();

        // 右クリックで発射
        if (Input.GetMouseButtonDown(1))
        {
            TryFireMissile();
        }
    }

    // =================================
    // 機銃の照準方向を取得
    // =================================
    Transform GetAimMuzzle()
    {
        if (playerShooting != null &&
            playerShooting.muzzle != null)
        {
            return playerShooting.muzzle;
        }

        return missileMuzzle;
    }

    // =================================
    // 敵を自動検索
    // =================================
    void UpdateEnemyList()
    {
        searchTimer -= Time.deltaTime;

        if (searchTimer > 0f)
            return;

        searchTimer = 0.2f;

#if UNITY_2022_2_OR_NEWER
        enemies = FindObjectsByType<ShipHealth>(
            FindObjectsSortMode.None
        );
#else
        enemies = FindObjectsOfType<ShipHealth>();
#endif
    }

    // =================================
    // ロックオン更新
    // =================================
    void UpdateLockOn()
    {
        Transform aimMuzzle = GetAimMuzzle();

        if (aimMuzzle == null || worldCamera == null)
        {
            currentTarget = null;
            lockTimer = 0f;
            return;
        }

        // 現在の対象がまだ狙える場合は維持
        if (!CanLock(currentTarget, aimMuzzle))
        {
            ShipHealth nextTarget =
                FindBestTarget(aimMuzzle);

            if (nextTarget != currentTarget)
            {
                currentTarget = nextTarget;
                lockTimer = 0f;
            }
        }

        if (currentTarget == null)
        {
            lockTimer = 0f;
            return;
        }

        lockTimer = Mathf.Min(
            lockDuration,
            lockTimer + Time.deltaTime
        );
    }

    // =================================
    // ロックオン可能か
    // =================================
    bool CanLock(
        ShipHealth ship,
        Transform aimMuzzle)
    {
        if (ship == null ||
            ship.Team != ShipTeam.Enemy ||
            ship.CurrentHP <= 0)
            return false;

        Vector3 direction =
            ship.transform.position -
            aimMuzzle.position;

        if (direction.sqrMagnitude < 0.001f)
            return false;

        if (direction.magnitude > lockRange)
            return false;

        float angle = Vector3.Angle(
            aimMuzzle.forward,
            direction
        );

        if (angle > lockAngle)
            return false;

        // 三人称カメラの画面内にあるか
        Vector3 viewport =
            worldCamera.WorldToViewportPoint(
                ship.transform.position
            );

        if (viewport.z <= 0f)
            return false;

        return viewport.x >= 0f &&
               viewport.x <= 1f &&
               viewport.y >= 0f &&
               viewport.y <= 1f;
    }

    // =================================
    // 照準に最も近い敵を探す
    // =================================
    ShipHealth FindBestTarget(Transform aimMuzzle)
    {
        ShipHealth bestTarget = null;

        float bestScore = float.PositiveInfinity;

        foreach (ShipHealth ship in enemies)
        {
            if (!CanLock(ship, aimMuzzle))
                continue;

            Vector3 direction =
                ship.transform.position -
                aimMuzzle.position;

            float angle = Vector3.Angle(
                aimMuzzle.forward,
                direction
            );

            // 照準に近い敵を優先
            float score =
                angle + direction.magnitude * 0.01f;

            if (score < bestScore)
            {
                bestScore = score;
                bestTarget = ship;
            }
        }

        return bestTarget;
    }

    // =================================
    // ミサイル発射
    // =================================
    void TryFireMissile()
    {
        if (!IsLocked ||
            currentAmmo <= 0 ||
            cooldownTimer > 0f)
            return;

        Transform launchPoint =
            missileMuzzle != null
            ? missileMuzzle
            : GetAimMuzzle();

        if (launchPoint == null)
            return;

        // ミサイル本体を自動生成
        GameObject missile =
            new GameObject("HomingMissile");

        missile.transform.SetPositionAndRotation(
            launchPoint.position +
            launchPoint.forward * 0.8f,
            launchPoint.rotation
        );

        HomingMissile homing =
            missile.AddComponent<HomingMissile>();

        homing.Initialize(
            currentTarget,
            missileSpeed,
            missileTurnSpeed,
            missileDamage,
            missileLifeTime,
            missileHitRadius,
            missileVisualPrefab,
            trailMaterial
        );

        currentAmmo--;

        cooldownTimer = fireCooldown;

        Debug.Log("ミサイル発射！");
    }

    // =================================
    // 弾薬回復
    // =================================
    void UpdateAmmo()
    {
        cooldownTimer = Mathf.Max(
            0f,
            cooldownTimer - Time.deltaTime
        );

        if (currentAmmo >= maxAmmo)
        {
            reloadTimer = 0f;
            return;
        }

        reloadTimer += Time.deltaTime;

        if (reloadTimer >= Mathf.Max(0.1f, reloadInterval))
        {
            reloadTimer = 0f;

            currentAmmo = Mathf.Min(
                maxAmmo,
                currentAmmo + 1
            );
        }
    }

    // =================================
    // ミサイルHUD
    // =================================
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint)
            return;

        if (GameManager.Instance != null &&
            GameManager.Instance.IsFinished)
            return;

        // ここから追加
        if (PlayerFlightHUD.HasMissileHUD)
        {
            DrawLockMarker();
            return;
        }
        // ここまで追加

        GUIStyle style =
            new GUIStyle(GUI.skin.label);

        style.fontSize = 20;
        style.fontStyle = FontStyle.Bold;
        style.alignment = TextAnchor.MiddleRight;

        style.normal.textColor = Color.white;

        string ammoText =
            $"MISSILE  {currentAmmo} / {maxAmmo}";

        GUI.Label(
            new Rect(
                Screen.width - 260,
                Screen.height - 110,
                240,
                30
            ),
            ammoText,
            style
        );

        string status;

        if (cooldownTimer > 0f)
        {
            style.normal.textColor =
                new Color(1f, 0.6f, 0.1f);

            status = $"COOLDOWN {cooldownTimer:F1}s";
        }
        else if (currentAmmo <= 0)
        {
            status = "RELOADING";
        }
        else if (IsLocked)
        {
            style.normal.textColor = Color.green;
            status = "LOCK ON / RMB";
        }
        else if (currentTarget != null)
        {
            style.normal.textColor = Color.yellow;
            status = "LOCKING...";
        }
        else
        {
            status = "SEARCHING";
        }

        GUI.Label(
            new Rect(
                Screen.width - 260,
                Screen.height - 80,
                240,
                30
            ),
            status,
            style
        );

        if (currentAmmo < maxAmmo)
        {
            style.fontSize = 16;
            style.normal.textColor = Color.white;

            GUI.Label(
                new Rect(
                    Screen.width - 260,
                    Screen.height - 50,
                    240,
                    30
                ),
                $"RELOAD: {Mathf.Max(0f, reloadInterval - reloadTimer):F1}s",
                style
            );
        }

        DrawLockMarker();
    }

    // =================================
    // 狙っている敵のロックオン表示
    // =================================
    void DrawLockMarker()
    {
        if (currentTarget == null ||
            worldCamera == null)
            return;

        Vector3 screen =
            worldCamera.WorldToScreenPoint(
                currentTarget.transform.position
            );

        if (screen.z <= 0f)
            return;

        float x = Mathf.Clamp(
            screen.x,
            65f,
            Screen.width - 65f
        );

        float y = Mathf.Clamp(
            Screen.height - screen.y - 75f,
            10f,
            Screen.height - 45f
        );

        float ratio = Mathf.Clamp01(
            lockTimer / Mathf.Max(0.01f, lockDuration)
        );

        Color color = IsLocked
            ? Color.green
            : Color.yellow;

        GUIStyle style =
            new GUIStyle(GUI.skin.label);

        style.fontSize = 18;
        style.fontStyle = FontStyle.Bold;
        style.alignment = TextAnchor.MiddleCenter;
        style.normal.textColor = color;

        string text = IsLocked
            ? "LOCK ON"
            : $"LOCKING {ratio * 100f:F0}%";

        GUI.Label(
            new Rect(x - 85f, y, 170f, 25f),
            text,
            style
        );

        Color previous = GUI.color;

        GUI.color = new Color(0f, 0f, 0f, 0.8f);

        GUI.DrawTexture(
            new Rect(x - 40f, y + 27f, 80f, 5f),
            Texture2D.whiteTexture
        );

        GUI.color = color;

        GUI.DrawTexture(
            new Rect(
                x - 40f,
                y + 27f,
                80f * ratio,
                5f
            ),
            Texture2D.whiteTexture
        );

        GUI.color = previous;
    }

    // =================================
    // Scene上でロックオン範囲を確認
    // =================================
    void OnDrawGizmosSelected()
    {
        Transform muzzle = GetAimMuzzle();

        if (muzzle == null)
            return;

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            muzzle.position,
            lockRange
        );

        Gizmos.DrawRay(
            muzzle.position,
            muzzle.forward * lockRange
        );
    }
}
