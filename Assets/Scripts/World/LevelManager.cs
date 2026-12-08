using FMOD.Studio;
using FMODUnity;
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    private EventInstance instance;
    [SerializeField] private EventReference levelSound;

    void Start()
    {
        PlaySounds(levelSound);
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
}
