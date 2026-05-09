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

    private float timer = 0f;
    private readonly List<GameObject> active = new List<GameObject>();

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

        active.Add(top);
        active.Add(bot);
    }
}
