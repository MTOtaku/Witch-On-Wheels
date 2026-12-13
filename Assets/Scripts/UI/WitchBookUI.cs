using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using Unity.VisualScripting;
using UnityEngine;

public class WitchBookUI : MonoBehaviour
{
    [SerializeField] private GameObject body;
    [SerializeField] private GenericButton questButton;
    [SerializeField] private GenericButton inventoryButton;
    [SerializeField] private GenericButton optionButton;
    [SerializeField] private GenericButton creditsButton;
    [SerializeField] private GenericButton gameExitButton;
    [SerializeField] private GenericButton menuExitButton;
    [SerializeField] private List<GameObject> mainScreensOption;
    [SerializeField] private List<GameObject> sideScreens;

    [SerializeField] private QuestBookUI questBookUI;
    [SerializeField] private InventoryUI inventoryUI;
    [SerializeField] private OptionsUI optionsUI;


    private EventInstance bookSoundInstance;
    [SerializeField] private EventReference openBookSound;
    [SerializeField] private EventReference closeBookSound;

    List<GameQuest> quests;

    void Start()
    {
        questButton.Initialize(OpenQuestBookMainScreen);
        inventoryButton.Initialize(OpenInventoryBookMainScreen);
        optionButton.Initialize(OpenMainScreen);
        creditsButton.Initialize(OpenMainScreen);
        menuExitButton.Initialize(CloseWitchBook);
    }

    void OnEnable()
    {
        GameEvents.UI.SetBookVisibility += SetBookVisibility;
    }

    void OnDisable()
    {
        GameEvents.UI.SetBookVisibility -= SetBookVisibility;
    }

    public void SetBookVisibility(TypeBook type, List<GameQuest> playerQuests)
    {
        quests = playerQuests;
        CloseQuestUI();
        body.gameObject.SetActive(!body.gameObject.activeSelf);
        PlayBookMusic();
        if (!body.gameObject.activeSelf)
        {
            return;
        }
        DesactiveAllButtons();

        switch (type)
        {
            case TypeBook.GameBook:
                questButton.SetActive(true);
                inventoryButton.SetActive(true);
                optionButton.SetActive(true);
                menuExitButton.SetActive(true);
                questButton.ClickSelectedButton(0);
                 optionsUI.SetupOptionsButton(type);
            break;
           case TypeBook.MenuBook:
                optionButton.SetActive(true);
                menuExitButton.SetActive(true);
                optionButton.ClickSelectedButton(2);
                optionsUI.SetupOptionsButton(type);
                break;

           case TypeBook.CreditsBook:
                creditsButton.SetActive(true);
                menuExitButton.SetActive(true);
                creditsButton.ClickSelectedButton(3);
                break; 
        }
    }

    private void DesactiveAllButtons()
    {
        questButton.SetActive(false);
        inventoryButton.SetActive(false);
        optionButton.SetActive(false);
        creditsButton.SetActive(false);
        gameExitButton.SetActive(false);
        menuExitButton.SetActive(false);
    }

    private void DesactiveAllMainScreen()
    {
        foreach (var screen in mainScreensOption)
        {
            screen.SetActive(false);
        }
        questBookUI.ResetQuestUI();
    }

    private void DesactiveAllSideScreens()
    {
        foreach (var screen in sideScreens)
        {
            screen.SetActive(false);
        }
    }

    private void OpenMainScreen(int index, GenericButton button)
    {
        if(index < 4)
        {
            DesactiveAllMainScreen();
            DesactiveAllSideScreens();          
            mainScreensOption[index].SetActive(true);
        }
    }

    private void CloseWitchBook(int index, GenericButton button)
    {
        SetBookVisibility(TypeBook.GameBook, new List<GameQuest>());
        GameEvents.System.PauseGame?.Invoke(false, PauseTypeEnum.QuestBook);
    }

    private void OpenQuestBookMainScreen(int index, GenericButton button)
    {
        OpenMainScreen(index, button);
        SetupQuest();
    }

    private void OpenInventoryBookMainScreen(int index, GenericButton button)
    {
        OpenMainScreen(index, button);
    }

    private void SetupQuest()
    {
        questBookUI.CreateQuestUI(quests);
    }

    private void CloseQuestUI()
    {
        questBookUI.DesactiveAllQuestUI();
    }

    private void PlayBookMusic()
    {
        EventReference sound = body.gameObject.activeSelf ? openBookSound : closeBookSound;
        if (Utils.IsMusicPlaying(bookSoundInstance))
        {
            bookSoundInstance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
        }
        bookSoundInstance = Utils.FmodSoundPlay(bookSoundInstance, sound);
    }
}

public enum TypeBook{
    GameBook,
    MenuBook,
    CreditsBook
}
