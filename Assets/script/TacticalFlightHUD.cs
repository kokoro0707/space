using UnityEngine;

public class TacticalFlightHUD : MonoBehaviour
{
    [Header("基本参照")]
    public PlayerController playerController;

    [Header("レーダー設定")]
    public float radarRange = 600f;
    public float warningDistance = 60f;

    [Header("HUD位置")]
    public float rightMargin = 24f;
    public float bottomMargin = 24f;

    [Header("HUDカラー")]
    public Color mainColor = new Color(0.4f, 0.9f, 1f);
    public Color enemyColor = new Color(1f, 0.25f, 0.3f);
    public Color baseColor = new Color(1f, 0.65f, 0.2f);

    private ShipHealth[] ships = new ShipHealth[0];

    private Vector3 previousPosition;
    private float displaySpeed;
    private float searchTimer;
    private bool boosting;

    private GUIStyle labelStyle;

    void Start()
    {
        if (playerController == null)
            playerController = GetComponent<PlayerController>();

        if (playerController != null)
        {
            previousPosition =
                playerController.transform.position;
        }

        SearchEnemies();
    }

    void LateUpdate()
    {
        if (playerController == null ||
            Time.deltaTime <= 0f)
            return;

        // 実際の移動速度を取得
        Vector3 position =
            playerController.transform.position;

        float speed =
            Vector3.Distance(position, previousPosition)
            / Time.deltaTime;

        previousPosition = position;

        displaySpeed = Mathf.Lerp(
            displaySpeed,
            speed,
            1f - Mathf.Exp(-10f * Time.deltaTime)
        );

        boosting =
            Input.GetKey(KeyCode.LeftShift) &&
            speed > 1f;

        // 敵の一覧を定期的に更新
        searchTimer -= Time.deltaTime;

        if (searchTimer <= 0f)
        {
            SearchEnemies();
            searchTimer = 0.25f;
        }
    }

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

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint)
            return;

        if (playerController == null)
            return;

        if (GameManager.Instance != null &&
            GameManager.Instance.IsFinished)
            return;

        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.fontStyle = FontStyle.Bold;
        }

        // 解像度に合わせてHUDサイズを調整
        float scale = Screen.height / 1080f;

        Matrix4x4 previousMatrix = GUI.matrix;

        GUI.matrix = previousMatrix *
            Matrix4x4.Scale(
                new Vector3(scale, scale, 1f)
            );

        float width = 260f;
        float height = 342f;

        float x =
            Screen.width / scale - width - rightMargin;

        float y =
            Screen.height / scale - height - bottomMargin;

        // 背景
        DrawRect(
            new Rect(x, y, width, height),
            new Color(0.015f, 0.05f, 0.08f, 0.85f)
        );

        // 上部の装飾線
        DrawRect(
            new Rect(x, y, width, 2f),
            mainColor
        );

        DrawLabel(
            new Rect(x + 12f, y + 7f, width - 24f, 24f),
            "TACTICAL RADAR",
            mainColor,
            16
        );

        DrawRadar(
            new Vector2(x + width / 2f, y + 120f),
            84f
        );

        DrawLabel(
            new Rect(x, y + 206f, width, 22f),
            $"RANGE {radarRange:F0} m",
            mainColor,
            12,
            TextAnchor.MiddleCenter
        );

        DrawRect(
            new Rect(x + 12f, y + 246f, width - 24f, 1f),
            mainColor * 0.5f
        );

        DrawSpeedMeter(x, y + 252f, width);

        GUI.matrix = previousMatrix;
    }

    // ==================================
    // レーダー
    // ==================================
    void DrawRadar(Vector2 center, float radius)
    {
        Color gridColor =
            new Color(0.25f, 0.65f, 0.8f, 0.35f);

        DrawCircle(center, radius, gridColor);
        DrawCircle(center, radius * 0.65f, gridColor);
        DrawCircle(center, radius * 0.3f, gridColor);

        DrawLine(
            center + Vector2.left * radius,
            center + Vector2.right * radius,
            gridColor, 1f
        );

        DrawLine(
            center + Vector2.up * radius,
            center + Vector2.down * radius,
            gridColor, 1f
        );

        // 自機の三角形
        Vector2 top = center + Vector2.up * 8f;
        Vector2 left = center + new Vector2(-5f, 6f);
        Vector2 right = center + new Vector2(5f, 6f);

        DrawLine(top, left, mainColor, 2f);
        DrawLine(left, right, mainColor, 2f);
        DrawLine(right, top, mainColor, 2f);

        Transform player = playerController.transform;

        float nearestEnemy = float.PositiveInfinity;

        // 敵機
        foreach (ShipHealth ship in ships)
        {
            if (ship == null ||
                ship.Team != ShipTeam.Enemy ||
                ship.CurrentHP <= 0)
                continue;

            float distance = Vector3.Distance(
                player.position,
                ship.transform.position
            );

            nearestEnemy = Mathf.Min(
                nearestEnemy,
                distance
            );

            if (distance > radarRange)
                continue;

            DrawRadarContact(
                ship.transform.position,
                center,
                radius,
                enemyColor,
                false
            );
        }

        // 攻略対象の拠点
        if (GameManager.Instance != null)
        {
            foreach (EnemyBaseHealth target in
                     GameManager.Instance.MissionBases)
            {
                if (target == null || target.IsDestroyed)
                    continue;

                Color color = target.IsShielded
                    ? Color.cyan
                    : baseColor;

                DrawRadarContact(
                    target.MarkerPosition,
                    center,
                    radius,
                    color,
                    true
                );
            }
        }

        // 敵接近警告
        if (nearestEnemy <= warningDistance)
        {
            float blink =
                Mathf.Sin(Time.unscaledTime * 10f);

            if (blink > 0f)
            {
                DrawLabel(
                    new Rect(
                        center.x - 100f,
                        center.y + radius + 24f,
                        200f,
                        24f
                    ),
                    "!! ENEMY NEARBY !!",
                    enemyColor,
                    14,
                    TextAnchor.MiddleCenter
                );
            }
        }
    }

    void DrawRadarContact(
        Vector3 worldPosition,
        Vector2 center,
        float radius,
        Color color,
        bool isBase)
    {
        Transform player = playerController.transform;

        Vector3 local = player.InverseTransformDirection(
            worldPosition - player.position
        );

        Vector2 direction = new Vector2(
            local.x,
            -local.z
        );

        Vector2 offset =
            direction / Mathf.Max(1f, radarRange)
            * radius;

        offset = Vector2.ClampMagnitude(
            offset,
            radius - 6f
        );

        Vector2 point = center + offset;

        if (isBase)
        {
            // 拠点はひし形
            Vector2 top = point + Vector2.up * 5f;
            Vector2 bottom = point + Vector2.down * 5f;
            Vector2 left = point + Vector2.left * 5f;
            Vector2 right = point + Vector2.right * 5f;

            DrawLine(top, right, color, 2f);
            DrawLine(right, bottom, color, 2f);
            DrawLine(bottom, left, color, 2f);
            DrawLine(left, top, color, 2f);
        }
        else
        {
            // 敵機は赤い四角
            DrawRect(
                new Rect(
                    point.x - 3f,
                    point.y - 3f,
                    6f,
                    6f
                ),
                color
            );
        }

        // 上下方向の表示
        if (Mathf.Abs(local.y) > 25f)
        {
            DrawLabel(
                new Rect(
                    point.x + 5f,
                    point.y - 9f,
                    24f,
                    18f
                ),
                local.y > 0f ? "+" : "-",
                color,
                11
            );
        }
    }

    // ==================================
    // 速度計
    // ==================================
    void DrawSpeedMeter(float x, float y, float width)
    {
        Color speedColor = boosting
            ? baseColor
            : mainColor;

        DrawLabel(
            new Rect(x + 12f, y, 150f, 18f),
            "VELOCITY",
            mainColor,
            12
        );

        DrawLabel(
            new Rect(x + 12f, y + 15f, 170f, 40f),
            $"{displaySpeed:F0} m/s",
            speedColor,
            28
        );

        DrawLabel(
            new Rect(x + 165f, y + 19f, 83f, 24f),
            boosting ? "BOOST" : "CRUISE",
            speedColor,
            13,
            TextAnchor.MiddleRight
        );

        float ratio = Mathf.Clamp01(
            displaySpeed /
            Mathf.Max(1f, playerController.boostSpeed)
        );

        int segments = 16;
        float barWidth = width - 24f;
        float segmentWidth = barWidth / segments;

        for (int i = 0; i < segments; i++)
        {
            bool active =
                (float)i / segments < ratio;

            DrawRect(
                new Rect(
                    x + 12f + i * segmentWidth,
                    y + 62f,
                    segmentWidth - 3f,
                    8f
                ),
                active
                    ? speedColor
                    : new Color(0.1f, 0.2f, 0.25f)
            );
        }
    }

    // ==================================
    // 共通描画
    // ==================================
    void DrawLabel(
        Rect rect,
        string content,
        Color color,
        int size,
        TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        labelStyle.fontSize = size;
        labelStyle.alignment = alignment;
        labelStyle.normal.textColor = color;

        GUI.Label(rect, content, labelStyle);
    }

    void DrawRect(Rect rect, Color color)
    {
        Color previousColor = GUI.color;

        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);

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
            delta.y, delta.x
        ) * Mathf.Rad2Deg;

        Matrix4x4 previousMatrix = GUI.matrix;

        GUIUtility.RotateAroundPivot(angle, start);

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

    void DrawCircle(
        Vector2 center,
        float radius,
        Color color)
    {
        int segments = 48;

        Vector2 previous =
            center + Vector2.right * radius;

        for (int i = 1; i <= segments; i++)
        {
            float angle =
                i * Mathf.PI * 2f / segments;

            Vector2 next = center + new Vector2(
                Mathf.Cos(angle),
                Mathf.Sin(angle)
            ) * radius;

            DrawLine(previous, next, color, 1f);

            previous = next;
        }
    }
}