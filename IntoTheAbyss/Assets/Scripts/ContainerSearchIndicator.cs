using UnityEngine;
using UnityEngine.UI;

// GDD 4.12: fills while the player is searching a loot container, the same circle arrow as ReloadIndicator.
public class ContainerSearchIndicator : MonoBehaviour
{
    [SerializeField]
    private ContainerSearcher _containerSearcher;

    [SerializeField]
    private Image _searchFill;

    private void OnEnable()
    {
        _containerSearcher.OnSearchProgress += HandleIndicator;

        _searchFill.enabled = false;
    }

    private void OnDisable()
    {
        _containerSearcher.OnSearchProgress -= HandleIndicator;
    }

    private void HandleIndicator(float progress)
    {
        _searchFill.enabled = progress < 1f;

        _searchFill.fillAmount = progress;
    }
}
