using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverUI : MonoBehaviour
{
    
    [SerializeField] private GenericButton mainMenuButton;
    private const string MAIN_MENU_SCENE = "MainMenu";
    void Start()
    {
        mainMenuButton.Initialize(MainMenuAction);
    }

    private void MainMenuAction()
    {
        SceneManager.LoadScene(MAIN_MENU_SCENE);
    }
}
