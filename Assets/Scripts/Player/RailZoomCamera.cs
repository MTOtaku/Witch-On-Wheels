using Unity.Cinemachine;
using UnityEngine;

public class RailCameraZoom : MonoBehaviour

{

    [Header("References")]
    [SerializeField] private CinemachineCamera cmCamera;
    [SerializeField] private PlayerController player;

    [Header("Zoom out amounts (added to the original lens size)")]
    [SerializeField] private float grindZoomOut = 2f;
    [SerializeField] private float boostZoomOut = 4f;

    [Header("Zoom speed (seconds to reach target, lower = faster)")]
    [SerializeField] private float zoomOutTime = 0.4f;
    [SerializeField] private float zoomInTime = 0.6f;

    [Header("Screen Position (Composition)")]
    [Tooltip("Added to the original Screen Position while rail grinding. (0,0) is screen center.")]
    public Vector2 grindScreenPositionOffset = new Vector2(0f, -0.15f);
    [Tooltip("Added to the original Screen Position while boosting (replaces the grind offset).")]
    public Vector2 boostScreenPositionOffset = new Vector2(0f, -0.25f);
    [Tooltip("Seconds to shift the screen position when grinding/boosting starts.")]
    [SerializeField] private float screenPosInTime = 0.4f;
    [Tooltip("Seconds to shift the screen position back when it ends.")]
    [SerializeField] private float screenPosOutTime = 0.6f;

    [Header("Behaviour")]
    [Tooltip("Seconds the player must be grounded before zooming back in (avoids flicker).")]
    [SerializeField] private float groundedConfirmTime = 0.05f;

    private CinemachinePositionComposer positionComposer;

    private float originalSize;
    private float sizeVelocity;
    private bool zoomSession;     // from grind start until landing
    private float groundedTimer;

    private Vector2 originalScreenPosition;
    private Vector2 screenPosVelocity;

    private void Start()
    {
        if (cmCamera == null) cmCamera = GetComponent<CinemachineCamera>();
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        originalSize = cmCamera.Lens.OrthographicSize;

        positionComposer = cmCamera.GetComponent<CinemachinePositionComposer>();
        if (positionComposer != null)
            originalScreenPosition = positionComposer.Composition.ScreenPosition;
        else
            Debug.LogWarning("No CinemachinePositionComposer found on the camera; screen position offset will be ignored.", this);
    }

    private void Update()
    {
        if (player == null) return;

        if (player.IsGrinding)
            zoomSession = true;

        // Landing: grounded and not on a rail, held for a short moment
        if (zoomSession)
        {
            bool landed = player.isGrounded && !player.IsGrinding;
            groundedTimer = landed ? groundedTimer + Time.deltaTime : 0f;

            if (groundedTimer >= groundedConfirmTime)
            {
                zoomSession = false;
                groundedTimer = 0f;
            }
        }

        UpdateZoom();
        UpdateScreenPosition();
    }

    private void UpdateZoom()
    {
        float target = originalSize;
        if (zoomSession)
            target += player.RailBoostActive ? boostZoomOut : grindZoomOut;

        var lens = cmCamera.Lens;
        float smoothTime = target > lens.OrthographicSize ? zoomOutTime : zoomInTime;
        float newSize = Mathf.SmoothDamp(lens.OrthographicSize, target, ref sizeVelocity, smoothTime);

        if (Mathf.Abs(newSize - target) < 0.01f)
        {
            newSize = target;
            sizeVelocity = 0f;
        }

        lens.OrthographicSize = newSize;
        cmCamera.Lens = lens;
    }

    private void UpdateScreenPosition()
    {
        if (positionComposer == null) return;

        // Boost takes priority over grind; no offset when neither is active
        Vector2 target = originalScreenPosition;
        bool offsetActive = false;

        if (player.RailBoostActive)
        {
            target += boostScreenPositionOffset;
            offsetActive = true;
        }
        else if (player.IsGrinding)
        {
            target += grindScreenPositionOffset;
            offsetActive = true;
        }

        var composition = positionComposer.Composition;
        float smoothTime = offsetActive ? screenPosInTime : screenPosOutTime;
        Vector2 newPos = Vector2.SmoothDamp(composition.ScreenPosition, target, ref screenPosVelocity, smoothTime);

        if ((newPos - target).sqrMagnitude < 0.0001f)
        {
            newPos = target;
            screenPosVelocity = Vector2.zero;
        }

        composition.ScreenPosition = newPos;
        positionComposer.Composition = composition;
    }
}