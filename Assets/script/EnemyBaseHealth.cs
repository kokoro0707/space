
using UnityEngine;

public class EnemyBaseHealth : MonoBehaviour
{
    [Header("基地の名前")]
    public string baseName = "ENEMY BASE";

    [Header("耐久力")]
    [Min(1)]
    public int maxHP = 300;

    [Header("マーカー表示位置")]
    public Transform markerPoint;

    [Header("シールド供給元の基地")]
    public EnemyBaseHealth shieldSource;

    [Header("破壊時の爆発")]
    public float explosionScale = 4f;

    public int CurrentHP { get; private set; }
    public int MaxHP => maxHP;

    public bool IsDestroyed { get; private set; }

    public bool IsShielded =>
        shieldSource != null &&
        shieldSource != this &&
        !shieldSource.IsDestroyed;

    public Vector3 MarkerPosition =>
        markerPoint != null
        ? markerPoint.position
        : transform.position;

    void Awake()
    {
        CurrentHP = Mathf.Max(1, maxHP);
    }

    // ==================================
    // ダメージ処理
    // ==================================
    public void TakeDamage(int damage)
    {
        if (IsDestroyed || damage <= 0)
            return;

        // シールドの供給元が生きている間は無敵
        if (IsShielded)
            return;

        CurrentHP = Mathf.Max(
            0,
            CurrentHP - damage
        );

        Debug.Log(
            $"{baseName} HP: {CurrentHP}/{MaxHP}"
        );

        if (CurrentHP <= 0)
        {
            DestroyBase();
        }
    }

    // ==================================
    // 基地破壊
    // ==================================
    void DestroyBase()
    {
        if (IsDestroyed)
            return;

        IsDestroyed = true;

        SpaceBattleVFX.PlayExplosion(
            transform.position,
            explosionScale
        );

        // どの基地を破壊したか通知
        GameManager.Instance?.BaseDestroyed(this);

        Destroy(gameObject);
    }
}
