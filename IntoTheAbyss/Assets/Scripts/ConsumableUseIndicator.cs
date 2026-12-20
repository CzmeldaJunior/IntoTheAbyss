using UnityEngine;
using UnityEngine.UI;

// GDD 4.5: fills while the player is using a consumable: the same circle arrow as ReloadIndicator,
// with a medical cross inside.
public class ConsumableUseIndicator : MonoBehaviour
{
    [SerializeField]
    private ConsumableUser _consumableUser;

    [SerializeField]
    private Image _useFill;

    [SerializeField]
    private Image _cross;

    private void OnEnable()
    {
        _consumableUser.OnUseProgress += HandleIndicator;

        _useFill.enabled = false;
        _cross.enabled = false;
    }

    private void OnDisable()
    {
        _consumableUser.OnUseProgress -= HandleIndicator;
    }

    private void HandleIndicator(float progress)
    {
        _useFill.enabled = progress < 1f;
        _cross.enabled = progress < 1f;

        _useFill.fillAmount = progress;
    }
}
