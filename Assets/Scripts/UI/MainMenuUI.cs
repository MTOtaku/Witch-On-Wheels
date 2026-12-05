using System.Collections.Generic;
using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.Diagnostics;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;

public class MainMenuUI : MonoBehaviour
{

    [Header("Gerenciador das telas")]
    [Tooltip("Linkar os Objetos de quais estes menus pertencem")]


    [SerializeField] private GenericButton startButton;
    [SerializeField] private GenericButton optionsButton;
    [SerializeField] private GenericButton creditsButton;
    [SerializeField] private GenericButton quitButton;
    //[SerializeField] private GenericButton2D languageButton;

    //[SerializeField] private List<string> keyReferences;
    [SerializeField] private List<GenericButton> backsButtons;
    //[SerializeField] private int currentLanguageIndex;
    [SerializeField] private TextMeshProUGUI gameVersionText;

    [Header("Level Start")]
    [Tooltip("Nome do Level ou da Scene que vai iniciar ao apertar o Play")]
    private const string GAME_SCENE_NAME = "LevelDesignBlocagem02RPD";


    private GameObject currentPanel;

    void Start()
    {
        startButton.Initialize(LoadGameLevel);
        creditsButton.Initialize(OpenCreditsPanel);
        optionsButton.Initialize(OpenSettingsPanel);
        quitButton.Initialize(QuitGame);

        foreach (var backButton in backsButtons)
        {
            backButton.Initialize(BackToTitleScreen);
        }

        //gameVersionText.text = $"Game Version: {Application.version}";
    }


    //Ativar somente o painel escolhido
    public void OpenPanel(GameObject selectedPanel)
    {
        if (selectedPanel == null)
            return;
        selectedPanel.SetActive(true);
        currentPanel = selectedPanel;
    }

    public void BackToTitleScreen()
    {
        if (currentPanel != null)
        {
            currentPanel.SetActive(false);
        }
        currentPanel = null;
    }

    /*public void OpenLevelSelectPanel()
    {
        GameEvents.UI.OnFadeAnimation?.Invoke(false, LoadGameLevel);
    }*/

    private void LoadGameLevel()
    {
        SceneManager.LoadScene(GAME_SCENE_NAME);
    }

    public void OpenSettingsPanel()
    {
        GameEvents.UI.SetBookVisibility?.Invoke(TypeBook.MenuBook, new List<GameQuest>());
    }

    public void OpenCreditsPanel()
    {
        GameEvents.UI.SetBookVisibility?.Invoke(TypeBook.CreditsBook, new List<GameQuest>());
    }
    public void QuitGame()
    {
        Debug.Log("Saindo do jogo");
        Application.Quit();
    }

    /*public void ChangeCurrentLanguage()
    {
        currentLanguageIndex++;
        if (currentLanguageIndex == LocalizationSettings.AvailableLocales.Locales.Count)
            currentLanguageIndex = 0;
        languageButton.ChangeKeyReference(keyReferences[currentLanguageIndex]);
        LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales[currentLanguageIndex];
        GameEvents.Localization.OnChangeLocalization?.Invoke();
    }*/


}
