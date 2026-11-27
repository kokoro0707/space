
using System.Collections.Generic;
using UnityEngine;

public class LeadAimIndicator : MonoBehaviour
{
    [Header("äÓñ{éQè∆")]
    public Camera worldCamera;
    public PlayerShooting playerShooting;

    [Header("ó\ë™è∆èÄê›íË")]
    public float maxTargetDistance = 180f;
    public float targetAngle = 35f;
    public float maxPredictionTime = 2f;

    [Header("ë¨ìxêÑíË")]
    public float velocitySmooth = 12f;
    public float maxTrackedSpeed = 120f;

    [Header("É}Å[ÉJÅ[")]
    public float markerSize = 11f;

    public Color markerColor =
        new Color(0.3f, 1f, 0.6f);

    public bool HasLead { get; private set; }
    public float InterceptDistance { get; private set; }

    public Vector3 LeadPoint => leadPoint; // í«â¡

    private Vector3 leadPoint;
    private ShipHealth currentTarget;

    private Bullet bulletSettings;
    private float searchTimer;

    // ìGÇ≤Ç∆ÇÃë¨ìxèÓïÒ
    private class EnemyMotion
    {
        public ShipHealth ship;
        public Vector3 lastPosition;
        public Vector3 velocity;
        public bool hasVelocity;
    }

    private readonly List<EnemyMotion> enemies =
        new List<EnemyMotion>();

    void Start()
    {
        if (worldCamera == null)
        {
            worldCamera = Camera.main;
        }

        if (playerShooting != null &&
            playerShooting.bulletPrefab != null)
        {
            bulletSettings =
                playerShooting.bulletPrefab
                .GetComponent<Bullet>();
        }
    }

    void LateUpdate()
    {
        HasLead = false;

        if (Time.deltaTime <= 0f)
            return;

        if (GameManager.Instance != null &&
            GameManager.Instance.IsFinished)
            return;

        if (worldCamera == null ||
            playerShooting == null ||
            playerShooting.muzzle == null ||
            bulletSettings == null)
            return;

        UpdateEnemyList();
        UpdateEnemyVelocities();
        FindLeadTarget();
    }

    // ==================================
    // ìGÇÃàÍóóÇä«óù
    // ==================================
    void UpdateEnemyList()
    {
        searchTimer -= Time.deltaTime;

        if (searchTimer > 0f)
            return;

        searchTimer = 0.25f;

        enemies.RemoveAll(e =>
            e.ship == null ||
            e.ship.CurrentHP <= 0 ||
            !e.ship.isActiveAndEnabled
        );

#if UNITY_2022_2_OR_NEWER
        ShipHealth[] ships =
            FindObjectsByType<ShipHealth>(
                FindObjectsSortMode.None
            );
#else
        ShipHealth[] ships =
            FindObjectsOfType<ShipHealth>();
#endif

        foreach (ShipHealth ship in ships)
        {
            if (ship.Team != ShipTeam.Enemy ||
                ship.CurrentHP <= 0 ||
                !ship.isActiveAndEnabled)
                continue;

            bool exists = enemies.Exists(
                e => e.ship == ship
            );

            if (exists)
                continue;

            EnemyMotion motion = new EnemyMotion();

            motion.ship = ship;
            motion.lastPosition =
                ship.transform.position;

            enemies.Add(motion);
        }
    }

    // ==================================
    // ìGÇÃà⁄ìÆë¨ìxÇêÑíË
    // ==================================
    void UpdateEnemyVelocities()
    {
        foreach (EnemyMotion enemy in enemies)
        {
            if (enemy.ship == null)
                continue;

            Vector3 position =
                enemy.ship.transform.position;

            Vector3 rawVelocity =
                (position - enemy.lastPosition) /
                Time.deltaTime;

            rawVelocity = Vector3.ClampMagnitude(
                rawVelocity,
                maxTrackedSpeed
            );

            if (!enemy.hasVelocity)
            {
                enemy.velocity = rawVelocity;
                enemy.hasVelocity = true;
            }
            else
            {
                float blend =
                    1f - Mathf.Exp(
                        -velocitySmooth * Time.deltaTime
                    );

                enemy.velocity = Vector3.Lerp(
                    enemy.velocity,
                    rawVelocity,
                    blend
                );
            }

            enemy.lastPosition = position;
        }
    }

    // ==================================
    // è∆èÄÇ…ãﬂÇ¢ìGÇëIÇ‘
    // ==================================
    void FindLeadTarget()
    {
        Transform muzzle = playerShooting.muzzle;

        float bulletSpeed = bulletSettings.speed;

        float predictionLimit = Mathf.Min(
            bulletSettings.lifeTime,
            maxPredictionTime
        );

        float bestScore = float.PositiveInfinity;

        ShipHealth bestTarget = null;

        foreach (EnemyMotion enemy in enemies)
        {
            if (enemy.ship == null ||
                enemy.ship.CurrentHP <= 0 ||
                !enemy.ship.isActiveAndEnabled)
                continue;

            Vector3 targetPosition =
                enemy.ship.transform.position;

            Vector3 toTarget =
                targetPosition - muzzle.position;

            if (toTarget.magnitude > maxTargetDistance)
                continue;

            // ìGÇ™âÊñ ì‡Ç…Ç¢ÇÈÇ©
            if (!IsOnScreen(targetPosition))
                continue;

            // íeÇ™ìGÇ…ìûíBÇ∑ÇÈéûä‘ÇåvéZ
            if (!TryCalculateIntercept(
                    toTarget,
                    enemy.velocity,
                    bulletSpeed,
                    out float interceptTime))
                continue;

            if (interceptTime > predictionLimit)
                continue;

            Vector3 predictedPosition =
                targetPosition +
                enemy.velocity * interceptTime;

            Ray aimRay = playerShooting.GetCameraAimRay();

            Vector3 aimDirection =
                predictedPosition - aimRay.origin;

            float angle = Vector3.Angle(
                aimRay.direction,
                aimDirection
            );

            if (angle > targetAngle)
                continue;

            if (!IsOnScreen(predictedPosition))
                continue;

            float score =
                angle + toTarget.magnitude * 0.01f;

            // ëŒè€ÇÃïpî…Ç»êÿÇËë÷ÇÌÇËÇó}Ç¶ÇÈ
            if (enemy.ship == currentTarget)
            {
                score -= 3f;
            }

            if (score >= bestScore)
                continue;

            bestScore = score;
            bestTarget = enemy.ship;

            leadPoint = predictedPosition;

            InterceptDistance =
                bulletSpeed * interceptTime;

            HasLead = true;
        }

        currentTarget = bestTarget;
    }

    // ==================================
    // íeÇ∆ìGÇ™åç∑Ç∑ÇÈéûä‘ÇãÅÇﬂÇÈ
    // ==================================
    bool TryCalculateIntercept(
        Vector3 relativePosition,
        Vector3 targetVelocity,
        float bulletSpeed,
        out float time)
    {
        time = 0f;

        if (bulletSpeed <= 0f)
            return false;

        float a =
            Vector3.Dot(targetVelocity, targetVelocity) -
            bulletSpeed * bulletSpeed;

        float b =
            2f * Vector3.Dot(
                relativePosition,
                targetVelocity
            );

        float c = relativePosition.sqrMagnitude;

        if (c < 0.0001f)
            return false;

        // àÍéüï˚íˆéÆÇ…Ç»ÇÈèÍçá
        if (Mathf.Abs(a) < 0.001f)
        {
            if (Mathf.Abs(b) < 0.001f)
                return false;

            time = -c / b;

            return time > 0f;
        }

        float discriminant =
            b * b - 4f * a * c;

        // íeÇ™í«Ç¢Ç¬ÇØÇ»Ç¢èÍçá
        if (discriminant < 0f)
            return false;

        float root = Mathf.Sqrt(discriminant);

        float t1 = (-b - root) / (2f * a);
        float t2 = (-b + root) / (2f * a);

        // ê≥ÇÃâÇÃÇ§Çøç≈Ç‡íZÇ¢éûä‘ÇçÃóp
        if (t1 > 0f && t2 > 0f)
        {
            time = Mathf.Min(t1, t2);
        }
        else if (t1 > 0f)
        {
            time = t1;
        }
        else if (t2 > 0f)
        {
            time = t2;
        }

        return time > 0f;
    }

    bool IsOnScreen(Vector3 position)
    {
        Vector3 viewport =
            worldCamera.WorldToViewportPoint(position);

        return viewport.z > 0f &&
               viewport.x >= 0f &&
               viewport.x <= 1f &&
               viewport.y >= 0f &&
               viewport.y <= 1f;
    }

    // ==================================
    // ó\ë™è∆èÄÇï\é¶
    // ==================================
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint)
            return;

        if (!HasLead ||
            worldCamera == null ||
            currentTarget == null)
            return;

        if (GameManager.Instance != null &&
            GameManager.Instance.IsFinished)
            return;

        Vector3 screen =
            worldCamera.WorldToScreenPoint(leadPoint);

        if (screen.z <= 0f)
            return;

        Vector2 p = new Vector2(
            screen.x,
            Screen.height - screen.y
        );

        float size = markerSize;

        // Ç–Çµå`ÇÃó\ë™É}Å[ÉJÅ[
        Vector2 top = p + Vector2.up * size;
        Vector2 bottom = p + Vector2.down * size;
        Vector2 left = p + Vector2.left * size;
        Vector2 right = p + Vector2.right * size;

        DrawLine(top, right);
        DrawLine(right, bottom);
        DrawLine(bottom, left);
        DrawLine(left, top);

        Color previousColor = GUI.color;

        GUI.color = markerColor;

        GUI.DrawTexture(
            new Rect(p.x - 2f, p.y - 2f, 4f, 4f),
            Texture2D.whiteTexture
        );

        GUI.color = previousColor;

        GUIStyle style =
            new GUIStyle(GUI.skin.label);

        style.fontSize = 14;
        style.alignment = TextAnchor.MiddleCenter;
        style.normal.textColor = markerColor;

        GUI.Label(
            new Rect(
                p.x - 60f,
                p.y - 36f,
                120f,
                22f
            ),
            "LEAD",
            style
        );
    }

    void DrawLine(Vector2 start, Vector2 end)
    {
        Vector2 delta = end - start;

        Matrix4x4 previousMatrix = GUI.matrix;
        Color previousColor = GUI.color;

        float angle =
            Mathf.Atan2(delta.y, delta.x) *
            Mathf.Rad2Deg;

        GUIUtility.RotateAroundPivot(
            angle,
            start
        );

        GUI.color = markerColor;

        GUI.DrawTexture(
            new Rect(
                start.x,
                start.y - 1f,
                delta.magnitude,
                2f
            ),
            Texture2D.whiteTexture
        );

        GUI.matrix = previousMatrix;
        GUI.color = previousColor;
    }
}
