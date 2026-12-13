using FMOD.Studio;
using FMODUnity;
using UnityEngine;

public class BackgroundSoundManager : Singleton<BackgroundSoundManager>
{
    private EventInstance instanciaMusica;
    public EventInstance InstanciaMusica => instanciaMusica;

    public void InicializarMusica(EventReference music)
    {
        Debug.Log("Ola");
        if(Utils.IsMusicPlaying(instanciaMusica))
            return;
        instanciaMusica = Utils.FmodSoundPlay(instanciaMusica, music);
    }

    public void ChangeParameter(EventInstance instance, string parameterName, int newValue)
    {
        instance.setParameterByName(parameterName, newValue);
    }

    public void ChangeParameter(EventInstance instance, string parameterName, string newLabelValue)
    {
        instance.setParameterByNameWithLabel(parameterName, newLabelValue);
    }
}