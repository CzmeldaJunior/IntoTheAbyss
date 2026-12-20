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

    // GDD 6.1: triangle in the bottom right corner of the icon in the colour of the item's rarity.
    [SerializeField]
    private Image _rarityCorner;
    [SerializeField]
    private RarityColors _rarityColors;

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

    // GDD 6.1: a triangle in the rarity colour in the bottom right corner. Hidden for an empty slot or no rarity.
    private void SetRarity(ItemRarity rarity)
    {
        if (_rarityCorner == null) return;

        Color color;

        if (_rarityColors != null && _rarityColors.TryGetColor(rarity, out color))
        {
            _rarityCorner.color = color;
            _rarityCorner.enabled = true;
        }
        else
        {
            _rarityCorner.enabled = false;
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
