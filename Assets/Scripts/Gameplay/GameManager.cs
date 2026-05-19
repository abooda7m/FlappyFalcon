// Flappy Falcon - Author: Abdulrahman Alkholaifi
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Central game controller. Singleton. Owns level config, panel visibility,
/// and exposes button-callable methods (SetEasy / SetHard / StartGame / RestartGame).
/// All shared tunables are static so other scripts read them without a hard reference.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // ---- Static tunables (read by FalconController & ObstacleSpawner) ----
    public static float FalconGravity  = 1.5f;
    public static float JumpForce      = 5.5f;
    public static float ObstacleSpeed  = 2.5f;   // overwritten by SetEasy/SetHard
    public static float ObstacleGap    = 4.5f;
    public static float SpawnInterval  = 2.6f;

    [Header("UI Panels")]
    public GameObject startMenuPanel;
    public GameObject gameOverPanel;
    public GameObject hud;

    [Header("UI Labels")]
    public Text levelLabel;

    [Header("Phase 2 HUD")]
    public Text liveProgressLabel;
    public Text scoreLabel;
    public Text bestScoreLabel;
    public Text pipeScoreLabel;
    public Text coinScoreLabel;
    public Text timerLabel;
    public Text powerLabel;
    public Text shieldLabel;
    public Image powerFillImage;
    public Text powerBarValueLabel;
    public Text finalScoreLabel;
    public Text gameOverTitleLabel;

    [Header("Phase 2 Shop")]
    public GameObject shopPanel;
    public Text selectedCharacterLabel;
    public Text menuBestScoreLabel;
    public Sprite[] characterSprites;
    public Color[] characterColors;

    [Header("Phase 2 Rules")]
    [Tooltip("Assignment asks for a timed finish of 1 minute or less.")]
    public float gameDurationSeconds = 60f;
    public float pipeDamagePercent = 5f;
    public int shieldCoinThreshold = 10;
    public float shieldDurationSeconds = 6f;

    [Header("Scene refs")]
    public GameObject falcon;
    public ObstacleSpawner spawner;

    private bool isPlaying = false;
    private int passedPipeCount = 0;
    private int collectedCoinCount = 0;
    private int bestScore = 0;
    private int bestPipeCount = 0;
    private int bestCoinCount = 0;
    private float currentPowerPercent = 100f;
    private float elapsedGameTime = 0f;
    private float shieldRemaining = 0f;
    private int nextShieldAward = 10;
    private int selectedCharacterIndex = 0;
    private Sprite baseCharacterSprite;
    private Sprite shieldSprite;
    private GameObject shieldVisual;
    private RectTransform powerFillRect;
    private readonly List<Button> shopButtons = new List<Button>();

    private static readonly string[] CharacterNames =
    {
        "Original Falcon",
        "Blue Falcon",
        "Red Falcon",
        "Green Falcon"
    };

    private static readonly Color[] DefaultCharacterColors =
    {
        new Color(1.00f, 1.00f, 1.00f),
        new Color(0.35f, 0.75f, 1.00f),
        new Color(1.00f, 0.32f, 0.22f),
        new Color(0.38f, 1.00f, 0.42f)
    };

    private const string BestScoreKey = "FlappyFalcon.BestScore";
    private const string BestPipeKey = "FlappyFalcon.BestPipes";
    private const string BestCoinKey = "FlappyFalcon.BestCoins";

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        // CRITICAL: if previous run paused via Time.timeScale = 0,
        // a scene reload would otherwise leave the game frozen.
        Time.timeScale = 1f;

        AutoWireSceneReferences();
        SetEasy();          // default difficulty
        LoadBestProgress();
        EnsurePhaseTwoUi();
        LoadSelectedCharacter();
        ApplySelectedCharacter();
        ShowStartMenu();
    }

    void Update()
    {
        if (!isPlaying) return;

        elapsedGameTime += Time.deltaTime;
        if (shieldRemaining > 0f)
            shieldRemaining = Mathf.Max(0f, shieldRemaining - Time.deltaTime);

        if (elapsedGameTime >= gameDurationSeconds)
        {
            FinishGame("YOU WIN");
            return;
        }

        UpdateHud();
    }

    // ---------- State transitions ----------

    public void ShowStartMenu()
    {
        SafeSet(startMenuPanel, true);
        SafeSet(gameOverPanel, false);
        SafeSet(hud, false);
        SafeSet(shopPanel, false);
        SafeSet(falcon, false);
        SafeSet(shieldVisual, false);
        if (spawner) spawner.gameObject.SetActive(false);
        isPlaying = false;
        UpdateShopUi();
    }

    public void StartGame()
    {
        ResetRunState();
        SafeSet(startMenuPanel, false);
        SafeSet(gameOverPanel, false);
        SafeSet(shopPanel, false);
        SafeSet(hud, true);

        if (falcon)
        {
            ApplySelectedCharacter();
            falcon.SetActive(true);
            falcon.transform.position = new Vector3(-3f, 0f, 0f);
            falcon.transform.rotation = Quaternion.identity;
            var rb = falcon.GetComponent<Rigidbody2D>();
            if (rb)
            {
                rb.gravityScale = FalconGravity;
                #if UNITY_6000_0_OR_NEWER
                rb.linearVelocity = Vector2.zero;
                #else
                rb.velocity = Vector2.zero;
                #endif
            }

            var controller = falcon.GetComponent<FalconController>();
            if (controller) controller.ResetForNewGame();
        }

        if (spawner)
        {
            spawner.gameObject.SetActive(true);
            spawner.ResetSpawner();
        }

        Time.timeScale = 1f;
        isPlaying = true;
        UpdateHud();
    }

    public void GameOver()
    {
        FinishGame("GAME OVER");
    }

    public void RestartGame()
    {
        // Always restore time before scene reload
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // ---------- Difficulty ----------

    public void SetEasy()
    {
        ObstacleSpeed   = 2.2f;
        ObstacleGap     = 4.5f;
        SpawnInterval   = 2.8f;
        if (levelLabel) levelLabel.text = "Level: Easy";
    }

    public void SetHard()
    {
        ObstacleSpeed   = 4.5f;
        ObstacleGap     = 2.6f;
        SpawnInterval   = 1.5f;
        if (levelLabel) levelLabel.text = "Level: Hard";
    }

    // ---------- Helpers ----------

    public bool IsPlaying() => isPlaying;

    public bool IsShieldActive() => shieldRemaining > 0f;

    void AutoWireSceneReferences()
    {
        if (!startMenuPanel)
            startMenuPanel = FindSceneObject("StartMenuPanel");

        if (!gameOverPanel)
            gameOverPanel = FindSceneObject("GameOverPanel");

        if (!hud)
            hud = FindSceneObject("HUD");

        if (!levelLabel && hud)
            levelLabel = FindText(hud.transform, "LevelLabel");

        if (!falcon)
            falcon = FindSceneObject("Falcon");

        if (!spawner)
        {
            var spawnerObject = FindSceneObject("ObstacleSpawner");
            if (spawnerObject)
                spawner = spawnerObject.GetComponent<ObstacleSpawner>();
        }
    }

    public void RegisterPipePassed()
    {
        if (!isPlaying) return;
        passedPipeCount++;
        SaveBestProgressIfNeeded();
        UpdateHud();
    }

    public void CollectCoin()
    {
        if (!isPlaying) return;

        collectedCoinCount++;

        if (shieldCoinThreshold > 0 && collectedCoinCount >= nextShieldAward)
        {
            ActivateShield();
            nextShieldAward += shieldCoinThreshold;
        }

        SaveBestProgressIfNeeded();
        UpdateHud();
    }

    /// <summary>
    /// Returns true when the hit ended the game.
    /// </summary>
    public bool ApplyPipeHit()
    {
        return ApplyPowerDamage();
    }

    public bool ApplyPowerDamage()
    {
        if (!isPlaying) return false;

        if (IsShieldActive())
        {
            UpdateHud();
            return false;
        }

        currentPowerPercent = Mathf.Max(0f, currentPowerPercent - pipeDamagePercent);
        UpdateHud();

        if (currentPowerPercent <= 0f)
        {
            FinishGame("POWER EMPTY");
            return true;
        }

        return false;
    }

    public void OpenShop()
    {
        SafeSet(shopPanel, true);
        UpdateShopUi();
    }

    public void CloseShop()
    {
        SafeSet(shopPanel, false);
    }

    public void SelectCharacter(int index)
    {
        selectedCharacterIndex = Mathf.Clamp(index, 0, CharacterNames.Length - 1);
        PlayerPrefs.SetInt("FlappyFalcon.SelectedCharacter", selectedCharacterIndex);
        PlayerPrefs.Save();
        ApplySelectedCharacter();
        UpdateShopUi();
    }

    void ResetRunState()
    {
        passedPipeCount = 0;
        collectedCoinCount = 0;
        currentPowerPercent = 100f;
        elapsedGameTime = 0f;
        shieldRemaining = 0f;
        nextShieldAward = Mathf.Max(1, shieldCoinThreshold);
        SafeSet(shieldVisual, false);
    }

    void FinishGame(string title)
    {
        if (!isPlaying) return;

        SaveBestProgressIfNeeded();
        isPlaying = false;
        Time.timeScale = 0f;
        SafeSet(hud, false);
        SafeSet(shopPanel, false);
        SafeSet(gameOverPanel, true);

        if (gameOverTitleLabel) gameOverTitleLabel.text = title;
        if (finalScoreLabel)
        {
            finalScoreLabel.text =
                "Score: " + CurrentScore() +
                "\nPipes Passed: " + passedPipeCount +
                "\nCoins Collected: " + collectedCoinCount +
                "\nBest Score: " + bestScore +
                "\nBest Pipes: " + bestPipeCount +
                "\nBest Coins: " + bestCoinCount +
                "\nPower Remaining: " + Mathf.CeilToInt(currentPowerPercent) + "%";
        }
    }

    void ActivateShield()
    {
        shieldRemaining = Mathf.Max(shieldRemaining, shieldDurationSeconds);
    }

    void UpdateHud()
    {
        float remaining = Mathf.Max(0f, gameDurationSeconds - elapsedGameTime);
        int remainingSeconds = Mathf.CeilToInt(remaining);

        string progressText =
            "Time: " + remainingSeconds + "s" +
            "   Score: " + CurrentScore() +
            "   Best: " + Mathf.Max(bestScore, CurrentScore()) +
            "   Pipes: " + passedPipeCount +
            "   Coins: " + collectedCoinCount;

        if (liveProgressLabel) liveProgressLabel.text = progressText;
        if (scoreLabel) scoreLabel.text = "Score: " + CurrentScore();
        if (bestScoreLabel) bestScoreLabel.text = "Best: " + Mathf.Max(bestScore, CurrentScore());
        if (pipeScoreLabel) pipeScoreLabel.text = "Pipes: " + passedPipeCount;
        if (coinScoreLabel) coinScoreLabel.text = "Coins: " + collectedCoinCount;

        if (timerLabel) timerLabel.text = "TIME: " + remainingSeconds + "s";

        string powerText = "Power: " + Mathf.CeilToInt(currentPowerPercent) + "%";
        if (powerLabel) powerLabel.text = powerText;
        if (powerBarValueLabel) powerBarValueLabel.text = powerText;
        UpdatePowerBarFill();
        SafeSet(shieldVisual, IsShieldActive());

        if (shieldLabel)
        {
            shieldLabel.text = IsShieldActive()
                ? "Shield: " + Mathf.CeilToInt(shieldRemaining) + "s"
                : "Shield: Ready at " + nextShieldAward + " coins";
        }
    }

    int CurrentScore()
    {
        return passedPipeCount + collectedCoinCount;
    }

    void LoadBestProgress()
    {
        bestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
        bestPipeCount = PlayerPrefs.GetInt(BestPipeKey, 0);
        bestCoinCount = PlayerPrefs.GetInt(BestCoinKey, 0);
    }

    void SaveBestProgressIfNeeded()
    {
        int score = CurrentScore();
        if (score <= bestScore) return;

        bestScore = score;
        bestPipeCount = passedPipeCount;
        bestCoinCount = collectedCoinCount;
        PlayerPrefs.SetInt(BestScoreKey, bestScore);
        PlayerPrefs.SetInt(BestPipeKey, bestPipeCount);
        PlayerPrefs.SetInt(BestCoinKey, bestCoinCount);
        PlayerPrefs.Save();
    }

    void LoadSelectedCharacter()
    {
        selectedCharacterIndex = Mathf.Clamp(
            PlayerPrefs.GetInt("FlappyFalcon.SelectedCharacter", 0),
            0,
            CharacterNames.Length - 1);
    }

    void ApplySelectedCharacter()
    {
        var sr = falcon ? falcon.GetComponent<SpriteRenderer>() : null;
        if (sr == null) return;

        if (baseCharacterSprite == null) baseCharacterSprite = sr.sprite;
        sr.sprite = GetCharacterSprite(selectedCharacterIndex);
        sr.color = GetCharacterColor(selectedCharacterIndex);
    }

    Sprite GetCharacterSprite(int index)
    {
        if (characterSprites != null &&
            index >= 0 &&
            index < characterSprites.Length &&
            characterSprites[index] != null)
        {
            return characterSprites[index];
        }

        return baseCharacterSprite;
    }

    Color GetCharacterColor(int index)
    {
        if (characterColors != null && index >= 0 && index < characterColors.Length)
            return characterColors[index];

        if (index >= 0 && index < DefaultCharacterColors.Length)
            return DefaultCharacterColors[index];

        return Color.white;
    }

    void EnsurePhaseTwoUi()
    {
        EnsureConfigDefaults();
        CacheBaseCharacterSprite();
        EnsureShieldVisual();

        if (hud)
            EnsureHudUi(hud.transform);

        if (gameOverPanel)
            EnsureGameOverUi(gameOverPanel.transform);

        if (startMenuPanel)
            EnsureShopUi(startMenuPanel.transform);

        UpdateHud();
    }

    void EnsureConfigDefaults()
    {
        if (gameDurationSeconds <= 0f || gameDurationSeconds > 60f) gameDurationSeconds = 60f;
        if (pipeDamagePercent <= 0f) pipeDamagePercent = 5f;
        if (shieldCoinThreshold <= 0) shieldCoinThreshold = 10;
        if (shieldDurationSeconds <= 0f) shieldDurationSeconds = 6f;
        if (characterColors == null || characterColors.Length < CharacterNames.Length)
            characterColors = (Color[])DefaultCharacterColors.Clone();
        nextShieldAward = Mathf.Max(1, shieldCoinThreshold);
    }

    void EnsureHudUi(Transform hudTransform)
    {
        liveProgressLabel = liveProgressLabel ? liveProgressLabel : FindText(hudTransform, "LiveProgressLabel");
        if (!liveProgressLabel)
            liveProgressLabel = CreateText(hudTransform, "LiveProgressLabel", "Time: 60s   Score: 0   Best: 0   Pipes: 0   Coins: 0", 32,
                new Vector2(0f, -238f), new Vector2(1100f, 46f), TextAnchor.UpperCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        liveProgressLabel.fontStyle = FontStyle.Bold;
        liveProgressLabel.color = Color.white;
        EnsureTextOutline(liveProgressLabel.gameObject, Color.black, new Vector2(2f, -2f));

        scoreLabel = scoreLabel ? scoreLabel : FindText(hudTransform, "ScoreLabel");
        if (!scoreLabel)
            scoreLabel = CreateText(hudTransform, "ScoreLabel", "Score: 0", 34,
                new Vector2(20f, -20f), new Vector2(360f, 48f), TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f));

        bestScoreLabel = bestScoreLabel ? bestScoreLabel : FindText(hudTransform, "BestScoreLabel");
        if (!bestScoreLabel)
            bestScoreLabel = CreateText(hudTransform, "BestScoreLabel", "Best: 0", 32,
                new Vector2(20f, -68f), new Vector2(360f, 48f), TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f));

        pipeScoreLabel = pipeScoreLabel ? pipeScoreLabel : FindText(hudTransform, "PipeScoreLabel");
        if (!pipeScoreLabel)
            pipeScoreLabel = CreateText(hudTransform, "PipeScoreLabel", "Pipes: 0", 34,
                new Vector2(20f, -116f), new Vector2(320f, 48f), TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f));

        coinScoreLabel = coinScoreLabel ? coinScoreLabel : FindText(hudTransform, "CoinScoreLabel");
        if (!coinScoreLabel)
            coinScoreLabel = CreateText(hudTransform, "CoinScoreLabel", "Coins: 0", 34,
                new Vector2(20f, -164f), new Vector2(320f, 48f), TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f));

        if (levelLabel)
        {
            var rt = levelLabel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(20f, -212f);
            rt.sizeDelta = new Vector2(320f, 42f);
            levelLabel.fontSize = 28;
            levelLabel.alignment = TextAnchor.UpperLeft;
        }

        timerLabel = timerLabel ? timerLabel : FindText(hudTransform, "TimerLabel");
        if (!timerLabel)
            timerLabel = CreateText(hudTransform, "TimerLabel", "TIME: 60s", 38,
                new Vector2(0f, -24f), new Vector2(420f, 60f), TextAnchor.UpperCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        timerLabel.fontSize = 52;
        timerLabel.fontStyle = FontStyle.Bold;
        timerLabel.color = new Color(1f, 0.95f, 0.18f, 1f);
        EnsureTextOutline(timerLabel.gameObject, Color.black, new Vector2(3f, -3f));

        powerLabel = powerLabel ? powerLabel : FindText(hudTransform, "PowerLabel");
        if (!powerLabel)
            powerLabel = CreateText(hudTransform, "PowerLabel", "Power: 100%", 28,
                new Vector2(-34f, -22f), new Vector2(360f, 44f), TextAnchor.UpperRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f));

        shieldLabel = shieldLabel ? shieldLabel : FindText(hudTransform, "ShieldLabel");
        if (!shieldLabel)
            shieldLabel = CreateText(hudTransform, "ShieldLabel", "Shield: Ready at 10 coins", 24,
                new Vector2(-34f, -104f), new Vector2(430f, 44f), TextAnchor.UpperRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f));

        powerFillImage = powerFillImage ? powerFillImage : FindImage(hudTransform, "PowerFill");
        if (!powerFillImage)
            powerFillImage = CreatePowerBar(hudTransform);
        powerFillRect = powerFillImage.GetComponent<RectTransform>();

        powerBarValueLabel = powerBarValueLabel ? powerBarValueLabel : FindText(hudTransform, "PowerBarValueLabel");
        if (!powerBarValueLabel)
            powerBarValueLabel = CreatePowerBarValueLabel(powerFillImage.transform.parent);

        LayoutPowerAndShieldHud(hudTransform);
        UpdatePowerBarFill();
    }

    void EnsureGameOverUi(Transform panelTransform)
    {
        gameOverTitleLabel = gameOverTitleLabel ? gameOverTitleLabel : FindText(panelTransform, "GameOverText");
        if (gameOverTitleLabel)
        {
            var titleRT = gameOverTitleLabel.GetComponent<RectTransform>();
            titleRT.anchoredPosition = new Vector2(0f, 190f);
            titleRT.sizeDelta = new Vector2(1200f, 130f);
        }

        finalScoreLabel = finalScoreLabel ? finalScoreLabel : FindText(panelTransform, "FinalScoreLabel");
        if (!finalScoreLabel)
            finalScoreLabel = CreateText(panelTransform, "FinalScoreLabel",
                "Pipes Passed: 0\nCoins Collected: 0\nPower Remaining: 100%",
                38, new Vector2(0f, -15f), new Vector2(820f, 180f), TextAnchor.MiddleCenter);

        var restartButton = FindChild(panelTransform, "RestartButton");
        if (restartButton)
            restartButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -230f);
    }

    void EnsureShopUi(Transform startTransform)
    {
        selectedCharacterLabel = selectedCharacterLabel ? selectedCharacterLabel : FindText(startTransform, "SelectedCharacterLabel");
        if (!selectedCharacterLabel)
            selectedCharacterLabel = CreateText(startTransform, "SelectedCharacterLabel", "Falcon Color: Original Falcon", 28,
                new Vector2(0f, -355f), new Vector2(620f, 50f), TextAnchor.MiddleCenter);

        menuBestScoreLabel = menuBestScoreLabel ? menuBestScoreLabel : FindText(startTransform, "MenuBestScoreLabel");
        if (!menuBestScoreLabel)
            menuBestScoreLabel = CreateText(startTransform, "MenuBestScoreLabel", "Best Score: 0", 30,
                new Vector2(0f, -410f), new Vector2(620f, 50f), TextAnchor.MiddleCenter);

        var shopButtonTransform = FindChild(startTransform, "ShopButton");
        Button shopButton;
        if (shopButtonTransform == null)
        {
            shopButton = CreateButton(startTransform, "ShopButton", "Shop", new Vector2(350f, -260f), new Vector2(240f, 90f), OpenShop);
        }
        else
        {
            shopButton = shopButtonTransform.GetComponent<Button>();
        }

        ConfigureShopButton(shopButton);

        if (!shopPanel)
            shopPanel = FindChild(startTransform, "ShopPanel")?.gameObject;

        if (!shopPanel)
        {
            shopPanel = CreatePanel(startTransform, "ShopPanel", new Color(0f, 0f, 0f, 0.86f));
            CreateText(shopPanel.transform, "ShopTitle", "Choose Falcon Color", 58,
                new Vector2(0f, 260f), new Vector2(900f, 100f), TextAnchor.MiddleCenter);

            float[] xs = { -480f, -160f, 160f, 480f };
            for (int i = 0; i < CharacterNames.Length; i++)
            {
                int index = i;
                var button = CreateButton(shopPanel.transform, "CharacterButton" + i, CharacterNames[i],
                    new Vector2(xs[i], 35f), new Vector2(240f, 250f), () => SelectCharacter(index));
                shopButtons.Add(button);

                var preview = CreateImage(button.transform, "Preview", GetCharacterSprite(i),
                    new Vector2(0f, 40f), new Vector2(110f, 110f));
                preview.color = GetCharacterColor(i);

                var swatch = CreateImage(button.transform, "ColorSwatch", null,
                    new Vector2(0f, -34f), new Vector2(120f, 28f));
                swatch.color = GetCharacterColor(i);

                var label = FindText(button.transform, "Text");
                if (label)
                {
                    var rt = label.GetComponent<RectTransform>();
                    rt.anchoredPosition = new Vector2(0f, -88f);
                    rt.sizeDelta = new Vector2(220f, 60f);
                    label.fontSize = 24;
                }
            }

            CreateButton(shopPanel.transform, "CloseShopButton", "Back", new Vector2(0f, -270f), new Vector2(240f, 70f), CloseShop);
            shopPanel.SetActive(false);
        }
        else
        {
            shopButtons.Clear();
            foreach (var button in shopPanel.GetComponentsInChildren<Button>(true))
                if (button.name.StartsWith("CharacterButton"))
                    shopButtons.Add(button);
        }
    }

    void UpdateShopUi()
    {
        if (selectedCharacterLabel)
            selectedCharacterLabel.text = "Falcon Color: " + CharacterNames[selectedCharacterIndex];

        if (menuBestScoreLabel)
        {
            menuBestScoreLabel.text = "Best Score: " + bestScore +
                "  (Pipes " + bestPipeCount + ", Coins " + bestCoinCount + ")";
        }

        for (int i = 0; i < shopButtons.Count; i++)
        {
            var colors = shopButtons[i].colors;
            colors.normalColor = i == selectedCharacterIndex ? new Color(1f, 0.90f, 0.35f) : Color.white;
            colors.highlightedColor = new Color(1f, 0.95f, 0.55f);
            shopButtons[i].colors = colors;
        }
    }

    void ConfigureShopButton(Button shopButton)
    {
        if (!shopButton) return;

        var rt = shopButton.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(350f, -260f);
        rt.sizeDelta = new Vector2(240f, 90f);

        var label = shopButton.GetComponentInChildren<Text>(true);
        if (label)
        {
            label.text = "SHOP";
            label.fontSize = 34;
        }

        shopButton.onClick.RemoveAllListeners();
        shopButton.onClick.AddListener(OpenShop);
    }

    void CacheBaseCharacterSprite()
    {
        if (baseCharacterSprite != null) return;

        var sr = falcon ? falcon.GetComponent<SpriteRenderer>() : null;
        if (sr) baseCharacterSprite = sr.sprite;
    }

    void EnsureShieldVisual()
    {
        if (!falcon) return;

        var existing = FindChild(falcon.transform, "ShieldVisual");
        if (existing)
        {
            shieldVisual = existing.gameObject;
            return;
        }

        shieldVisual = new GameObject("ShieldVisual");
        shieldVisual.transform.SetParent(falcon.transform, false);
        shieldVisual.transform.localScale = new Vector3(1.55f, 1.55f, 1f);

        var sr = shieldVisual.AddComponent<SpriteRenderer>();
        sr.sprite = GetShieldSprite();
        sr.color = new Color(0.35f, 0.85f, 1f, 0.55f);
        sr.sortingOrder = 7;

        shieldVisual.SetActive(false);
    }

    Sprite GetShieldSprite()
    {
        if (shieldSprite != null) return shieldSprite;

        const int size = 96;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var clear = new Color(0f, 0f, 0f, 0f);
        var center = new Vector2(size * 0.5f, size * 0.5f);
        float outer = size * 0.47f;
        float inner = size * 0.36f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                tex.SetPixel(x, y, d <= outer && d >= inner ? Color.white : clear);
            }
        }

        tex.Apply();
        shieldSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        shieldSprite.name = "RuntimeShieldSprite";
        return shieldSprite;
    }

    Image CreatePowerBar(Transform parent)
    {
        var bgGO = new GameObject("PowerBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgGO.transform.SetParent(parent, false);
        var bg = bgGO.GetComponent<Image>();
        bg.color = new Color(0.12f, 0.08f, 0.08f, 0.85f);

        var fillGO = new GameObject("PowerFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fillGO.transform.SetParent(bgGO.transform, false);
        var fillRT = fillGO.GetComponent<RectTransform>();
        fillRT.anchorMin = Vector2.zero;
        fillRT.anchorMax = Vector2.one;
        fillRT.offsetMin = new Vector2(4f, 4f);
        fillRT.offsetMax = new Vector2(-4f, -4f);
        var fill = fillGO.GetComponent<Image>();
        fill.color = new Color(1f, 0.18f, 0.10f, 1f);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 1f;
        return fill;
    }

    Text CreatePowerBarValueLabel(Transform powerBarTransform)
    {
        var text = CreateText(powerBarTransform, "PowerBarValueLabel", "Power: 100%", 24,
            Vector2.zero, new Vector2(420f, 34f), TextAnchor.MiddleCenter);
        text.color = Color.white;

        var rt = text.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return text;
    }

    void UpdatePowerBarFill()
    {
        if (!powerFillImage) return;

        if (!powerFillRect)
            powerFillRect = powerFillImage.GetComponent<RectTransform>();

        float percent = Mathf.Clamp01(currentPowerPercent / 100f);
        powerFillImage.fillAmount = percent;

        if (powerFillRect)
        {
            powerFillRect.anchorMin = Vector2.zero;
            powerFillRect.anchorMax = new Vector2(percent, 1f);
            powerFillRect.offsetMin = new Vector2(4f, 4f);
            powerFillRect.offsetMax = new Vector2(-4f, -4f);
        }
    }

    void LayoutPowerAndShieldHud(Transform hudTransform)
    {
        if (timerLabel)
        {
            var rt = timerLabel.GetComponent<RectTransform>();
            SetTopCenter(rt, new Vector2(0f, -34f), new Vector2(520f, 58f));
            timerLabel.alignment = TextAnchor.UpperCenter;
        }

        if (powerLabel)
        {
            var rt = powerLabel.GetComponent<RectTransform>();
            SetTopCenter(rt, new Vector2(0f, -100f), new Vector2(420f, 34f));
            powerLabel.alignment = TextAnchor.UpperCenter;
        }

        var powerBar = FindChild(hudTransform, "PowerBar");
        if (powerBar)
            SetTopCenter(powerBar.GetComponent<RectTransform>(), new Vector2(0f, -138f), new Vector2(420f, 34f));

        if (shieldLabel)
        {
            var rt = shieldLabel.GetComponent<RectTransform>();
            SetTopCenter(rt, new Vector2(0f, -180f), new Vector2(520f, 34f));
            shieldLabel.alignment = TextAnchor.UpperCenter;
        }

        if (liveProgressLabel)
        {
            var rt = liveProgressLabel.GetComponent<RectTransform>();
            SetTopCenter(rt, new Vector2(0f, -238f), new Vector2(1100f, 46f));
            liveProgressLabel.alignment = TextAnchor.UpperCenter;
        }

    }

    void EnsureTextOutline(GameObject go, Color color, Vector2 effectDistance)
    {
        if (!go) return;

        var outline = go.GetComponent<Outline>();
        if (!outline)
            outline = go.AddComponent<Outline>();

        outline.effectColor = color;
        outline.effectDistance = effectDistance;
    }

    void SetTopCenter(RectTransform rt, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        if (!rt) return;

        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = sizeDelta;
    }

    GameObject CreatePanel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        StretchFull(go.GetComponent<RectTransform>());
        go.GetComponent<Image>().color = color;
        return go;
    }

    Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var img = go.GetComponent<Image>();
        img.color = Color.white;

        var button = go.GetComponent<Button>();
        button.targetGraphic = img;
        button.onClick.AddListener(onClick);

        CreateText(go.transform, "Text", label, 30, Vector2.zero, size, TextAnchor.MiddleCenter);
        return button;
    }

    Image CreateImage(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        return img;
    }

    Text CreateText(Transform parent, string name, string content, int size,
                    Vector2 anchoredPos, Vector2 sizeDelta,
                    TextAnchor align = TextAnchor.MiddleCenter,
                    Vector2? anchorMin = null, Vector2? anchorMax = null)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        if (anchorMin.HasValue && anchorMax.HasValue)
        {
            rt.anchorMin = anchorMin.Value;
            rt.anchorMax = anchorMax.Value;
            rt.pivot = new Vector2(anchorMin.Value.x, anchorMax.Value.y);
        }
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        var text = go.AddComponent<Text>();
        text.text = content;
        text.fontSize = size;
        text.alignment = align;
        text.color = Color.white;
        text.font = LoadDefaultFont();
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    static Font LoadDefaultFont()
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return font;
    }

    static Transform FindChild(Transform root, string name)
    {
        if (!root) return null;
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == name)
                return child;
        return null;
    }

    static Text FindText(Transform root, string name)
    {
        var child = FindChild(root, name);
        return child ? child.GetComponent<Text>() : null;
    }

    static Image FindImage(Transform root, string name)
    {
        var child = FindChild(root, name);
        return child ? child.GetComponent<Image>() : null;
    }

    static GameObject FindSceneObject(string name)
    {
        foreach (var transform in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (transform.name == name &&
                transform.gameObject.scene == SceneManager.GetActiveScene())
            {
                return transform.gameObject;
            }
        }

        return null;
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void SafeSet(GameObject go, bool active)
    {
        if (go && go.activeSelf != active) go.SetActive(active);
    }
}
