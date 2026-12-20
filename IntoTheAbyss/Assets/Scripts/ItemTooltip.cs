using TMPro;
using UnityEngine;
using UnityEngine.UI;

// GDD 6.5: tooltip of the item a player would pick up. It floats next to the item and is written in from left to right.
// Sits in the player's HUD content, so it is hidden together with the HUD while the inventory is open.
public class ItemTooltip : MonoBehaviour
{
    [SerializeField]
    private InteractionManager _interactionManager;

    // Only to read the player's own key bindings.
    [SerializeField]
    private UnityEngine.InputSystem.PlayerInput _input;

    [SerializeField]
    private Canvas _canvas;

    // The visible tooltip. Its pivot decides the side: right edge for player 1 (opens left), left edge for player 2.
    [SerializeField]
    private RectTransform _root;

    [Header("--CONTENT--")]

    // Pivot at the top, so it grows downwards.
    [SerializeField]
    private RectTransform _line;
    [SerializeField]
    private Image _icon;
    [SerializeField]
    private Vector2 _iconSize = new Vector2(40f, 40f);
    [SerializeField]
    private TMP_Text _nameText;
    [SerializeField]
    private TMP_Text _amountText;
    [SerializeField]
    private TMP_Text _typeText;
    [SerializeField]
    private TMP_Text _descriptionText;
    [SerializeField]
    private TMP_Text _promptText;

    [Header("--PLACEMENT--")]

    // Point above the item's pivot that the tooltip is placed next to.
    [SerializeField]
    private float _heightAboveItem = 0.5f;
    // Gap between that point and the tooltip, in canvas units (1920x1080).
    [SerializeField]
    private Vector2 _offset = new Vector2(-40f, 0f);
    [SerializeField]
    private float _screenMargin = 16f;

    [Header("--ANIMATION--")]

    [SerializeField]
    private float _lineTime = 0.08f;
    [SerializeField]
    private float _rowDelay = 0.05f;
    [SerializeField]
    private float _rowWriteTime = 0.12f;

    [Header("--COLORS--")]

    [SerializeField]
    private Color _playerColor = Color.white;
    [SerializeField]
    private Color _dangerColor = Color.red;

    private WorldItem _item;
    private Camera _camera;
    private float _shownTime;
    private bool _canPickUp;
    private int _shownAmount;

    private TMP_Text[][] _rows;

    private void Awake()
    {
        _camera = Camera.main;

        // Name and amount are written together as the first row.
        _rows = new TMP_Text[][]
        {
            new TMP_Text[] { _nameText, _amountText },
            new TMP_Text[] { _typeText },
            new TMP_Text[] { _descriptionText },
            new TMP_Text[] { _promptText },
        };
    }

    private void OnEnable()
    {
        _interactionManager.OnTargetChanged += Show;

        Show(_interactionManager.Target);
    }

    private void OnDisable()
    {
        _interactionManager.OnTargetChanged -= Show;

        Show(null);
    }

    private void Show(WorldItem item)
    {
        _item = item;

        if (_item == null)
        {
            _root.gameObject.SetActive(false);
            return;
        }

        _root.gameObject.SetActive(true);

        ItemData data = _item.itemData;

        IconFitter.Fit(_icon, data.icon, _iconSize);
        _nameText.text = data.itemName;
        _typeText.text = data.itemType.ToString().ToUpperInvariant();
        _descriptionText.text = data.description;
        _amountText.text = GetAmountText();
        _shownAmount = _item.amount;

        _canPickUp = _interactionManager.CanPickUpTarget;
        SetPrompt();

        foreach (TMP_Text[] row in _rows)
        {
            foreach (TMP_Text text in row)
            {
                text.ForceMeshUpdate();
            }
        }

        // The size can change with the description; place it in the same frame so it does not jump.
        LayoutRebuilder.ForceRebuildLayoutImmediate(_root);

        _shownTime = Time.unscaledTime;
        Animate();
        Place();
    }

    private string GetAmountText()
    {
        if (_item.itemData.itemType == ItemType.Weapon)
        {
            Weapon weapon = _item.GetComponent<Weapon>();

            if (weapon != null)
            {
                return weapon.currentAmmo + "/" + weapon.MagazineSize;
            }

            return string.Empty;
        }

        if (_item.amount > 1)
        {
            return "x" + _item.amount;
        }

        return string.Empty;
    }

    private void SetPrompt()
    {
        if (_canPickUp)
        {
            _promptText.text = "[" + KeyNames.Get(_input, "Gameplay/Interact") + "] Pick up";
            _promptText.color = _playerColor;
        }
        else
        {
            _promptText.text = "Inventory full";
            _promptText.color = _dangerColor;
        }

        _promptText.ForceMeshUpdate();
    }

    private void LateUpdate()
    {
        if (_item == null)
        {
            if (_root.gameObject.activeSelf)
            {
                _root.gameObject.SetActive(false);
            }

            return;
        }

        // A partly picked-up stack or a fuller backpack changes these without changing the item.
        if (_item.amount != _shownAmount)
        {
            _shownAmount = _item.amount;
            _amountText.text = GetAmountText();
            _amountText.ForceMeshUpdate();
        }

        bool canPickUp = _interactionManager.CanPickUpTarget;

        if (canPickUp != _canPickUp)
        {
            _canPickUp = canPickUp;
            SetPrompt();
        }

        Animate();
        Place();
    }

    // GDD 6.5: the line grows in, then each row is written letter by letter, each a moment after the one above.
    private void Animate()
    {
        float time = Time.unscaledTime - _shownTime;

        float lineProgress = 1f;

        if (_lineTime > 0f)
        {
            lineProgress = Mathf.Clamp01(time / _lineTime);
        }

        _line.localScale = new Vector3(1f, lineProgress, 1f);

        for (int i = 0; i < _rows.Length; i++)
        {
            float rowStart = _lineTime + i * _rowDelay;
            float progress = 1f;

            if (_rowWriteTime > 0f)
            {
                progress = Mathf.Clamp01((time - rowStart) / _rowWriteTime);
            }

            WriteRow(_rows[i], progress);
        }
    }

    // The row's texts are written one after another, as one line.
    private void WriteRow(TMP_Text[] row, float progress)
    {
        int total = 0;

        foreach (TMP_Text text in row)
        {
            total += text.textInfo.characterCount;
        }

        int visible = Mathf.FloorToInt(progress * total);

        foreach (TMP_Text text in row)
        {
            int count = text.textInfo.characterCount;

            text.maxVisibleCharacters = Mathf.Clamp(visible, 0, count);
            visible -= count;
        }
    }

    private void Place()
    {
        Vector3 screenPoint = _camera.WorldToScreenPoint(_item.transform.position + Vector3.up * _heightAboveItem);

        // Behind the camera.
        if (screenPoint.z < 0f)
        {
            _root.gameObject.SetActive(false);
            return;
        }

        if (!_root.gameObject.activeSelf)
        {
            _root.gameObject.SetActive(true);
        }

        float scale = _canvas.scaleFactor;
        Vector2 position = new Vector2(screenPoint.x, screenPoint.y) + _offset * scale;

        // Keep the whole tooltip on screen.
        Vector2 size = _root.rect.size * scale;
        Vector2 pivot = _root.pivot;
        float margin = _screenMargin * scale;

        float minX = margin + size.x * pivot.x;
        float maxX = Screen.width - margin - size.x * (1f - pivot.x);
        float minY = margin + size.y * pivot.y;
        float maxY = Screen.height - margin - size.y * (1f - pivot.y);

        position.x = Mathf.Clamp(position.x, minX, Mathf.Max(minX, maxX));
        position.y = Mathf.Clamp(position.y, minY, Mathf.Max(minY, maxY));

        _root.position = position;
    }
}
