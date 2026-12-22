using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;

[System.Serializable]
public struct RecipeStep
{
    public string expectedFood;
    public Sprite resultingPlateSprite;
}

public class ItemSlot : MonoBehaviour, IDropHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Tooltip("The picture of the plate when it has absolutely nothing on it")]
    public Sprite emptyPlateSprite;

    [Tooltip("Set up your recipe sequence here!")]
    public List<RecipeStep> recipeSequence = new List<RecipeStep>();

    [Header("Drag Settings")]
    public float dragScale = 1.2f;

    [Tooltip("If checked, you can drag a half-finished plate into the trash to start over.")]
    public bool allowDraggingPartialDish = true;

    private int currentStep = 0;
    private Image plateImage;
    private Color originalColor;
    private GameObject ghostIcon;
    private Sprite spriteBeforeDrag;
    private bool isDragging = false;

    private void Awake()
    {
        plateImage = GetComponent<Image>();
        if (plateImage != null)
        {
            originalColor = plateImage.color;
        }
    }

    // --- Helpers for Customer and TrashBin ---
    public bool IsDishReady()
    {
        return recipeSequence.Count > 0 && currentStep >= recipeSequence.Count;
    }

    public bool HasFoodOnPlate()
    {
        return currentStep > 0;
    }

    public Sprite GetCurrentDishSprite()
    {
        if (isDragging && spriteBeforeDrag != null) return spriteBeforeDrag;
        return plateImage != null ? plateImage.sprite : null;
    }

    // --- Receiving ingredients from Drag.cs ---
    public void OnDrop(PointerEventData eventData)
    {
        if (Time.timeScale == 0f || eventData.pointerDrag == null) return;

        Drag droppedFood = eventData.pointerDrag.GetComponent<Drag>();
        if (droppedFood == null) return;

        if (IsDishReady())
        {
            Debug.Log("The plate is already finished! Drag it to a customer or the trash.");
            return;
        }

        if (currentStep < recipeSequence.Count && droppedFood.foodName == recipeSequence[currentStep].expectedFood)
        {
            if (recipeSequence[currentStep].resultingPlateSprite != null)
            {
                plateImage.sprite = recipeSequence[currentStep].resultingPlateSprite;
            }
            currentStep++;
        }
        else if (currentStep < recipeSequence.Count)
        {
            Debug.LogWarning("Wrong order! We need " + recipeSequence[currentStep].expectedFood + " next.");
        }
    }

    // --- Dragging the dish off the plate ---
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (Time.timeScale == 0f || !HasFoodOnPlate()) return;

        if (!allowDraggingPartialDish && !IsDishReady())
        {
            Debug.Log("The dish isn't finished yet!");
            return;
        }

        Canvas parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas == null) return;

        isDragging = true;
        spriteBeforeDrag = plateImage.sprite;

        ghostIcon = new GameObject("PlateDragGhost");
        ghostIcon.transform.SetParent(parentCanvas.rootCanvas.transform, false);
        ghostIcon.transform.SetAsLastSibling();

        Image ghostImage = ghostIcon.AddComponent<Image>();
        ghostImage.sprite = spriteBeforeDrag;
        ghostImage.rectTransform.sizeDelta = plateImage.rectTransform.sizeDelta;
        ghostImage.preserveAspect = plateImage.preserveAspect;
        ghostImage.raycastTarget = false; // Required so Customer/Trash receive OnDrop

        ghostIcon.transform.localScale = new Vector3(dragScale, dragScale, dragScale);
        ghostIcon.transform.position = eventData.position;

        // Visually lift the food off the plate
        if (emptyPlateSprite != null)
            plateImage.sprite = emptyPlateSprite;
        else
            plateImage.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0.5f);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (ghostIcon != null)
        {
            ghostIcon.transform.position = eventData.position;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (ghostIcon != null)
        {
            Destroy(ghostIcon);
            ghostIcon = null;
        }

        // Dropped on empty space or invalid target -> put dish back on plate
        if (isDragging)
        {
            RestorePlateVisual();
        }
    }

    private void OnDisable()
    {
        if (ghostIcon != null)
        {
            Destroy(ghostIcon);
            ghostIcon = null;
        }

        if (isDragging)
        {
            RestorePlateVisual();
        }
    }

    private void RestorePlateVisual()
    {
        if (plateImage != null)
        {
            if (spriteBeforeDrag != null) plateImage.sprite = spriteBeforeDrag;
            plateImage.color = originalColor;
        }

        spriteBeforeDrag = null;
        isDragging = false;
    }

    public void ClearPlate()
    {
        currentStep = 0;
        spriteBeforeDrag = null;
        isDragging = false;

        if (plateImage != null)
        {
            if (emptyPlateSprite != null) plateImage.sprite = emptyPlateSprite;
            plateImage.color = originalColor;
        }

        Debug.Log("Plate cleared! Ready to start over.");
    }
}