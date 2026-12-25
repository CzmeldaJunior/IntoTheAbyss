using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// GDD 6.6: one line of the character creator: a character, a part of the look or a skin tone.
public class CharacterMenuRow : MonoBehaviour, IPointerMoveHandler, IPointerClickHandler
{
    // Skin tones have no label, characters have no colour.
    [SerializeField]
    private TMP_Text _label;
    [SerializeField]
    private Image _color;
    [SerializeField]
    private GameObject _selectedLine;

    [SerializeField]
    private Color _normalColor = Color.gray;
    [SerializeField]
    private Color _selectedColor = Color.white;
    [SerializeField]
    private Color _blockedColor = Color.black;

    public event Action<CharacterMenuRow> OnPointed;
    public event Action<CharacterMenuRow> OnClicked;

    public void SetText(string text)
    {
        _label.text = text;
    }

    public void SetColor(Color color)
    {
        _color.color = color;
    }

    public void SetState(bool isSelected, bool isBlocked)
    {
        _selectedLine.SetActive(isSelected);

        if (_label == null) return;

        if (isBlocked)
        {
            _label.color = _blockedColor;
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

    // Only a moving mouse points at a row, not a row that appears under a still one.
    public void OnPointerMove(PointerEventData eventData)
    {
        OnPointed?.Invoke(this);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        OnClicked?.Invoke(this);
    }
}
