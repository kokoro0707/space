
using UnityEngine;

public class ThirdPersonCombatHUD : MonoBehaviour
{
    [Header("基本参照")]
    public Camera worldCamera;
    public PlayerShooting playerShooting;

    [Header("敵基地")]
    public EnemyBaseHealth enemyBase;
    public Transform baseMarkerPoint;

    [Header("表示設定")]
    public bool showEnemyMarkers = true;
    public bool showBaseMarker = true;
    public bool showEnemyHP = true;

    [Header("照準設定")]
    public float aimDistance = 180f;
    public float edgePadding = 85f;
    public float enemyDisplayDistance = 500f;

    [Header("HUDの色")]
    public Color normalAimColor = Color.cyan;
    public Color enemyColor = new Color(1f, 0.3f, 0.3f);
    public Color baseColor = new Color(1f, 0.65f, 0.15f);

    [Header("予測照準")]
    public LeadAimIndicator leadAimIndicator;

    private ShipHealth[] ships = new ShipHealth[0];

    private Vector3 aimPoint;
    private bool aimingAtEnemy;
    private bool hasAim;

    private float nextSearchTime;
    private GUIStyle labelStyle;

    void Start()
    {
        if (worldCamera == null)
        {
            worldCamera = Camera.main;
        }

        SearchEnemies();
    }

    void LateUpdate()
    {
        if (GameManager.Instance != null &&
            GameManager.Instance.IsFinished)
            return;

        // 0.25秒ごとに敵の一覧を更新
        if (Time.unscaledTime >= nextSearchTime)
        {
            SearchEnemies();

            nextSearchTime = Time.unscaledTime + 0.25f;
        }

        UpdateAim();
    }

    // ==================================
    // 敵を自動取得
    // ==================================
    void SearchEnemies()
    {
#if UNITY_2022_2_OR_NEWER
        ships = FindObjectsByType<ShipHealth>(
            FindObjectsSortMode.None
        );
#else
        ships = FindObjectsOfType<ShipHealth>();
#endif
    }

    // ==================================
    // 銃口の方向から照準位置を計算
    // ==================================
    void UpdateAim()
    {
        hasAim = false;
        aimingAtEnemy = false;

        if (playerShooting == null ||
            playerShooting.muzzle == null)
            return;

        Transform muzzle = playerShooting.muzzle;

        float range = Mathf.Max(1f, aimDistance);

        Vector3 origin = muzzle.position;
        Vector3 direction = muzzle.forward;

        // 何も狙っていない場合の照準位置
        aimPoint = origin + direction * range;

        hasAim = true;

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            direction,
            range,
            ~0,
            QueryTriggerInteraction.Collide
        );

        float nearestDistance = range;

        foreach (RaycastHit hit in hits)
        {
            ShipHealth ship =
                hit.collider.GetComponentInParent<ShipHealth>();

            EnemyBaseHealth targetBase =
                hit.collider.GetComponentInParent<EnemyBaseHealth>();

            bool isEnemy;

            if (ship != null)
            {
                isEnemy =
                    ship.Team == ShipTeam.Enemy &&
                    ship.CurrentHP > 0;
            }
            else
            {
                isEnemy =
                    targetBase != null &&
                    targetBase.CurrentHP > 0;
            }

            if (!isEnemy)
                continue;

            if (hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;

                aimPoint = hit.point;
                aimingAtEnemy = true;
            }
        }
    }

    // ==================================
    // HUD描画
    // ==================================
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint)
            return;

        if (worldCamera == null)
            return;

        if (GameManager.Instance != null &&
            GameManager.Instance.IsFinished)
            return;

        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label);

            labelStyle.alignment = TextAnchor.MiddleCenter;
            labelStyle.fontSize = 16;
            labelStyle.fontStyle = FontStyle.Bold;
        }

        if (showBaseMarker)
        {
            DrawBaseMarker();
        }

        if (showEnemyMarkers)
        {
            DrawEnemyMarkers();
        }

        DrawAim();

        GUI.color = Color.white;
    }

    // ==================================
    // プレイヤーの位置
    // ==================================
    Vector3 GetPlayerPosition()
    {
        if (playerShooting != null)
        {
            return playerShooting.transform.position;
        }

        return worldCamera.transform.position;
    }

    // ==================================
    // 基地マーカー
    // ==================================
    void DrawBaseMarker()
    {
        if (GameManager.Instance == null)
            return;

        foreach (EnemyBaseHealth target in
                 GameManager.Instance.MissionBases)
        {
            if (target == null || target.IsDestroyed)
                continue;

            Vector3 position = target.MarkerPosition;

            float distance = Vector3.Distance(
                GetPlayerPosition(),
                position
            );

            // シールド中は水色
            Color color = target.IsShielded
                ? Color.cyan
                : baseColor;

            DrawTargetMarker(
                position,
                $"{target.baseName} {distance:F0}m",
                color,
                28f,
                -1f
            );
        }
    }

    // ==================================
    // 敵機マーカー
    // ==================================
    void DrawEnemyMarkers()
    {
        foreach (ShipHealth ship in ships)
        {
            if (ship == null)
                continue;

            if (ship.Team != ShipTeam.Enemy ||
                ship.CurrentHP <= 0)
                continue;

            float distance = Vector3.Distance(
                GetPlayerPosition(),
                ship.transform.position
            );

            if (distance > enemyDisplayDistance)
                continue;

            float hpRatio =
                (float)ship.CurrentHP /
                Mathf.Max(1, ship.MaxHP);

            DrawTargetMarker(
                ship.transform.position,
                $"{distance:F0} m",
                enemyColor,
                18f,
                showEnemyHP ? hpRatio : -1f
            );
        }
    }

    // ==================================
    // 画面内・画面外のマーカー
    // ==================================
    void DrawTargetMarker(
        Vector3 worldPosition,
        string label,
        Color color,
        float size,
        float hpRatio)
    {
        Vector3 screen =
            worldCamera.WorldToScreenPoint(
                worldPosition
            );

        Vector2 point = new Vector2(
            screen.x,
            Screen.height - screen.y
        );

        Vector2 center = new Vector2(
            Screen.width * 0.5f,
            Screen.height * 0.5f
        );

        float paddingX = Mathf.Clamp(
            edgePadding, 0f, center.x - 1f
        );

        float paddingY = Mathf.Clamp(
            edgePadding, 0f, center.y - 1f
        );

        bool behind = screen.z <= 0f;

        bool onScreen =
            !behind &&
            point.x >= paddingX &&
            point.x <= Screen.width - paddingX &&
            point.y >= paddingY &&
            point.y <= Screen.height - paddingY;

        // 画面内
        if (onScreen)
        {
            DrawCorners(point, size, color);

            DrawLabel(
                point + Vector2.down * (size + 15f),
                label,
                color
            );

            if (hpRatio >= 0f)
            {
                DrawHPBar(
                    point + Vector2.up * (size + 8f),
                    hpRatio,
                    color
                );
            }

            return;
        }

        // 画面外
        Vector2 direction = point - center;

        // 後方にある場合
        if (behind)
        {
            Vector3 local =
                worldCamera.transform.InverseTransformPoint(
                    worldPosition
                );

            direction = new Vector2(
                local.x,
                -local.y
            );
        }

        if (direction.sqrMagnitude < 0.001f)
        {
            direction = Vector2.down;
        }

        direction.Normalize();

        float limitX = center.x - paddingX;
        float limitY = center.y - paddingY;

        float scaleX = limitX /
            Mathf.Max(0.0001f, Mathf.Abs(direction.x));

        float scaleY = limitY /
            Mathf.Max(0.0001f, Mathf.Abs(direction.y));

        Vector2 edgePoint =
            center + direction *
            Mathf.Min(scaleX, scaleY);

        DrawArrow(edgePoint, direction, color);

        DrawLabel(
            edgePoint + Vector2.down * 25f,
            behind ? label + " REAR" : label,
            color
        );
    }

    // ==================================
    // 照準
    // ==================================
    void DrawAim()
    {
        if (!hasAim)
            return;

        Vector3 displayAimPoint = aimPoint;

        if (leadAimIndicator != null &&
            leadAimIndicator.HasLead &&
            playerShooting != null &&
            playerShooting.muzzle != null)
        {
            Transform muzzle = playerShooting.muzzle;

            displayAimPoint =
                muzzle.position +
                muzzle.forward *
                leadAimIndicator.InterceptDistance;
        }

        Vector3 screen =
            worldCamera.WorldToScreenPoint(displayAimPoint);

        if (screen.z <= 0f)
            return;

        Vector2 p = new Vector2(
            screen.x,
            Screen.height - screen.y
        );

        if (p.x < 0 || p.x > Screen.width ||
            p.y < 0 || p.y > Screen.height)
            return;

        Color color =
            aimingAtEnemy ? enemyColor : normalAimColor;

        // 十字照準
        DrawLine(
            p + Vector2.left * 21f,
            p + Vector2.left * 8f,
            color, 2f
        );

        DrawLine(
            p + Vector2.right * 8f,
            p + Vector2.right * 21f,
            color, 2f
        );

        DrawLine(
            p + Vector2.up * 21f,
            p + Vector2.up * 8f,
            color, 2f
        );

        DrawLine(
            p + Vector2.down * 8f,
            p + Vector2.down * 21f,
            color, 2f
        );

        DrawRect(
            new Rect(p.x - 2f, p.y - 2f, 4f, 4f),
            color
        );
    }

    // ==================================
    // 四隅のターゲット枠
    // ==================================
    void DrawCorners(
        Vector2 center,
        float size,
        Color color)
    {
        float length = size * 0.5f;
        float thickness = 2f;

        for (int x = -1; x <= 1; x += 2)
        {
            for (int y = -1; y <= 1; y += 2)
            {
                Vector2 corner =
                    center + new Vector2(x, y) * size;

                DrawLine(
                    corner,
                    corner + new Vector2(-x * length, 0f),
                    color,
                    thickness
                );

                DrawLine(
                    corner,
                    corner + new Vector2(0f, -y * length),
                    color,
                    thickness
                );
            }
        }
    }

    // ==================================
    // 画面外の矢印
    // ==================================
    void DrawArrow(
        Vector2 position,
        Vector2 direction,
        Color color)
    {
        Vector2 side = new Vector2(
            -direction.y,
            direction.x
        );

        Vector2 tip =
            position + direction * 14f;

        Vector2 back =
            position - direction * 3f;

        DrawLine(
            position - direction * 13f,
            tip,
            color,
            3f
        );

        DrawLine(
            tip,
            back + side * 9f,
            color,
            3f
        );

        DrawLine(
            tip,
            back - side * 9f,
            color,
            3f
        );
    }

    // ==================================
    // HPバー
    // ==================================
    void DrawHPBar(
        Vector2 position,
        float ratio,
        Color color)
    {
        float width = 36f;
        float height = 4f;

        Rect rect = new Rect(
            position.x - width * 0.5f,
            position.y,
            width,
            height
        );

        DrawRect(
            rect,
            new Color(0f, 0f, 0f, 0.75f)
        );

        rect.width *= Mathf.Clamp01(ratio);

        DrawRect(rect, color);
    }

    // ==================================
    // 共通描画
    // ==================================
    void DrawLabel(
        Vector2 position,
        string text,
        Color color)
    {
        GUI.color = Color.white;

        labelStyle.normal.textColor = color;

        GUI.Label(
            new Rect(
                position.x - 80f,
                position.y - 12f,
                160f,
                24f
            ),
            text,
            labelStyle
        );
    }

    void DrawRect(Rect rect, Color color)
    {
        Color previousColor = GUI.color;

        GUI.color = color;

        GUI.DrawTexture(
            rect,
            Texture2D.whiteTexture
        );

        GUI.color = previousColor;
    }

    void DrawLine(
        Vector2 start,
        Vector2 end,
        Color color,
        float thickness)
    {
        Vector2 delta = end - start;

        float angle = Mathf.Atan2(
            delta.y,
            delta.x
        ) * Mathf.Rad2Deg;

        Matrix4x4 previousMatrix = GUI.matrix;

        GUIUtility.RotateAroundPivot(
            angle,
            start
        );

        DrawRect(
            new Rect(
                start.x,
                start.y - thickness * 0.5f,
                delta.magnitude,
                thickness
            ),
            color
        );

        GUI.matrix = previousMatrix;
    }
}
