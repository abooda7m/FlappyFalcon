// Flappy Falcon - Author: Abdulrahman Alkholaifi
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

    // ---- Static tunables (read by FishController & ObstacleSpawner) ----
    public static float FishGravity    = 1.5f;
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

    [Header("Scene refs")]
    public GameObject fish;
    public ObstacleSpawner spawner;

    private bool isPlaying = false;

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

        SetEasy();          // default difficulty
        ShowStartMenu();
    }

    // ---------- State transitions ----------

    public void ShowStartMenu()
    {
        SafeSet(startMenuPanel, true);
        SafeSet(gameOverPanel, false);
        SafeSet(hud, false);
        SafeSet(fish, false);
        if (spawner) spawner.gameObject.SetActive(false);
        isPlaying = false;
    }

    public void StartGame()
    {
        SafeSet(startMenuPanel, false);
        SafeSet(gameOverPanel, false);
        SafeSet(hud, true);

        if (fish)
        {
            fish.SetActive(true);
            fish.transform.position = new Vector3(-3f, 0f, 0f);
            fish.transform.rotation = Quaternion.identity;
            var rb = fish.GetComponent<Rigidbody2D>();
            if (rb)
            {
                rb.gravityScale = FishGravity;
                #if UNITY_6000_0_OR_NEWER
                rb.linearVelocity = Vector2.zero;
                #else
                rb.velocity = Vector2.zero;
                #endif
            }
        }

        if (spawner)
        {
            spawner.gameObject.SetActive(true);
            spawner.ResetSpawner();
        }

        Time.timeScale = 1f;
        isPlaying = true;
    }

    public void GameOver()
    {
        if (!isPlaying) return;
        isPlaying = false;
        Time.timeScale = 0f;
        SafeSet(gameOverPanel, true);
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

    static void SafeSet(GameObject go, bool active)
    {
        if (go && go.activeSelf != active) go.SetActive(active);
    }
}
