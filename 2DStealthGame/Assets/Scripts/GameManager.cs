using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private Vector2 playerStartPosition = new Vector2(-7.5f, -3.7f);
    [SerializeField] private float walkSpeed = 4f;
    [SerializeField] private float crouchSpeed = 2f;
    [SerializeField, Range(0.1f, 1f)] private float characterColliderScale = 0.75f;

    [Header("Guards")]
    [SerializeField] private float guardSpeed = 1.6f;
    [SerializeField] private float guardViewDistance = 6f;
    [SerializeField] private float guardViewAngle = 70f;
    [SerializeField] private Color guardVisionColor = new Color(1f, 0.08f, 0.05f, 0.2f);
    [SerializeField] private int guardVisionRayCount = 40;
    [SerializeField] private Color floorColor = new Color(0.16f, 0.2f, 0.2f);
    [SerializeField] private Color wallColor = new Color(0.48f, 0.52f, 0.52f);
    [SerializeField] private Color coverColor = new Color(0.32f, 0.36f, 0.36f);
    [SerializeField] private Color playerColor = new Color(0.2f, 0.55f, 1f);
    [SerializeField] private Color guardColor = new Color(1f, 0.25f, 0.2f);
    [SerializeField] private Color keycardColor = new Color(1f, 0.8f, 0.15f);
    [SerializeField] private Color exitColor = new Color(0.2f, 0.85f, 1f);

    [Header("Patrol routes")]
    [SerializeField] private Vector2[] northGuardPatrolPoints =
    {
        new Vector2(-1.8f, 3.6f),
        new Vector2(-1.8f, 4.5f),
        new Vector2(1.8f, 4.5f),
        new Vector2(1.8f, 3.6f)
    };
    [SerializeField] private Vector2[] southGuardPatrolPoints =
    {
        new Vector2(4.2f, -3.4f),
        new Vector2(4.2f, -4.3f),
        new Vector2(7.5f, -4.3f),
        new Vector2(7.5f, -3.4f)
    };

    [Header("Mission")]
    [SerializeField] private Vector2 keycardPosition = new Vector2(-6f, 3.7f);
    [SerializeField] private Vector2 exitPosition = new Vector2(7.5f, 3.7f);

    private PlayerController player;
    private MissionItem missionItem;
    private StealthHud hud;
    private TMP_FontAsset hudFont;
    private Sprite defaultSprite;
    private readonly List<GuardAI> guards = new List<GuardAI>();
    private bool hasKeycard;
    private bool gameEnded;
    private bool isAlerted;
    private float alertTimeRemaining;

    private const string WallLayerName = "Wall";
    private const float AlertDuration = 4f;
    private int wallLayer;

    public bool HasKeycard
    {
        get { return hasKeycard; }
    }

    private void Start()
    {
        Time.timeScale = 1f;
        wallLayer = LayerMask.NameToLayer(WallLayerName);
        if (wallLayer < 0)
        {
            Debug.LogError("Tag ManagerにWallレイヤーを追加してください。");
            return;
        }

        Texture2D defaultTexture = Texture2D.whiteTexture;
        defaultSprite = Sprite.Create(
            defaultTexture,
            new Rect(0f, 0f, defaultTexture.width, defaultTexture.height),
            new Vector2(0.5f, 0.5f),
            Mathf.Max(defaultTexture.width, defaultTexture.height));

        BuildStage();
        CreateHud();
    }

    private void Update()
    {
        if (gameEnded)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                RestartMission();
            }

            return;
        }

        if (isAlerted)
        {
            alertTimeRemaining -= Time.deltaTime;
            if (alertTimeRemaining <= 0f)
            {
                isAlerted = false;
                hud.SetAlert(false);
            }
        }
    }

    private void BuildStage()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            mainCamera.transform.position = new Vector3(0f, 0f, -10f);
            mainCamera.orthographic = true;
            mainCamera.orthographicSize = 5.7f;
            mainCamera.backgroundColor = new Color(0.035f, 0.07f, 0.08f);
        }

        CreateBox("Floor", Vector2.zero, new Vector2(20f, 11f),
            defaultSprite, floorColor, -5, false);

        AddWall("North wall", new Vector2(0f, 5.25f), new Vector2(20f, 0.5f));
        AddWall("South wall", new Vector2(0f, -5.25f), new Vector2(20f, 0.5f));
        AddWall("West wall", new Vector2(-9.75f, 0f), new Vector2(0.5f, 11f));
        AddWall("East wall", new Vector2(9.75f, 0f), new Vector2(0.5f, 11f));

        AddWall("West divider upper", new Vector2(-3.2f, 2.9f), new Vector2(0.45f, 4.2f));
        AddWall("West divider lower", new Vector2(-3.2f, -2.9f), new Vector2(0.45f, 4.2f));
        AddWall("East divider upper", new Vector2(3.2f, 2.9f), new Vector2(0.45f, 4.2f));
        AddWall("East divider lower", new Vector2(3.2f, -2.9f), new Vector2(0.45f, 4.2f));

        AddWall("West cover", new Vector2(-6f, 0.2f), new Vector2(2.1f, 0.35f), true);
        AddWall("Center cover", new Vector2(0f, 2.3f), new Vector2(2.8f, 0.35f), true);
        AddWall("East cover", new Vector2(5f, -1f), new Vector2(2.5f, 0.35f), true);

        CreatePlayer();
        CreateGuard("North patrol", northGuardPatrolPoints);
        CreateGuard("South patrol", southGuardPatrolPoints);
        CreateKeycard();
        CreateExit();
    }

    private void CreatePlayer()
    {
        GameObject playerObject = CreateBox("Player", playerStartPosition,
            new Vector2(0.55f, 0.7f), defaultSprite, playerColor, 2, true,
            characterColliderScale);

        Rigidbody2D body = playerObject.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        player = playerObject.AddComponent<PlayerController>();
        player.Setup(walkSpeed, crouchSpeed);
    }

    private void CreateGuard(string guardName, Vector2[] patrolPoints)
    {
        if (patrolPoints == null || patrolPoints.Length < 2)
        {
            Debug.LogError(guardName + "には、2つ以上の巡回地点を設定してください。");
            return;
        }

        Vector2 startPosition = patrolPoints[0];
        GameObject guardObject = CreateBox(guardName, startPosition,
            new Vector2(0.65f, 0.65f), defaultSprite, guardColor, 2, true,
            characterColliderScale);

        Rigidbody2D body = guardObject.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.freezeRotation = false;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        GuardAI guard = guardObject.AddComponent<GuardAI>();
        guard.Setup(player.transform, player, this, patrolPoints,
            guardSpeed, guardViewDistance, guardViewAngle, 1 << wallLayer);

        GuardVision vision = new GameObject("Red vision area").AddComponent<GuardVision>();
        vision.transform.SetParent(guardObject.transform, false);
        vision.Setup(guardViewDistance, guardViewAngle, 1 << wallLayer,
            guardVisionColor, guardVisionRayCount);
        guard.SetVision(vision);

        guards.Add(guard);
    }

    private void CreateKeycard()
    {
        GameObject keycard = CreateBox("Keycard", keycardPosition,
            new Vector2(0.55f, 0.4f), defaultSprite, keycardColor, 4, false);
        CircleCollider2D trigger = keycard.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.radius = 0.8f;
        missionItem = keycard.AddComponent<MissionItem>();
        missionItem.Setup(this);
    }

    private void CreateExit()
    {
        GameObject exitObject = CreateBox("Extraction", exitPosition,
            new Vector2(1.1f, 1.1f), defaultSprite, exitColor, 1, false);
        BoxCollider2D trigger = exitObject.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        exitObject.AddComponent<ExitZone>().Setup(this);
    }

    private void AddWall(string wallName, Vector2 position, Vector2 size, bool isCover = false)
    {
        Color color = isCover ? coverColor : wallColor;
        GameObject wall = CreateBox(wallName, position, size, defaultSprite, color, 3, true);
        wall.layer = wallLayer;
    }

    private GameObject CreateBox(string objectName, Vector2 position, Vector2 size,
        Sprite sprite, Color color, int sortingOrder, bool addBoxCollider,
        float colliderSizeScale = 1f)
    {
        GameObject createdObject = new GameObject(objectName);
        createdObject.transform.position = position;

        SpriteRenderer spriteRenderer = createdObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        spriteRenderer.color = color;
        spriteRenderer.sortingOrder = sortingOrder;

        Vector2 spriteSize = sprite.bounds.size;
        createdObject.transform.localScale = new Vector3(
            size.x / spriteSize.x, size.y / spriteSize.y, 1f);

        if (addBoxCollider)
        {
            BoxCollider2D collider = createdObject.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one * colliderSizeScale;
        }

        return createdObject;
    }

    private void CreateHud()
    {
        GameObject canvasObject = new GameObject("HUD");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.AddComponent<CanvasScaler>();
        canvasObject.AddComponent<GraphicRaycaster>();

        Font japaneseFont = Resources.Load<Font>("Fonts/NotoSansJP[wght]");
        if (japaneseFont == null)
        {
            Debug.LogError("日本語フォントが見つかりません: Assets/Resources/Fonts/NotoSansJP[wght].ttf");
        }
        else
        {
            hudFont = TMP_FontAsset.CreateFontAsset(
                japaneseFont, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
            if (hudFont == null)
            {
                Debug.LogError("日本語TMPフォントの生成に失敗しました。フォントのImport Settingsを確認してください。");
            }
        }

        if (hudFont == null)
        {
            hudFont = TMP_Settings.defaultFontAsset;
        }

        if (hudFont == null)
        {
            Debug.LogError("TMPの標準フォントが見つからないため、HUDを作成できません。");
            return;
        }

        TMP_Settings.defaultFontAsset = hudFont;

        TMP_Text objectiveText = CreateText(canvasObject.transform, "Objective",
            new Vector2(24f, -22f), new Vector2(900f, 44f), 28f);
        TMP_Text messageText = CreateText(canvasObject.transform, "Message",
            new Vector2(24f, -72f), new Vector2(1200f, 44f), 23f);
        TMP_Text resultText = CreateText(canvasObject.transform, "Result",
            Vector2.zero, new Vector2(800f, 150f), 72f);
        RectTransform resultRect = resultText.rectTransform;
        resultRect.anchorMin = new Vector2(0.5f, 0.5f);
        resultRect.anchorMax = new Vector2(0.5f, 0.5f);
        resultRect.pivot = new Vector2(0.5f, 0.5f);
        resultText.alignment = TextAlignmentOptions.Center;
        resultText.gameObject.SetActive(false);

        hud = canvasObject.AddComponent<StealthHud>();
        hud.Setup(objectiveText, messageText, resultText);
        hud.SetKeycardCollected(false);
    }

    private TMP_Text CreateText(Transform parent, string objectName, Vector2 position,
        Vector2 size, float fontSize)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = hudFont;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    public void CollectKeycard()
    {
        if (hasKeycard || gameEnded)
        {
            return;
        }

        hasKeycard = true;
        hud.SetKeycardCollected(true);
        hud.ShowMessage("カードを取得！青い回収地点へ向かおう");
    }

    public void TryExtract()
    {
        if (gameEnded)
        {
            return;
        }

        if (!hasKeycard)
        {
            hud.ShowMessage("回収地点: 先に黄色いカードを探そう");
            return;
        }

        EndMission("クリア");
    }

    public void SetAlerted()
    {
        if (gameEnded)
        {
            return;
        }

        isAlerted = true;
        alertTimeRemaining = AlertDuration;
        hud.SetAlert(true);
    }

    public void CatchPlayer()
    {
        if (gameEnded)
        {
            return;
        }

        EndMission("ゲームオーバー");
    }

    private void EndMission(string result)
    {
        if (gameEnded)
        {
            return;
        }

        gameEnded = true;
        player.enabled = false;
        foreach (GuardAI guard in guards)
        {
            guard.enabled = false;
        }

        hud.ShowResult(result);
        Time.timeScale = 0f;
    }

    private void RestartMission()
    {
        Time.timeScale = 1f;
        gameEnded = false;
        hasKeycard = false;
        isAlerted = false;
        alertTimeRemaining = 0f;

        player.enabled = true;
        player.ResetPosition(playerStartPosition);
        missionItem.ResetItem();

        foreach (GuardAI guard in guards)
        {
            guard.enabled = true;
            guard.ResetGuard();
        }

        hud.ResetResult();
        hud.SetAlert(false);
        hud.SetKeycardCollected(false);
    }
}
