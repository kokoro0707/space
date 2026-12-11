using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(100)]
public class PlayerFlightHUD : MonoBehaviour
{
    public static PlayerFlightHUD Instance
    {
        get;
        private set;
    }

    public static bool HasVitalsHUD =>
        Instance != null &&
        Instance.isActiveAndEnabled &&
        Instance.playerHealth != null &&
        Instance.playerController != null;

    public static bool HasMissileHUD =>
        Instance != null &&
        Instance.isActiveAndEnabled &&
        Instance.missileLauncher != null;

    [Header("基本参照")]
    public PlayerController playerController;
    public ShipHealth playerHealth;
    public PlayerMissileLauncher missileLauncher;
    public CanvasGroup canvasGroup;

    [Header("HP")]
    public Image hpFill;
    public Text hpText;

    [Header("シールド")]
    public Image shieldFill;
    public Text shieldText;

    [Header("緊急回避")]
    public Image dodgeFill;
    public Text dodgeText;

    [Header("ミサイル")]
    public Text missileAmmoText;
    public Text missileStatusText;

    public Image missileCooldownFill;
    public Text missileCooldownText;

    public Image missileReloadFill;
    public Text missileReloadText;

    [Header("速度")]
    public Text speedText;
    public Text boostText;
    public Image speedFill;

    [Header("演出")]
    public float gaugeSmooth = 10f;
    public float speedSmooth = 8f;

    [Header("カラー")]
    public Color normalColor =
        new Color(0.4f, 0.9f, 1f);

    public Color readyColor =
        new Color(0.3f, 1f, 0.6f);

    public Color warningColor =
        new Color(1f, 0.65f, 0.15f);

    public Color dangerColor =
        new Color(1f, 0.2f, 0.25f);

    private Vector3 previousPosition;
    private float displaySpeed;

    void OnEnable()
    {
        Instance = this;

        if (playerController != null)
        {
            previousPosition =
                playerController.transform.position;
        }
    }

    void OnDisable()
    {
        if (Instance == this)
            Instance = null;
    }

    void LateUpdate()
    {
        bool finished =
            GameManager.Instance != null &&
            GameManager.Instance.IsFinished;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = finished ? 0f : 1f;
        }

        if (finished)
            return;

        UpdateHealth();
        UpdateDodge();
        UpdateMissile();
        UpdateSpeed();
    }

    // ==================================
    // HP・シールド
    // ==================================
    void UpdateHealth()
    {
        if (playerHealth == null)
            return;

        float hpRatio =
            (float)playerHealth.CurrentHP /
            Mathf.Max(1, playerHealth.MaxHP);

        float shieldRatio =
            (float)playerHealth.CurrentShield /
            Mathf.Max(1, playerHealth.MaxShield);

        UpdateGauge(hpFill, hpRatio);
        UpdateGauge(shieldFill, shieldRatio);

        SetText(
            hpText,
            $"{playerHealth.CurrentHP} / " +
            $"{playerHealth.MaxHP}"
        );

        SetText(
            shieldText,
            $"{playerHealth.CurrentShield} / " +
            $"{playerHealth.MaxShield}"
        );

        if (hpFill != null)
        {
            hpFill.color = hpRatio <= 0.25f
                ? dangerColor
                : readyColor;
        }
    }

    // ==================================
    // 緊急回避
    // ==================================
    void UpdateDodge()
    {
        if (playerController == null)
            return;

        float remaining =
            playerController.DodgeCooldownRemaining;

        float ratio = 1f - remaining /
            Mathf.Max(0.01f,
                playerController.dodgeCooldown);

        UpdateGauge(dodgeFill, ratio);

        bool ready = remaining <= 0f;

        SetText(
            dodgeText,
            ready
                ? "DODGE [F]  READY"
                : $"DODGE [F]  {remaining:F1}s"
        );

        if (dodgeFill != null)
        {
            dodgeFill.color = ready
                ? normalColor
                : warningColor;
        }

        if (dodgeText != null)
        {
            dodgeText.color = ready
                ? normalColor
                : warningColor;
        }
    }

    // ==================================
    // ミサイル
    // ==================================
    void UpdateMissile()
    {
        if (missileLauncher == null)
            return;

        int ammo = missileLauncher.CurrentAmmo;
        int maxAmmo = missileLauncher.maxAmmo;

        float cooldown =
            missileLauncher.CooldownRemaining;

        float reload =
            missileLauncher.ReloadRemaining;

        float cooldownRatio =
            1f - cooldown /
            Mathf.Max(
                0.01f,
                missileLauncher.fireCooldown
            );

        float reloadRatio =
            1f - reload /
            Mathf.Max(
                0.1f,
                missileLauncher.reloadInterval
            );

        UpdateGauge(
            missileCooldownFill,
            cooldownRatio
        );

        UpdateGauge(
            missileReloadFill,
            reloadRatio
        );

        SetText(
            missileAmmoText,
            $"{ammo} / {maxAmmo}"
        );

        SetText(
            missileCooldownText,
            cooldown > 0f
                ? $"COOLDOWN  {cooldown:F1}s"
                : "WEAPON READY"
        );

        SetText(
            missileReloadText,
            ammo >= maxAmmo
                ? "FULL AMMO"
                : $"RELOAD  {reload:F1}s"
        );

        string status;
        Color color;

        if (cooldown > 0f)
        {
            status = "COOLDOWN";
            color = warningColor;
        }
        else if (ammo <= 0)
        {
            status = "RELOADING";
            color = warningColor;
        }
        else if (missileLauncher.IsLocked)
        {
            status = "LOCK ON";
            color = readyColor;
        }
        else if (missileLauncher.HasLockTarget)
        {
            status = "LOCKING...";
            color = warningColor;
        }
        else
        {
            status = "SEARCHING";
            color = normalColor;
        }

        SetText(missileStatusText, status);

        if (missileStatusText != null)
        {
            missileStatusText.color = color;
        }

        if (missileCooldownFill != null)
        {
            missileCooldownFill.color =
                cooldown > 0f
                ? warningColor
                : readyColor;
        }
    }

    // ==================================
    // 速度計
    // ==================================
    void UpdateSpeed()
    {
        if (playerController == null ||
            Time.deltaTime <= 0f)
            return;

        Vector3 position =
            playerController.transform.position;

        float actualSpeed =
            Vector3.Distance(
                position,
                previousPosition
            ) / Time.deltaTime;

        previousPosition = position;

        displaySpeed = Mathf.Lerp(
            displaySpeed,
            actualSpeed,
            1f - Mathf.Exp(
                -speedSmooth * Time.deltaTime
            )
        );

        bool boosting =
            Input.GetKey(KeyCode.LeftShift) &&
            actualSpeed > 1f;

        Color color = boosting
            ? warningColor
            : normalColor;

        SetText(
            speedText,
            $"{displaySpeed:F0} m/s"
        );

        SetText(
            boostText,
            boosting ? "BOOST" : "CRUISE"
        );

        float ratio =
            displaySpeed /
            Mathf.Max(
                1f,
                playerController.boostSpeed
            );

        UpdateGauge(speedFill, ratio);

        if (speedText != null)
            speedText.color = color;

        if (boostText != null)
            boostText.color = color;

        if (speedFill != null)
            speedFill.color = color;
    }

    // ==================================
    // ゲージの滑らかな変化
    // ==================================
    void UpdateGauge(Image image, float ratio)
    {
        if (image == null)
            return;

        image.fillAmount = Mathf.Lerp(
            image.fillAmount,
            Mathf.Clamp01(ratio),
            1f - Mathf.Exp(
                -gaugeSmooth * Time.deltaTime
            )
        );
    }

    void SetText(Text target, string value)
    {
        if (target != null)
            target.text = value;
    }
}