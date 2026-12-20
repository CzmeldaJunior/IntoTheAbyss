using System.Collections.Generic;
using TMPro;
using UnityEngine;

// GDD 6.3: one StatusEffectRow per active effect. Used for the HUD rings,
// the rows shown while holding InspectStatus and the list in the Status tab.
public class StatusEffectList : MonoBehaviour
{
    [SerializeField]
    private StatusEffects _statusEffects;
    [SerializeField]
    private StatusEffectRow _rowPrefab;

    [Header("--ONLY IN THE STATUS TAB--")]

    [SerializeField]
    private TMP_Text _countText;
    [SerializeField]
    private GameObject _emptyText;

    private List<StatusEffectRow> _rows = new List<StatusEffectRow>();

    private void OnEnable()
    {
        _statusEffects.OnEffectsChanged += UpdateUI;

        UpdateUI();
    }

    private void OnDisable()
    {
        _statusEffects.OnEffectsChanged -= UpdateUI;
    }

    private void UpdateUI()
    {
        int count = _statusEffects.Active.Count;

        while (_rows.Count < count)
        {
            _rows.Add(Instantiate(_rowPrefab, transform));
        }

        for (int i = 0; i < _rows.Count; i++)
        {
            if (i < count)
            {
                _rows[i].Show(_statusEffects.Active[i]);
            }
            else
            {
                _rows[i].Hide();
            }
        }

        if (_emptyText != null)
        {
            _emptyText.SetActive(count == 0);
        }

        if (_countText == null) return;

        if (count == 0)
        {
            _countText.text = "none";
        }
        else
        {
            _countText.text = count + " active";
        }
    }
}
