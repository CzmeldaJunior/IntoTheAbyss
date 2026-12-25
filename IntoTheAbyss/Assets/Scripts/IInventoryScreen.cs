using UnityEngine;

// GDD 6.2, 6.7: a screen with inventory slots (the inventory in the level, one half of the stash).
// It decides what a click, a button press or a drop on its slots does.
public interface IInventoryScreen
{
    // A dragged icon moves here, so it closes together with the screen.
    Transform DragLayer { get; }

    // An item was dragged from one slot to another.
    void MoveBetweenSlots(InventoryUISlot from, InventoryUISlot to);

    // The dragged item, null when the drag ends.
    void HoldItem(InventoryItem item);

    // Left mouse button.
    void ClickSlot(InventoryUISlot slot);

    // Right mouse button.
    void OpenItemMenu(InventoryUISlot slot);

    // South button on a gamepad.
    void SubmitSlot(InventoryUISlot slot);
}
