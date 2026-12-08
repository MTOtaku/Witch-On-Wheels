using System;
using System.Collections;
using FMOD.Studio;
using FMODUnity;
using TMPro;
using UnityEngine;

public class BubbleChatController : MonoBehaviour
{
    [SerializeField] private AvatarData avatar;
    public AvatarData Avatar => avatar;
    [SerializeField] private GameObject body;
    [SerializeField] private TextMeshPro bubbleDialogue;
    [SerializeField] private GenericButton2D finishBubbleButton;
    private Action dialogFinishCallBack;
    private Coroutine showDialogCoroutine;

    private EventInstance dialogInstance;
    private EventInstance wordInstance;
    [SerializeField] private EventReference dialogPopUp;
    [SerializeField] private EventReference wordPopUp;
    [SerializeField] private EventReference nextSound;
    void Start()
    {
        finishBubbleButton.SetupButton(FinishDialog);
    }
    public void ShowChat(bool isShow)
    {
        body.SetActive(isShow);
    }

    public void ClearChat()
    {
        bubbleDialogue.text = "";
    }

    public void SetupBubbleDialog(DialogPart dialog, Action callback)
    {
        finishBubbleButton.gameObject.SetActive(false);
        dialogFinishCallBack = callback;
        PlayDialogSounds(dialogPopUp);
        showDialogCoroutine = StartCoroutine(WriteDialog(dialog));
    }

    IEnumerator WriteDialog(DialogPart dialog)
    {
        int count = 0;

        if (dialog.IsNeedClearDialog)
        {
            yield return new WaitForSeconds(0.5f);
            bubbleDialogue.text = "";
        }

        while (count < dialog.Sentence.Length)
        {
            PlayWordSounds(wordPopUp);
            bubbleDialogue.text += dialog.Sentence[count];
            yield return new WaitForSeconds(dialog.CharacterDisplayDelay);
            count++;
        }
        finishBubbleButton.gameObject.SetActive(true);
        showDialogCoroutine = null;
    }

    public void ForceShowAllDialog(DialogPart dialog)
    {
        if (!finishBubbleButton.gameObject.activeSelf)
        {
            StopCoroutine(showDialogCoroutine);
            bubbleDialogue.text = dialog.Sentence;
            finishBubbleButton.gameObject.SetActive(true);
        }
        else
        {
            ButtonClick();
        }
        StopSounds(wordInstance);
        PlayDialogSounds(nextSound);
    }

    private void FinishDialog()
    {
        PlayDialogSounds(nextSound);
        bubbleDialogue.text = "";
        dialogFinishCallBack?.Invoke();
    }

    public void ButtonClick()
    {
        finishBubbleButton?.OnPointerClick();
    }

    public void StopSounds(EventInstance instance)
    {
        if (Utils.IsMusicPlaying(instance))
        {
            instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
        }
    }

    public void PlayDialogSounds(EventReference soundReference)
    {
        StopSounds(dialogInstance);
        dialogInstance = Utils.FmodSoundPlay(dialogInstance, soundReference);
    }

        public void PlayWordSounds(EventReference soundReference)
    {
        StopSounds(wordInstance);
        wordInstance = Utils.FmodSoundPlay(wordInstance, soundReference);
    }
}
