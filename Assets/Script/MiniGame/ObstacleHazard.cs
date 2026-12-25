using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ObstacleHazard : MonoBehaviour
{
    public bool isPitfall = false;
    public int damage = 1;
    public bool applyKnockback = true;

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryHit(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!isPitfall)
        {
            TryHit(other);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision != null)
        {
            TryHit(collision.collider);
        }
    }

    private void TryHit(Collider2D other)
    {
        if (other == null) return;

        PlayerHealth playerHealth = other.GetComponent<PlayerHealth>();
        if (playerHealth == null) return;

        if (isPitfall)
        {
            playerHealth.FallOutOfBounds();
        }
        else if (damage > 0)
        {
            playerHealth.TakeDamage(damage, transform.position, applyKnockback);
        }
    }
}
