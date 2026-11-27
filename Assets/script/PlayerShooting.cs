using UnityEngine;

public class PlayerShooting : MonoBehaviour
{
    [Header("発射設定")]
    public GameObject bulletPrefab;
    public Transform muzzle;

    [Header("照準設定")]
    public Camera worldCamera;
    public float aimDistance = 180f;
    public LeadAimIndicator leadAimIndicator;

    [Header("武器性能")]
    public float fireInterval = 0.15f;
    public int bulletDamage = 25;

    private float fireTimer;

    void Start()
    {
        fireTimer = fireInterval;

        if (worldCamera == null)
            worldCamera = Camera.main;
    }

    void Update()
    {
        fireTimer += Time.deltaTime;

        if (Input.GetKey(KeyCode.Space) &&
            fireTimer >= fireInterval)
        {
            fireTimer = 0f;
            Shoot();
        }
    }

    // カメラ中央の照準方向
    public Ray GetCameraAimRay()
    {
        if (worldCamera != null)
        {
            return worldCamera.ViewportPointToRay(
                new Vector3(0.5f, 0.5f, 0f)
            );
        }

        if (muzzle != null)
        {
            return new Ray(
                muzzle.position,
                muzzle.forward
            );
        }

        return new Ray(
            transform.position,
            transform.forward
        );
    }

    // 照準の目標地点を取得
    public bool TryGetAimPoint(
        out Vector3 aimPoint,
        out bool aimingAtEnemy)
    {
        aimPoint = Vector3.zero;
        aimingAtEnemy = false;

        if (muzzle == null)
            return false;

        Ray ray = GetCameraAimRay();

        float muzzleDepth = Vector3.Dot(
            muzzle.position - ray.origin,
            ray.direction
        );

        float minDistance =
            Mathf.Max(1f, muzzleDepth + 0.5f);

        float range = Mathf.Max(
            minDistance + 1f,
            muzzleDepth + aimDistance
        );

        aimPoint = ray.GetPoint(range);

        // 予測照準の距離に合わせる
        if (leadAimIndicator != null &&
            leadAimIndicator.HasLead)
        {
            float leadDepth = Vector3.Dot(
                leadAimIndicator.LeadPoint - ray.origin,
                ray.direction
            );

            if (leadDepth > minDistance)
            {
                aimPoint = ray.GetPoint(leadDepth);
            }
        }

        // 敵や基地を直接狙っている場合
        RaycastHit[] hits = Physics.RaycastAll(
            ray.origin,
            ray.direction,
            range,
            ~0,
            QueryTriggerInteraction.Collide
        );

        float nearestDistance = float.PositiveInfinity;

        foreach (RaycastHit hit in hits)
        {
            if (hit.distance < minDistance)
                continue;

            ShipHealth ship =
                hit.collider.GetComponentInParent<
                    ShipHealth>();

            EnemyBaseHealth targetBase =
                hit.collider.GetComponentInParent<
                    EnemyBaseHealth>();

            bool isEnemy = ship != null
                ? ship.Team == ShipTeam.Enemy &&
                  ship.CurrentHP > 0
                : targetBase != null &&
                  targetBase.CurrentHP > 0;

            if (!isEnemy)
                continue;

            if (hit.distance >= nearestDistance)
                continue;

            nearestDistance = hit.distance;
            aimPoint = hit.point;
            aimingAtEnemy = true;
        }

        return true;
    }

    void Shoot()
    {
        if (bulletPrefab == null || muzzle == null)
            return;

        if (!TryGetAimPoint(out Vector3 aimPoint, out _))
            return;

        Vector3 direction =
            aimPoint - muzzle.position;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion bulletRotation =
            Quaternion.LookRotation(
                direction.normalized,
                muzzle.up
            );

        GameObject bulletObject = Instantiate(
            bulletPrefab,
            muzzle.position,
            bulletRotation
        );

        Bullet bullet =
            bulletObject.GetComponent<Bullet>();

        if (bullet != null)
        {
            bullet.Initialize(
                ShipTeam.Player,
                bulletDamage
            );
        }
    }
}