using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using GameJam.CameraSystem;

[RequireComponent(typeof(RawImage))]
public class StaticOverlayController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SecurityCameraRig cameraRig;
    [SerializeField] private MaintenanceController maintenanceController;
    [SerializeField] private ThreatLevelUI threatLevelUI;
    [SerializeField] private GameObject threatOfflineIndicator; // Optional "ERR // OFFLINE" label

    [Header("UV Scrolling")]
    [SerializeField] private Vector2 scrollSpeed = new Vector2(12f, 8f);

    [Header("Opacity States (0 to 1)")]
    [Range(0f, 1f)] [SerializeField] private float baselineAlpha = 0.08f;
    [Range(0f, 1f)] [SerializeField] private float switchBurstAlpha = 0.85f;
    [Range(0f, 1f)] [SerializeField] private float sabotagedAlpha = 1.0f;

    [Header("Switch Burst Timing")]
    [SerializeField] private float burstDuration = 0.22f;

    [Header("Sabotage View Blocker")]
    [Tooltip("Optional dark/black UI Image behind the static RawImage so semi-transparent static textures still block 100% of the camera view.")]
    [SerializeField] private GameObject blackoutBacking;

    private RawImage staticImage;
    private Rect uvRect;
    private Coroutine burstRoutine;
    private bool isVideoSabotaged;

    private void Awake()
    {
        staticImage = GetComponent<RawImage>();
        staticImage.raycastTarget = false;
        uvRect = staticImage.uvRect;
        SetAlpha(baselineAlpha);

        if (threatOfflineIndicator != null)
            threatOfflineIndicator.SetActive(false);
    }

    private void OnEnable()
    {
        if (cameraRig != null)
        {
            cameraRig.OnCameraChanged += HandleCameraChanged;
        }

        if (maintenanceController != null)
        {
            maintenanceController.OnSubsystemStateChanged += HandleSubsystemStateChanged;

            // Sync immediately in case a subsystem is already down
            HandleSubsystemStateChanged(MaintenanceController.MaintenanceSubsystem.Camera, maintenanceController.IsCameraDown);
            HandleSubsystemStateChanged(MaintenanceController.MaintenanceSubsystem.Audio, maintenanceController.IsAudioDown);
        }
    }

    private void OnDisable()
    {
        if (cameraRig != null)
        {
            cameraRig.OnCameraChanged -= HandleCameraChanged;
        }

        if (maintenanceController != null)
        {
            maintenanceController.OnSubsystemStateChanged -= HandleSubsystemStateChanged;
        }
    }

    private void Update()
    {
        uvRect.x = (uvRect.x + scrollSpeed.x * Time.unscaledDeltaTime) % 1f;
        uvRect.y = (uvRect.y + scrollSpeed.y * Time.unscaledDeltaTime) % 1f;
        staticImage.uvRect = uvRect;
    }

    private void HandleSubsystemStateChanged(MaintenanceController.MaintenanceSubsystem subsystem, bool isDown)
    {
        if (subsystem == MaintenanceController.MaintenanceSubsystem.Camera)
        {
            SetVideoSabotaged(isDown);

            if (threatLevelUI != null)
                threatLevelUI.gameObject.SetActive(!isDown);

            if (threatOfflineIndicator != null)
                threatOfflineIndicator.SetActive(isDown);
        }
        else if (subsystem == MaintenanceController.MaintenanceSubsystem.Audio)
        {
            if (cameraRig != null)
                cameraRig.SetAudioSabotaged(isDown);
        }
    }

    private void HandleCameraChanged(int roomIndex, RoomController selectedRoom)
    {
        if (isVideoSabotaged) return;
        TriggerStaticBurst(burstDuration);
    }

    public void TriggerStaticBurst(float duration = -1f)
    {
        if (isVideoSabotaged) return;

        float actualDuration = duration > 0f ? duration : burstDuration;

        if (burstRoutine != null)
        {
            StopCoroutine(burstRoutine);
        }

        burstRoutine = StartCoroutine(BurstCoroutine(actualDuration));
    }

    public void SetVideoSabotaged(bool sabotaged)
    {
        isVideoSabotaged = sabotaged;

        if (burstRoutine != null)
        {
            StopCoroutine(burstRoutine);
            burstRoutine = null;
        }

        if (blackoutBacking != null)
        {
            blackoutBacking.SetActive(isVideoSabotaged);
        }

        SetAlpha(isVideoSabotaged ? sabotagedAlpha : baselineAlpha);
    }

    private IEnumerator BurstCoroutine(float duration)
    {
        SetAlpha(switchBurstAlpha);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            SetAlpha(Mathf.Lerp(switchBurstAlpha, baselineAlpha, t));
            yield return null;
        }

        SetAlpha(isVideoSabotaged ? sabotagedAlpha : baselineAlpha);
        burstRoutine = null;
    }

    private void SetAlpha(float alpha)
    {
        if (staticImage == null) return;
        Color c = staticImage.color;
        c.a = alpha;
        staticImage.color = c;
    }
}