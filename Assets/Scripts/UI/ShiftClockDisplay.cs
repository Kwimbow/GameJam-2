using GameJam.Core;
using TMPro;
using UnityEngine;

public class ShiftClockDisplay : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TimeManager timeManager;
    [SerializeField] private TMP_Text clockNumberText;

    [Header("Display Style")]
    [Tooltip("If true, updates every minute (12:00, 12:01). If false, only updates on whole hours (12:00, 1:00).")]
    [SerializeField] private bool showMinutes = true;

    private void OnEnable()
    {
        if (timeManager == null) return;

        if (showMinutes)
        {
            timeManager.OnClockUpdated -= HandleClockUpdated;
            timeManager.OnClockUpdated += HandleClockUpdated;
            if (clockNumberText != null)
                clockNumberText.text = timeManager.FormattedTime;
        }
        else
        {
            timeManager.OnHourChanged -= HandleHourChanged;
            timeManager.OnHourChanged += HandleHourChanged;
            if (clockNumberText != null)
                clockNumberText.text = $"{timeManager.CurrentDisplayHour}:00";
        }
    }

    private void OnDisable()
    {
        if (timeManager == null) return;

        timeManager.OnClockUpdated -= HandleClockUpdated;
        timeManager.OnHourChanged -= HandleHourChanged;
    }

    private void HandleClockUpdated(string formattedTime, string period)
    {
        if (clockNumberText != null)
            clockNumberText.text = formattedTime;
    }

    private void HandleHourChanged(int displayHour)
    {
        if (clockNumberText != null)
            clockNumberText.text = $"{displayHour}:00";
    }
}