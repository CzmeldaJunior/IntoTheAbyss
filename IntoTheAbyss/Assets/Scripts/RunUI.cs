using System.Collections.Generic;
using TMPro;
using UnityEngine;

// GDD 1.1, 6.1: the time left for the second player, and how the run ended for each player.
public class RunUI : MonoBehaviour
{
    // Seconds left when the time turns red.
    private const float LowTime = 10f;

    [SerializeField]
    private GameObject _partnerTimeRoot;
    [SerializeField]
    private TMP_Text _partnerTimeText;

    [SerializeField]
    private GameObject _resultRoot;
    // Player 1 (left), player 2 (right).
    [SerializeField]
    private GameObject[] _resultHalves;
    [SerializeField]
    private TMP_Text[] _nameTexts;
    [SerializeField]
    private TMP_Text[] _resultTexts;

    [SerializeField]
    private Color _textColor = Color.white;
    [SerializeField]
    private Color _dangerColor = Color.red;

    private void Awake()
    {
        _partnerTimeRoot.SetActive(false);
        _resultRoot.SetActive(false);
    }

    public void ShowPartnerTime(float secondsLeft)
    {
        int seconds = Mathf.Max(0, Mathf.CeilToInt(secondsLeft));

        _partnerTimeRoot.SetActive(true);
        _partnerTimeText.text = (seconds / 60) + ":" + (seconds % 60).ToString("00");

        if (secondsLeft <= LowTime)
        {
            _partnerTimeText.color = _dangerColor;
        }
        else
        {
            _partnerTimeText.color = _textColor;
        }
    }

    public void HidePartnerTime()
    {
        _partnerTimeRoot.SetActive(false);
    }

    public void ShowResult(List<RunPlayer> players)
    {
        foreach (GameObject half in _resultHalves)
        {
            half.SetActive(false);
        }

        foreach (RunPlayer runPlayer in players)
        {
            _resultHalves[runPlayer.index].SetActive(true);
            _nameTexts[runPlayer.index].text = runPlayer.Name;

            if (runPlayer.state == RunState.Extracted)
            {
                _resultTexts[runPlayer.index].text = "Extracted";
                _resultTexts[runPlayer.index].color = _textColor;
            }
            else
            {
                _resultTexts[runPlayer.index].text = "Lost";
                _resultTexts[runPlayer.index].color = _dangerColor;
            }
        }

        _resultRoot.SetActive(true);
    }
}
