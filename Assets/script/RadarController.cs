using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class RadarController : MonoBehaviour
{
    [Header("基本参照")]
    public PlayerController playerController;
    public RectTransform contactLayer;
    public Image contactTemplate;
    public RectTransform radarSweep;
    public Text rangeText;

    [Header("レーダー設定")]
    public float radarRange = 600f;
    public float edgePadding = 12f;
    public float searchInterval = 0.25f;
    public float sweepSpeed = 120f;

    [Header("アイコン画像")]
    public Sprite enemySprite;
    public Sprite baseSprite;
    public Sprite shieldedBaseSprite;

    [Header("アイコンサイズ")]
    public float enemySize = 10f;
    public float baseSize = 16f;

    [Header("アイコンカラー")]
    public Color enemyColor = Color.red;
    public Color baseColor =
        new Color(1f, 0.65f, 0.2f);
    public Color shieldedBaseColor = Color.cyan;

    private ShipHealth[] enemies = new ShipHealth[0];

    private readonly List<Image> contacts =
        new List<Image>();

    private int usedContacts;
    private float searchTimer;

    void Start()
    {
        if (playerController == null)
        {
            playerController =
                FindFirstObjectByType<PlayerController>();
        }

        if (contactTemplate != null)
            contactTemplate.gameObject.SetActive(false);

        SearchEnemies();
    }

    void LateUpdate()
    {
        if (playerController == null ||
            contactLayer == null ||
            contactTemplate == null)
            return;

        if (GameManager.Instance != null &&
            GameManager.Instance.IsFinished)
        {
            HideUnusedContacts(0);
            return;
        }

        UpdateSweep();

        searchTimer -= Time.deltaTime;

        if (searchTimer <= 0f)
        {
            SearchEnemies();
            searchTimer = searchInterval;
        }

        usedContacts = 0;

        UpdateEnemyContacts();
        UpdateBaseContacts();

        HideUnusedContacts(usedContacts);

        if (rangeText != null)
        {
            rangeText.text = $"RANGE {radarRange:F0} m";
        }
    }

    // ==================================
    // 敵の検索
    // ==================================
    void SearchEnemies()
    {
        enemies = FindObjectsByType<ShipHealth>(
            FindObjectsSortMode.None
        );
    }

    // ==================================
    // 敵機の表示
    // ==================================
    void UpdateEnemyContacts()
    {
        foreach (ShipHealth enemy in enemies)
        {
            if (enemy == null ||
                enemy.Team != ShipTeam.Enemy ||
                enemy.CurrentHP <= 0 ||
                !enemy.isActiveAndEnabled)
                continue;

            float distance = Vector3.Distance(
                playerController.transform.position,
                enemy.transform.position
            );

            if (distance > radarRange)
                continue;

            DrawContact(
                enemy.transform.position,
                enemySprite,
                enemyColor,
                enemySize
            );
        }
    }

    // ==================================
    // 拠点の表示
    // ==================================
    void UpdateBaseContacts()
    {
        if (GameManager.Instance == null)
            return;

        foreach (EnemyBaseHealth target in
                 GameManager.Instance.MissionBases)
        {
            if (target == null ||
                target.IsDestroyed)
                continue;

            Sprite sprite = target.IsShielded
                ? shieldedBaseSprite
                : baseSprite;

            Color color = target.IsShielded
                ? shieldedBaseColor
                : baseColor;

            DrawContact(
                target.MarkerPosition,
                sprite,
                color,
                baseSize
            );
        }
    }

    // ==================================
    // レーダー座標の計算
    // ==================================
    void DrawContact(
        Vector3 worldPosition,
        Sprite sprite,
        Color color,
        float size)
    {
        Vector3 localPosition =
            playerController.transform
            .InverseTransformDirection(
                worldPosition -
                playerController.transform.position
            );

        float radius = Mathf.Max(
            0f,
            Mathf.Min(
                contactLayer.rect.width,
                contactLayer.rect.height
            ) * 0.5f - edgePadding - size * 0.5f
        );

        Vector2 radarPosition = new Vector2(
            localPosition.x,
            localPosition.z
        );

        radarPosition *=
            radius / Mathf.Max(1f, radarRange);

        radarPosition = Vector2.ClampMagnitude(
            radarPosition,
            radius
        );

        Image contact = GetContact();

        contact.sprite = sprite;
        contact.color = color;

        contact.rectTransform.anchoredPosition =
            radarPosition;

        contact.rectTransform.sizeDelta =
            new Vector2(size, size);

        contact.gameObject.SetActive(true);
    }

    // ==================================
    // アイコンの再利用
    // ==================================
    Image GetContact()
    {
        if (usedContacts >= contacts.Count)
        {
            Image newContact = Instantiate(
                contactTemplate,
                contactLayer,
                false
            );

            newContact.name = "RadarContact";

            contacts.Add(newContact);
        }

        Image contact = contacts[usedContacts];

        usedContacts++;

        return contact;
    }

    void HideUnusedContacts(int startIndex)
    {
        for (int i = startIndex; i < contacts.Count; i++)
        {
            contacts[i].gameObject.SetActive(false);
        }
    }

    // ==================================
    // 走査線の回転
    // ==================================
    void UpdateSweep()
    {
        if (radarSweep == null)
            return;

        radarSweep.Rotate(
            0f,
            0f,
            -sweepSpeed * Time.deltaTime
        );
    }

    void OnDisable()
    {
        HideUnusedContacts(0);
    }
}