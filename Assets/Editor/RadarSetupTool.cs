using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public static class RadarSetupTool
{
    private const string AssetFolder =
        "Assets/UI/Radar";

    [MenuItem("Tools/Space Game/Create Radar UI")]
    public static void CreateRadarUI()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Playモードを終了してください。");
            return;
        }

        RadarController existing =
            Object.FindFirstObjectByType<RadarController>(
                FindObjectsInactive.Include
            );

        if (existing != null)
        {
            Selection.activeGameObject =
                existing.gameObject;

            Debug.LogWarning(
                "レーダーは既に作成されています。"
            );

            return;
        }

        PlayerController player =
            Object.FindFirstObjectByType<PlayerController>();

        if (player == null)
        {
            Debug.LogError(
                "シーン内にPlayerControllerがありません。"
            );

            return;
        }

        CreateFolders();

        // 仮のUI画像を生成
        Sprite background = CreateSprite("RadarBackground", 0);
        Sprite grid = CreateSprite("RadarGrid", 1);
        Sprite frame = CreateSprite("RadarFrame", 2);
        Sprite sweep = CreateSprite("RadarSweep", 3);
        Sprite playerIcon = CreateSprite("PlayerIcon", 4);
        Sprite enemyIcon = CreateSprite("EnemyIcon", 5);
        Sprite baseIcon = CreateSprite("BaseIcon", 6);

        // Canvas生成
        GameObject canvasObject = new GameObject(
            "RadarCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler)
        );

        Undo.RegisterCreatedObjectUndo(
            canvasObject,
            "Create Radar Canvas"
        );

        Canvas canvas =
            canvasObject.GetComponent<Canvas>();

        canvas.renderMode =
            RenderMode.ScreenSpaceOverlay;

        canvas.sortingOrder = 5;

        CanvasScaler scaler =
            canvasObject.GetComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(1920, 1080);

        scaler.matchWidthOrHeight = 0.5f;

        // レーダー本体
        RectTransform panel = CreateRect(
            "RadarPanel",
            canvasObject.transform,
            new Vector2(260f, 260f)
        );

        panel.anchorMin = new Vector2(1f, 0f);
        panel.anchorMax = new Vector2(1f, 0f);
        panel.pivot = new Vector2(1f, 0f);

        panel.anchoredPosition =
            new Vector2(-35f, 65f);

        // 背景
        CreateImage(
            "RadarBackground",
            panel,
            background,
            new Color(0.02f, 0.07f, 0.1f, 0.85f),
            new Vector2(260f, 260f)
        );

        // グリッド
        CreateImage(
            "RadarGrid",
            panel,
            grid,
            new Color(0.2f, 0.75f, 1f, 0.4f),
            new Vector2(260f, 260f)
        );

        // 走査線
        Image sweepImage = CreateImage(
            "RadarSweep",
            panel,
            sweep,
            new Color(0.2f, 0.9f, 1f, 0.5f),
            new Vector2(250f, 250f)
        );

        // 敵機・拠点アイコンの親
        RectTransform contactLayer = CreateRect(
            "ContactLayer",
            panel,
            new Vector2(250f, 250f)
        );

        // アイコン生成用テンプレート
        Image template = CreateImage(
            "ContactTemplate",
            contactLayer,
            enemyIcon,
            Color.red,
            new Vector2(10f, 10f)
        );

        template.gameObject.SetActive(false);

        // 自機アイコン
        CreateImage(
            "PlayerIcon",
            panel,
            playerIcon,
            Color.cyan,
            new Vector2(22f, 22f)
        );

        // 外枠
        CreateImage(
            "RadarFrame",
            panel,
            frame,
            Color.cyan,
            new Vector2(260f, 260f)
        );

        // 距離表示
        RectTransform textRect = CreateRect(
            "RangeText",
            panel,
            new Vector2(260f, 30f)
        );

        textRect.anchoredPosition =
            new Vector2(0f, -145f);

        Text rangeText =
            textRect.gameObject.AddComponent<Text>();

        rangeText.font =
            Resources.GetBuiltinResource<Font>(
                "LegacyRuntime.ttf"
            );

        rangeText.fontSize = 18;
        rangeText.alignment = TextAnchor.MiddleCenter;
        rangeText.color = Color.cyan;
        rangeText.text = "RANGE 600 m";
        rangeText.raycastTarget = false;

        // スクリプトの自動設定
        RadarController radar =
            panel.gameObject.AddComponent<RadarController>();

        radar.playerController = player;
        radar.contactLayer = contactLayer;
        radar.contactTemplate = template;
        radar.radarSweep = sweepImage.rectTransform;
        radar.rangeText = rangeText;

        radar.enemySprite = enemyIcon;
        radar.baseSprite = baseIcon;
        radar.shieldedBaseSprite = baseIcon;

        EditorUtility.SetDirty(radar);

        EditorSceneManager.MarkSceneDirty(
            canvasObject.scene
        );

        Selection.activeGameObject = panel.gameObject;

        Debug.Log("レーダーUIの生成が完了しました！");
    }

    // ==================================
    // RectTransform生成
    // ==================================
    private static RectTransform CreateRect(
        string name,
        Transform parent,
        Vector2 size)
    {
        GameObject obj = new GameObject(
            name,
            typeof(RectTransform)
        );

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        rect.SetParent(parent, false);

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;

        return rect;
    }

    // ==================================
    // Image生成
    // ==================================
    private static Image CreateImage(
        string name,
        Transform parent,
        Sprite sprite,
        Color color,
        Vector2 size)
    {
        RectTransform rect =
            CreateRect(name, parent, size);

        Image image =
            rect.gameObject.AddComponent<Image>();

        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        image.preserveAspect = true;

        return image;
    }

    // ==================================
    // フォルダ生成
    // ==================================
    private static void CreateFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/UI"))
        {
            AssetDatabase.CreateFolder(
                "Assets",
                "UI"
            );
        }

        if (!AssetDatabase.IsValidFolder(AssetFolder))
        {
            AssetDatabase.CreateFolder(
                "Assets/UI",
                "Radar"
            );
        }
    }

    // ==================================
    // 仮のUI素材をPNGとして生成
    // ==================================
    private static Sprite CreateSprite(
        string name,
        int type)
    {
        string path =
            $"{AssetFolder}/{name}.png";

        Sprite existing =
            AssetDatabase.LoadAssetAtPath<Sprite>(path);

        if (existing != null)
            return existing;

        int size = 256;

        Texture2D texture = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false
        );

        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px =
                    (x + 0.5f - size * 0.5f)
                    / (size * 0.5f);

                float py =
                    (y + 0.5f - size * 0.5f)
                    / (size * 0.5f);

                float distance = Mathf.Sqrt(
                    px * px + py * py
                );

                float alpha = 0f;

                switch (type)
                {
                    // 背景
                    case 0:
                        alpha = distance <= 0.96f
                            ? 1f : 0f;
                        break;

                    // グリッド
                    case 1:
                        bool rings =
                            Mathf.Abs(distance - 0.3f) < 0.006f ||
                            Mathf.Abs(distance - 0.6f) < 0.006f ||
                            Mathf.Abs(distance - 0.9f) < 0.006f;

                        bool cross =
                            Mathf.Abs(px) < 0.005f ||
                            Mathf.Abs(py) < 0.005f;

                        alpha = distance < 0.94f &&
                                (rings || cross)
                            ? 1f : 0f;

                        break;

                    // 外枠
                    case 2:
                        alpha =
                            Mathf.Abs(distance - 0.96f)
                            < 0.012f
                            ? 1f : 0f;
                        break;

                    // 走査線
                    case 3:
                        float angle = Mathf.Atan2(px, py)
                                      * Mathf.Rad2Deg;

                        angle = Mathf.Repeat(angle, 360f);

                        if (distance <= 0.96f &&
                            angle <= 55f)
                        {
                            alpha = 1f - angle / 55f;
                        }

                        break;

                    // 自機の三角形
                    case 4:
                        alpha =
                            py >= -0.75f &&
                            py <= 0.85f &&
                            Mathf.Abs(px) <=
                            (0.85f - py) * 0.5f
                            ? 1f : 0f;

                        break;

                    // 敵機
                    case 5:
                        alpha = distance <= 0.8f
                            ? 1f : 0f;
                        break;

                    // 拠点
                    case 6:
                        float diamond =
                            Mathf.Abs(px) + Mathf.Abs(py);

                        alpha =
                            diamond <= 0.9f &&
                            diamond >= 0.58f
                            ? 1f : 0f;

                        break;
                }

                pixels[y * size + x] =
                    new Color(1f, 1f, 1f, alpha);
            }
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

            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;

            importer.textureCompression =
                TextureImporterCompression.Uncompressed;

            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(
            path
        );
    }
}