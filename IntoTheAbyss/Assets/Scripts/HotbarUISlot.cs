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
    }

    public void ClearSlot()
    {
        quantity = 0;

        icon = null;

        IconFitter.Fit(itemIcon, null, _iconSize);

        quantityText.text = "0";

        _emptyDash.SetActive(true);
        _textGroup.alpha = _emptyAlpha;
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
