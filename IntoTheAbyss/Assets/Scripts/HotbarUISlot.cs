using TMPro;
using UnityEngine;
using UnityEngine.UI;

// GDD 6.1: one quick-use slot on the HUD: icon, total amount and the key that uses it.
public class HotbarUISlot : MonoBehaviour
{
    public int quantity;
    public Sprite icon;

    [SerializeField]
    private TMP_Text quantityText;
    [SerializeField]
    private Image itemIcon;
    [SerializeField]
    private Vector2 _iconSize = new Vector2(64f, 62f);

    // Shown instead of the icon while the slot is empty.
    [SerializeField]
    private GameObject _emptyDash;
    [SerializeField]
    private TMP_Text _keyText;

    // Filled while the item is being used.
    [SerializeField]
    private GameObject _useRoot;
    [SerializeField]
    private RectTransform _useLine;

    [SerializeField]
    private CanvasGroup _textGroup;
    [SerializeField]
    private float _emptyAlpha = 0.35f;

    [Header("--RARITY--")]

    // GDD 6.1: background behind the icon that takes the colour of the item's rarity.
    [SerializeField]
    private Image _rarityBackground;
    [SerializeField]
    private RarityColors _rarityColors;
    [SerializeField]
    private float _rarityTintAlpha = 0.25f;

    // The background's own colour, shown when the slot has no rarity.
    private Color _backgroundColor;
    private bool _hasBackgroundColor;

    private void Awake()
    {
        StoreBackgroundColor();
    }

    public void SetSlot(InventoryItem item)
    {
        if (item == null || item.itemData == null || item.amount <= 0)
        {
            ClearSlot();
            return;
        }

        quantity = item.amount;

        icon = item.itemData.icon;

        IconFitter.Fit(itemIcon, icon, _iconSize);

        quantityText.text = quantity.ToString();

        _emptyDash.SetActive(false);
        _textGroup.alpha = 1f;

        SetRarity(item.itemData.rarity);
    }

    public void ClearSlot()
    {
        quantity = 0;

        icon = null;

        IconFitter.Fit(itemIcon, null, _iconSize);

        quantityText.text = "0";

        _emptyDash.SetActive(true);
        _textGroup.alpha = _emptyAlpha;

        SetRarity(ItemRarity.None);
    }

    // The HUD may fill the slot before Awake, so the colour is also stored on first use.
    private void StoreBackgroundColor()
    {
        if (_hasBackgroundColor || _rarityBackground == null) return;

        _backgroundColor = _rarityBackground.color;
        _hasBackgroundColor = true;
    }

    // GDD 6.1: the background takes the rarity colour; no rarity gives back its own colour.
    private void SetRarity(ItemRarity rarity)
    {
        if (_rarityBackground == null) return;

        StoreBackgroundColor();

        Color color;

        if (_rarityColors != null && _rarityColors.TryGetColor(rarity, out color))
        {
            _rarityBackground.color = RarityColors.Tint(_backgroundColor, color, _rarityTintAlpha);
        }
        else
        {
            _rarityBackground.color = _backgroundColor;
        }
    }

    public void SetKey(string key)
    {
        _keyText.text = key;
    }

    // 0..1 while using, 1 when finished or cancelled.
    public void ShowUse(float progress)
    {
        _useRoot.SetActive(progress < 1f);

        _useLine.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
    }
}
