using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class Customer : MonoBehaviour, IDropHandler
{
    public enum CustomerState
    {
        Happy,
        Impatient,
        Angry
    }

    [Header("Customer Needs")]
    public Sprite desiredDish;
    public float maxWaitTime = 30f;
    public float currentWaitTime;

    [Header("Penalty")]
    [Tooltip("How many seconds are removed from the patience bar when served the wrong dish")]
    public float wrongDishPenalty = 5f;

    [Header("Rewards")]
    public GameObject coinPrefab;

    [Tooltip("Drag an Empty GameObject here to set the exact coin drop spot!")]
    public Transform coinSpawnPoint;

    [Header("Coin Spread (UI units)")]
    public float coinSpreadX = 80f;
    public float coinSpreadY = 15f;
    public float minCoinDistance = 35f;

    [Tooltip("Tip")]
    public int happyTip = 3000;
    public int impatientTip = 1000;
    public int angryTip = 500;

    [Header("State Visuals")]
    public Image customerImage;

    public Sprite happySprite;
    public Sprite impatientSprite;
    public Sprite angrySprite;

    [Header("UI Waiting Bar")]
    public Image waitBarFill;
    public Color happyColor = Color.green;
    public Color impatientColor = Color.yellow;
    public Color angryColor = Color.red;

    private CustomerState currentState;
    private bool hasLeft = false;

    private void Start()
    {
        RushHourManager rushManager = FindFirstObjectByType<RushHourManager>();
        if (rushManager != null && rushManager.isRushHourActive)
        {
            maxWaitTime = rushManager.rushHourCustomerWaitTime;
        }

        currentWaitTime = maxWaitTime;
        ChangeState(CustomerState.Happy);
        UpdatePatienceUI();
    }

    private void Update()
    {
        if (Time.timeScale == 0f || hasLeft) return;

        float drainMultiplier = 1f;
        RushHourManager rushManager = FindFirstObjectByType<RushHourManager>();
        if (rushManager != null && rushManager.isRushHourActive)
        {
            drainMultiplier = Mathf.Max(0.1f, rushManager.rushHourWaitDrainMultiplier);
        }

        currentWaitTime = Mathf.Max(0f, currentWaitTime - Time.deltaTime * drainMultiplier);

        if (currentWaitTime <= 0f)
        {
            CustomerLeave();
            return;
        }

        UpdatePatienceUI();
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (Time.timeScale == 0f || hasLeft || eventData.pointerDrag == null) return;

        ItemSlot plate = eventData.pointerDrag.GetComponent<ItemSlot>();
        if (plate == null) return;

        if (!plate.IsDishReady())
        {
            Debug.Log("The dish isn't finished yet! You can't serve it.");
            return;
        }

        ReceiveFood(plate.GetCurrentDishSprite());
        plate.ClearPlate();
    }

    private void UpdatePatienceUI()
    {
        float timePercentage = maxWaitTime > 0f ? Mathf.Clamp01(currentWaitTime / maxWaitTime) : 0f;

        if (timePercentage > 0.5f && currentState != CustomerState.Happy)
        {
            ChangeState(CustomerState.Happy);
        }
        else if (timePercentage <= 0.5f && timePercentage > 0.2f && currentState != CustomerState.Impatient)
        {
            ChangeState(CustomerState.Impatient);
        }
        else if (timePercentage <= 0.2f && currentState != CustomerState.Angry)
        {
            ChangeState(CustomerState.Angry);
        }

        if (waitBarFill != null)
        {
            waitBarFill.fillAmount = timePercentage;

            if (currentState == CustomerState.Happy)
                waitBarFill.color = happyColor;
            else if (currentState == CustomerState.Impatient)
                waitBarFill.color = impatientColor;
            else if (currentState == CustomerState.Angry)
                waitBarFill.color = angryColor;
        }
    }

    private void ChangeState(CustomerState newState)
    {
        currentState = newState;

        if (customerImage != null)
        {
            switch (currentState)
            {
                case CustomerState.Happy:
                    if (happySprite != null) customerImage.sprite = happySprite;
                    break;
                case CustomerState.Impatient:
                    if (impatientSprite != null) customerImage.sprite = impatientSprite;
                    break;
                case CustomerState.Angry:
                    if (angrySprite != null) customerImage.sprite = angrySprite;
                    break;
            }
        }
    }

    private void CustomerLeave()
    {
        if (hasLeft) return;
        hasLeft = true;

        if (waitBarFill != null) waitBarFill.fillAmount = 0f;

        Debug.Log("Pelanggan kabur!");

        MoneyManager bank = FindObjectOfType<MoneyManager>();
        if (bank != null) bank.customersLeft++;

        Destroy(gameObject);
    }

    public void ReceiveFood(Sprite servedDish)
    {
        if (hasLeft) return;

        if (servedDish == desiredDish)
        {
            Debug.Log("Makasih Bang!");
            hasLeft = true;

            AudioManager audioManager = FindObjectOfType<AudioManager>();
            if (audioManager != null) audioManager.PlayHappySound();

            MoneyManager bank = FindObjectOfType<MoneyManager>();
            if (bank != null) bank.customersServed++;

            SpawnCoin(bank);
            Destroy(gameObject);
        }
        else
        {
            Debug.Log("Saya gak order ini!");

            AudioManager audioManager = FindObjectOfType<AudioManager>();
            if (audioManager != null) audioManager.PlayAngrySound();

            currentWaitTime = Mathf.Max(0f, currentWaitTime - wrongDishPenalty);
            UpdatePatienceUI();

            if (currentWaitTime <= 0f)
            {
                CustomerLeave();
            }
        }
    }

    private void SpawnCoin(MoneyManager bank)
    {
        if (coinPrefab == null) return;

        Transform coinParent = transform.parent;
        Coin[] existingCoins = coinParent != null ? coinParent.GetComponentsInChildren<Coin>() : new Coin[0];

        GameObject newCoin = Instantiate(coinPrefab, coinParent);
        newCoin.transform.localRotation = Quaternion.identity;
        newCoin.transform.localScale = Vector3.one;

        Vector3 baseWorldPos = coinSpawnPoint != null ? coinSpawnPoint.position : transform.position;
        newCoin.transform.position = baseWorldPos;
        Vector3 baseLocalPos = newCoin.transform.localPosition;

        Vector3 chosenLocalPos = baseLocalPos;
        for (int attempt = 0; attempt < 10; attempt++)
        {
            Vector3 candidate = baseLocalPos + new Vector3(
                Random.Range(-coinSpreadX, coinSpreadX),
                Random.Range(-coinSpreadY, coinSpreadY),
                0f
            );

            bool tooClose = false;
            foreach (Coin other in existingCoins)
            {
                if (other == null) continue;
                Vector3 otherLocal = coinParent != null
                    ? coinParent.InverseTransformPoint(other.transform.position)
                    : other.transform.localPosition;

                if (Vector2.Distance(candidate, otherLocal) < minCoinDistance)
                {
                    tooClose = true;
                    break;
                }
            }

            chosenLocalPos = candidate;
            if (!tooClose) break;
        }

        newCoin.transform.localPosition = chosenLocalPos;

        // Place coins at the bottom of the parent hierarchy so they render & get clicked in front of customers
        newCoin.transform.SetAsLastSibling();

        Coin coinScript = newCoin.GetComponentInChildren<Coin>();
        if (coinScript != null)
        {
            int finalTip = 0;

            if (currentState == CustomerState.Happy) finalTip = happyTip;
            else if (currentState == CustomerState.Impatient) finalTip = impatientTip;
            else if (currentState == CustomerState.Angry) finalTip = angryTip;

            RushHourManager rushManager = FindFirstObjectByType<RushHourManager>();
            if (rushManager != null && rushManager.isRushHourActive)
            {
                int bonusAmount = rushManager.rushHourBonusAmount;
                finalTip += bonusAmount;

                if (bank != null) bank.rushHourBonusMoney += bonusAmount;
            }

            coinScript.coinValue += finalTip;
        }
        else
        {
            Debug.LogWarning("coinPrefab has no Coin script attached!");
        }
    }
}