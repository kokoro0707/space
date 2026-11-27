
using System.Collections;
using UnityEngine;

public class SpaceBattleVFX : MonoBehaviour
{
    private static SpaceBattleVFX runner;
    private static Material particleMaterial;

    // ====================================
    // エフェクト管理オブジェクト
    // ====================================
    static SpaceBattleVFX GetRunner()
    {
        if (runner == null)
        {
            GameObject obj =
                new GameObject("SpaceBattleVFX");

            runner = obj.AddComponent<SpaceBattleVFX>();
        }

        return runner;
    }

    // ====================================
    // 弾のヒットエフェクト
    // ====================================
    public static void PlayImpact(
        Vector3 position,
        bool shieldHit)
    {
        SpaceBattleVFX vfx = GetRunner();

        GameObject root =
            new GameObject("BulletImpact");

        root.transform.position = position;

        Color color = shieldHit
            ? new Color(0.2f, 0.85f, 1f)
            : new Color(1f, 0.5f, 0.12f);

        // 命中時の一瞬の発光
        CreateParticles(
            root.transform,
            "ImpactFlash",
            1,
            color,
            0.12f, 0.18f,
            1.2f, 1.8f,
            0f, 0f,
            false
        );

        // 飛び散る火花
        CreateParticles(
            root.transform,
            "ImpactSparks",
            15,
            color,
            0.15f, 0.35f,
            0.12f, 0.28f,
            6f, 18f,
            true
        );

        vfx.StartCoroutine(
            vfx.RemoveAfter(root, 1f)
        );
    }

    // ====================================
    // 戦闘機の爆発エフェクト
    // ====================================
    public static void PlayExplosion(
        Vector3 position,
        float scale = 1f)
    {
        SpaceBattleVFX vfx = GetRunner();

        GameObject root =
            new GameObject("ShipExplosion");

        root.transform.position = position;
        root.transform.localScale =
            Vector3.one * Mathf.Max(0.1f, scale);

        // 爆発中心の閃光
        CreateParticles(
            root.transform,
            "ExplosionFlash",
            1,
            new Color(1f, 0.95f, 0.55f),
            0.18f, 0.25f,
            4f, 6f,
            0f, 0f,
            false
        );

        // 炎の広がり
        CreateParticles(
            root.transform,
            "FireBurst",
            30,
            new Color(1f, 0.35f, 0.05f),
            0.3f, 0.65f,
            0.8f, 2f,
            4f, 14f,
            false
        );

        // 高速で飛び散る火花
        CreateParticles(
            root.transform,
            "ExplosionSparks",
            35,
            new Color(1f, 0.8f, 0.2f),
            0.3f, 0.8f,
            0.12f, 0.3f,
            12f, 28f,
            true
        );

        // 爆発後の煙
        CreateParticles(
            root.transform,
            "Smoke",
            18,
            new Color(0.3f, 0.3f, 0.35f),
            0.7f, 1.4f,
            1f, 2.5f,
            1f, 5f,
            false
        );

        vfx.StartCoroutine(
            vfx.RemoveAfter(root, 2f)
        );
    }

    // ====================================
    // Particle Systemの自動生成
    // ====================================
    static void CreateParticles(
        Transform parent,
        string effectName,
        int count,
        Color color,
        float minLifetime,
        float maxLifetime,
        float minSize,
        float maxSize,
        float minSpeed,
        float maxSpeed,
        bool stretched)
    {
        GameObject obj = new GameObject(effectName);

        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = Vector3.zero;

        ParticleSystem ps =
            obj.AddComponent<ParticleSystem>();

        ps.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        var main = ps.main;

        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.1f;

        main.startLifetime =
            new ParticleSystem.MinMaxCurve(
                minLifetime, maxLifetime
            );

        main.startSize =
            new ParticleSystem.MinMaxCurve(
                minSize, maxSize
            );

        main.startSpeed =
            new ParticleSystem.MinMaxCurve(
                minSpeed, maxSpeed
            );

        main.startColor = color;
        main.maxParticles = Mathf.Max(32, count + 4);

        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        main.scalingMode =
            ParticleSystemScalingMode.Hierarchy;

        // ゲームクリアでTimeScaleが0でも再生
        main.useUnscaledTime = true;

        // 一度だけ粒子を放出する
        var emission = ps.emission;
        emission.rateOverTime = 0f;

        emission.SetBursts(
            new ParticleSystem.Burst[]
            {
                new ParticleSystem.Burst(
                    0f, (short)count
                )
            }
        );

        // 全方向に飛び散る
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType =
            ParticleSystemShapeType.Sphere;

        shape.radius = 0.05f;
        shape.randomDirectionAmount = 1f;

        // 時間経過で透明になる
        var colorOverLifetime =
            ps.colorOverLifetime;

        colorOverLifetime.enabled = true;

        Gradient gradient = new Gradient();

        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.85f, 0.2f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        colorOverLifetime.color =
            new ParticleSystem.MinMaxGradient(gradient);

        // 時間経過で小さくする
        var sizeOverLifetime =
            ps.sizeOverLifetime;

        sizeOverLifetime.enabled = true;

        sizeOverLifetime.size =
            new ParticleSystem.MinMaxCurve(
                1f,
                new AnimationCurve(
                    new Keyframe(0f, 1f),
                    new Keyframe(1f, 0f)
                )
            );

        // 描画設定
        ParticleSystemRenderer renderer =
            obj.GetComponent<ParticleSystemRenderer>();

        renderer.sharedMaterial = GetParticleMaterial();

        renderer.renderMode = stretched
            ? ParticleSystemRenderMode.Stretch
            : ParticleSystemRenderMode.Billboard;

        if (stretched)
        {
            renderer.lengthScale = 2f;
            renderer.velocityScale = 0.15f;
        }

        ps.Play();
    }

    // ====================================
    // 粒子用マテリアル生成
    // ====================================
    static Material GetParticleMaterial()
    {
        if (particleMaterial != null)
            return particleMaterial;

        Shader shader = Shader.Find(
            "Universal Render Pipeline/Particles/Unlit"
        );

        if (shader == null)
        {
            shader = Shader.Find(
                "Particles/Standard Unlit"
            );
        }

        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        if (shader == null)
        {
            Debug.LogError(
                "エフェクト用Shaderが見つかりません"
            );
            return null;
        }

        particleMaterial = new Material(shader);
        particleMaterial.name = "RuntimeParticleMaterial";

        // 外部画像なしで柔らかい光のテクスチャを生成
        Texture2D texture = CreateGlowTexture();

        if (particleMaterial.HasProperty("_BaseMap"))
        {
            particleMaterial.SetTexture(
                "_BaseMap", texture
            );
        }

        if (particleMaterial.HasProperty("_MainTex"))
        {
            particleMaterial.SetTexture(
                "_MainTex", texture
            );
        }

        if (particleMaterial.HasProperty("_BaseColor"))
        {
            particleMaterial.SetColor(
                "_BaseColor", Color.white
            );
        }

        if (particleMaterial.HasProperty("_Color"))
        {
            particleMaterial.SetColor(
                "_Color", Color.white
            );
        }

        return particleMaterial;
    }

    static Texture2D CreateGlowTexture()
    {
        const int size = 64;

        Texture2D texture = new Texture2D(
            size, size, TextureFormat.RGBA32, false
        );

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float ny = (y + 0.5f) / size * 2f - 1f;

                float distance =
                    Mathf.Sqrt(nx * nx + ny * ny);

                float alpha = Mathf.Pow(
                    Mathf.Clamp01(1f - distance),
                    2f
                );

                texture.SetPixel(
                    x, y,
                    new Color(1f, 1f, 1f, alpha)
                );
            }
        }

        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        texture.Apply();

        return texture;
    }

    // ====================================
    // エフェクトを自動削除
    // ====================================
    IEnumerator RemoveAfter(
        GameObject target,
        float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);

        if (target != null)
        {
            Destroy(target);
        }
    }
}
