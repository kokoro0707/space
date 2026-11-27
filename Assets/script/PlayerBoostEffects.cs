using UnityEngine;

public class PlayerBoostEffects : MonoBehaviour
{
    [Header("カメラ")]
    public Camera playerCamera;

    [Header("FOV")]
    public float normalFOV = 60f;
    public float boostFOV = 85f;

    public float fovSmooth = 6f;

    [Header("エフェクト")]
    public ParticleSystem speedLines;
    public ParticleSystem[] boostEngines;

    private Vector3 previousPosition;
    private bool wasBoosting;

    void OnEnable()
    {
        previousPosition = transform.position;
        wasBoosting = false;
    }

    void LateUpdate()
    {
        // 実際に移動しているか確認
        float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);

        float actualSpeed = Vector3.Distance(
            transform.position,
            previousPosition
        ) / deltaTime;

        previousPosition = transform.position;

        bool isBoosting =
            Input.GetKey(KeyCode.LeftShift)
            && actualSpeed > 1f;

        // カメラの視野角を変更
        if (playerCamera != null)
        {
            float targetFOV = isBoosting
                ? boostFOV : normalFOV;

            playerCamera.fieldOfView = Mathf.Lerp(
                playerCamera.fieldOfView,
                targetFOV,
                1f - Mathf.Exp(
                    -fovSmooth * Time.deltaTime
                )
            );
        }

        // ブースト状態が変わったときだけ実行
        if (isBoosting != wasBoosting)
        {
            SetEffect(speedLines, isBoosting);

            if (boostEngines != null)
            {
                foreach (ParticleSystem engine in boostEngines)
                {
                    SetEffect(engine, isBoosting);
                }
            }

            wasBoosting = isBoosting;
        }
    }

    void SetEffect(ParticleSystem effect, bool active)
    {
        if (effect == null) return;

        if (active)
        {
            effect.Play();
        }
        else
        {
            effect.Stop(
                true,
                ParticleSystemStopBehavior.StopEmitting
            );
        }
    }

    void OnDisable()
    {
        SetEffect(speedLines, false);

        if (boostEngines != null)
        {
            foreach (ParticleSystem engine in boostEngines)
            {
                SetEffect(engine, false);
            }
        }

        if (playerCamera != null)
        {
            playerCamera.fieldOfView = normalFOV;
        }
    }
}