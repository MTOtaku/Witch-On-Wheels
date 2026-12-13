using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "TaskData", menuName = "WitchOnWheels/QuestData/Task")]

public class TaskData : ScriptableObject
{
    public string Name;
    public List<SubTaskData> SubTasks;
    public List<AvatarData> AvatarsWillDisappearWhenTaskConcluded;
    public List<AvatarData> AvatarsWillAppearWhenTaskConcluded;

}
