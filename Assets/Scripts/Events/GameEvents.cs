using UnityEngine;
using System;
using System.Collections.Generic;

public static class GameEvents
{
    public static class Audio
    {
        public static Action<bool> SetRailGrinding;
    }

    public static class System
    {
        public static Action FinishGame;
        public static Action<bool, PauseTypeEnum> PauseGame;
        public static Action<List<AvatarData>> HideAvatarsAfterTaskCompleted;
        public static Action<List<AvatarData>> ShowAvatarsAfterTaskCompleted;

    }

    public static class Quest
    {
        public static Action<QuestData> DeliveryQuest;
        public static Action<ItemData, AvatarData, int> PlayerObtainItem;
        public static Action<ItemData, AvatarData, int> PlayerDeliveryItem;
        public static Action<AvatarData> PlayerSpeakWithNPC;
        public static Action<string> QuestCompleted;
    }

    public static class Item
    {
        public static Action<ItemData, int> DeliveryItem;
        public static Action<ItemData, int> ReceiveItem;
    }

    public static class Dialog
    {
        public static Action<AvatarData> AvatarUpdateDialogStatusInNewTask;
        public static Action<AvatarData> AvatarUpdateDialogStatusToFinishQuest;
        public static Action<bool> StatusDialog;
        public static Action AdvancedDialogAction;
    }

    public static class UI
    {
        public static Action<List<ItemSlot>> UpdateAvatarItemUI;

        public static Action<TypeBook, List<GameQuest>> SetBookVisibility;
        public static Action<List<GameQuest>> UpdateQuestUI;
    }
}
