// Flappy Falcon - Author: Abdulrahman Alkholaifi
using UnityEngine;

/// <summary>
/// The fish. Reads input (Space / Mouse / Touch), applies an upward impulse,
/// and on first collision plays the collision SFX then notifies GameManager.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(Collider2D))]
public class FishController : MonoBehaviour
{
    [Header("Audio")]
    public AudioClip collisionSound;
    public AudioClip flapSound;

    [Header("Visual feedback")]
    [Tooltip("How strongly the fish tilts based on vertical velocity.")]
    public float tiltMultiplier = 5f;
    public float maxTilt = 45f;

    private Rigidbody2D rb;
    private AudioSource audioSource;
    private bool isDead = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
    }

    void Start()
    {
        // Safety in case fish is enabled before GameManager Start() runs
        Time.timeScale = 1f;
        rb.gravityScale = GameManager.FishGravity;
        isDead = false;
    }

    void Update()
    {
        if (isDead) return;
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying()) return;

        if (Input.GetKeyDown(KeyCode.Space) ||
            Input.GetMouseButtonDown(0) ||
            (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began))
        {
            Flap();
        }

        // Tilt for visual juice
        #if UNITY_6000_0_OR_NEWER
        float vy = rb.linearVelocity.y;
        #else
        float vy = rb.velocity.y;
        #endif
        float angle = Mathf.Clamp(vy * tiltMultiplier, -maxTilt, maxTilt);
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    void Flap()
    {
        #if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, GameManager.JumpForce);
        #else
        rb.velocity = new Vector2(rb.velocity.x, GameManager.JumpForce);
        #endif

        if (flapSound) audioSource.PlayOneShot(flapSound, 0.4f);
    }

    void OnCollisionEnter2D(Collision2D collision) => Die();

    void Die()
    {
        if (isDead) return;
        isDead = true;

        if (collisionSound) audioSource.PlayOneShot(collisionSound);

        // Wait a hair so the SFX is audible before time freezes
        Invoke(nameof(NotifyGameOver), 0.25f);
    }

    void NotifyGameOver()
    {
        if (GameManager.Instance) GameManager.Instance.GameOver();
    }
}
