using System;
using UnityEngine;

[RequireComponent(typeof(Player_Mov))]
public class PlayerHealth : MonoBehaviour
{
    [Header("Hearts")]
    public int maxHearts = 3;
    [SerializeField] private int currentHearts = 3;

    [Header("Damage Feedback")]
    public float invulnerabilityDuration = 1.4f;
    public float blinkInterval = 0.1f;
    public float knockbackX = 6.5f;
    public float knockbackY = 10f;
    public float hurtControlLock = 0.25f;

    [Header("Respawn")]
    public Vector3 respawnPosition;

    public event Action<int, int> OnHeartsChanged;

    private Player_Mov playerMov;
    private SpriteRenderer spriteRenderer;
    private Color originalColor = Color.white;
    private float invulnerabilityTimer = 0f;
    private float blinkTimer = 0f;

    public int CurrentHearts => currentHearts;
    public int MaxHearts => maxHearts;
    public bool IsInvulnerable => invulnerabilityTimer > 0f;

    private void Awake()
    {
        playerMov = GetComponent<Player_Mov>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }

        currentHearts = maxHearts;
        respawnPosition = transform.position;
    }

    private void Start()
    {
        OnHeartsChanged?.Invoke(currentHearts, maxHearts);
    }

    private void Update()
    {
        if (invulnerabilityTimer <= 0f) return;

        invulnerabilityTimer -= Time.deltaTime;
        blinkTimer -= Time.deltaTime;

        if (blinkTimer <= 0f)
        {
            blinkTimer = blinkInterval;
            if (spriteRenderer != null)
            {
                bool faded = spriteRenderer.color.a < 0.7f;
                spriteRenderer.color = new Color(
                    originalColor.r,
                    originalColor.g,
                    originalColor.b,
                    faded ? originalColor.a : 0.35f
                );
            }
        }

        if (invulnerabilityTimer <= 0f)
        {
            RestoreAlpha();
        }
    }

    public void SetCheckpoint(Vector3 newRespawnPosition)
    {
        respawnPosition = newRespawnPosition;
    }

    public bool TakeDamage(int amount, Vector2 hitSourcePosition, bool applyKnockback = true)
    {
        MiniGameManager manager = MiniGameManager.Instance;
        if (manager != null && !manager.IsPlaying) return false;
        if (invulnerabilityTimer > 0f || currentHearts <= 0) return false;

        currentHearts = Mathf.Max(0, currentHearts - amount);
        invulnerabilityTimer = invulnerabilityDuration;
        blinkTimer = 0f;

        if (manager != null)
        {
            manager.PlayHurtSFX();
        }

        OnHeartsChanged?.Invoke(currentHearts, maxHearts);

        if (currentHearts <= 0)
        {
            RestoreAlpha();
            if (playerMov != null)
            {
                playerMov.ApplyKnockback(new Vector2(0f, knockbackY * 0.7f), hurtControlLock);
                playerMov.SetControlsEnabled(false);
            }
            if (manager != null)
            {
                manager.LoseStage("Out of Hearts!");
            }
            return true;
        }

        if (applyKnockback && playerMov != null)
        {
            float dir = transform.position.x >= hitSourcePosition.x ? 1f : -1f;
            playerMov.ApplyKnockback(new Vector2(dir * knockbackX, knockbackY), hurtControlLock);
        }

        return true;
    }

    public void FallOutOfBounds()
    {
        MiniGameManager manager = MiniGameManager.Instance;
        if (manager != null && !manager.IsPlaying) return;

        currentHearts = Mathf.Max(0, currentHearts - 1);
        OnHeartsChanged?.Invoke(currentHearts, maxHearts);

        if (manager != null)
        {
            manager.PlayHurtSFX();
        }

        if (currentHearts <= 0)
        {
            RestoreAlpha();
            if (playerMov != null)
            {
                playerMov.ResetMotion();
                playerMov.SetControlsEnabled(false);
            }
            if (manager != null)
            {
                manager.LoseStage("Out of Hearts!");
            }
            return;
        }

        transform.position = respawnPosition;
        if (playerMov != null)
        {
            playerMov.ResetMotion();
        }

        invulnerabilityTimer = invulnerabilityDuration;
        blinkTimer = 0f;
    }

    public void RestoreAlpha()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalColor;
        }
    }
}
