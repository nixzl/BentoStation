using UnityEngine;
using UnityEngine.UI;

public class MoneyManager : MonoBehaviour
{
    public int currentMoney = 0;

    [Tooltip("Requirement Money")]
    public int targetMoney = 15000;

    [Header("UI References")]
    public Text moneyText;
    public Text targetMoneyText;

    [Tooltip("Optional: drag the 'TARGET UANG' label text here if it is a separate Text object")]
    public Text targetLabelText;

    [Header("Target Text Colors")]
    public Color targetNotAchievedColor = Color.red;

    [Header("Stats")]
    public int customersServed = 0;
    public int customersLeft = 0;
    public int rushHourBonusMoney = 0;

    private Color normalTargetMoneyColor = Color.white;
    private Color normalTargetLabelColor = Color.white;

    private void Start()
    {
        // Remember the original Inspector colors as "normal"
        if (targetMoneyText != null) normalTargetMoneyColor = targetMoneyText.color;
        if (targetLabelText != null) normalTargetLabelColor = targetLabelText.color;

        LoadGame();

        if (targetMoneyText != null)
        {
            targetMoneyText.text = "Rp. " + targetMoney.ToString();
        }

        UpdateMoneyUI();
    }

    public void AddMoney(int amount)
    {
        currentMoney += amount;
        UpdateMoneyUI();
        Debug.Log("Collected Rp " + amount + "! Total: Rp " + currentMoney);
    }

    private void UpdateMoneyUI()
    {
        if (moneyText != null)
        {
            moneyText.text = "Rp " + currentMoney.ToString();
        }

        UpdateTargetColor();
    }

    private void UpdateTargetColor()
    {
        bool achieved = currentMoney >= targetMoney;

        if (targetMoneyText != null)
        {
            targetMoneyText.color = achieved ? normalTargetMoneyColor : targetNotAchievedColor;
        }

        if (targetLabelText != null)
        {
            targetLabelText.color = achieved ? normalTargetLabelColor : targetNotAchievedColor;
        }
    }

    public void SaveGame()
    {
        PlayerPrefs.SetInt("PlayerMoney", currentMoney);
        PlayerPrefs.Save();
        Debug.Log("Game Saved! You have Rp " + currentMoney);
    }

    private void LoadGame()
    {
        if (PlayerPrefs.HasKey("PlayerMoney"))
        {
            currentMoney = PlayerPrefs.GetInt("PlayerMoney");
            Debug.Log("Game Loaded! Starting with Rp " + currentMoney);
        }
        else
        {
            currentMoney = 0;
        }
    }
}