using UnityEngine;

public class LevelMusicManager : MonoBehaviour
{
    private const string CITY_LABEL = "cidade";
    private const string GAMEPLAY_LABEL = "gameplay";

    private const string PARAMETER_NAME = "gameplay";

    void OnEnable()
    {
        GameEvents.Audio.SetRailGrinding += SetLevelMusic;
    }

    void OnDisable()
    {
         GameEvents.Audio.SetRailGrinding -= SetLevelMusic;
    }

    private void ChangeTypeMusic(string parameterTypeMusic)
    {
        BackgroundSoundManager.Instance.ChangeParameter(BackgroundSoundManager.Instance.InstanciaMusica, PARAMETER_NAME , parameterTypeMusic);
    }

    private void SetLevelMusic(bool IsGrinding)
    {
        string musicParameter = IsGrinding ? GAMEPLAY_LABEL : CITY_LABEL;
        ChangeTypeMusic(musicParameter);
    }
}
