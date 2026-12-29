using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(BoxCollider2D))]
public class PatrolEnemy : MonoBehaviour
{
    [Header("Patrol Settings")]
    public float patrolSpeed = 2.6f;
    public float patrolLeftDistance = 2.5f;
    public float patrolRightDistance = 2.5f;
    public bool startMovingLeft = true;
    public bool spriteFacesLeft = true;
    public bool turnAtWalls = true;
    public bool turnAtLedges = true;
    public string groundTag = "Ground";

    [Header("Alert & Stomp (Mario Style)")]
    public float alertRange = 4.5f;
    public float stompBounceVelocity = 13.5f;
    public float stompHeightTolerance = 0.12f;
    public float defeatedDuration = 0.55f;

    [Header("Sprites")]
    public Sprite patrolSprite;
    public Sprite angrySprite;
    public Sprite stunnedSprite;

    [Header("Walk Feel")]
    public float bobAmplitude = 0.04f;
    public float bobFrequency = 10f;

    private SpriteRenderer spriteRenderer;
    private BoxCollider2D boxCollider;
    private Transform playerTransform;

    private float minX;
    private float maxX;
    private float baseY;
    private float bobTimer = 0f;
    private float angryFlashTimer = 0f;
    private float defeatedTimer = 0f;
    private bool movingRight;
    private bool isDefeated = false;
    private Vector3 initialScale;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        boxCollider = GetComponent<BoxCollider2D>();
        boxCollider.isTrigger = true;
        initialScale = transform.localScale;
    }

    private void Start()
    {
        float startX = transform.position.x;
        baseY = transform.position.y;
        minX = startX - Mathf.Abs(patrolLeftDistance);
        maxX = startX + Mathf.Abs(patrolRightDistance);
        movingRight = !startMovingLeft;

        if (patrolSprite == null && spriteRenderer != null)
        {
            patrolSprite = spriteRenderer.sprite;
        }

        Player_Mov player = FindFirstObjectByType<Player_Mov>();
        if (player != null)
        {
            playerTransform = player.transform;
        }

        ApplyFacing();
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        if (isDefeated)
        {
            defeatedTimer += Time.deltaTime;
            float t = Mathf.Clamp01(defeatedTimer / Mathf.Max(0.1f, defeatedDuration));
            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = 1f - t;
                spriteRenderer.color = c;
            }
            if (defeatedTimer >= defeatedDuration)
            {
                Destroy(gameObject);
            }
            return;
        }

        MiniGameManager manager = MiniGameManager.Instance;
        if (manager != null && !manager.IsPlaying)
        {
            return;
        }

        float dir = movingRight ? 1f : -1f;

        if (ShouldTurnAround(dir))
        {
            movingRight = !movingRight;
            dir = movingRight ? 1f : -1f;
            ApplyFacing();
        }

        float nextX = transform.position.x + dir * patrolSpeed * Time.deltaTime;
        if (nextX <= minX)
        {
            nextX = minX;
            movingRight = true;
            ApplyFacing();
        }
        else if (nextX >= maxX)
        {
            nextX = maxX;
            movingRight = false;
            ApplyFacing();
        }

        bobTimer += Time.deltaTime * bobFrequency;
        float yOffset = Mathf.Abs(Mathf.Sin(bobTimer)) * bobAmplitude;
        transform.position = new Vector3(nextX, baseY + yOffset, transform.position.z);

        UpdateExpression();
    }

    private bool ShouldTurnAround(float dir)
    {
        if (boxCollider == null) return false;
        Bounds b = boxCollider.bounds;

        if (turnAtWalls)
        {
            Vector2 wallOrigin = new Vector2(b.center.x + dir * (b.extents.x * 0.9f), b.center.y);
            RaycastHit2D[] wallHits = Physics2D.RaycastAll(wallOrigin, Vector2.right * dir, 0.25f);
            for (int i = 0; i < wallHits.Length; i++)
            {
                Collider2D col = wallHits[i].collider;
                if (col != null && !col.isTrigger && col != boxCollider && col.CompareTag(groundTag))
                {
                    return true;
                }
            }
        }

        if (turnAtLedges)
        {
            Vector2 ledgeOrigin = new Vector2(b.center.x + dir * (b.extents.x + 0.15f), b.min.y + 0.15f);
            RaycastHit2D[] groundHits = Physics2D.RaycastAll(ledgeOrigin, Vector2.down, 0.45f);
            bool hasGroundAhead = false;
            for (int i = 0; i < groundHits.Length; i++)
            {
                Collider2D col = groundHits[i].collider;
                if (col != null && !col.isTrigger && col.CompareTag(groundTag))
                {
                    hasGroundAhead = true;
                    break;
                }
            }
            if (!hasGroundAhead)
            {
                return true;
            }
        }

        return false;
    }

    private void UpdateExpression()
    {
        if (spriteRenderer == null) return;

        if (angryFlashTimer > 0f)
        {
            angryFlashTimer = Mathf.Max(0f, angryFlashTimer - Time.deltaTime);
            if (angrySprite != null) spriteRenderer.sprite = angrySprite;
            return;
        }

        bool playerClose = false;
        if (playerTransform != null)
        {
            float dx = Mathf.Abs(playerTransform.position.x - transform.position.x);
            float dy = Mathf.Abs(playerTransform.position.y - transform.position.y);
            playerClose = dx <= alertRange && dy <= 2.2f;
        }

        if (playerClose && angrySprite != null)
        {
            spriteRenderer.sprite = angrySprite;
        }
        else if (patrolSprite != null)
        {
            spriteRenderer.sprite = patrolSprite;
        }
    }

    private void ApplyFacing()
    {
        if (spriteRenderer == null) return;
        spriteRenderer.flipX = spriteFacesLeft ? movingRight : !movingRight;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandlePlayerContact(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        HandlePlayerContact(other);
    }

    private void HandlePlayerContact(Collider2D other)
    {
        if (isDefeated || other == null) return;

        MiniGameManager manager = MiniGameManager.Instance;
        if (manager != null && !manager.IsPlaying) return;

        Player_Mov playerMov = other.GetComponent<Player_Mov>();
        if (playerMov == null) return;

        PlayerHealth playerHealth = other.GetComponent<PlayerHealth>();
        Bounds enemyBounds = boxCollider.bounds;
        Bounds playerBounds = other.bounds;

        bool isFallingOntoEnemy = playerMov.Body != null && playerMov.Body.linearVelocity.y <= 0.5f;
        bool isAboveStompLine = playerBounds.min.y >= enemyBounds.center.y - stompHeightTolerance;

        if (isFallingOntoEnemy && isAboveStompLine)
        {
            StompDefeat(playerMov);
            return;
        }

        if (playerHealth != null && !playerHealth.IsInvulnerable)
        {
            if (playerHealth.TakeDamage(1, transform.position))
            {
                angryFlashTimer = 0.6f;
                if (angrySprite != null && spriteRenderer != null)
                {
                    spriteRenderer.sprite = angrySprite;
                }
            }
        }
    }

    private void StompDefeat(Player_Mov playerMov)
    {
        isDefeated = true;
        defeatedTimer = 0f;

        if (boxCollider != null)
        {
            boxCollider.enabled = false;
        }

        if (spriteRenderer != null && stunnedSprite != null)
        {
            spriteRenderer.sprite = stunnedSprite;
        }

        transform.localScale = new Vector3(initialScale.x * 1.15f, initialScale.y * 0.65f, initialScale.z);
        transform.position = new Vector3(transform.position.x, baseY - 0.12f, transform.position.z);

        playerMov.Bounce(stompBounceVelocity);

        MiniGameManager manager = MiniGameManager.Instance;
        if (manager != null)
        {
            manager.PlayStompSFX();
        }
    }

    private void OnDrawGizmosSelected()
    {
        float cx = Application.isPlaying ? (minX + maxX) * 0.5f : transform.position.x;
        float lx = Application.isPlaying ? minX : transform.position.x - Mathf.Abs(patrolLeftDistance);
        float rx = Application.isPlaying ? maxX : transform.position.x + Mathf.Abs(patrolRightDistance);

        Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.9f);
        Gizmos.DrawLine(new Vector3(lx, transform.position.y, 0f), new Vector3(rx, transform.position.y, 0f));
        Gizmos.DrawSphere(new Vector3(lx, transform.position.y, 0f), 0.1f);
        Gizmos.DrawSphere(new Vector3(rx, transform.position.y, 0f), 0.1f);
        Gizmos.DrawWireCube(new Vector3(cx, transform.position.y, 0f), new Vector3(rx - lx, 0.2f, 0f));
    }
}
