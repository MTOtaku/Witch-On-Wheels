using System.Collections.Generic;
using UnityEngine;

public class NPCController : MonoBehaviour, IInteractable
{
    [Header("Avatar information")]
    [SerializeField] private NPCStateEnum npcState;
    [SerializeField] private AvatarData avatarData;

    [Header("Avatar Objects")]
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private CapsuleCollider2D colliderInteraction;

    [Header("Avatar Dialog Objects")]
    [SerializeField] private DialogController dialogController;
    [SerializeField] private BubbleChatController chatController;

    [Header("Quest State Objects")]
    [SerializeField] private QuestStateController questStatus;
    [Header("Dialogs")]
    [SerializeField] private DialogData defaultNPCDialog;
    [SerializeField] private DialogData hasQuestToGiveDialog;
    [SerializeField] private DialogData waitingToFinishQuestDialog;
    [SerializeField] private DialogData questCompletedDialog;
    [Header("Quest Possui Pré Requisito")]
    [SerializeField] private QuestData preRequisiteQuestToShowQuest;
    private bool canInteract = true;

    void Start()
    {
        body.sprite = avatarData.AvatarSprite;
        chatController.ShowChat(false);
        if(hasQuestToGiveDialog == null || preRequisiteQuestToShowQuest != null)
            UpdateNPCState(NPCStateEnum.Default);        
        else
            UpdateNPCState(NPCStateEnum.HasQuestToGive);
    }

    void OnEnable()
    {
        GameEvents.System.HideAvatarsAfterTaskCompleted += HideAvatarsAfterTaskCompleted;
        GameEvents.System.ShowAvatarsAfterTaskCompleted += ShowAvatarsAfterTaskCompleted;
        GameEvents.Dialog.AvatarUpdateDialogStatusInNewTask += CheckAvatar;
        GameEvents.Quest.PlayerDeliveryItem += DeliveryItem;
        GameEvents.Quest.PlayerObtainItem += ReceiveItem;
        GameEvents.Quest.QuestCompleted += QuestCompleted;
    }

    void OnDisable()
    {
        GameEvents.System.HideAvatarsAfterTaskCompleted -= HideAvatarsAfterTaskCompleted;
        GameEvents.System.ShowAvatarsAfterTaskCompleted -= ShowAvatarsAfterTaskCompleted;
        GameEvents.Dialog.AvatarUpdateDialogStatusInNewTask -= CheckAvatar;
        GameEvents.Quest.PlayerDeliveryItem -= DeliveryItem;
        GameEvents.Quest.PlayerObtainItem -= ReceiveItem;
        GameEvents.Quest.QuestCompleted -= QuestCompleted;
    }

    public void Interact(PlayerInteractable playerInteractable)
    {
        if(!canInteract)
            return;

        ShowDialog(playerInteractable.ChatController);
    }

    private void FinishDialog()
    {
        UpdateNPCState(NPCStateEnum.Default);
        SetCanInteract();

    }
    private void SetCanInteract()
    {
        canInteract = !canInteract;
    }

    private void ShowDialog(BubbleChatController playerChat)
    {
        var controller = ObjectPoolManager.SpawnObject<DialogController>(dialogController, transform.position, transform.rotation, PoolType.DialogSystem);
        List<BubbleChatController> allDialogChats = new List<BubbleChatController>(){playerChat, chatController};
        SetCanInteract();
        var dialog = ReturnCorrectDialog();
        controller.SetupDialog(dialog, allDialogChats, FinishDialog);
    }

    private void CheckAvatar(AvatarData data)
    {
        if(avatarData.AvatarName != data.AvatarName)
            return;

        UpdateNPCState(NPCStateEnum.QuestCompleted);
    }

    private DialogData ReturnCorrectDialog()
    {
        switch(npcState)
        {
            case NPCStateEnum.Default:
                return defaultNPCDialog;
            case NPCStateEnum.HasQuestToGive:
                return hasQuestToGiveDialog;
            case NPCStateEnum.WaitingToFinishQuest:
                return waitingToFinishQuestDialog;
            case NPCStateEnum.QuestCompleted:
                return questCompletedDialog;
        }
        Debug.LogWarning("Nao to retornando nenhum dialogo");
        return null;
    }
    
    private void DeliveryItem(ItemData itemData, AvatarData npcData, int count)
    {
        if(questCompletedDialog == null)
            return;
        if(questCompletedDialog.NPCDeliveryAnItem == null)
            return;
        if(avatarData.AvatarName != npcData.AvatarName)
            return;
        if(questCompletedDialog.NPCDeliveryAnItem.Name == itemData.Name)
            UpdateNPCState(NPCStateEnum.Default);
    }

    private void ReceiveItem(ItemData itemData, AvatarData npcData, int count)
    {
        if(questCompletedDialog == null)
            return;

        if(questCompletedDialog.NPCReceiveAnItem == null)
            return;
        if(npcData == null)
            return;
        if(npcData.AvatarName != avatarData.AvatarName)
            return;

        if(questCompletedDialog.NPCReceiveAnItem.Name == itemData.Name)
            UpdateNPCState(NPCStateEnum.Default);
    }

    private void UpdateNPCState(NPCStateEnum newState)
    {
        npcState = newState;
        questStatus.UpdateState(npcState);
    }

    private void QuestCompleted(string questCompletedName)
    {
        if(preRequisiteQuestToShowQuest == null)
            return;
        if(preRequisiteQuestToShowQuest.Name != questCompletedName)
            return;
        UpdateNPCState(NPCStateEnum.HasQuestToGive);
    }

    private void HideAvatarsAfterTaskCompleted(List<AvatarData> avatars)
    {
        if(avatars.Contains(avatarData))        
            ActivateNPC(false);        
    }

    private void ShowAvatarsAfterTaskCompleted(List<AvatarData> avatars)
    {
        if (avatars.Contains(avatarData))        
            ActivateNPC(true);        
    }

    private void ActivateNPC(bool value)
    {
        colliderInteraction.enabled = value;
        body.enabled = value;
    }
}
