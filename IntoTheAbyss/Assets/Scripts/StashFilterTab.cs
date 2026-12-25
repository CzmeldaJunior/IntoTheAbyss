using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public enum StashFilter
{
    All,
    Weapons,
    Ammo,
    Medical,
    Gear,
    Materials
}

// GDD 6.7: one filter above the stash. A click shows only items of that kind.
public class StashFilterTab : MonoBehaviour, IPointerClickHandler
{
    public StashFilter filter;

    [SerializeField]
    private TMP_Text _label;
    [SerializeField]
    private GameObject _line;

    public event Action<StashFilter> OnClicked;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        OnClicked?.Invoke(filter);
    }

    public void SetActiveFilter(bool isActive, Color activeColor, Color normalColor)
    {
        _line.SetActive(isActive);

        if (isActive)
        {
            _label.color = activeColor;
        }
        else
        {
            _label.color = normalColor;
        }
    }

    public static bool Matches(StashFilter filter, ItemData itemData)
    {
        switch (filter)
        {
            case StashFilter.Weapons:
                return itemData.itemType == ItemType.Weapon;
            case StashFilter.Ammo:
                return itemData.itemType == ItemType.Ammo;
            case StashFilter.Medical:
                return itemData.itemType == ItemType.Consumable;
            case StashFilter.Gear:
                return itemData.itemType == ItemType.Throwable || itemData.itemType == ItemType.Attachment;
            case StashFilter.Materials:
                return itemData.itemType == ItemType.Material;
            default:
                return true;
        }
    }
}
