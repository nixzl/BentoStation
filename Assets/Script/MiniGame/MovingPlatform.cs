using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class MovingPlatform : MonoBehaviour
{
    [Header("Path (relative to start position)")]
    public Vector2 pointAOffset = Vector2.zero;
    public Vector2 pointBOffset = new Vector2(4f, 0f);
    public float speed = 2.8f;
    public float pauseAtEnds = 0.25f;
    public bool startTowardB = true;

    private Vector3 worldA;
    private Vector3 worldB;
    private bool headingToB;
    private float pauseTimer = 0f;
    private BoxCollider2D boxCollider;
    private Player_Mov cachedPlayer;

    private void Awake()
    {
        boxCollider = GetComponent<BoxCollider2D>();
        worldA = transform.position + (Vector3)pointAOffset;
        worldB = transform.position + (Vector3)pointBOffset;
        headingToB = startTowardB;
    }

    private void Start()
    {
        cachedPlayer = FindFirstObjectByType<Player_Mov>();
    }

    private void FixedUpdate()
    {
        if (Time.timeScale == 0f) return;

        if (pauseTimer > 0f)
        {
            pauseTimer = Mathf.Max(0f, pauseTimer - Time.fixedDeltaTime);
            return;
        }

        Vector3 target = headingToB ? worldB : worldA;
        Vector3 prevPos = transform.position;
        Vector3 nextPos = Vector3.MoveTowards(prevPos, target, speed * Time.fixedDeltaTime);
        Vector3 delta = nextPos - prevPos;

        transform.position = nextPos;

        CarryPlayerIfStanding(prevPos, delta);

        if ((nextPos - target).sqrMagnitude <= 0.0004f)
        {
            headingToB = !headingToB;
            pauseTimer = pauseAtEnds;
        }
    }

    private void CarryPlayerIfStanding(Vector3 prevPlatformPos, Vector3 delta)
    {
        if (cachedPlayer == null || boxCollider == null || cachedPlayer.Collider == null) return;
        if (cachedPlayer.Body != null && cachedPlayer.Body.linearVelocity.y > 0.5f) return;

        Bounds platBounds = boxCollider.bounds;
        Bounds prevBounds = new Bounds(prevPlatformPos + (platBounds.center - transform.position), platBounds.size);
        Bounds pBounds = cachedPlayer.Collider.bounds;

        bool overlapsX = pBounds.max.x > prevBounds.min.x + 0.05f && pBounds.min.x < prevBounds.max.x - 0.05f;
        float footGap = pBounds.min.y - prevBounds.max.y;
        bool standingOnTop = footGap >= -0.18f && footGap <= 0.22f;

        if (overlapsX && standingOnTop)
        {
            cachedPlayer.transform.position += delta;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 basePos = Application.isPlaying ? (worldA - (Vector3)pointAOffset) : transform.position;
        Vector3 a = basePos + (Vector3)pointAOffset;
        Vector3 b = basePos + (Vector3)pointBOffset;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(a, b);
        Gizmos.DrawWireCube(a, new Vector3(1.0f, 0.35f, 0f));
        Gizmos.DrawWireCube(b, new Vector3(1.0f, 0.35f, 0f));
    }
}
