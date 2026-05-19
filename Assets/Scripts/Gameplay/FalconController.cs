// Flappy Falcon - Author: Abdulrahman Alkholaifi
using UnityEngine;

/// <summary>
/// The falcon. Reads input (Space / Mouse / Touch), applies an upward impulse,
/// and delegates pipe/boundary power damage plus shield survival to GameManager.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(Collider2D))]
public class FalconController : MonoBehaviour
{
    [Header("Audio")]
    public AudioClip collisionSound;
    public AudioClip flapSound;
    public float flapVolume = 0.45f;

    [Header("Visual feedback")]
    [Tooltip("How strongly the falcon tilts based on vertical velocity.")]
    public float tiltMultiplier = 5f;
    public float maxTilt = 45f;

    [Header("Phase 2")]
    [Tooltip("Prevents one pipe contact from draining power many times instantly.")]
    public float pipeHitCooldown = 0.45f;
    public float hitBounceForce = 3.5f;

    private Rigidbody2D rb;
    private AudioSource audioSource;
    private bool isDead = false;
    private float nextHazardHitTime = 0f;
    private AudioClip generatedFlapSound;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        generatedFlapSound = CreateFallbackFlapSound();
    }

    void Start()
    {
        // Safety in case falcon is enabled before GameManager Start() runs
        Time.timeScale = 1f;
        rb.gravityScale = GameManager.FalconGravity;
        isDead = false;
    }

    public void ResetForNewGame()
    {
        isDead = false;
        nextHazardHitTime = 0f;
        rb.gravityScale = GameManager.FalconGravity;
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

        var clip = flapSound ? flapSound : generatedFlapSound;
        if (clip) audioSource.PlayOneShot(clip, flapVolume);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying())
            return;

        if (IsPipeCollision(collision.gameObject))
        {
            HandleHazardHit(collision);
            return;
        }

        if (IsBoundaryCollision(collision.gameObject))
        {
            HandleHazardHit(collision);
            return;
        }

        Die();
    }

    bool IsPipeCollision(GameObject other)
    {
        if (!other) return false;
        if (other.GetComponent<PipeObstacle>() != null) return true;
        return other.name.Contains("Obstacle");
    }

    bool IsBoundaryCollision(GameObject other)
    {
        if (!other) return false;
        return other.name.Contains("Ground") ||
               other.name.Contains("Ceiling") ||
               other.name.Contains("Boundary");
    }

    void HandleHazardHit(Collision2D collision)
    {
        if (isDead || Time.time < nextHazardHitTime) return;
        nextHazardHitTime = Time.time + pipeHitCooldown;

        if (collisionSound) audioSource.PlayOneShot(collisionSound, 0.8f);

        bool ended = GameManager.Instance.ApplyPowerDamage();
        if (ended)
        {
            isDead = true;
            return;
        }

        BounceAwayFrom(collision.gameObject);
    }

    void BounceAwayFrom(GameObject hazard)
    {
        float bounceY = IsCeilingCollision(hazard) ? -Mathf.Abs(hitBounceForce) : Mathf.Abs(hitBounceForce);
        #if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, bounceY);
        #else
        rb.velocity = new Vector2(rb.velocity.x, bounceY);
        #endif
    }

    bool IsCeilingCollision(GameObject other)
    {
        return other && other.name.Contains("Ceiling");
    }

    AudioClip CreateFallbackFlapSound()
    {
        const int sampleRate = 44100;
        const float duration = 0.10f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        var samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleCount;
            float frequency = Mathf.Lerp(760f, 360f, t);
            float envelope = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.25f);
            phase += 2f * Mathf.PI * frequency / sampleRate;
            samples[i] = Mathf.Sin(phase) * envelope * 0.35f;
        }

        var clip = AudioClip.Create("GeneratedFlapSound", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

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
