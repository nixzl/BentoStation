using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class CollectibleBelonging : MonoBehaviour
{
    public string itemName = "Phone";
    public int slotIndex = 0;
    public float bobAmplitude = 0.16f;
    public float bobFrequency = 3.6f;

    private Vector3 basePosition;
    private bool collected = false;

    private void Awake()
    {
        basePosition = transform.position;
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void Update()
    {
        if (collected || Time.timeScale == 0f) return;

        float yOff = Mathf.Sin(Time.time * bobFrequency + slotIndex * 1.1f) * bobAmplitude;
        transform.position = new Vector3(basePosition.x, basePosition.y + yOff, basePosition.z);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || other == null) return;

        Player_Mov player = other.GetComponent<Player_Mov>();
        if (player == null) return;

        MiniGameManager manager = MiniGameManager.Instance;
        if (manager != null && !manager.IsPlaying) return;

        collected = true;
        if (manager != null)
        {
            manager.CollectBelonging(itemName, slotIndex);
        }

        gameObject.SetActive(false);
    }
}
