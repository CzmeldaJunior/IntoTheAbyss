using UnityEngine;
using UnityEngine.Serialization;

// GDD 4.8: shows the selected throwable and consumable of this player's quick-use slots,
// with the total amount the player has in the backpack.
public class HotbarUI : MonoBehaviour
{
    [SerializeField]
    private HotbarUISlot _consumableSlot;
    [SerializeField, FormerlySerializedAs("_trowableSlot")]
    private HotbarUISlot _throwableSlot;

    [SerializeField]
    private QuickUseSlots _quickUseSlots;

    private void OnEnable()
    {
        _quickUseSlots.OnSelectionChanged += UpdateUI;

        UpdateUI();
    }
    private void OnDisable()
    {
        _quickUseSlots.OnSelectionChanged -= UpdateUI;
    }

    public void UpdateUI()
    {
        ShowSelected(_consumableSlot, _quickUseSlots.selectedConsumable);
        ShowSelected(_throwableSlot, _quickUseSlots.selectedThrowable);
    }

    private void ShowSelected(HotbarUISlot slot, ItemData itemData)
    {
        if (slot == null) return;

        if (itemData == null)
        {
            slot.ClearSlot();
            return;
        }

        slot.SetSlot(new InventoryItem(itemData, _quickUseSlots.GetCount(itemData)));
    }
}
