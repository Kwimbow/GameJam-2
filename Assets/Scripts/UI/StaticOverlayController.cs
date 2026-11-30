using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using GameJam.CameraSystem;

[RequireComponent(typeof(RawImage))]
public class StaticOverlayController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SecurityCameraRig cameraRig;

    [Header("UV Scrolling")]
    [SerializeField] private Vector2 scrollSpeed = new Vector2(12f, 8f);

    [Header("Opacity States (0 to 1)")]
    [Range(0f, 1f)] [SerializeField] private float baselineAlpha = 0.08f;
    [Range(0f, 1f)] [SerializeField] private float switchBurstAlpha = 0.85f;
    [Range(0f, 1f)] [SerializeField] private float sabotagedAlpha = 1.0f;

    [Header("Switch Burst Timing")]
    [SerializeField] private float burstDuration = 0.22f;

    private RawImage staticImage;
    private Rect uvRect;
    private Coroutine burstRoutine;
    private bool isVideoSabotaged;

    private void Awake()
    {
        staticImage = GetComponent<RawImage>();
        staticImage.raycastTarget = false; // Never block clicks to HUD/malware
        uvRect = staticImage.uvRect;
        SetAlpha(baselineAlpha);
    }

    private void OnEnable()
    {
        if (cameraRig != null)
        {
            cameraRig.OnCameraChanged += HandleCameraChanged;
        }
    }

    private void OnDisable()
    {
        if (cameraRig != null)
        {
            cameraRig.OnCameraChanged -= HandleCameraChanged;
        }
    }

    private void Update()
    {
        // Scroll UVs for animated CRT noise
        uvRect.x = (uvRect.x + scrollSpeed.x * Time.unscaledDeltaTime) % 1f;
        uvRect.y = (uvRect.y + scrollSpeed.y * Time.unscaledDeltaTime) % 1f;
        staticImage.uvRect = uvRect;
    }

    private void HandleCameraChanged(int roomIndex, RoomController selectedRoom)
    {
        if (isVideoSabotaged) return;
        TriggerStaticBurst(burstDuration);
    }

    /// <summary>
    /// Briefly spikes static opacity (e.g., when switching cameras or when an entity moves).
    /// </summary>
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

    /// <summary>
    /// Called by the maintenance/sabotage system when camera video goes offline.
    /// </summary>
    public void SetVideoSabotaged(bool sabotaged)
    {
        isVideoSabotaged = sabotaged;

        if (burstRoutine != null)
        {
            StopCoroutine(burstRoutine);
            burstRoutine = null;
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