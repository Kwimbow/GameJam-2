using System;
using System.Collections;
using UnityEngine;

namespace GameJam.Core
{
    /// <summary>
    /// Tracks the 6-hour night shift (12:00 AM to 6:00 AM over 270 unscaled seconds by default).
    /// </summary>
    public class TimeManager : MonoBehaviour
    {
        [Header("Shift Timing")]
        [SerializeField] private float shiftDurationSeconds = 270f;
        [SerializeField] private int totalShiftHours = 6;
        [SerializeField] private int startingHourDisplay = 12;

        private Coroutine shiftCoroutine;
        private int lastBroadcastHourIndex = -1;
        private int lastBroadcastMinute = -1;

        public bool IsRunning { get; private set; }
        public float ShiftDurationSeconds => shiftDurationSeconds;
        public float ElapsedSeconds { get; private set; }
        public float RemainingSeconds => Mathf.Max(0f, shiftDurationSeconds - ElapsedSeconds);
        public float NormalizedProgress =>
            shiftDurationSeconds > 0f ? Mathf.Clamp01(ElapsedSeconds / shiftDurationSeconds) : 1f;

        /// <summary>
        /// Elapsed in-game hours from 0 (12:00 AM) to 6 (6:00 AM).
        /// </summary>
        public int CurrentElapsedHours { get; private set; }

        /// <summary>
        /// Clock hour in 12-hour format (12, 1, 2, 3, 4, 5, 6).
        /// </summary>
        public int CurrentDisplayHour { get; private set; } = 12;

        /// <summary>
        /// Current in-game minute (0..59).
        /// </summary>
        public int CurrentMinute { get; private set; }

        /// <summary>
        /// Period suffix ("AM") for Person 3's clock UI.
        /// </summary>
        public string CurrentPeriod => "AM";

        /// <summary>
        /// Formatted time string (e.g., "12:00", "3:45", "6:00") for Person 3's Clock TMP text.
        /// </summary>
        public string FormattedTime => $"{CurrentDisplayHour}:{CurrentMinute:00}";

        /// <summary>
        /// Fired whenever the in-game hour advances (passes display hour: 12, 1, 2, 3, 4, 5, 6).
        /// </summary>
        public event Action<int> OnHourChanged;

        /// <summary>
        /// Fired whenever the displayed clock minute changes. Parameters: (formattedTime, amPmPeriod).
        /// </summary>
        public event Action<string, string> OnClockUpdated;

        /// <summary>
        /// Fired once when the shift reaches 6:00 AM.
        /// </summary>
        public event Action OnShiftEnded;

        private void Awake()
        {
            if (shiftDurationSeconds <= 0f)
            {
                Debug.LogWarning("[TimeManager] Shift Duration Seconds must be positive. Resetting to 270s.", this);
                shiftDurationSeconds = 270f;
            }

            if (totalShiftHours <= 0)
            {
                Debug.LogWarning("[TimeManager] Total Shift Hours must be positive. Resetting to 6.", this);
                totalShiftHours = 6;
            }
        }

        private void OnDisable()
        {
            StopShift();
        }

        /// <summary>
        /// Resets the shift clock to 12:00 AM and starts the unscaled countdown.
        /// </summary>
        public void StartShift()
        {
            StopShift();

            ElapsedSeconds = 0f;
            lastBroadcastHourIndex = -1;
            lastBroadcastMinute = -1;
            IsRunning = true;

            UpdateClockFromElapsed(0f);
            shiftCoroutine = StartCoroutine(ShiftRoutine());
        }

        /// <summary>
        /// Stops the shift timer immediately (e.g., on early loss or scene teardown).
        /// </summary>
        public void StopShift()
        {
            IsRunning = false;

            if (shiftCoroutine != null)
            {
                StopCoroutine(shiftCoroutine);
                shiftCoroutine = null;
            }
        }

        private IEnumerator ShiftRoutine()
        {
            while (IsRunning && ElapsedSeconds < shiftDurationSeconds)
            {
                yield return null;

                if (!IsRunning)
                {
                    yield break;
                }

                // Use unscaledDeltaTime so Time.timeScale pauses do not extend the real-time 270s shift.
                ElapsedSeconds = Mathf.Min(shiftDurationSeconds, ElapsedSeconds + Time.unscaledDeltaTime);
                UpdateClockFromElapsed(ElapsedSeconds);
            }

            if (!IsRunning)
            {
                yield break;
            }

            IsRunning = false;
            shiftCoroutine = null;
            OnShiftEnded?.Invoke();
        }

        private void UpdateClockFromElapsed(float elapsed)
        {
            float progress = shiftDurationSeconds > 0f ? Mathf.Clamp01(elapsed / shiftDurationSeconds) : 1f;
            int totalMinutes = Mathf.FloorToInt(progress * totalShiftHours * 60f);
            totalMinutes = Mathf.Clamp(totalMinutes, 0, totalShiftHours * 60);

            int hourIndex = totalMinutes / 60;
            int minute = totalMinutes % 60;
            int displayHour = ConvertHourIndexTo12Hour(hourIndex);

            CurrentElapsedHours = hourIndex;
            CurrentDisplayHour = displayHour;
            CurrentMinute = minute;

            if (hourIndex != lastBroadcastHourIndex)
            {
                lastBroadcastHourIndex = hourIndex;
                OnHourChanged?.Invoke(displayHour);
            }

            if (minute != lastBroadcastMinute || hourIndex == totalShiftHours)
            {
                lastBroadcastMinute = minute;
                OnClockUpdated?.Invoke(FormattedTime, CurrentPeriod);
            }
        }

        private int ConvertHourIndexTo12Hour(int hourIndex)
        {
            if (hourIndex == 0)
            {
                return startingHourDisplay;
            }

            int hour = (startingHourDisplay + hourIndex) % 12;
            return hour == 0 ? 12 : hour;
        }
    }
}
