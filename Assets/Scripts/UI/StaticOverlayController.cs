using System.Collections;
using GameJam.Anomalies;
using UnityEngine;
using UnityEngine.UI;
using GameJam.CameraSystem;

[RequireComponent(typeof(RawImage))]
public class StaticOverlayController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private AnomalyManager anomalyManager;
    [SerializeField] private SecurityCameraRig cameraRig;
    [SerializeField] private MaintenanceController maintenanceController;
    [SerializeField] private ThreatLevelUI threatLevelUI;
    [SerializeField] private GameObject threatOfflineIndicator; // Optional "ERR // OFFLINE" label

    [Header("UV Scrolling")]
    [SerializeField] private Vector2 scrollSpeed = new Vector2(12f, 8f);

    [Header("Opacity States (0 to 1)")]
    [Range(0f, 1f)] [SerializeField] private float baselineAlpha = 0.08f;
    [Range(0f, 1f)] [SerializeField] private float switchBurstAlpha = 0.85f;
    [Range(0f, 1f)] [SerializeField] private float spawnStaticAlpha = 0.95f;
    [Range(0f, 1f)] [SerializeField] private float purgeWipeAlpha = 1.0f;
    [Range(0f, 1f)] [SerializeField] private float subtleGlitchAlpha = 0.35f;
    [Range(0f, 1f)] [SerializeField] private float sabotagedAlpha = 1.0f;

    [Header("Switch Burst Timing")]
    [SerializeField] private float burstDuration = 0.22f;

    [Header("Sabotage View Blocker")]
    [Tooltip("Optional dark/black UI Image behind the static RawImage so semi-transparent static textures still block 100% of the camera view.")]
    [SerializeField] private GameObject blackoutBacking;

    [Header("Static Audio SFX")]
    [SerializeField] private AudioSource staticAudioSource;
    [SerializeField] private AudioClip burstStaticClip;       // Camera switch / spawn / purge static burst
    [SerializeField] private AudioClip subtleGlitchClip;      // Optional brief tick for off-camera spawn (falls back to burstStaticClip)
    [SerializeField] private AudioClip sabotageLoopClip;      // Continuous static loop while camera system is down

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
        if (anomalyManager != null)
        {
            anomalyManager.OnAnomalySpawned -= HandleAnomalySpawned;
            anomalyManager.OnAnomalySpawned += HandleAnomalySpawned;
            anomalyManager.OnReportSucceeded -= HandleReportSucceeded;
            anomalyManager.OnReportSucceeded += HandleReportSucceeded;
        }

        if (cameraRig != null)
        {
            cameraRig.OnCameraChanged -= HandleCameraChanged;
            cameraRig.OnCameraChanged += HandleCameraChanged;
        }

        if (maintenanceController != null)
        {
            maintenanceController.OnSubsystemStateChanged -= HandleSubsystemStateChanged;
            maintenanceController.OnSubsystemStateChanged += HandleSubsystemStateChanged;

            // Sync immediately in case a subsystem is already down
            HandleSubsystemStateChanged(MaintenanceController.MaintenanceSubsystem.Camera, maintenanceController.IsCameraDown);
            HandleSubsystemStateChanged(MaintenanceController.MaintenanceSubsystem.Audio, maintenanceController.IsAudioDown);
        }
    }

    private void OnDisable()
    {
        if (anomalyManager != null)
        {
            anomalyManager.OnAnomalySpawned -= HandleAnomalySpawned;
            anomalyManager.OnReportSucceeded -= HandleReportSucceeded;
        }

        if (cameraRig != null)
        {
            cameraRig.OnCameraChanged -= HandleCameraChanged;
        }

        if (maintenanceController != null)
        {
            maintenanceController.OnSubsystemStateChanged -= HandleSubsystemStateChanged;
        }

        if (burstRoutine != null)
        {
            StopCoroutine(burstRoutine);
            burstRoutine = null;
        }

        isVideoSabotaged = false;
        if (blackoutBacking != null)
            blackoutBacking.SetActive(false);

        UpdateSabotageLoopAudio(false);
        SetAlpha(baselineAlpha);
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
        TriggerStaticBurst(burstDuration, switchBurstAlpha);
    }

    private void HandleAnomalySpawned(AnomalyBase anomaly, bool isViewedRoom)
    {
        if (isViewedRoom)
        {
            PlaySpawnStatic(1.5f);
        }
        else
        {
            PlaySubtleGlitch(0.3f);
        }
    }

    private void HandleReportSucceeded(AnomalyBase anomaly)
    {
        PlayPurgeStatic(1.0f);
    }

    public void PlaySpawnStatic(float duration = 1.5f)
    {
        TriggerStaticBurst(duration > 0f ? duration : 1.5f, spawnStaticAlpha);
    }

    public void PlayPurgeStatic(float duration = 1.0f)
    {
        TriggerStaticBurst(duration > 0f ? duration : 1.0f, purgeWipeAlpha);
    }

    public void PlaySubtleGlitch(float duration = 0.25f)
    {
        AudioClip clipToPlay = subtleGlitchClip != null ? subtleGlitchClip : burstStaticClip;
        TriggerStaticBurst(duration > 0f ? duration : 0.25f, subtleGlitchAlpha, clipToPlay);
    }

    public void TriggerStaticBurst(float duration = -1f, float peakAlpha = -1f, AudioClip overrideClip = null)
    {
        if (isVideoSabotaged) return;

        float actualDuration = duration > 0f ? duration : burstDuration;
        float actualAlpha = peakAlpha >= 0f ? peakAlpha : switchBurstAlpha;

        AudioClip clipToPlay = overrideClip != null ? overrideClip : burstStaticClip;
        if (staticAudioSource != null && clipToPlay != null)
        {
            staticAudioSource.PlayOneShot(clipToPlay);
        }

        if (burstRoutine != null)
        {
            StopCoroutine(burstRoutine);
        }

        burstRoutine = StartCoroutine(BurstCoroutine(actualDuration, actualAlpha));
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

        UpdateSabotageLoopAudio(isVideoSabotaged);
        SetAlpha(isVideoSabotaged ? sabotagedAlpha : baselineAlpha);
    }

    private void UpdateSabotageLoopAudio(bool shouldLoop)
    {
        if (staticAudioSource == null || sabotageLoopClip == null) return;

        if (shouldLoop)
        {
            if (staticAudioSource.clip != sabotageLoopClip || !staticAudioSource.isPlaying)
            {
                staticAudioSource.clip = sabotageLoopClip;
                staticAudioSource.loop = true;
                staticAudioSource.Play();
            }
        }
        else if (staticAudioSource.clip == sabotageLoopClip)
        {
            staticAudioSource.Stop();
            staticAudioSource.loop = false;
            staticAudioSource.clip = null;
        }
    }

    private IEnumerator BurstCoroutine(float duration, float peakAlpha)
    {
        SetAlpha(peakAlpha);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            SetAlpha(Mathf.Lerp(peakAlpha, baselineAlpha, t));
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