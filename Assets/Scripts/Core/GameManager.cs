using System;
using GameJam.Anomalies;
using GameJam.CameraSystem;
using UnityEngine;

namespace GameJam.Core
{
    /// <summary>
    /// Overall match lifecycle state.
    /// </summary>
    public enum GameState
    {
        Playing = 0,
        Won = 1,
        Lost = 2
    }

    /// <summary>
    /// Coordinates shift start/end, anomaly quota tracking, and win/loss evaluation without Singletons.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("Core Systems")]
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private AnomalyManager anomalyManager;
        [SerializeField] private JumpscareController jumpscareController;
        [SerializeField] private SecurityCameraRig securityCameraRig;

        [Header("Win / Loss Rules")]
        [SerializeField] private int requiredAnomalyQuota = 10;
        [SerializeField] private bool startShiftOnStart = true;

        private bool isSubscribed;

        public GameState CurrentState { get; private set; } = GameState.Playing;
        public int ReportedAnomaliesCount { get; private set; }
        public int RequiredAnomalyQuota => requiredAnomalyQuota;

        /// <summary>
        /// Fired whenever GameState transitions (Playing, Won, Lost).
        /// </summary>
        public event Action<GameState> OnGameStateChanged;

        /// <summary>
        /// Fired whenever the reported anomaly count updates. Parameters: (reportedCount, requiredQuota).
        /// </summary>
        public event Action<int, int> OnReportCountChanged;

        /// <summary>
        /// Fired when the player survives until 6:00 AM and meets the anomaly quota.
        /// Parameters: (reportedCount, requiredQuota).
        /// </summary>
        public event Action<int, int> OnGameWon;

        /// <summary>
        /// Fired when the player loses via Threat Overload or Quota Failure. Parameter: loss reason.
        /// </summary>
        public event Action<string> OnGameLost;

        private void Awake()
        {
            if (requiredAnomalyQuota < 0)
            {
                requiredAnomalyQuota = 0;
            }

            ValidateReferences();
        }

        private void OnEnable()
        {
            SubscribeToSystems();
        }

        private void OnDisable()
        {
            UnsubscribeFromSystems();
        }

        private void Start()
        {
            if (startShiftOnStart)
            {
                StartGame();
            }
        }

        /// <summary>
        /// Starts or restarts the shift, resetting quota tracking and starting TimeManager and AnomalyManager.
        /// </summary>
        public void StartGame()
        {
            SubscribeToSystems();

            ReportedAnomaliesCount = 0;
            CurrentState = GameState.Playing;

            OnGameStateChanged?.Invoke(CurrentState);
            OnReportCountChanged?.Invoke(ReportedAnomaliesCount, requiredAnomalyQuota);

            if (timeManager != null)
            {
                timeManager.StartShift();
            }

            if (anomalyManager != null)
            {
                anomalyManager.StartSpawning();
            }
        }

        private void HandleReportSucceeded(AnomalyBase _)
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            ReportedAnomaliesCount++;
            OnReportCountChanged?.Invoke(ReportedAnomaliesCount, requiredAnomalyQuota);
        }

        private void HandleShiftEnded()
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            if (ReportedAnomaliesCount >= requiredAnomalyQuota)
            {
                EndGameWon();
            }
            else
            {
                EndGameLost($"Shift ended at 6:00 AM below anomaly quota ({ReportedAnomaliesCount}/{requiredAnomalyQuota}).");
            }
        }

        private void HandleThreatOverload()
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            EndGameLost("Facility Threat Level reached Critical Overload.");
        }

        private void EndGameWon()
        {
            CurrentState = GameState.Won;
            StopGameplaySystems();

            OnGameStateChanged?.Invoke(CurrentState);
            OnGameWon?.Invoke(ReportedAnomaliesCount, requiredAnomalyQuota);
        }

        private void EndGameLost(string reason)
        {
            CurrentState = GameState.Lost;
            StopGameplaySystems();

            OnGameStateChanged?.Invoke(CurrentState);
            OnGameLost?.Invoke(reason);

            if (jumpscareController != null)
            {
                jumpscareController.TriggerJumpscare(reason);
            }
            else
            {
                Debug.LogWarning($"[GameManager] JumpscareController is not assigned (loss reason: {reason}).", this);
            }
        }

        private void StopGameplaySystems()
        {
            if (timeManager != null)
            {
                timeManager.StopShift();
            }

            if (anomalyManager != null)
            {
                anomalyManager.StopSpawning();
                anomalyManager.ResolveAllActiveAnomalies();
            }
        }

        private void SubscribeToSystems()
        {
            if (isSubscribed)
            {
                return;
            }

            if (timeManager != null)
            {
                timeManager.OnShiftEnded += HandleShiftEnded;
            }

            if (anomalyManager != null)
            {
                anomalyManager.OnReportSucceeded += HandleReportSucceeded;
                anomalyManager.OnThreatOverload += HandleThreatOverload;
            }

            isSubscribed = true;
        }

        private void UnsubscribeFromSystems()
        {
            if (!isSubscribed)
            {
                return;
            }

            if (timeManager != null)
            {
                timeManager.OnShiftEnded -= HandleShiftEnded;
            }

            if (anomalyManager != null)
            {
                anomalyManager.OnReportSucceeded -= HandleReportSucceeded;
                anomalyManager.OnThreatOverload -= HandleThreatOverload;
            }

            isSubscribed = false;
        }

        private void ValidateReferences()
        {
            if (timeManager == null)
            {
                Debug.LogWarning("[GameManager] TimeManager is not assigned.", this);
            }

            if (anomalyManager == null)
            {
                Debug.LogWarning("[GameManager] AnomalyManager is not assigned.", this);
            }

            if (jumpscareController == null)
            {
                Debug.LogWarning("[GameManager] JumpscareController is not assigned.", this);
            }

            if (securityCameraRig == null)
            {
                Debug.LogWarning("[GameManager] SecurityCameraRig is not assigned.", this);
            }
        }
    }
}
