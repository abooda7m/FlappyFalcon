// Flappy Falcon - Phase 2 collectible coin
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class CoinPickup : MonoBehaviour
{
    private bool collected = false;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.GetComponent<FalconController>()) return;

        collected = true;
        if (GameManager.Instance)
            GameManager.Instance.CollectCoin();

        Destroy(gameObject);
    }
}
