using FMOD.Studio;
using FMODUnity;
using UnityEngine;

public static class Utils
{
public static bool IsMusicPlaying(EventInstance instance)
    {
        PLAYBACK_STATE state;
        instance.getPlaybackState(out state);
        
        // Retorna verdadeiro se o estado não for STOPPED
        return state != PLAYBACK_STATE.STOPPED;
    }

    public static EventInstance FmodSoundPlay(EventInstance soundInstance, EventReference soundReference)
    {
        soundInstance = RuntimeManager.CreateInstance(soundReference);
        soundInstance.start();
        return soundInstance;
    }
    public static EventInstance Fmod3DSoundPlay(EventInstance soundInstance, EventReference soundReference, GameObject soundObject)
    {
        soundInstance = RuntimeManager.CreateInstance(soundReference);
        RuntimeManager.AttachInstanceToGameObject(soundInstance, soundObject);

        soundInstance.start();
        return soundInstance;
    }

    public static VCA GetFmodVCA(string VCAPath)
    {
        return RuntimeManager.GetVCA(VCAPath);
    }

    public static float GetVolumeFromVCA(VCA vca)
    {
         vca.getVolume(out float volume, out float finalVolume);
         return volume;
    }

    public static void SetVolumeInVCA(float newVolume, VCA vca)
    {
        vca.setVolume(newVolume);
    }

    public static void ChangeParameter(EventInstance instance, string parameterName, string newLabelValue)
    {
        instance.setParameterByNameWithLabel(parameterName, newLabelValue);
    }
    public static void ChangeGlobalParameter(string parameterName, string newLabelValue)
    {
        RuntimeManager.StudioSystem.setParameterByNameWithLabel(parameterName, newLabelValue);
    }
}
