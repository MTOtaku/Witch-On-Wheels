using UnityEngine;
using UnityEngine.SceneManagement;

public class OptionsUI : MonoBehaviour
{
    [SerializeField] private GenericButton audioButton;
    [SerializeField] private GenericButton controlsButton;
    [SerializeField] private GenericButton mainMenuButton;
    [SerializeField] private GenericButton exitButton;
    [SerializeField] private GameObject audioInformation;
    [SerializeField] private GameObject controlsInformation;

    private const string MAIN_MENU_SCENE = "MainMenu";

    void Start()
    {
        audioButton.Initialize(AudioAction);
        controlsButton.Initialize(ControlsAction);
        mainMenuButton.Initialize(MainMenuAction);
        exitButton.Initialize(ExitAction);
    }

    private void MainMenuAction()
    {
        SceneManager.LoadScene(MAIN_MENU_SCENE);
    }

    private void ExitAction()
    {
        Application.Quit();
    }

    public void SetupOptionsButton(TypeBook type)
    {
        switch (type)
        {
            case TypeBook.GameBook:
                audioButton.gameObject.SetActive(true);
                controlsButton.gameObject.SetActive(true);
                mainMenuButton.gameObject.SetActive(true);
                exitButton.gameObject.SetActive(true);
                break;
           case TypeBook.MenuBook:
                audioButton.gameObject.SetActive(true);
                controlsButton.gameObject.SetActive(true);
                mainMenuButton.gameObject.SetActive(false);
                exitButton.gameObject.SetActive(false);
                break;
           case TypeBook.CreditsBook:
                audioButton.gameObject.SetActive(true);
                controlsButton.gameObject.SetActive(true);
                mainMenuButton.gameObject.SetActive(false);
                exitButton.gameObject.SetActive(false);
                break; 
        }
    }
    private void AudioAction()
    {
        controlsInformation.SetActive(false);
        audioInformation.SetActive(true);
    }

    private void ControlsAction()
    {
        audioInformation.SetActive(false);
        controlsInformation.SetActive(true);
    }
}
