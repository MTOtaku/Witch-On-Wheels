using System.Collections.Generic;
using UnityEngine;
using System.Threading.Tasks;
using System.Collections;
using FMOD;
using System;

public class PlayerQuestManager : MonoBehaviour
{
    [SerializeField] private List<GameQuest> playerQuests;
    public List<GameQuest> PlayerQuest => playerQuests;

    private void OnEnable()
    {
        GameEvents.Quest.DeliveryQuest += ReceiveQuest;
        GameEvents.Quest.PlayerObtainItem += PlayerObtainedItem;
        GameEvents.Quest.PlayerDeliveryItem += PlayerDeliveryItem;

    }

    private void OnDisable()
    {
        GameEvents.Quest.DeliveryQuest -= ReceiveQuest;
        GameEvents.Quest.PlayerObtainItem -= PlayerObtainedItem;
        GameEvents.Quest.PlayerDeliveryItem -= PlayerDeliveryItem;
    }

    private void ReceiveQuest(QuestData data)
    {
        GameQuest newQuest = new GameQuest();
        newQuest.Initialize(data, this);
        playerQuests.Add(newQuest);
    }

    private void PlayerObtainedItem(ItemData itemData, AvatarData avatarData, int count)
    {
        foreach(var quest in playerQuests)
        {
            if (!quest.IsComplete)
            {
                quest.CheckQuest(itemData, avatarData);
            }
        }
    }

    private void PlayerDeliveryItem(ItemData itemData, AvatarData avatarData, int count)
    {
       foreach(var quest in playerQuests)
        {
            if (!quest.IsComplete)
            {
                quest.CheckQuest(itemData, avatarData);
            }
        } 
    }
}


[System.Serializable]
public class GameQuest
{
    private MonoBehaviour _runner;
    public string QuestName;
    public Sprite QuestPostage;
    public string Description;

    public List<Task> QuestTask = new List<Task>();
    public int CurrentTaskIndex;
    public bool IsComplete;

    public void Initialize(QuestData data, MonoBehaviour runner)
    {
        _runner = runner;
        QuestName = data.Name;
        QuestPostage = data.QuestPostage;
        Description = data.Description;
        CurrentTaskIndex = 0;
        foreach (var taskData in data.Tasks)
        {
            Task task = new Task();
            task.Initialize(taskData);
            QuestTask.Add(task);
        }
        IsComplete = false;
        InitializeFirstTask();
    }

    public void CheckQuest(ScriptableObject objective, AvatarData avatarData)
    {
        var currentTask = QuestTask[CurrentTaskIndex];
        var wasComplete = currentTask.CheckTask(objective, avatarData);
        if (wasComplete)
        {
            CurrentTaskIndex++;
            if(CurrentTaskIndex < QuestTask.Count)
            {
                var newTask = QuestTask[CurrentTaskIndex];
                newTask.CheckQuestDeliveryItemToAvatar(); 
            }
        }

        if(CurrentTaskIndex == QuestTask.Count)
        {
            _runner.StartCoroutine(QuestCompleted());
        }
    }

    public void InitializeFirstTask()
    {
        var task = QuestTask[CurrentTaskIndex];
        task.FindAndUpdateAllSubTasksWorld();
    }
    public IEnumerator QuestCompleted()
    {
        yield return null; 
        IsComplete = true;
        GameEvents.Quest.QuestCompleted?.Invoke(QuestName);
    }
}

[System.Serializable]
public class Task
{
    public string Name;
    public List<SubTask> SubTasks = new List<SubTask>();
    public List<AvatarData> AvatarsWillDisappearWhenTaskConcluded = new List<AvatarData>();
    public List<AvatarData> AvatarsWillAppearWhenTaskConcluded = new List<AvatarData>();
    public bool IsComplete;

    public void Initialize(TaskData data)
    {
        foreach (var subTaskData in data.SubTasks)
        {
            SubTask subTask = new SubTask();
            subTask.Initialize(subTaskData);
            SubTasks.Add(subTask);
        }
        Name = data.Name;
        AvatarsWillDisappearWhenTaskConcluded.Clear();
        foreach(var avatar in data.AvatarsWillDisappearWhenTaskConcluded)
        {
            AvatarsWillDisappearWhenTaskConcluded.Add(avatar);
        }

        AvatarsWillAppearWhenTaskConcluded.Clear();
        foreach(var avatar in data.AvatarsWillAppearWhenTaskConcluded)
        {
            AvatarsWillAppearWhenTaskConcluded.Add(avatar);
        }
    }

    public bool CheckTask(ScriptableObject objective, AvatarData npcObjective)
    {
        bool isAllCompleted = true;

        foreach(var subtask in SubTasks)
        {
            if (!subtask.IsComplete)
            {
                var wasComplete = subtask.CheckObjective(objective, npcObjective);
                UnityEngine.Debug.Log(wasComplete);
                if (!wasComplete)
                {
                    isAllCompleted = false;
                }
            }
        }
        UpdateAvatarsScenario();
        IsComplete = isAllCompleted;
        return IsComplete;
    }

    private void UpdateAvatarsScenario()
    {
        if(AvatarsWillDisappearWhenTaskConcluded.Count > 0)
            GameEvents.System.HideAvatarsAfterTaskCompleted?.Invoke(AvatarsWillDisappearWhenTaskConcluded);

          if(AvatarsWillAppearWhenTaskConcluded.Count > 0)
            GameEvents.System.ShowAvatarsAfterTaskCompleted?.Invoke(AvatarsWillAppearWhenTaskConcluded);      
    }
    public void CheckQuestDeliveryItemToAvatar()
    {
        foreach(var subtask in SubTasks)
        {
            subtask.CheckAvatarUpdateDialog();
        }
    }

    public void FindAndUpdateAllSubTasksWorld()
    {
        foreach(var subtask in SubTasks)
        {
            if(subtask.ObjectiveType == ObjectiveTypeEnum.Avatar)
            {
                subtask.UpdateAvatarSubTaskDialog((AvatarData) subtask.Objective);
            }

            if(subtask.ObjectiveType == ObjectiveTypeEnum.Place)
                subtask.UpdateAvatarSubTaskDialog((AvatarData) subtask.Objective);

        }
    }
}

[System.Serializable]
public class SubTask
{
    public string Name;
    public ObjectiveTypeEnum ObjectiveType;
    public ScriptableObject Objective;
    public ItemData ReceiveItem;
    public ItemData DeliveryItem;
    public int Count;
    public bool IsComplete;

    public void Initialize(SubTaskData data)
    {
        Name = data.Name;
        ObjectiveType = data.ObjectiveType;
        Objective = data.Objective;
        ReceiveItem = data.ReceiveItem;
        DeliveryItem = data.DeliveryItem;
        Count = data.count;
    }

    public bool CheckObjective(ScriptableObject objective, AvatarData npcObjective)
    {
        if(Objective is AvatarData)
        {
            var objectiveSubtask = objective as ItemData;
            ItemData compareItem = new ItemData();
            var npcTesting = Objective as AvatarData;
            if(ReceiveItem != null)
            {
                compareItem = ReceiveItem;
            }

            if(DeliveryItem != null)
            {
                compareItem = DeliveryItem;
            }

            if(ObjectiveType == ObjectiveTypeEnum.Avatar && objectiveSubtask.Name == compareItem.Name)
            {
                IsComplete = true;
            }

            if(ObjectiveType == ObjectiveTypeEnum.DeliveryItem && objectiveSubtask.Name == compareItem.Name && npcTesting.AvatarName == npcObjective.AvatarName)
            {
                IsComplete = true;
            }

            if(ObjectiveType == ObjectiveTypeEnum.Place && objectiveSubtask.Name == compareItem.Name)
            {
                IsComplete = true;
            }


        }
        return IsComplete;
    }

    public void CheckAvatarUpdateDialog()
    {
        if(ObjectiveType == ObjectiveTypeEnum.Avatar)
        {
            GameEvents.Dialog.AvatarUpdateDialogStatusInNewTask?.Invoke((AvatarData) Objective);
            return;
        }
        if(ObjectiveType == ObjectiveTypeEnum.DeliveryItem)
        {
             GameEvents.Dialog.AvatarUpdateDialogStatusInNewTask?.Invoke((AvatarData) Objective);
            return;
        }
    }

    public void UpdateAvatarSubTaskDialog(AvatarData data)
    {
        GameEvents.Dialog.AvatarUpdateDialogStatusInNewTask?.Invoke(data);
    }

    public void UpdateAvatarSubTaskDialog(ItemData data)
    {
        
    }
}
