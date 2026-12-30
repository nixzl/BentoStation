using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class BouncePad : MonoBehaviour
{
    public float launchVelocity = 22.5f;
    public float cooldown = 0.2f;
    public float squashDuration = 0.22f;

    private Vector3 initialScale;
    private float cooldownTimer = 0f;
    private float squashTimer = 0f;

    private void Awake()
    {
        initialScale = transform.localScale;
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        if (cooldownTimer > 0f)
        {
            cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);
        }

        if (squashTimer > 0f)
        {
            squashTimer = Mathf.Max(0f, squashTimer - Time.deltaTime);
            float t = 1f - (squashTimer / Mathf.Max(0.01f, squashDuration));
            float bounceWave = Mathf.Sin(t * Mathf.PI);
            transform.localScale = new Vector3(
                initialScale.x * (1f + 0.22f * bounceWave),
                initialScale.y * (1f - 0.35f * bounceWave + 0.18f * Mathf.Sin(t * Mathf.PI * 2f)),
                initialScale.z
            );
            if (squashTimer <= 0f)
            {
                transform.localScale = initialScale;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryBounce(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryBounce(other);
    }

    private void TryBounce(Collider2D other)
    {
        if (cooldownTimer > 0f || other == null) return;

        MiniGameManager manager = MiniGameManager.Instance;
        if (manager != null && !manager.IsPlaying) return;

        Player_Mov playerMov = other.GetComponent<Player_Mov>();
        if (playerMov == null || playerMov.Body == null) return;

        // Only launch when landing from above or standing on the pad
        if (playerMov.Body.linearVelocity.y > 2.5f) return;

        playerMov.Bounce(launchVelocity);
        cooldownTimer = cooldown;
        squashTimer = squashDuration;

        if (manager != null)
        {
            manager.PlayBounceSFX();
        }
    }
}
