// Flappy Falcon - Author: Abdulrahman Alkholaifi
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns top/bottom obstacle pairs at a fixed X with a configurable vertical gap,
/// then moves them left at GameManager.ObstacleSpeed. Recycles via Destroy when off-screen.
/// </summary>
public class ObstacleSpawner : MonoBehaviour
{
    [Header("Prefab")]
    public GameObject obstaclePrefab;

    [Header("Spawn geometry")]
    public float spawnX = 9f;
    public float despawnX = -11f;
    public float gapCenterMin = -1.5f;
    public float gapCenterMax =  1.5f;
    [Tooltip("Half-height of one obstacle sprite (used to push the pair apart by the gap value).")]
    public float obstacleHalfHeight = 2.5f;

    [Header("Phase 2 Coins")]
    public int minCoinsPerGap = 1;
    public int maxCoinsPerGap = 3;
    public float coinRadius = 0.25f;
    public float coinGapPadding = 0.45f;
    public float coinXJitter = 0.75f;

    private float timer = 0f;
    private readonly List<GameObject> active = new List<GameObject>();
    private Sprite coinSprite;

    public void ResetSpawner()
    {
        for (int i = active.Count - 1; i >= 0; i--)
            if (active[i]) Destroy(active[i]);
        active.Clear();
        timer = GameManager.SpawnInterval; // spawn one immediately
    }

    void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying()) return;

        // Move existing
        float dx = GameManager.ObstacleSpeed * Time.deltaTime;
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var go = active[i];
            if (go == null) { active.RemoveAt(i); continue; }
            go.transform.position += Vector3.left * dx;
            if (go.transform.position.x < despawnX)
            {
                Destroy(go);
                active.RemoveAt(i);
            }
        }

        // Spawn new pair
        timer += Time.deltaTime;
        if (timer >= GameManager.SpawnInterval)
        {
            timer = 0f;
            SpawnPair();
        }
    }

    void SpawnPair()
    {
        if (obstaclePrefab == null)
        {
            Debug.LogWarning("[ObstacleSpawner] obstaclePrefab is not assigned.");
            return;
        }

        float yCenter = Random.Range(gapCenterMin, gapCenterMax);
        float halfGap = GameManager.ObstacleGap * 0.5f;

        Vector3 topPos = new Vector3(spawnX, yCenter + halfGap + obstacleHalfHeight, 0f);
        Vector3 botPos = new Vector3(spawnX, yCenter - halfGap - obstacleHalfHeight, 0f);

        var top = Instantiate(obstaclePrefab, topPos, Quaternion.identity);
        var bot = Instantiate(obstaclePrefab, botPos, Quaternion.identity);
        top.name = "Obstacle_Top";
        bot.name = "Obstacle_Bot";
        EnsurePipeMarker(top);
        EnsurePipeMarker(bot);

        active.Add(top);
        active.Add(bot);

        CreatePassTrigger(yCenter);
        SpawnCoins(yCenter, halfGap);
    }

    void CreatePassTrigger(float yCenter)
    {
        var go = new GameObject("PipePassTrigger");
        go.transform.position = new Vector3(spawnX, yCenter, 0f);

        var trigger = go.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(0.35f, GameManager.ObstacleGap);

        go.AddComponent<PipePassTrigger>();
        active.Add(go);
    }

    void SpawnCoins(float yCenter, float halfGap)
    {
        int min = Mathf.Max(0, minCoinsPerGap);
        int max = Mathf.Max(min, maxCoinsPerGap);
        int count = Random.Range(min, max + 1);
        if (count == 0) return;

        float minY = yCenter - halfGap + coinGapPadding;
        float maxY = yCenter + halfGap - coinGapPadding;
        if (maxY < minY)
        {
            minY = yCenter;
            maxY = yCenter;
        }

        for (int i = 0; i < count; i++)
        {
            var coin = new GameObject("CollectibleCoin");
            float x = spawnX + Random.Range(-coinXJitter, coinXJitter);
            float y = Random.Range(minY, maxY);
            coin.transform.position = new Vector3(x, y, 0f);

            var sr = coin.AddComponent<SpriteRenderer>();
            sr.sprite = GetCoinSprite();
            sr.sortingOrder = 6;

            var collider = coin.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = coinRadius;

            coin.AddComponent<CoinPickup>();
            active.Add(coin);
        }
    }

    void EnsurePipeMarker(GameObject pipe)
    {
        if (pipe && pipe.GetComponent<PipeObstacle>() == null)
            pipe.AddComponent<PipeObstacle>();
    }

    Sprite GetCoinSprite()
    {
        if (coinSprite != null) return coinSprite;

        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var clear = new Color(0f, 0f, 0f, 0f);
        var center = new Vector2(size * 0.5f, size * 0.5f);
        float outer = size * 0.46f;
        float inner = size * 0.36f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                if (d > outer)
                {
                    tex.SetPixel(x, y, clear);
                }
                else if (d > inner)
                {
                    tex.SetPixel(x, y, new Color(0.95f, 0.55f, 0.02f, 1f));
                }
                else
                {
                    tex.SetPixel(x, y, new Color(1f, 0.86f, 0.12f, 1f));
                }
            }
        }

        tex.Apply();
        coinSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        coinSprite.name = "RuntimeCoinSprite";
        return coinSprite;
    }
}
