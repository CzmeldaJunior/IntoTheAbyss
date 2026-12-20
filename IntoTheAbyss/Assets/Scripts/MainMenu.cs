using UnityEngine;
using UnityEngine.SceneManagement;

// GDD 6.4: the buttons of the main menu. Settings has no contents yet, so it is not wired.
public class MainMenu : MonoBehaviour
{
    [SerializeField]
    private string _gameScene = "TestingArea";

    public void StartGame()
    {
        SceneManager.LoadScene(_gameScene);
    }

    public void Quit()
    {
        Debug.Log("Quit");

        Application.Quit();
    }
}
