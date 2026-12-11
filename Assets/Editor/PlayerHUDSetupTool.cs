using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public static class PlayerHUDSetupTool
{
    private static readonly Color MainColor =
        new Color(0.4f, 0.9f, 1f);

    private static readonly Color GreenColor =
        new Color(0.3f, 1f, 0.6f);

    private static readonly Color BlueColor =
        new Color(0.25f, 0.6f, 1f);

    private static readonly Color OrangeColor =
        new Color(1f, 0.65f, 0.15f);

    private static readonly Color PanelColor =
        new Color(0.025f, 0.07f, 0.1f, 0.88f);

    private static readonly Color GaugeBackColor =
        new Color(0.15f, 0.23f, 0.28f);

    private static Sprite whiteSprite;
    private static Font uiFont;

    [MenuItem("Tools/Space Game/Create Player HUD")]
    public static void CreateHUD()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning(
                "Playモードを終了してください。"
            );

            return;
        }

        PlayerFlightHUD existing =
            Object.FindFirstObjectByType<PlayerFlightHUD>(
                FindObjectsInactive.Include
            );

        if (existing != null)
        {
            Selection.activeGameObject =
                existing.gameObject;

            Debug.LogWarning(
                "Player HUDは既に存在します。"
            );

            return;
        }

        PlayerController player =
            Object.FindFirstObjectByType<PlayerController>();

        if (player == null)
        {
            Debug.LogError(
                "PlayerControllerが見つかりません。"
            );

            return;
        }

        ShipHealth health =
            player.GetComponent<ShipHealth>();

        if (health == null)
        {
            health =
                player.GetComponentInChildren<ShipHealth>();
        }

        PlayerMissileLauncher missile =
            player.GetComponent<PlayerMissileLauncher>();

        if (missile == null)
        {
            missile = player.GetComponentInChildren<
                PlayerMissileLauncher>();
        }

        if (health == null || missile == null)
        {
            Debug.LogError(
                "PlayerのShipHealthまたは" +
                "PlayerMissileLauncherが見つかりません。"
            );

            return;
        }

        whiteSprite = CreateWhiteSprite();

        uiFont =
            Resources.GetBuiltinResource<Font>(
                "LegacyRuntime.ttf"
            );

        // ==================================
        // Canvas生成
        // ==================================
        GameObject root = new GameObject(
            "PlayerHUDCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(CanvasGroup),
            typeof(PlayerFlightHUD)
        );

        Canvas canvas = root.GetComponent<Canvas>();

        canvas.renderMode =
            RenderMode.ScreenSpaceOverlay;

        canvas.sortingOrder = 5;

        CanvasScaler scaler =
            root.GetComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(1920, 1080);

        scaler.matchWidthOrHeight = 0.5f;

        CanvasGroup group =
            root.GetComponent<CanvasGroup>();

        group.interactable = false;
        group.blocksRaycasts = false;

        PlayerFlightHUD hud =
            root.GetComponent<PlayerFlightHUD>();

        hud.playerController = player;
        hud.playerHealth = health;
        hud.missileLauncher = missile;
        hud.canvasGroup = group;

        // ==================================
        // 機体情報パネル
        // ==================================
        RectTransform vitals = CreatePanel(
            "VitalsPanel",
            root.transform,
            new Vector2(0f, 0f),
            new Vector2(0f, 0f),
            new Vector2(35f, 35f),
            new Vector2(430f, 230f)
        );

        CreateText(
            "Title", vitals,
            "SHIP STATUS",
            18, 10, 394, 28,
            22, MainColor
        );

        CreateText(
            "HPLabel", vitals,
            "HULL INTEGRITY",
            18, 48, 240, 25,
            18, MainColor
        );

        hud.hpText = CreateText(
            "HPValue", vitals,
            "100 / 100",
            258, 48, 154, 25,
            18, Color.white,
            TextAnchor.MiddleRight
        );

        hud.hpFill = CreateGauge(
            "HPGauge", vitals,
            18, 78, 394, 13,
            GreenColor
        );

        CreateText(
            "ShieldLabel", vitals,
            "SHIELD",
            18, 103, 240, 25,
            18, MainColor
        );

        hud.shieldText = CreateText(
            "ShieldValue", vitals,
            "50 / 50",
            258, 103, 154, 25,
            18, Color.white,
            TextAnchor.MiddleRight
        );

        hud.shieldFill = CreateGauge(
            "ShieldGauge", vitals,
            18, 133, 394, 13,
            BlueColor
        );

        hud.dodgeText = CreateText(
            "DodgeText", vitals,
            "DODGE [F]  READY",
            18, 165, 394, 25,
            18, MainColor
        );

        hud.dodgeFill = CreateGauge(
            "DodgeGauge", vitals,
            18, 197, 394, 8,
            MainColor
        );

        // ==================================
        // ミサイルパネル
        // ==================================
        RectTransform missilePanel = CreatePanel(
            "MissilePanel",
            root.transform,
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, 35f),
            new Vector2(460f, 165f)
        );

        CreateText(
            "MissileLabel", missilePanel,
            "MISSILE [RMB]",
            18, 8, 290, 28,
            21, MainColor
        );

        hud.missileAmmoText = CreateText(
            "AmmoValue", missilePanel,
            "2 / 2",
            310, 8, 132, 28,
            22, Color.white,
            TextAnchor.MiddleRight
        );

        hud.missileStatusText = CreateText(
            "MissileStatus", missilePanel,
            "SEARCHING",
            18, 40, 424, 25,
            20, MainColor
        );

        hud.missileCooldownText = CreateText(
            "CooldownText", missilePanel,
            "WEAPON READY",
            18, 72, 424, 20,
            16, Color.white
        );

        hud.missileCooldownFill = CreateGauge(
            "CooldownGauge", missilePanel,
            18, 95, 424, 7,
            OrangeColor
        );

        hud.missileReloadText = CreateText(
            "ReloadText", missilePanel,
            "FULL AMMO",
            18, 111, 424, 20,
            16, Color.white
        );

        hud.missileReloadFill = CreateGauge(
            "ReloadGauge", missilePanel,
            18, 137, 424, 7,
            MainColor
        );

        // ==================================
        // 速度パネル
        // ==================================
        RectTransform speedPanel = CreatePanel(
            "SpeedPanel",
            root.transform,
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(-35f, 350f),
            new Vector2(260f, 115f)
        );

        CreateText(
            "SpeedLabel", speedPanel,
            "VELOCITY",
            12, 8, 130, 25,
            17, MainColor
        );

        hud.boostText = CreateText(
            "BoostStatus", speedPanel,
            "CRUISE",
            140, 8, 108, 25,
            17, MainColor,
            TextAnchor.MiddleRight
        );

        hud.speedText = CreateText(
            "SpeedValue", speedPanel,
            "0 m/s",
            12, 35, 236, 42,
            34, MainColor
        );

        hud.speedFill = CreateGauge(
            "SpeedGauge", speedPanel,
            12, 89, 236, 9,
            MainColor
        );

        // ==================================
        // 完了処理
        // ==================================
        Undo.RegisterCreatedObjectUndo(
            root,
            "Create Player HUD"
        );

        EditorUtility.SetDirty(hud);

        EditorSceneManager.MarkSceneDirty(
            root.scene
        );

        Selection.activeGameObject = root;

        Debug.Log(
            "Player HUDの生成が完了しました！"
        );
    }

    // ==================================
    // パネル生成
    // ==================================
    private static RectTransform CreatePanel(
        string name,
        Transform parent,
        Vector2 anchor,
        Vector2 pivot,
        Vector2 position,
        Vector2 size)
    {
        GameObject obj = new GameObject(
            name,
            typeof(RectTransform)
        );

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        rect.SetParent(parent, false);

        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        CreateImage(
            "Background", rect,
            0, 0, size.x, size.y,
            PanelColor
        );

        CreateImage(
            "AccentLine", rect,
            0, 0, size.x, 3,
            MainColor
        );

        return rect;
    }

    // ==================================
    // RectTransform生成
    // ==================================
    private static RectTransform CreateRect(
        string name,
        Transform parent,
        float x,
        float y,
        float width,
        float height)
    {
        GameObject obj = new GameObject(
            name,
            typeof(RectTransform)
        );

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        rect.SetParent(parent, false);

        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);

        rect.anchoredPosition =
            new Vector2(x, -y);

        rect.sizeDelta =
            new Vector2(width, height);

        return rect;
    }

    // ==================================
    // Image生成
    // ==================================
    private static Image CreateImage(
        string name,
        Transform parent,
        float x,
        float y,
        float width,
        float height,
        Color color)
    {
        RectTransform rect = CreateRect(
            name, parent,
            x, y, width, height
        );

        Image image =
            rect.gameObject.AddComponent<Image>();

        image.sprite = whiteSprite;
        image.color = color;
        image.raycastTarget = false;

        return image;
    }

    // ==================================
    // ゲージ生成
    // ==================================
    private static Image CreateGauge(
        string name,
        Transform parent,
        float x,
        float y,
        float width,
        float height,
        Color color)
    {
        RectTransform gauge = CreateRect(
            name, parent,
            x, y, width, height
        );

        CreateImage(
            "Background",
            gauge,
            0, 0, width, height,
            GaugeBackColor
        );

        Image fill = CreateImage(
            "Fill",
            gauge,
            0, 0, width, height,
            color
        );

        fill.type = Image.Type.Filled;

        fill.fillMethod =
            Image.FillMethod.Horizontal;

        fill.fillOrigin =
            (int)Image.OriginHorizontal.Left;

        fill.fillAmount = 1f;

        return fill;
    }

    // ==================================
    // テキスト生成
    // ==================================
    private static Text CreateText(
        string name,
        Transform parent,
        string content,
        float x,
        float y,
        float width,
        float height,
        int fontSize,
        Color color,
        TextAnchor alignment =
            TextAnchor.MiddleLeft)
    {
        RectTransform rect = CreateRect(
            name, parent,
            x, y, width, height
        );

        Text text =
            rect.gameObject.AddComponent<Text>();

        text.font = uiFont;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;

        text.text = content;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;

        return text;
    }

    // ==================================
    // 仮の画像素材生成
    // ==================================
    private static Sprite CreateWhiteSprite()
    {
        if (!AssetDatabase.IsValidFolder("Assets/UI"))
        {
            AssetDatabase.CreateFolder(
                "Assets", "UI"
            );
        }

        if (!AssetDatabase.IsValidFolder(
                "Assets/UI/FlightHUD"))
        {
            AssetDatabase.CreateFolder(
                "Assets/UI", "FlightHUD"
            );
        }

        string path =
            "Assets/UI/FlightHUD/HUDWhite.png";

        Sprite existing =
            AssetDatabase.LoadAssetAtPath<Sprite>(path);

        if (existing != null)
            return existing;

        Texture2D texture = new Texture2D(
            16, 16,
            TextureFormat.RGBA32,
            false
        );

        Color[] pixels = new Color[16 * 16];

        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = Color.white;
        }

        texture.SetPixels(pixels);
        texture.Apply();

        File.WriteAllBytes(
            path,
            texture.EncodeToPNG()
        );

        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(
            path,
            ImportAssetOptions.ForceSynchronousImport
        );

        TextureImporter importer =
            AssetImporter.GetAtPath(path)
            as TextureImporter;

        if (importer != null)
        {
            importer.textureType =
                TextureImporterType.Sprite;

            importer.spriteImportMode =
                SpriteImportMode.Single;

            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;

            importer.textureCompression =
                TextureImporterCompression.Uncompressed;

            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(
            path
        );
    }
}