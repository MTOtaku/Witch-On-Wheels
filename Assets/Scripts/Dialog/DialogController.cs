using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DialogController : MonoBehaviour
{
    [SerializeField] private DialogData dialogData;
    [SerializeField] private List<BubbleChatController> avatarsChatController = new List<BubbleChatController>();
    [SerializeField] private bool isShowingMessage;
    private DialogPart currentDialogData;
    private BubbleChatController currentChat;
    private Coroutine currentDialog;
    [SerializeField] private Action finishDialogCallback;

    void OnEnable()
    {
        GameEvents.Dialog.AdvancedDialogAction += AdvancedDialogAction;
    }

    void OnDisable()
    {
        GameEvents.Dialog.AdvancedDialogAction -= AdvancedDialogAction;
    }

    public void SetupDialog(DialogData newDialog, List<BubbleChatController> avatarChats, Action finishCallback = null)
    {
        if(currentDialog != null)
            return;
        GameEvents.System.PauseGame?.Invoke(true, PauseTypeEnum.Dialog);
        avatarsChatController.Clear();
        foreach (var chat in avatarChats)
        {
            avatarsChatController.Add(chat);
        }
        dialogData = newDialog;
        finishDialogCallback = finishCallback;
        currentDialog = StartCoroutine(StartDialog());
    }

    IEnumerator StartDialog()
    {
        var currentDialogIndex = 0;
        while(dialogData.LoadNextSequence(currentDialogIndex) != null)
        {
            currentDialogData = dialogData.LoadNextSequence(currentDialogIndex);
            currentDialogIndex++;
            HideAllChats();
            currentChat = null;
            currentChat = avatarsChatController.Find(x => x.Avatar.AvatarName == currentDialogData.Avatar.AvatarName);
            currentChat?.ShowChat(true);
            isShowingMessage = true;
            currentChat?.SetupBubbleDialog(currentDialogData, FinishWriteDialogSentence);
            yield return new WaitUntil(() => !isShowingMessage);
        }
        HideAllChats();
        finishDialogCallback?.Invoke();

        if(dialogData.NPCDeliveryAnItem != null)
        {
            NPCDelivery();
        }

        if(dialogData.NPCReceiveAnItem != null)
        {
           NPCReceive();
        }
        GameEvents.System.PauseGame?.Invoke(false, PauseTypeEnum.Dialog);
        currentDialog = null;
        ObjectPoolManager.ReturnObjectToPool(this.gameObject, PoolType.DialogSystem);
    }

    private void AdvancedDialogAction()
    {
        currentChat?.ForceShowAllDialog(currentDialogData);
    }

    private void FinishWriteDialogSentence()
    {
        isShowingMessage = false;
    }

    private void HideAllChats()
    {
        foreach(var chat in avatarsChatController)
        {
            chat.ClearChat();
            chat.ShowChat(false);
        }
    }

    private void NPCDelivery()
    {
            if(dialogData.NPCDeliveryAnItem == null)
                return;

            if(dialogData.NPCDeliveryAnItem is ItemData)
            {
                GameEvents.Item.DeliveryItem?.Invoke((ItemData) dialogData.NPCDeliveryAnItem, dialogData.CountDeliveryItem);
            }

            if(dialogData.NPCDeliveryAnItem is QuestData)
            {
                GameEvents.Quest.DeliveryQuest?.Invoke((QuestData) dialogData.NPCDeliveryAnItem);
            }
    }

    private void NPCReceive()
    {
        if(dialogData.NPCReceiveAnItem == null)
            return;

        if(dialogData.NPCReceiveAnItem is ItemData)
        {
            GameEvents.Item.ReceiveItem?.Invoke((ItemData) dialogData.NPCReceiveAnItem, dialogData.CountReceiveItem);
            GameEvents.Quest.PlayerDeliveryItem?.Invoke((ItemData) dialogData.NPCReceiveAnItem, avatarsChatController[1].Avatar, dialogData.CountReceiveItem);
        }
    }
}
