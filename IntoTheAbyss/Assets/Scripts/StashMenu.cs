using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// GDD 6.7: placeholder of the stash. Shows who is going in and starts the run. Items come later.
public class StashMenu : MonoBehaviour
{
    // Player 1, player 2.
    [SerializeField]
    private TMP_Text[] _nameTexts;

    [SerializeField]
    private string _gameScene = "TestingArea";
    [SerializeField]
    private string _characterScene = "CharacterCreator";

    private void Start()
    {
        for (int i = 0; i < _nameTexts.Length; i++)
        {
            SessionPlayer player = GameSession.GetPlayer(i);

            if (player == null)
            {
                _nameTexts[i].text = string.Empty;
            }
            else
            {
                _nameTexts[i].text = player.character.name;
            }
        }
    }

    public void StartRun()
    {
        SceneManager.LoadScene(_gameScene);
    }

    public void BackToCharacters()
    {
        SceneManager.LoadScene(_characterScene);
    }
}
