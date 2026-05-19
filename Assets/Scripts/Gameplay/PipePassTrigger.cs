// Flappy Falcon - scores a pipe once the player passes through it
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PipePassTrigger : MonoBehaviour
{
    private bool scored = false;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (scored || !other.GetComponent<FalconController>()) return;

        scored = true;
        if (GameManager.Instance)
            GameManager.Instance.RegisterPipePassed();

        Destroy(gameObject);
    }
}
