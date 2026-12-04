using System;
using System.Collections;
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
    }

    private void FinishDialog()
    {
        bubbleDialogue.text = "";
        dialogFinishCallBack?.Invoke();
    }

    public void ButtonClick()
    {
        finishBubbleButton?.OnPointerClick();
    }
}
