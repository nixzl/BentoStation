using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    public float respawnOffsetY = 0.5f;
    private bool activated = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (activated || other == null) return;

        PlayerHealth playerHealth = other.GetComponent<PlayerHealth>();
        if (playerHealth == null) return;

        activated = true;
        playerHealth.SetCheckpoint(new Vector3(transform.position.x, transform.position.y + respawnOffsetY, other.transform.position.z));
    }
}
