using System.Collections;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class CutSceneManager : MonoBehaviour
{
    [SerializeField] private VideoPlayer video;
    [SerializeField] private float waitingTimerForFadeout;
    private const string TITLE_SCREEN_SCENE = "MainMenu";

    [SerializeField] private EventReference _cutSceneSound;

    private EventInstance cutSceneInstance;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        ShowVideo();
    }

    void OnDisable()
    {
    }

    private void ShowVideo(){
        StartCoroutine(CoroutineShowVideo());
    }
    IEnumerator CoroutineShowVideo()
    {
        yield return new WaitForSeconds(1f);
        yield return new WaitUntil(() => !video.isPlaying);
        video.Pause();
        Debug.Log("Ola sadhjklfsadhlkjfhlkj");
        GoToMainMenu();
    }

    private void GoToMainMenu()
    {
        SceneManager.LoadScene(TITLE_SCREEN_SCENE);
    }
}
