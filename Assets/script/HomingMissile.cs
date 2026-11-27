
using UnityEngine;

public class HomingMissile : MonoBehaviour
{
    private ShipHealth target;

    private float speed;
    private float turnSpeed;
    private float hitRadius;
    private float lifeTimer;

    private int damage;

    private Vector3 lastTargetPosition;
    private Vector3 targetVelocity;

    private bool initialized;

    private static Material defaultTrailMaterial;

    public void Initialize(
        ShipHealth enemy,
        float missileSpeed,
        float missileTurnSpeed,
        int missileDamage,
        float lifeTime,
        float radius,
        GameObject visualPrefab,
        Material trailMaterial)
    {
        target = enemy;

        speed = missileSpeed;
        turnSpeed = missileTurnSpeed;
        damage = missileDamage;
        lifeTimer = lifeTime;
        hitRadius = radius;

        lastTargetPosition = enemy.transform.position;

        CreateVisual(visualPrefab, trailMaterial);

        initialized = true;
    }

    void LateUpdate()
    {
        if (!initialized || Time.deltaTime <= 0f)
            return;

        if (GameManager.Instance != null &&
            GameManager.Instance.IsFinished)
            return;

        lifeTimer -= Time.deltaTime;

        // 寿命切れ・追尾対象の消失
        if (lifeTimer <= 0f ||
            target == null ||
            target.CurrentHP <= 0)
        {
            Destroy(gameObject);
            return;
        }

        UpdateGuidance();

        float moveDistance = speed * Time.deltaTime;

        // 移動した敵機のCollider座標を同期
        Physics.SyncTransforms();

        if (CheckHit(moveDistance))
            return;

        transform.position +=
            transform.forward * moveDistance;
    }

    // =================================
    // 敵の移動先を予測して追尾
    // =================================
    void UpdateGuidance()
    {
        Vector3 targetPosition =
            target.transform.position;

        Vector3 velocity =
            (targetPosition - lastTargetPosition) /
            Time.deltaTime;

        targetVelocity = Vector3.Lerp(
            targetVelocity,
            Vector3.ClampMagnitude(velocity, 100f),
            1f - Mathf.Exp(-10f * Time.deltaTime)
        );

        lastTargetPosition = targetPosition;

        float distance = Vector3.Distance(
            transform.position,
            targetPosition
        );

        float predictionTime = Mathf.Min(
            distance / Mathf.Max(1f, speed),
            0.5f
        );

        Vector3 predictedPosition =
            targetPosition +
            targetVelocity * predictionTime;

        Vector3 direction =
            predictedPosition - transform.position;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Vector3 up = transform.up;

        if (Mathf.Abs(Vector3.Dot(
            direction.normalized, up)) > 0.98f)
        {
            up = transform.right;
        }

        Quaternion targetRotation =
            Quaternion.LookRotation(direction, up);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            turnSpeed * Time.deltaTime
        );
    }

    // =================================
    // 命中判定
    // =================================
    bool CheckHit(float moveDistance)
    {
        RaycastHit[] hits = Physics.SphereCastAll(
            transform.position,
            Mathf.Max(0.01f, hitRadius),
            transform.forward,
            moveDistance,
            ~0,
            QueryTriggerInteraction.Collide
        );

        ShipHealth hitShip = null;

        float nearest = float.PositiveInfinity;
        Vector3 hitPoint = transform.position;

        foreach (RaycastHit hit in hits)
        {
            ShipHealth ship =
                hit.collider.GetComponentInParent<ShipHealth>();

            if (ship == null ||
                ship.Team != ShipTeam.Enemy ||
                ship.CurrentHP <= 0)
                continue;

            if (hit.distance < nearest)
            {
                nearest = hit.distance;

                hitShip = ship;

                hitPoint = hit.distance <= 0f
                    ? transform.position
                    : hit.point;
            }
        }

        if (hitShip == null)
            return false;

        // シールドに命中
        if (hitShip.CurrentShield > 0)
        {
            SpaceBattleVFX.PlayImpact(
                hitPoint,
                true
            );
        }
        else
        {
            // 小規模な着弾爆発
            SpaceBattleVFX.PlayExplosion(
                hitPoint,
                0.45f
            );
        }

        hitShip.TakeDamage(damage);

        Destroy(gameObject);

        return true;
    }

    // =================================
    // ミサイルの見た目
    // =================================
    void CreateVisual(
        GameObject visualPrefab,
        Material trailMaterial)
    {
        GameObject model;

        if (visualPrefab != null)
        {
            model = Instantiate(
                visualPrefab,
                transform,
                false
            );

            model.transform.localPosition = Vector3.zero;
        }
        else
        {
            // モデル素材がない場合は自動生成
            model = GameObject.CreatePrimitive(
                PrimitiveType.Capsule
            );

            model.name = "MissileModel";

            model.transform.SetParent(
                transform,
                false
            );

            model.transform.localRotation =
                Quaternion.Euler(90f, 0f, 0f);

            model.transform.localScale =
                new Vector3(0.35f, 0.85f, 0.35f);
        }

        // ミサイルの判定はSphereCastで行う
        foreach (Collider col in
                 model.GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        CreateTrail(trailMaterial);
    }

    // =================================
    // 噴射の軌跡
    // =================================
    void CreateTrail(Material material)
    {
        if (material == null)
        {
            if (defaultTrailMaterial == null)
            {
                Shader shader =
                    Shader.Find("Sprites/Default");

                if (shader != null && shader.isSupported)
                {
                    defaultTrailMaterial =
                        new Material(shader);
                }
            }

            material = defaultTrailMaterial;
        }

        if (material == null)
            return;

        TrailRenderer trail =
            gameObject.AddComponent<TrailRenderer>();

        trail.sharedMaterial = material;

        trail.time = 0.35f;
        trail.startWidth = 0.22f;
        trail.endWidth = 0f;
        trail.minVertexDistance = 0.15f;

        trail.startColor =
            new Color(1f, 0.85f, 0.3f, 1f);

        trail.endColor =
            new Color(1f, 0.2f, 0f, 0f);
    }
}
