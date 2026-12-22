using UnityEngine;
using UnityEngine.EventSystems;

public class Coin : MonoBehaviour, IPointerClickHandler
{
    [Tooltip("How much money is this coin worth?")]
    public int coinValue = 10;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (Time.timeScale == 0f)
        {
            Debug.Log("Coin click ignored because game is paused.");
            return;
        }

        MoneyManager bank = FindObjectOfType<MoneyManager>();
        if (bank != null)
        {
            bank.AddMoney(coinValue);
        }
        else
        {
            Debug.LogWarning("MoneyManager not found in scene! Cannot add Rp " + coinValue);
        }

        AudioManager audioManager = FindObjectOfType<AudioManager>();
        if (audioManager != null) audioManager.PlayCoinSound();

        Destroy(gameObject);
    }
}