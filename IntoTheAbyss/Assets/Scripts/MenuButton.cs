using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// GDD 6.4: look of one main menu item. The selected one is bright and has a line next to it.
public class MenuButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    [SerializeField]
    private TMP_Text _label;
    [SerializeField]
    private GameObject _selectedLine;
    [SerializeField]
    private Color _normalColor = Color.gray;
    [SerializeField]
    private Color _selectedColor = Color.white;

    // Pointing with the mouse selects, so mouse and gamepad share one highlight.
    public void OnPointerEnter(PointerEventData eventData)
    {
        EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnSelect(BaseEventData eventData)
    {
        SetSelected(true);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        SetSelected(false);
    }

    private void SetSelected(bool isSelected)
    {
        _selectedLine.SetActive(isSelected);

        if (isSelected)
        {
            _label.color = _selectedColor;
        }
        else
        {
            _label.color = _normalColor;
        }
    }
}
