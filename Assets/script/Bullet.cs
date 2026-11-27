
using UnityEngine;

public class Bullet : MonoBehaviour
{
    [Header("弾の性能")]
    public float speed = 40f;
    public float lifeTime = 5f;

    [Header("当たり判定")]
    public float hitRadius = 0.2f;

    [Header("デバッグ")]
    public bool debugHits = true;

    private int damage = 25;
    private ShipTeam ownerTeam;

    private bool initialized;
    private bool hasHit;

    // ==================================
    // 発射時の初期化
    // ==================================
    public void Initialize(
        ShipTeam team,
        int bulletDamage)
    {
        ownerTeam = team;
        damage = Mathf.Max(1, bulletDamage);
        initialized = true;

        if (debugHits)
        {
            Debug.Log(
                $"弾を発射: {ownerTeam} / Damage:{damage}"
            );
        }
    }

    void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        if (hasHit) return;

        Vector3 movement =
            transform.forward * speed * Time.deltaTime;

        // 弾の移動経路を調べる
        if (initialized && movement.sqrMagnitude > 0f)
        {
            RaycastHit[] hits = Physics.SphereCastAll(
                transform.position,
                Mathf.Max(0.01f, hitRadius),
                movement.normalized,
                movement.magnitude,
                ~0,
                QueryTriggerInteraction.Collide
            );

            System.Array.Sort(
                hits,
                (a, b) => a.distance.CompareTo(b.distance)
            );

            foreach (RaycastHit hit in hits)
            {
                if (TryHit(hit.collider, hit.point))
                    return;
            }
        }

        transform.position += movement;

        // 弾が既にCollider内部にいる場合も確認
        if (initialized)
        {
            Collider[] overlaps = Physics.OverlapSphere(
                transform.position,
                Mathf.Max(0.01f, hitRadius),
                ~0,
                QueryTriggerInteraction.Collide
            );

            foreach (Collider col in overlaps)
            {
                Vector3 hitPoint =
                    col.ClosestPoint(transform.position);

                if (TryHit(col, hitPoint))
                    return;
            }
        }
    }

    // ==================================
    // 通常のTrigger判定
    // ==================================
    void OnTriggerEnter(Collider other)
    {
        if (debugHits)
        {
            Debug.Log(
                $"弾が接触: {other.name}",
                this
            );
        }

        TryHit(other,other.ClosestPoint(transform.position));
    }

    // ==================================
    // ダメージ判定
    // ==================================
    bool TryHit(Collider other, Vector3 hitPoint)
    {
        if (!initialized || hasHit || other == null)
            return false;

        ShipHealth ship =
            other.GetComponentInParent<ShipHealth>();

        if (ship != null)
        {
            // 味方にはダメージを与えない
            if (ship.Team == ownerTeam)
                return false;

            hasHit = true;

            bool shieldHit =
                ship.CurrentShield > 0;

            SpaceBattleVFX.PlayImpact(
                hitPoint,
                shieldHit
            );

            ship.TakeDamage(damage);

            if (debugHits)
            {
                Debug.Log(
                    $"{ownerTeam}弾が{ship.name}に命中！" +
                    $" 残りHP:{ship.CurrentHP}" +
                    $" シールド:{ship.CurrentShield}"
                );
            }

            Destroy(gameObject);
            return true;
        }

        // 敵基地へのダメージ
        EnemyBaseHealth enemyBase =
            other.GetComponentInParent<EnemyBaseHealth>();

        if (enemyBase != null &&!enemyBase.IsDestroyed &&ownerTeam == ShipTeam.Player)
        {
            hasHit = true;

            SpaceBattleVFX.PlayImpact(
                hitPoint,
                enemyBase.IsShielded
            );

            enemyBase.TakeDamage(damage);

            Destroy(gameObject);
            return true;
        }
        return false;
    }
}
