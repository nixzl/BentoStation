using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class CrumblingPlatform : MonoBehaviour
{
    public float shakeDuration = 0.65f;
    public float respawnDelay = 3.2f;
    public float shakeMagnitude = 0.08f;
    public float fallSpeed = 9f;
    public float fallHideDuration = 0.55f;

    private enum State { Solid, Shaking, Falling, Hidden }

    private State state = State.Solid;
    private float timer = 0f;
    private Vector3 homePosition;
    private Color originalColor;
    private BoxCollider2D boxCollider;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        homePosition = transform.position;
        boxCollider = GetComponent<BoxCollider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        switch (state)
        {
            case State.Shaking:
                timer += Time.deltaTime;
                float sx = Random.Range(-shakeMagnitude, shakeMagnitude);
                float sy = Random.Range(-shakeMagnitude * 0.4f, shakeMagnitude * 0.4f);
                transform.position = homePosition + new Vector3(sx, sy, 0f);
                if (spriteRenderer != null)
                {
                    spriteRenderer.color = Color.Lerp(originalColor, new Color(1f, 0.72f, 0.65f, 1f), timer / Mathf.Max(0.05f, shakeDuration));
                }
                if (timer >= shakeDuration)
                {
                    state = State.Falling;
                    timer = 0f;
                    transform.position = homePosition;
                    if (boxCollider != null) boxCollider.enabled = false;
                }
                break;

            case State.Falling:
                timer += Time.deltaTime;
                transform.position += Vector3.down * fallSpeed * Time.deltaTime;
                if (spriteRenderer != null)
                {
                    float alpha = 1f - Mathf.Clamp01(timer / Mathf.Max(0.05f, fallHideDuration));
                    spriteRenderer.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
                }
                if (timer >= fallHideDuration)
                {
                    state = State.Hidden;
                    timer = 0f;
                    if (spriteRenderer != null) spriteRenderer.enabled = false;
                }
                break;

            case State.Hidden:
                timer += Time.deltaTime;
                if (timer >= respawnDelay)
                {
                    state = State.Solid;
                    timer = 0f;
                    transform.position = homePosition;
                    if (boxCollider != null) boxCollider.enabled = true;
                    if (spriteRenderer != null)
                    {
                        spriteRenderer.enabled = true;
                        spriteRenderer.color = originalColor;
                    }
                }
                break;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryTrigger(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryTrigger(collision);
    }

    private void TryTrigger(Collision2D collision)
    {
        if (state != State.Solid || collision == null || collision.collider == null) return;

        Player_Mov player = collision.collider.GetComponent<Player_Mov>();
        if (player == null || boxCollider == null) return;

        // Only crumble when stepped on from above
        if (collision.collider.bounds.min.y >= boxCollider.bounds.max.y - 0.3f)
        {
            state = State.Shaking;
            timer = 0f;
        }
    }
}
