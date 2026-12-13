using FMOD;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.UI;

public class AudioInfoController : MonoBehaviour
{
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    private const string VCA_MASTER_PATH = "vca:/geral";
    private string VCA_MUSIC_PATH = "vca:/music";

    private string VCA_SFX_PATH = "vca:/sound effects";

    private VCA masterVCA;
    private VCA sfxVCA;

    private VCA musicVCA;


    void Start()
    {
        masterVCA = Utils.GetFmodVCA(VCA_MASTER_PATH);
        musicVCA = Utils.GetFmodVCA(VCA_MUSIC_PATH);
        sfxVCA = Utils.GetFmodVCA(VCA_SFX_PATH);
        masterSlider.value = Utils.GetVolumeFromVCA(masterVCA);
        musicSlider.value = Utils.GetVolumeFromVCA(musicVCA);
        sfxSlider.value = Utils.GetVolumeFromVCA(sfxVCA);
    }

    public void ChangeVolumeMaster()
    {
        Utils.SetVolumeInVCA(masterSlider.value, masterVCA);
    }

    public void ChangeVolumeMusic()
    {
        Utils.SetVolumeInVCA(musicSlider.value, musicVCA);
    }

    public void ChangeVolumeSFX()
    {
        Utils.SetVolumeInVCA(sfxSlider.value, sfxVCA);
    }
}


