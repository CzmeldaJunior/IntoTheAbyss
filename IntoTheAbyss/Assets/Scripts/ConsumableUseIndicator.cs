using UnityEngine;
using UnityEngine.UI;

// GDD 4.5: fills while the player is using a consumable (works like ReloadIndicator).
public class ConsumableUseIndicator : MonoBehaviour
{
    [SerializeField]
    private ConsumableUser _consumableUser;

    [SerializeField]
    private Image _useFill;

    private void OnEnable()
    {
        _consumableUser.OnUseProgress += HandleIndicator;

        _useFill.enabled = false;
    }

    private void OnDisable()
    {
        _consumableUser.OnUseProgress -= HandleIndicator;
    }

    private void HandleIndicator(float progress)
    {
        _useFill.enabled = progress < 1f;

        _useFill.fillAmount = progress;
    }
}
