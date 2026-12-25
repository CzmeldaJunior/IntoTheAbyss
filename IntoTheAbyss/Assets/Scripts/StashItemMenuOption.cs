using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum StashItemAction
{
    Equip,
    Repair,
    Give,
    Recycle
}

// GDD 6.7: one option of the item menu. A gray option cannot be selected or chosen.
[RequireComponent(typeof(Button))]
public class StashItemMenuOption : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
{
    public StashItemAction action;

    [SerializeField]
    private Button _button;
    [SerializeField]
    private TMP_Text _label;
    [SerializeField]
    private GameObject _selectedLine;

    [SerializeField]
    private Color _normalColor = Color.gray;
    [SerializeField]
    private Color _selectedColor = Color.white;
    [SerializeField]
    private Color _disabledColor = Color.gray;

    public event Action<StashItemAction> OnChosen;

    public bool IsAvailable
    {
        get { return gameObject.activeSelf && _button.interactable; }
    }

    public Button Button
    {
        get { return _button; }
    }

    private void Awake()
    {
        _button.onClick.AddListener(Choose);
    }

    private void OnDisable()
    {
        ShowSelected(false);
    }

    public void Show(string text, bool isAvailable)
    {
        gameObject.SetActive(true);

        _label.text = text;
        _button.interactable = isAvailable;

        ShowSelected(false);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void Choose()
    {
        OnChosen?.Invoke(action);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!_button.interactable) return;

        eventData.currentInputModule.GetComponent<EventSystem>().SetSelectedGameObject(gameObject);
    }

    public void OnSelect(BaseEventData eventData)
    {
        ShowSelected(true);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        ShowSelected(false);
    }

    private void ShowSelected(bool isSelected)
    {
        _selectedLine.SetActive(isSelected);

        if (!_button.interactable)
        {
            _label.color = _disabledColor;
        }
        else if (isSelected)
        {
            _label.color = _selectedColor;
        }
        else
        {
            _label.color = _normalColor;
        }
    }
}
