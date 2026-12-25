using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// GDD 6.5: tooltip of the item a player would pick up. It floats next to the item and is written in from left to right.
// Sits in the player's HUD content, so it is hidden together with the HUD while the inventory is open.
// When two players highlight the same item, the first player's tooltip shows both of them and the other one hides.
public class ItemTooltip : MonoBehaviour
{
    private enum Prompt
    {
        PickUp,
        InventoryFull,
        Search,
        Open,
        InUse
    }

    // Every tooltip that is on, one per player. Used only to find another player on the same item.
    private static readonly List<ItemTooltip> _tooltips = new List<ItemTooltip>();

    [SerializeField]
    private InteractionManager _interactionManager;

    // Only to read the player's own key bindings and player number.
    [SerializeField]
    private UnityEngine.InputSystem.PlayerInput _input;

    [SerializeField]
    private Canvas _canvas;

    // The visible tooltip. Its pivot decides the side: right edge for player 1 (opens left), left edge for player 2.
    [SerializeField]
    private RectTransform _root;

    [Header("--CONTENT--")]

    // Pivot at the top, so it grows downwards. In a shared tooltip it is the top half.
    [SerializeField]
    private RectTransform _line;
    // Bottom half of the line in a shared tooltip, in the other player's colour. Pivot at the bottom.
    [SerializeField]
    private RectTransform _partnerLine;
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
    private TMP_Text _promptText;
    // The other player's pickup line in a shared tooltip.
    [SerializeField]
    private TMP_Text _partnerPromptText;
    // GDD 6.5: colour of the rarity word next to the item type.
    [SerializeField]
    private RarityColors _rarityColors;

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
    // How long the line takes to split when the other player joins.
    [SerializeField]
    private float _splitTime = 0.15f;

    [Header("--COLORS--")]

    [SerializeField]
    private Color _playerColor = Color.white;
    [SerializeField]
    private Color _dangerColor = Color.red;

    private WorldItem _item;
    // GDD 4.12: a loot container instead of an item. Only one of the two is set.
    private LootContainer _container;
    private Camera _camera;
    private float _shownTime;
    private int _shownAmount;
    // The prompts on screen, to notice when they change.
    private Prompt _shownPrompt;
    private Prompt _shownPartnerPrompt;

    // Hidden because another player's tooltip shows this item for both.
    private bool _isHiddenByPartner;
    // The other player shown in this tooltip, or null.
    private ItemTooltip _partner;
    private float _partnerTime;

    private TMP_Text[][] _rows;

    // The item or container the tooltip is for, or null.
    private Component TooltipTarget
    {
        get
        {
            if (_container != null) return _container;

            return _item;
        }
    }

    private int PlayerNumber
    {
        get { return _input.playerIndex; }
    }

    private void Awake()
    {
        _camera = Camera.main;

        // Name and amount are written together as the first row.
        _rows = new TMP_Text[][]
        {
            new TMP_Text[] { _nameText, _amountText },
            new TMP_Text[] { _typeText },
            new TMP_Text[] { _promptText },
        };
    }

    private void OnEnable()
    {
        _tooltips.Add(this);
        _interactionManager.OnTargetChanged += ShowItem;
        _interactionManager.OnTargetContainerChanged += ShowContainer;

        Show(_interactionManager.Target, _interactionManager.TargetContainer);
    }

    private void OnDisable()
    {
        _tooltips.Remove(this);
        _interactionManager.OnTargetChanged -= ShowItem;
        _interactionManager.OnTargetContainerChanged -= ShowContainer;

        Show(null, null);
    }

    private void ShowItem(WorldItem item)
    {
        Show(item, null);
    }

    private void ShowContainer(LootContainer container)
    {
        Show(null, container);
    }

    private void Show(WorldItem item, LootContainer container)
    {
        _item = item;
        _container = container;
        _isHiddenByPartner = false;
        SetPartner(null);

        if (TooltipTarget == null)
        {
            _root.gameObject.SetActive(false);
            return;
        }

        _root.gameObject.SetActive(true);

        if (_container != null)
        {
            IconFitter.Fit(_icon, null, _iconSize);
            _nameText.text = _container.Data.containerName;
            _typeText.text = GetContainerText();
            _amountText.text = string.Empty;
        }
        else
        {
            ItemData data = _item.itemData;

            IconFitter.Fit(_icon, data.icon, _iconSize);
            _nameText.text = data.itemName;
            _typeText.text = GetTypeText(data);
            _amountText.text = GetAmountText();
            _shownAmount = _item.amount;
        }

        // Another player may already be on this item.
        UpdatePartner();
        SetPrompt();

        foreach (TMP_Text[] row in _rows)
        {
            foreach (TMP_Text text in row)
            {
                text.ForceMeshUpdate();
            }
        }

        // The size can change with the texts; place it in the same frame so it does not jump.
        LayoutRebuilder.ForceRebuildLayoutImmediate(_root);

        _shownTime = Time.unscaledTime;
        _partnerTime = _shownTime;

        if (!_isHiddenByPartner)
        {
            Animate();
            Place();
        }
    }

    // GDD 6.5: the rarity in its colour before the type, e.g. "RARE  ·  WEAPON". No rarity shows only the type.
    private string GetTypeText(ItemData data)
    {
        string type = data.itemType.ToString().ToUpperInvariant();

        Color color;

        if (_rarityColors != null && _rarityColors.TryGetColor(data.rarity, out color))
        {
            string rarity = data.rarity.ToString().ToUpperInvariant();

            return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + rarity + "</color>  \u00B7  " + type;
        }

        return type;
    }

    private string GetContainerText()
    {
        if (_container.IsSearched && _container.IsEmpty) return "EMPTY";

        return "CONTAINER";
    }

    private string GetAmountText()
    {
        if (_item.itemData.itemType == ItemType.Weapon)
        {
            Weapon weapon = _item.GetComponent<Weapon>();

            if (weapon != null)
            {
                return weapon.currentAmmo + "/" + weapon.MagazineSize + "  \u00B7  " + GetDurabilityText(weapon);
            }

            return string.Empty;
        }

        if (_item.amount > 1)
        {
            return "x" + _item.amount;
        }

        return string.Empty;
    }

    // GDD 3.8: durability in percent, red when the weapon is worn.
    private string GetDurabilityText(Weapon weapon)
    {
        string text = weapon.Durability + "%";

        if (weapon.IsWorn)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(_dangerColor) + ">" + text + "</color>";
        }

        return text;
    }

    // In a shared tooltip "Inventory full" and "In use" are in the player's colour, so it is clear whose they are.
    // Alone they are red.
    private void SetPrompt()
    {
        _shownPrompt = GetPrompt();
        _promptText.text = GetPromptText(_shownPrompt);

        bool isBlocked = _shownPrompt == Prompt.InventoryFull || _shownPrompt == Prompt.InUse;

        if (isBlocked && _partner == null)
        {
            _promptText.color = _dangerColor;
        }
        else
        {
            _promptText.color = _playerColor;
        }

        _promptText.ForceMeshUpdate();
    }

    private void SetPartnerPrompt()
    {
        if (_partner == null) return;

        _shownPartnerPrompt = _partner.GetPrompt();
        _partnerPromptText.text = _partner.GetPromptText(_shownPartnerPrompt);
        _partnerPromptText.color = _partner._playerColor;
        _partnerPromptText.ForceMeshUpdate();
    }

    // What this player can do with the item or container now.
    private Prompt GetPrompt()
    {
        if (_container != null)
        {
            if (!_interactionManager.CanUseTargetContainer) return Prompt.InUse;
            if (_container.IsSearched) return Prompt.Open;

            return Prompt.Search;
        }

        if (_interactionManager.CanPickUpTarget) return Prompt.PickUp;

        return Prompt.InventoryFull;
    }

    private string GetPromptText(Prompt prompt)
    {
        if (prompt == Prompt.InventoryFull) return "Inventory full";
        if (prompt == Prompt.InUse) return "In use";

        string key = "[" + KeyNames.Get(_input, "Gameplay/Interact") + "] ";

        if (prompt == Prompt.Search) return key + "Search";
        if (prompt == Prompt.Open) return key + "Open";

        return key + "Pick up";
    }

    private ItemTooltip FindPartner()
    {
        foreach (ItemTooltip other in _tooltips)
        {
            if (other != this && other.TooltipTarget != null && other.TooltipTarget == TooltipTarget)
            {
                return other;
            }
        }

        return null;
    }

    // GDD 6.5: the player with the lower number shows the shared tooltip, the other one hides theirs.
    private void UpdatePartner()
    {
        ItemTooltip other = FindPartner();

        bool hide = other != null && other.PlayerNumber < PlayerNumber;

        if (hide != _isHiddenByPartner)
        {
            _isHiddenByPartner = hide;

            // Shown again after the other player left: written in as new.
            if (!hide)
            {
                _shownTime = Time.unscaledTime;
            }
        }

        ItemTooltip partner = null;

        if (other != null && !hide)
        {
            partner = other;
        }

        if (partner != _partner)
        {
            SetPartner(partner);
            SetPrompt();
        }

        if (_partner != null)
        {
            if (_partner.GetPrompt() != _shownPartnerPrompt)
            {
                SetPartnerPrompt();
            }
        }
    }

    private void SetPartner(ItemTooltip partner)
    {
        _partner = partner;

        bool isShared = _partner != null;

        _partnerPromptText.gameObject.SetActive(isShared);
        _partnerLine.gameObject.SetActive(isShared);

        if (isShared)
        {
            _partnerTime = Time.unscaledTime;
            _partnerLine.GetComponent<Image>().color = _partner._playerColor;
            SetPartnerPrompt();
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(_root);
    }

    private void LateUpdate()
    {
        if (TooltipTarget == null)
        {
            if (_root.gameObject.activeSelf)
            {
                _root.gameObject.SetActive(false);
            }

            return;
        }

        UpdatePartner();

        if (_isHiddenByPartner)
        {
            if (_root.gameObject.activeSelf)
            {
                _root.gameObject.SetActive(false);
            }

            return;
        }

        // A partly picked-up stack or a fuller backpack changes these without changing the item.
        if (_item != null && _item.amount != _shownAmount)
        {
            _shownAmount = _item.amount;
            _amountText.text = GetAmountText();
            _amountText.ForceMeshUpdate();
        }

        if (GetPrompt() != _shownPrompt)
        {
            SetPrompt();
        }

        Animate();
        Place();
    }

    // GDD 6.5: the line grows in, then each row is written letter by letter, each a moment after the one above.
    // When the other player joins, the line splits and only their pickup line is written in.
    private void Animate()
    {
        float time = Time.unscaledTime - _shownTime;

        float lineProgress = Progress(time, _lineTime);
        float split = 0f;

        if (_partner != null)
        {
            split = Progress(Time.unscaledTime - _partnerTime, _splitTime);
        }

        _line.localScale = new Vector3(1f, lineProgress * (1f - 0.5f * split), 1f);
        _partnerLine.localScale = new Vector3(1f, lineProgress * 0.5f * split, 1f);

        for (int i = 0; i < _rows.Length; i++)
        {
            float rowStart = _lineTime + i * _rowDelay;

            WriteRow(_rows[i], Progress(time - rowStart, _rowWriteTime));
        }

        if (_partner != null)
        {
            // After the own rows when both arrive together, otherwise right as the line starts to split.
            float partnerStart = Mathf.Max(_partnerTime - _shownTime, _lineTime + _rows.Length * _rowDelay);
            float progress = Progress(time - partnerStart, _rowWriteTime);

            _partnerPromptText.maxVisibleCharacters = Mathf.FloorToInt(progress * _partnerPromptText.textInfo.characterCount);
        }
    }

    private float Progress(float time, float duration)
    {
        if (duration <= 0f) return 1f;

        return Mathf.Clamp01(time / duration);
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
        // GDD 2.7: while the screen is split, the item is placed by the player's own view.
        Camera view = SplitScreenCamera.GetView(PlayerNumber, _camera);
        Vector3 screenPoint = view.WorldToScreenPoint(TooltipTarget.transform.position + Vector3.up * _heightAboveItem);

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
