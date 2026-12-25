using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// GDD 6.7: the menu next to an item in the stash. It covers the player's whole half, so a click outside closes it.
public class StashItemMenu : MonoBehaviour, IPointerClickHandler
{
    // Top left corner is its pivot, its height follows the options.
    [SerializeField]
    private RectTransform _panel;
    [SerializeField]
    private StashItemMenuOption[] _options;

    [SerializeField]
    private float _distance = 8f;
    [SerializeField]
    private float _screenMargin = 20f;

    public InventoryUISlot Slot { get; private set; }

    public bool IsOpen
    {
        get { return Slot != null; }
    }

    public event Action<StashItemAction> OnChosen;
    public event Action OnClickedOutside;

    private void Awake()
    {
        foreach (StashItemMenuOption option in _options)
        {
            option.OnChosen += Choose;
        }
    }

    // The options are set with ShowOption after this.
    public void Open(InventoryUISlot slot)
    {
        Slot = slot;

        gameObject.SetActive(true);

        foreach (StashItemMenuOption option in _options)
        {
            option.Hide();
        }
    }

    public void Close()
    {
        Slot = null;

        gameObject.SetActive(false);
    }

    public void ShowOption(StashItemAction action, string text, bool isAvailable)
    {
        foreach (StashItemMenuOption option in _options)
        {
            if (option.action == action)
            {
                option.Show(text, isAvailable);
            }
        }
    }

    // Call when all options are set.
    public void Finish(EventSystem eventSystem)
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(_panel);

        PlaceNextToSlot();
        SetNavigation(eventSystem);
    }

    // Right of the icon, or left of it when there is no space.
    private void PlaceNextToSlot()
    {
        RectTransform area = (RectTransform)transform;
        RectTransform slotRect = (RectTransform)Slot.transform;
        Vector2 slotSize = slotRect.rect.size;

        // A weapon line is wide, its icon is only at the start.
        slotSize.x = Mathf.Min(slotSize.x, 148f);

        Vector2 topLeft = area.InverseTransformPoint(slotRect.TransformPoint(Vector2.zero));
        Vector2 bottomRight = area.InverseTransformPoint(slotRect.TransformPoint(new Vector2(slotSize.x, -slotSize.y)));

        float x = bottomRight.x + _distance;

        if (x + _panel.rect.width > area.rect.width - _screenMargin)
        {
            x = topLeft.x - _distance - _panel.rect.width;
        }

        float lowest = -area.rect.height + _screenMargin + _panel.rect.height;

        _panel.anchoredPosition = new Vector2(x, Mathf.Max(topLeft.y, lowest));
    }

    // Up and down goes only through the options that can be chosen.
    private void SetNavigation(EventSystem eventSystem)
    {
        List<Button> buttons = new List<Button>();

        foreach (StashItemMenuOption option in _options)
        {
            if (option.IsAvailable)
            {
                buttons.Add(option.Button);
            }
        }

        for (int i = 0; i < buttons.Count; i++)
        {
            Navigation navigation = new Navigation();
            navigation.mode = Navigation.Mode.Explicit;

            if (i > 0)
            {
                navigation.selectOnUp = buttons[i - 1];
            }

            if (i < buttons.Count - 1)
            {
                navigation.selectOnDown = buttons[i + 1];
            }

            buttons[i].navigation = navigation;
        }

        if (buttons.Count > 0)
        {
            eventSystem.SetSelectedGameObject(buttons[0].gameObject);
        }
    }

    private void Choose(StashItemAction action)
    {
        OnChosen?.Invoke(action);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // A gray option also sends its click here.
        if (RectTransformUtility.RectangleContainsScreenPoint(_panel, eventData.position, eventData.pressEventCamera)) return;

        OnClickedOutside?.Invoke();
    }
}
