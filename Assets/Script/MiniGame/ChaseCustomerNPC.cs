using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ChaseCustomerNPC : MonoBehaviour
{
    [Header("Chase Behavior")]
    public bool runAheadAtStart = true;
    public float runSpeed = 4.2f;
    public float goalStopX = 54.5f;
    public float maxLeadDistance = 12f;
    public float bobAmplitude = 0.08f;
    public float bobFrequency = 11f;

    [Header("Delivery Requirement")]
    [Tooltip("Number of belongings the player must collect before delivering (0 = deliver immediately).")]
    public int requiredBelongings = 0;
    public float missingHintCooldown = 1.6f;

    [Header("Alert Bubble")]
    public Transform alertBubble;
    public float bubbleBaseLocalY = 2.6f;
    public float bubbleBobAmplitude = 0.14f;
    public float bubbleBobFrequency = 4.5f;

    private Transform playerTransform;
    private float baseY;
    private float bobTimer = 0f;
    private float hintCooldownTimer = 0f;
    private bool reachedGoal = false;
    private bool reunited = false;

    private void Start()
    {
        baseY = transform.position.y;

        Player_Mov player = FindFirstObjectByType<Player_Mov>();
        if (player != null)
        {
            playerTransform = player.transform;
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        if (hintCooldownTimer > 0f)
        {
            hintCooldownTimer = Mathf.Max(0f, hintCooldownTimer - Time.deltaTime);
        }

        MiniGameManager manager = MiniGameManager.Instance;
        if (manager != null && !manager.IsPlaying && !reunited)
        {
            return;
        }

        if (reunited)
        {
            // Celebratory little hop when belongings are returned!
            bobTimer += Time.deltaTime * 10f;
            float happyHop = Mathf.Abs(Mathf.Sin(bobTimer)) * 0.22f;
            transform.position = new Vector3(transform.position.x, baseY + happyHop, transform.position.z);
            if (alertBubble != null) alertBubble.gameObject.SetActive(false);
            return;
        }

        bool isRunning = false;
        if (runAheadAtStart && !reachedGoal && transform.position.x < goalStopX)
        {
            float distanceAhead = playerTransform != null
                ? transform.position.x - playerTransform.position.x
                : 0f;

            // Gently wait if too far ahead so the player keeps seeing the customer during the chase
            if (distanceAhead < maxLeadDistance)
            {
                isRunning = true;
                float nextX = Mathf.Min(goalStopX, transform.position.x + runSpeed * Time.deltaTime);
                transform.position = new Vector3(nextX, transform.position.y, transform.position.z);
                if (nextX >= goalStopX - 0.01f)
                {
                    reachedGoal = true;
                }
            }
        }
        else
        {
            reachedGoal = true;
        }

        bobTimer += Time.deltaTime * (isRunning ? bobFrequency : 4.5f);
        float yOffset = Mathf.Abs(Mathf.Sin(bobTimer)) * (isRunning ? bobAmplitude : bobAmplitude * 0.45f);
        transform.position = new Vector3(transform.position.x, baseY + yOffset, transform.position.z);

        if (alertBubble != null)
        {
            float bOff = Mathf.Sin(Time.time * bubbleBobFrequency) * bubbleBobAmplitude;
            alertBubble.localPosition = new Vector3(
                alertBubble.localPosition.x,
                bubbleBaseLocalY + bOff,
                alertBubble.localPosition.z
            );
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryDeliver(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryDeliver(other);
    }

    private void TryDeliver(Collider2D other)
    {
        if (reunited || other == null) return;

        Player_Mov player = other.GetComponent<Player_Mov>();
        if (player == null) return;

        MiniGameManager manager = MiniGameManager.Instance;
        if (manager != null && !manager.IsPlaying) return;

        int targetCount = requiredBelongings > 0
            ? requiredBelongings
            : (manager != null ? manager.requiredBelongings : 0);

        if (manager != null && targetCount > 0 && manager.CollectedBelongings < targetCount)
        {
            if (hintCooldownTimer <= 0f)
            {
                int remaining = targetCount - manager.CollectedBelongings;
                manager.ShowTemporaryHint(
                    string.Format("Find {0} more belonging{1} first!", remaining, remaining == 1 ? "" : "s"),
                    2.0f
                );
                hintCooldownTimer = missingHintCooldown;
            }
            return;
        }

        reunited = true;
        bobTimer = 0f;
        if (alertBubble != null)
        {
            alertBubble.gameObject.SetActive(false);
        }

        if (manager != null)
        {
            manager.WinStage();
        }
    }
}
