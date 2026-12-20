using TMPro;
using UnityEngine;
using UnityEngine.UI;

// GDD 6.3: shows one status effect. The HUD ring has only the ring and the icon,
// the detailed row also has the name, description and time left.
public class StatusEffectRow : MonoBehaviour
{
    private const float EndingSoonTime = 5f;

    [SerializeField]
    private Image _ringFill;
    [SerializeField]
    private Image _icon;

    [Header("--ONLY IN THE DETAILED ROW--")]

    [SerializeField]
    private TMP_Text _nameText;
    [SerializeField]
    private TMP_Text _descriptionText;
    [SerializeField]
    private TMP_Text _timeText;
    [SerializeField]
    private Color _timeColor = Color.white;
    [SerializeField]
    private Color _endingSoonColor = Color.red;

    private StatusEffects.ActiveEffect _effect;

    public void Show(StatusEffects.ActiveEffect effect)
    {
        _effect = effect;

        _ringFill.color = effect.data.color;
        _icon.color = effect.data.color;
        _icon.sprite = effect.data.icon;

        if (_nameText != null)
        {
            _nameText.text = effect.data.effectName;
            _descriptionText.text = effect.Description;
        }

        gameObject.SetActive(true);

        Update();
    }

    public void Hide()
    {
        _effect = null;

        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (_effect == null) return;

        // GDD 2.6: an effect without a timer shows its progress and no time.
        if (!_effect.hasTimer)
        {
            _ringFill.fillAmount = _effect.progress;

            if (_timeText != null)
            {
                _timeText.text = "";
            }

            return;
        }

        _ringFill.fillAmount = _effect.TimeLeft / _effect.duration;

        if (_timeText == null) return;

        _timeText.text = Mathf.CeilToInt(_effect.TimeLeft) + "s";

        if (_effect.data.isHarmful && _effect.TimeLeft < EndingSoonTime)
        {
            _timeText.color = _endingSoonColor;
        }
        else
        {
            _timeText.color = _timeColor;
        }
    }
}
