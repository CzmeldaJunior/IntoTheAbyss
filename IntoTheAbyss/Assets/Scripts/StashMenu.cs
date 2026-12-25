using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// GDD 6.7: the stash. Each player has their own half; the run starts once everyone is ready.
public class StashMenu : MonoBehaviour
{
    // Player 1 (left), player 2 (right).
    [SerializeField]
    private StashUI[] _halves;

    [SerializeField]
    private ItemDatabase _itemDatabase;
    // Only for the length of the countdown, the same as in the character creator.
    [SerializeField]
    private CharacterOptionsData _options;

    // The countdown, or who wants to go back.
    [SerializeField]
    private TMP_Text _countdownText;

    [SerializeField]
    private string _gameScene = "Game";
    [SerializeField]
    private string _characterScene = "CharacterCreator";

    private float _countdown;
    // Empty when nobody wants to go back.
    private string _backText = string.Empty;
    private bool _isLeaving;

    private void Start()
    {
        for (int i = 0; i < _halves.Length; i++)
        {
            SessionPlayer player = GameSession.GetPlayer(i);

            _halves[i].gameObject.SetActive(player != null);

            if (player != null)
            {
                _halves[i].Setup(this, player, GetPartnerName(i), _itemDatabase);
            }
        }

        _countdownText.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (_isLeaving) return;

        bool isAnyonePlaying = false;

        foreach (StashUI half in _halves)
        {
            if (!half.IsUsed) continue;

            isAnyonePlaying = true;

            half.Tick();
        }

        // The scene was opened directly in Unity.
        if (!isAnyonePlaying)
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Leave(_characterScene);
            }

            return;
        }

        if (UpdateBack()) return;

        UpdateCountdown();
    }

    private void LateUpdate()
    {
        SaveChanges();
    }

    // Moves an item to the other player's stash. Their file is written first, so a crash can never lose the item.
    public void Give(StashUI giver, InventoryUISlot slot)
    {
        StashUI receiver = GetPartner(giver);

        if (receiver == null) return;

        if (giver.GiveItem(slot, receiver))
        {
            receiver.Save();
        }
    }

    private StashUI GetPartner(StashUI asking)
    {
        foreach (StashUI half in _halves)
        {
            if (half != asking && half.IsUsed) return half;
        }

        return null;
    }

    // Empty when the player is alone.
    private string GetPartnerName(int index)
    {
        for (int i = 0; i < _halves.Length; i++)
        {
            SessionPlayer player = GameSession.GetPlayer(i);

            if (i != index && player != null) return player.character.name;
        }

        return string.Empty;
    }

    private void SaveChanges()
    {
        foreach (StashUI half in _halves)
        {
            if (half.IsUsed && half.HasUnsavedChanges)
            {
                half.Save();
            }
        }
    }

    // Everyone has to agree to go back. Returns true when they did.
    private bool UpdateBack()
    {
        string asking = string.Empty;
        bool isEveryoneBack = true;

        foreach (StashUI half in _halves)
        {
            if (!half.IsUsed) continue;

            if (half.WantsBack)
            {
                asking = half.CharacterName;
            }
            else
            {
                isEveryoneBack = false;
            }
        }

        if (isEveryoneBack)
        {
            Leave(_characterScene);

            return true;
        }

        _backText = string.Empty;

        if (asking != string.Empty)
        {
            _backText = asking + " wants to go back";
        }

        return false;
    }

    private void UpdateCountdown()
    {
        if (!IsEveryoneReady())
        {
            _countdown = _options.readyCountdown;
            _countdownText.text = _backText;
            _countdownText.gameObject.SetActive(_backText != string.Empty);

            return;
        }

        _countdown -= Time.unscaledDeltaTime;
        _countdownText.gameObject.SetActive(true);
        _countdownText.text = "Going in " + Mathf.Max(1, Mathf.CeilToInt(_countdown));

        if (_countdown <= 0f)
        {
            Leave(_gameScene);
        }
    }

    private bool IsEveryoneReady()
    {
        foreach (StashUI half in _halves)
        {
            if (half.IsUsed && !half.IsReady) return false;
        }

        return true;
    }

    private void Leave(string scene)
    {
        _isLeaving = true;

        SaveChanges();
        SceneManager.LoadScene(scene);
    }
}
