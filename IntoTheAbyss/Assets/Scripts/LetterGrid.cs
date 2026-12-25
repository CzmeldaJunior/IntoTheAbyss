using TMPro;
using UnityEngine;

// GDD 6.6: letters on screen, so a gamepad player can write a name.
public class LetterGrid : MonoBehaviour
{
    private const int Columns = 8;

    private static readonly string[] Pages = { "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-", "ÁČĎÉĚÍŇÓŘŠŤÚŮÝŽ" };

    // In reading order, Columns in a row. As many as the longest page needs.
    [SerializeField]
    private TMP_Text[] _cells;
    [SerializeField]
    private RectTransform _selectedLine;

    [SerializeField]
    private Color _normalColor = Color.gray;
    [SerializeField]
    private Color _selectedColor = Color.white;

    private int _page;
    private int _selected;
    private bool _isCapitals;

    public char Letter
    {
        get
        {
            char letter = Pages[_page][_selected];

            if (_isCapitals) return letter;

            return char.ToLowerInvariant(letter);
        }
    }

    public void ResetGrid()
    {
        _page = 0;
        _selected = 0;

        Refresh();
    }

    public void SetCapitals(bool isCapitals)
    {
        _isCapitals = isCapitals;

        Refresh();
    }

    public void ToggleCapitals()
    {
        SetCapitals(!_isCapitals);
    }

    public void NextPage()
    {
        _page = (_page + 1) % Pages.Length;
        _selected = 0;

        Refresh();
    }

    // Goes around at the edges.
    public void Move(Vector2Int step)
    {
        int count = Pages[_page].Length;
        int rows = Mathf.CeilToInt(count / (float)Columns);

        int row = (_selected / Columns + step.y + rows) % rows;
        int rowLength = Mathf.Min(Columns, count - row * Columns);

        int column = Mathf.Min(_selected % Columns, rowLength - 1);
        column = (column + step.x + rowLength) % rowLength;

        _selected = row * Columns + column;

        Refresh();
    }

    private void Refresh()
    {
        string letters = Pages[_page];

        if (!_isCapitals)
        {
            letters = letters.ToLowerInvariant();
        }

        for (int i = 0; i < _cells.Length; i++)
        {
            _cells[i].gameObject.SetActive(i < letters.Length);

            if (i >= letters.Length) continue;

            _cells[i].text = letters[i].ToString();

            if (i == _selected)
            {
                _cells[i].color = _selectedColor;
            }
            else
            {
                _cells[i].color = _normalColor;
            }
        }

        // Under the selected letter: the line is a child of its cell.
        _selectedLine.SetParent(_cells[_selected].transform, false);
    }
}
