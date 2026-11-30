using System.Collections;
using GameJam.Anomalies;
using UnityEngine;
using UnityEngine.UI;

public class ThreatLevelUI : MonoBehaviour
{
    [Header("Core System Reference")]
    [SerializeField] private AnomalyManager anomalyManager;

    [Header("4 Segmented Bars (Left to Right: Green, Yellow, Red, Dark Red)")]
    [SerializeField] private Image[] threatBars;

    [Header("Bar Visibility")]
    [Range(0f, 1f)]
    [SerializeField] private float inactiveAlpha = 0f;
    [Range(0f, 1f)]
    [SerializeField] private float activeAlpha = 1f;
    [Range(0f, 15f)]
    [SerializeField] private float criticalBlinkSpeed = 8f;

    [Header("High Threat Alarm Audio")]
    [SerializeField] private AudioSource alarmAudioSource;
    [SerializeField] private AudioClip highThreatAlarmClip;
    [Tooltip("Minimum active threat bars (out of 4) required to loop the alarm (e.g., 3 or 4).")]
    [Range(1, 4)] [SerializeField] private int alarmThresholdBars = 3;

    private Coroutine blinkCoroutine;

    private void OnEnable()
    {
        if (anomalyManager != null)
        {
            anomalyManager.OnThreatLevelChanged -= HandleThreatLevelChanged;
            anomalyManager.OnThreatLevelChanged += HandleThreatLevelChanged;
            anomalyManager.OnCriticalWarningStarted -= HandleCriticalWarningStarted;
            anomalyManager.OnCriticalWarningStarted += HandleCriticalWarningStarted;
            anomalyManager.OnCriticalWarningCancelled -= HandleCriticalWarningCancelled;
            anomalyManager.OnCriticalWarningCancelled += HandleCriticalWarningCancelled;

            // Sync immediately on enable
            UpdateBarsByCount(anomalyManager.ActiveAnomalyCount);
            if (anomalyManager.IsOverloadWarningActive)
            {
                HandleCriticalWarningStarted(0f);
            }
        }
    }

    private void OnDisable()
    {
        if (anomalyManager != null)
        {
            anomalyManager.OnThreatLevelChanged -= HandleThreatLevelChanged;
            anomalyManager.OnCriticalWarningStarted -= HandleCriticalWarningStarted;
            anomalyManager.OnCriticalWarningCancelled -= HandleCriticalWarningCancelled;
        }

        StopCriticalBlink();
        StopAlarmLoop();
    }

    private void HandleThreatLevelChanged(ThreatLevel level, int activeCount)
    {
        UpdateBarsByCount(activeCount);
    }

    private void UpdateBarsByCount(int activeCount)
    {
        if (threatBars == null || threatBars.Length == 0)
        {
            UpdateThreatAlarm(activeCount);
            return;
        }

        int litBars = Mathf.Clamp(activeCount, 0, threatBars.Length);

        for (int i = 0; i < threatBars.Length; i++)
        {
            if (threatBars[i] == null) continue;

            Color c = threatBars[i].color;
            c.a = (i < litBars) ? activeAlpha : inactiveAlpha;
            threatBars[i].color = c;
        }

        UpdateThreatAlarm(litBars);
    }

    private void HandleCriticalWarningStarted(float warningSeconds)
    {
        StopCriticalBlink();
        blinkCoroutine = StartCoroutine(BlinkLastBarRoutine());
    }

    private void HandleCriticalWarningCancelled()
    {
        StopCriticalBlink();
        if (anomalyManager != null)
            UpdateBarsByCount(anomalyManager.ActiveAnomalyCount);
    }

    private void StopCriticalBlink()
    {
        if (blinkCoroutine != null)
        {
            StopCoroutine(blinkCoroutine);
            blinkCoroutine = null;
        }
    }

    private IEnumerator BlinkLastBarRoutine()
    {
        if (threatBars == null || threatBars.Length == 0) yield break;
        Image lastBar = threatBars[threatBars.Length - 1];
        if (lastBar == null) yield break;

        while (true)
        {
            float pulse = Mathf.PingPong(Time.unscaledTime * criticalBlinkSpeed, 1f);
            Color c = lastBar.color;
            c.a = Mathf.Lerp(inactiveAlpha, activeAlpha, pulse);
            lastBar.color = c;
            yield return null;
        }
    }

    private void UpdateThreatAlarm(int activeBars)
    {
        if (alarmAudioSource == null || highThreatAlarmClip == null) return;

        if (activeBars >= alarmThresholdBars)
        {
            if (alarmAudioSource.clip != highThreatAlarmClip || !alarmAudioSource.isPlaying)
            {
                alarmAudioSource.clip = highThreatAlarmClip;
                alarmAudioSource.loop = true;
                alarmAudioSource.Play();
            }
        }
        else
        {
            StopAlarmLoop();
        }
    }

    private void StopAlarmLoop()
    {
        if (alarmAudioSource != null && alarmAudioSource.clip == highThreatAlarmClip)
        {
            alarmAudioSource.Stop();
            alarmAudioSource.loop = false;
            alarmAudioSource.clip = null;
        }
    }
}