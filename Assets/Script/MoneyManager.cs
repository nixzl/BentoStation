using UnityEngine;
using UnityEngine.UI;

public class MoneyManager : MonoBehaviour
{
    [Tooltip("Total accumulated money saved across all days")]
    public int currentMoney = 0;

    [Tooltip("Money earned during the current day only (resets to 0 each day)")]
    public int todayMoney = 0;

    [Tooltip("Requirement Money")]
    public int targetMoney = 15000;

    [Tooltip("If checked, targetMoney is compared against today's earnings instead of total saved money")]
    public bool checkTargetWithTodayMoney = true;

    [Header("UI References")]
    [Tooltip("Displays today's earned money")]
    public Text moneyText;
    [Tooltip("Optional: displays total accumulated money across all days")]
    public Text totalMoneyText;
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

        todayMoney = 0;
        LoadGame();

        if (targetMoneyText != null)
        {
            targetMoneyText.text = "Rp. " + targetMoney.ToString();
        }

        UpdateMoneyUI();
    }

    public void AddMoney(int amount)
    {
        todayMoney += amount;
        currentMoney += amount;
        UpdateMoneyUI();
        Debug.Log("Collected Rp " + amount + "! Today: Rp " + todayMoney + " | Total: Rp " + currentMoney);
    }

    private void UpdateMoneyUI()
    {
        if (moneyText != null)
        {
            moneyText.text = "Rp " + todayMoney.ToString();
        }

        if (totalMoneyText != null)
        {
            totalMoneyText.text = "Rp " + currentMoney.ToString();
        }

        UpdateTargetColor();
    }

    private void UpdateTargetColor()
    {
        int trackedMoney = checkTargetWithTodayMoney ? todayMoney : currentMoney;
        bool achieved = trackedMoney >= targetMoney;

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
        Debug.Log("Game Saved! Today: Rp " + todayMoney + " | Total: Rp " + currentMoney);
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