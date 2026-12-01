using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Controla a CinemachineCamera através de 4 momentos:
///   Ground   -> No chão, pelas cidades
///   Grind    -> Durante o Railgrinding
///   Boost    -> Boost durante o railgrinding
///   Dialogue -> zoom-in durante diálogos (inativo por enquanto)
///
/// Prioridade da câmera: Diálogo > Boost > Grind > Ground.
/// </summary>
public class RailCameraZoom : MonoBehaviour
{
    public enum CameraMoment { Ground, Grind, Boost, Dialogue }

    /// <summary>
    /// Everything that can change per moment on the Position Composer
    /// (besides zoom and screen position, which have their own fields).
    /// Values are ABSOLUTE (not offsets).
    /// </summary>
    [System.Serializable]
    public class ComposerProfile
    {
        [Header("Dead Zone")]
        public bool deadZoneEnabled = false;
        [Tooltip("Screen-space size of the dead zone (0 to 2).")]
        public Vector2 deadZoneSize = new Vector2(0.2f, 0.2f);

        [Header("Hard Limits")]
        public bool hardLimitsEnabled = false;
        [Tooltip("Screen-space size of the hard limits (0 to 2).")]
        public Vector2 hardLimitsSize = new Vector2(0.8f, 0.8f);
        [Tooltip("Offset of the hard limits from the screen position.")]
        public Vector2 hardLimitsOffset = Vector2.zero;

        [Header("Lookahead")]
        public bool lookaheadEnabled = false;
        [Range(0f, 1f)] public float lookaheadTime = 0.2f;
        [Range(0f, 30f)] public float lookaheadSmoothing = 10f;
        public bool lookaheadIgnoreY = false;
    }

    [Header("References")]
    [SerializeField] private CinemachineCamera cmCamera;
    [SerializeField] private PlayerController player;

    // ------------------------------------------------------------------
    // ZOOM
    // ------------------------------------------------------------------
    [Header("Zoom out amounts (added to the original lens size)")]
    [SerializeField] private float grindZoomOut = 2f;
    [SerializeField] private float boostZoomOut = 4f;

    [Header("Zoom speed (seconds to reach target, lower = faster)")]
    [SerializeField] private float zoomOutTime = 0.4f;
    [SerializeField] private float zoomInTime = 0.6f;

    // ------------------------------------------------------------------
    // SCREEN POSITION
    // ------------------------------------------------------------------
    [Header("Screen Position (Composition)")]
    [Tooltip("Added to the original Screen Position while rail grinding. (0,0) is screen center.")]
    public Vector2 grindScreenPositionOffset = new Vector2(0f, -0.15f);
    [Tooltip("Added to the original Screen Position while boosting (replaces the grind offset).")]
    public Vector2 boostScreenPositionOffset = new Vector2(0f, -0.25f);
    [Tooltip("Seconds to shift the screen position when grinding/boosting starts.")]
    [SerializeField] private float screenPosInTime = 0.4f;
    [Tooltip("Seconds to shift the screen position back when it ends.")]
    [SerializeField] private float screenPosOutTime = 0.6f;

    // ------------------------------------------------------------------
    // DEAD ZONE / HARD LIMITS / LOOKAHEAD PER MOMENT
    // ------------------------------------------------------------------
    [Header("Composer Settings per Moment (absolute values)")]
    [Tooltip("If true, the Ground profile is read from the camera when the game starts, " +
             "so Ground always matches what you set on the Position Composer. " +
             "Untick it to type the Ground values manually below.")]
    [SerializeField] private bool captureGroundFromCamera = true;
    [SerializeField] private ComposerProfile groundProfile = new ComposerProfile();
    [SerializeField]
    private ComposerProfile grindProfile = new ComposerProfile
    {
        lookaheadEnabled = true,
        lookaheadTime = 0.3f,
        lookaheadSmoothing = 10f
    };
    [SerializeField]
    private ComposerProfile boostProfile = new ComposerProfile
    {
        lookaheadEnabled = true,
        lookaheadTime = 0.5f,
        lookaheadSmoothing = 15f
    };

    [Tooltip("Seconds for dead zone / hard limits / lookahead values to blend between moments.")]
    [SerializeField] private float composerBlendTime = 0.4f;

    // ------------------------------------------------------------------
    // DIALOGUE
    // ------------------------------------------------------------------
    [Header("Dialogue")]
    [Tooltip("How much the lens size is REDUCED during dialogue (zoom in). Subtracted from the original size.")]
    [SerializeField] private float dialogueZoomIn = 1.5f;
    [Tooltip("Seconds to zoom in when a dialogue starts.")]
    [SerializeField] private float dialogueZoomInTime = 0.5f;
    [Tooltip("Added to the original Screen Position during dialogue (e.g. shift to frame the NPC).")]
    public Vector2 dialogueScreenPositionOffset = Vector2.zero;
    [Tooltip("If true, dialogue uses the Ground dead zone/hard limits/lookahead. Untick to use the custom profile below.")]
    [SerializeField] private bool dialogueUsesGroundProfile = true;
    [SerializeField] private ComposerProfile dialogueProfile = new ComposerProfile();

    // ------------------------------------------------------------------
    // BEHAVIOUR
    // ------------------------------------------------------------------
    [Header("Behaviour")]
    [Tooltip("Seconds the player must be grounded before zooming back in (avoids flicker).")]
    [SerializeField] private float groundedConfirmTime = 0.05f;

    // ------------------------------------------------------------------
    // PRIVATE STATE
    // ------------------------------------------------------------------
    private CinemachinePositionComposer positionComposer;

    private float originalSize;
    private float sizeVelocity;
    private bool zoomSession;     // from grind start until landing
    private float groundedTimer;

    private Vector2 originalScreenPosition;
    private Vector2 screenPosVelocity;

    // Smoothing velocities for the composer settings
    private Vector2 deadZoneVelocity;
    private Vector2 hardLimitsSizeVelocity;
    private Vector2 hardLimitsOffsetVelocity;
    private float lookaheadTimeVelocity;
    private float lookaheadSmoothingVelocity;

    // =====================================================================
    //  DIALOGUE SETUP (read this when you're ready to connect the boolean)
    // =====================================================================
    // The whole dialogue camera logic below is ALREADY WORKING; it is just
    // waiting for this single bool to become true. Right now nothing sets it,
    // so it stays false and the camera behaves exactly as before.
    private bool dialogueActive = false;

    // There are two ways to feed the bool. Pick ONE and uncomment it.
    //
    // ---------------------------------------------------------------------
    // OPTION A  -  POLLING (this script reads the other script's variable)
    // ---------------------------------------------------------------------
    // Use this when the other script has a public bool like "isOnDialogue".
    //
    // 1) Uncomment the field below and change the type/name to your real script:
    //
    //      [SerializeField] private DialogueManager dialogueSource;
    //
    // 2) Drag the object that has that script into the new slot in the Inspector
    //    (or find it in Start() with FindFirstObjectByType<DialogueManager>()).
    //
    // 3) In Update(), uncomment the line marked "OPTION A" so the bool is read
    //    every frame BEFORE anything else uses it:
    //
    //      dialogueActive = dialogueSource != null && dialogueSource.isOnDialogue;
    //
    // ---------------------------------------------------------------------
    // OPTION B  -  PUSHING (the dialogue script tells the camera)
    // ---------------------------------------------------------------------
    // Use this if you'd rather call the camera only when a dialogue starts/ends.
    //
    // 1) Uncomment this method:
    //
    //      public void SetDialogueActive(bool active)
    //      {
    //          dialogueActive = active;
    //      }
    //
    // 2) In your dialogue script, call it when the conversation begins and ends:
    //
    //      railCameraZoom.SetDialogueActive(true);   // dialogue starts
    //      railCameraZoom.SetDialogueActive(false);  // dialogue ends
    //
    // ---------------------------------------------------------------------
    // WHY THIS CAN'T BREAK THE OTHER MOMENTS
    // ---------------------------------------------------------------------
    // - Dialogue has the highest priority, so it always wins over Grind/Boost.
    // - If the player jumps from a rail straight into an NPC, the pending
    //   "zoom out until landing" session is cancelled the moment the dialogue
    //   starts. Without this the camera would stay zoomed out, or zoom back out
    //   as soon as the dialogue ended.
    // - All values use SmoothDamp, which keeps its velocity, so switching from
    //   a zoomed-out rail camera to the dialogue zoom is a smooth blend with
    //   no snapping.
    // - When the dialogue ends, the camera resolves the moment from the player's
    //   real state again (normally Ground), so nothing gets stuck.
    // =====================================================================

    private void Start()
    {
        if (cmCamera == null) cmCamera = GetComponent<CinemachineCamera>();
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        originalSize = cmCamera.Lens.OrthographicSize;

        positionComposer = cmCamera.GetComponent<CinemachinePositionComposer>();
        if (positionComposer != null)
        {
            originalScreenPosition = positionComposer.Composition.ScreenPosition;

            if (captureGroundFromCamera)
                groundProfile = ReadProfileFromCamera();
        }
        else
        {
            Debug.LogWarning("No CinemachinePositionComposer found on the camera; composition settings will be ignored.", this);
        }
    }

    private void Update()
    {
        if (player == null) return;

        // OPTION A (uncomment once you've set up the field above):
        // dialogueActive = dialogueSource != null && dialogueSource.isOnDialogue;

        if (dialogueActive)
        {
            // Dialogue overrides any rail session (e.g. jumped off a rail into an NPC).
            zoomSession = false;
            groundedTimer = 0f;
        }
        else
        {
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
        }

        CameraMoment moment = GetCurrentMoment();

        UpdateZoom(moment);
        UpdateComposition(moment);
        UpdateLookahead(moment);
    }

    /// <summary>Dialogue > Boost > Grind > Ground. Zoom session keeps Grind/Boost until landing.</summary>
    private CameraMoment GetCurrentMoment()
    {
        if (dialogueActive) return CameraMoment.Dialogue;
        if (!zoomSession) return CameraMoment.Ground;
        return player.RailBoostActive ? CameraMoment.Boost : CameraMoment.Grind;
    }

    private ComposerProfile GetProfile(CameraMoment moment)
    {
        switch (moment)
        {
            case CameraMoment.Grind: return grindProfile;
            case CameraMoment.Boost: return boostProfile;
            case CameraMoment.Dialogue: return dialogueUsesGroundProfile ? groundProfile : dialogueProfile;
            default: return groundProfile;
        }
    }

    // ------------------------------------------------------------------
    // ZOOM
    // ------------------------------------------------------------------
    private void UpdateZoom(CameraMoment moment)
    {
        float target = originalSize;
        switch (moment)
        {
            case CameraMoment.Grind: target += grindZoomOut; break;
            case CameraMoment.Boost: target += boostZoomOut; break;
            case CameraMoment.Dialogue: target = Mathf.Max(0.1f, originalSize - dialogueZoomIn); break;
        }

        var lens = cmCamera.Lens;

        float smoothTime;
        if (moment == CameraMoment.Dialogue)
            smoothTime = dialogueZoomInTime;
        else
            smoothTime = target > lens.OrthographicSize ? zoomOutTime : zoomInTime;

        float newSize = Mathf.SmoothDamp(lens.OrthographicSize, target, ref sizeVelocity, smoothTime);

        if (Mathf.Abs(newSize - target) < 0.01f)
        {
            newSize = target;
            sizeVelocity = 0f;
        }

        lens.OrthographicSize = newSize;
        cmCamera.Lens = lens;
    }

    // ------------------------------------------------------------------
    // COMPOSITION: screen position + dead zone + hard limits
    // (done in one read/write so nothing overwrites anything else)
    // ------------------------------------------------------------------
    private void UpdateComposition(CameraMoment moment)
    {
        if (positionComposer == null) return;

        // ---- Screen position (boost > grind, same behaviour as before; dialogue on top) ----
        Vector2 targetScreenPos = originalScreenPosition;
        bool offsetActive = false;

        if (moment == CameraMoment.Dialogue)
        {
            targetScreenPos += dialogueScreenPositionOffset;
            offsetActive = true;
        }
        else if (player.RailBoostActive)
        {
            targetScreenPos += boostScreenPositionOffset;
            offsetActive = true;
        }
        else if (player.IsGrinding)
        {
            targetScreenPos += grindScreenPositionOffset;
            offsetActive = true;
        }

        var composition = positionComposer.Composition;

        float posSmoothTime = offsetActive ? screenPosInTime : screenPosOutTime;
        Vector2 newPos = Vector2.SmoothDamp(composition.ScreenPosition, targetScreenPos, ref screenPosVelocity, posSmoothTime);
        if ((newPos - targetScreenPos).sqrMagnitude < 0.0001f)
        {
            newPos = targetScreenPos;
            screenPosVelocity = Vector2.zero;
        }
        composition.ScreenPosition = newPos;

        // ---- Dead zone & hard limits ----
        // Sizes are always blended (even while disabled) so enabling them never pops.
        ComposerProfile profile = GetProfile(moment);

        composition.DeadZone.Enabled = profile.deadZoneEnabled;
        composition.DeadZone.Size = SmoothVec2(composition.DeadZone.Size, profile.deadZoneSize,
                                               ref deadZoneVelocity, composerBlendTime);

        composition.HardLimits.Enabled = profile.hardLimitsEnabled;
        composition.HardLimits.Size = SmoothVec2(composition.HardLimits.Size, profile.hardLimitsSize,
                                                 ref hardLimitsSizeVelocity, composerBlendTime);
        composition.HardLimits.Offset = SmoothVec2(composition.HardLimits.Offset, profile.hardLimitsOffset,
                                                   ref hardLimitsOffsetVelocity, composerBlendTime);

        positionComposer.Composition = composition;
    }

    // ------------------------------------------------------------------
    // LOOKAHEAD
    // ------------------------------------------------------------------
    private void UpdateLookahead(CameraMoment moment)
    {
        if (positionComposer == null) return;

        ComposerProfile profile = GetProfile(moment);
        var lookahead = positionComposer.Lookahead;

        lookahead.Enabled = profile.lookaheadEnabled;
        lookahead.IgnoreY = profile.lookaheadIgnoreY;

        lookahead.Time = Mathf.SmoothDamp(lookahead.Time, profile.lookaheadTime,
                                          ref lookaheadTimeVelocity, composerBlendTime);
        lookahead.Smoothing = Mathf.SmoothDamp(lookahead.Smoothing, profile.lookaheadSmoothing,
                                               ref lookaheadSmoothingVelocity, composerBlendTime);

        positionComposer.Lookahead = lookahead;
    }

    // ------------------------------------------------------------------
    // HELPERS
    // ------------------------------------------------------------------
    private static Vector2 SmoothVec2(Vector2 current, Vector2 target, ref Vector2 velocity, float smoothTime)
    {
        Vector2 result = Vector2.SmoothDamp(current, target, ref velocity, smoothTime);
        if ((result - target).sqrMagnitude < 0.00001f)
        {
            result = target;
            velocity = Vector2.zero;
        }
        return result;
    }

    private ComposerProfile ReadProfileFromCamera()
    {
        var c = positionComposer.Composition;
        var l = positionComposer.Lookahead;

        return new ComposerProfile
        {
            deadZoneEnabled = c.DeadZone.Enabled,
            deadZoneSize = c.DeadZone.Size,
            hardLimitsEnabled = c.HardLimits.Enabled,
            hardLimitsSize = c.HardLimits.Size,
            hardLimitsOffset = c.HardLimits.Offset,
            lookaheadEnabled = l.Enabled,
            lookaheadTime = l.Time,
            lookaheadSmoothing = l.Smoothing,
            lookaheadIgnoreY = l.IgnoreY
        };
    }
}