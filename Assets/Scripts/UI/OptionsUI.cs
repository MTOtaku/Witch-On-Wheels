using UnityEngine;

public class OptionsUI : MonoBehaviour
{
    [SerializeField] private GenericButton audioButton;
    [SerializeField] private GenericButton controlsButton;
    [SerializeField] private GameObject audioInformation;
    [SerializeField] private GameObject controlsInformation;

    void Start()
    {
        audioButton.Initialize(AudioAction);
        controlsButton.Initialize(ControlsAction);
    }

    private void AudioAction()
    {
        controlsInformation.SetActive(false);
        audioInformation.SetActive(true);
    }

    private void ControlsAction()
    {
        audioInformation.SetActive(false);
        controlsInformation.SetActive(true);
    }
}
