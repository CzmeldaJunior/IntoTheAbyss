using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

// GDD 4.8, 6.1: shows the selected throwable and consumable of this player's quick-use slots,
// with the total amount the player has in the backpack and the key that uses them.
public class HotbarUI : MonoBehaviour
{
    [SerializeField]
    private HotbarUISlot _consumableSlot;
    [SerializeField, FormerlySerializedAs("_trowableSlot")]
    private HotbarUISlot _throwableSlot;

    [SerializeField]
    private QuickUseSlots _quickUseSlots;
    [SerializeField]
    private ConsumableUser _consumableUser;

    // Only to read the player's own key bindings.
    [SerializeField]
    private UnityEngine.InputSystem.PlayerInput _input;

    private void OnEnable()
    {
        _quickUseSlots.OnSelectionChanged += UpdateUI;
        _consumableUser.OnUseProgress += _consumableSlot.ShowUse;

        _consumableSlot.ShowUse(1f);

        UpdateUI();
    }
    private void OnDisable()
    {
        _quickUseSlots.OnSelectionChanged -= UpdateUI;
        _consumableUser.OnUseProgress -= _consumableSlot.ShowUse;
    }

    private void Start()
    {
        _throwableSlot.ShowUse(1f);

        _throwableSlot.SetKey(KeyNames.Get(_input, "Gameplay/Throw"));
        _consumableSlot.SetKey(KeyNames.Get(_input, "Gameplay/UseConsumable"));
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
