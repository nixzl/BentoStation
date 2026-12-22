using UnityEngine;
using UnityEngine.EventSystems;

public class Trash : MonoBehaviour, IDropHandler
{
    public void OnDrop(PointerEventData eventData)
    {
        if (Time.timeScale == 0f || eventData.pointerDrag == null) return;

        ItemSlot plate = eventData.pointerDrag.GetComponent<ItemSlot>();
        if (plate != null && plate.HasFoodOnPlate())
        {
            plate.ClearPlate();
            Debug.Log("Plate thrown in the trash!");
        }
    }
}