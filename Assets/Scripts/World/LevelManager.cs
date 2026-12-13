using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelManager : MonoBehaviour
{
    private EventInstance instance;
    [SerializeField] private EventReference levelSound;
    private const string GAME_OVER_SCENE = "GameOver";
    void Start()
    {
        PlaySounds(levelSound);
    }

    void OnEnable()
    {
        GameEvents.Quest.QuestCompleted += QuestCompleted;
    }

    void OnDisable()
    {
        GameEvents.Quest.QuestCompleted -= QuestCompleted;
    }

    public void StopSounds(EventInstance instance)
    {
        if (Utils.IsMusicPlaying(instance))
        {
            instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
        }
    }

    public void PlaySounds(EventReference soundReference)
    {
        StopSounds(instance);
        instance = Utils.FmodSoundPlay(instance, soundReference);
    }

    private void QuestCompleted(string questName)
    {
        if(questName == "De volta ao lar")
            SceneManager.LoadScene(GAME_OVER_SCENE);
    }
}
