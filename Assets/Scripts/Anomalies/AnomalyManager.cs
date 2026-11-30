using System;
using System.Collections;
using System.Collections.Generic;
using GameJam.CameraSystem;
using UnityEngine;

namespace GameJam.Anomalies
{
    /// <summary>
    /// Controls timed anomaly spawning, threat level evaluation, critical overload warning,
    /// player report validation, and false-report hardware lockout.
    /// </summary>
    public class AnomalyManager : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private SecurityCameraRig securityCameraRig;
        [SerializeField] private List<AnomalyBase> registeredAnomalies = new List<AnomalyBase>();
        [SerializeField] private bool gatherAnomaliesFromCameraRigRooms = true;

        [Header("Spawn & Threat Balancing")]
        [SerializeField] private float spawnIntervalSeconds = 18f;
        [SerializeField] private int maxConcurrentAnomalies = 4;
        [SerializeField] private float criticalOverloadWarningSeconds = 3f;
        [SerializeField] private float falseReportLockoutSeconds = 5f;

        private readonly List<AnomalyBase> allAnomalies = new List<AnomalyBase>();
        private readonly List<AnomalyBase> activeAnomalies = new List<AnomalyBase>();
        private readonly List<AnomalyBase> candidateBuffer = new List<AnomalyBase>();

        private Coroutine spawnCoroutine;
        private Coroutine overloadWarningCoroutine;
        private Coroutine lockoutCoroutine;

        public IReadOnlyList<AnomalyBase> ActiveAnomalies => activeAnomalies;
        public int ActiveAnomalyCount => activeAnomalies.Count;
        public ThreatLevel CurrentThreatLevel { get; private set; } = ThreatLevel.Low;
        public bool IsSpawning { get; private set; }
        public bool IsReportLockedOut { get; private set; }
        public bool IsOverloadWarningActive { get; private set; }

        /// <summary>
        /// Fired when an anomaly spawns. Parameters: (anomaly, spawnedInCurrentlyViewedRoom).
        /// </summary>
        public event Action<AnomalyBase, bool> OnAnomalySpawned;

        /// <summary>
        /// Fired when an active anomaly is resolved.
        /// </summary>
        public event Action<AnomalyBase> OnAnomalyResolved;

        /// <summary>
        /// Fired when active anomaly count or threat level updates. Parameters: (threatLevel, activeCount).
        /// </summary>
        public event Action<ThreatLevel, int> OnThreatLevelChanged;

        /// <summary>
        /// Fired when a player report successfully resolves an anomaly.
        /// </summary>
        public event Action<AnomalyBase> OnReportSucceeded;

        /// <summary>
        /// Fired when a player report fails and triggers lockout. Parameters: (lockoutSeconds, failureReason).
        /// </summary>
        public event Action<float, ReportFailureReason> OnReportFailed;

        /// <summary>
        /// Fired when active anomalies reach Critical count and the overload warning timer begins.
        /// </summary>
        public event Action<float> OnCriticalWarningStarted;

        /// <summary>
        /// Fired if the active anomaly count drops below Critical before overload triggers.
        /// </summary>
        public event Action OnCriticalWarningCancelled;

        /// <summary>
        /// Fired when Critical anomaly count persists through the full warning duration.
        /// </summary>
        public event Action OnThreatOverload;

        private void Awake()
        {
            ValidateSettings();
            RebuildAnomalyPool();
        }

        private void OnDisable()
        {
            StopSpawning();
        }

        /// <summary>
        /// Begins periodic anomaly spawning and resets threat/lockout tracking for a fresh shift.
        /// </summary>
        public void StartSpawning()
        {
            StopSpawning();
            ResolveActiveAnomaliesInternal(notifyThreatState: false);

            if (allAnomalies.Count == 0)
            {
                RebuildAnomalyPool();
            }

            if (allAnomalies.Count == 0)
            {
                Debug.LogWarning("[AnomalyManager] No anomalies are registered or assigned to rooms.", this);
            }

            IsSpawning = true;
            IsReportLockedOut = false;
            UpdateThreatState();
            spawnCoroutine = StartCoroutine(SpawnLoopRoutine());
        }

        /// <summary>
        /// Halts anomaly spawning, pending critical overload warnings, and report lockout coroutines.
        /// </summary>
        public void StopSpawning()
        {
            IsSpawning = false;

            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
                spawnCoroutine = null;
            }

            CancelOverloadWarning(notifyCancellation: false);

            if (lockoutCoroutine != null)
            {
                StopCoroutine(lockoutCoroutine);
                lockoutCoroutine = null;
            }

            IsReportLockedOut = false;
        }

        /// <summary>
        /// Resolves all currently active anomalies, clears active tracking, and refreshes threat state.
        /// </summary>
        public void ResolveAllActiveAnomalies()
        {
            ResolveActiveAnomaliesInternal(notifyThreatState: true);
        }

        /// <summary>
        /// Validates a report for the selected anomaly category inside the currently viewed room.
        /// </summary>
        public ReportResult SubmitReport(AnomalyType selectedType)
        {
            int currentRoomIndex = securityCameraRig != null ? securityCameraRig.CurrentRoomIndex : -1;

            if (!IsSpawning)
            {
                return ReportResult.Failure(
                    ReportFailureReason.GameNotPlaying,
                    currentRoomIndex,
                    selectedType,
                    0f,
                    "Cannot submit report when gameplay is not active.");
            }

            if (IsReportLockedOut)
            {
                return ReportResult.Failure(
                    ReportFailureReason.LockedOut,
                    currentRoomIndex,
                    selectedType,
                    falseReportLockoutSeconds,
                    "Report button is currently jammed.");
            }

            RoomController currentRoom = securityCameraRig != null ? securityCameraRig.CurrentRoom : null;
            if (currentRoom == null)
            {
                Debug.LogWarning("[AnomalyManager] SubmitReport failed: SecurityCameraRig or CurrentRoom is null.", this);
                return ReportResult.Failure(
                    ReportFailureReason.InvalidRoom,
                    currentRoomIndex,
                    selectedType,
                    0f,
                    "No active camera room selected.");
            }

            AnomalyBase matchedAnomaly = FindActiveAnomalyInRoom(currentRoom, selectedType);
            if (matchedAnomaly != null)
            {
                matchedAnomaly.Resolve();
                activeAnomalies.Remove(matchedAnomaly);

                OnAnomalyResolved?.Invoke(matchedAnomaly);
                UpdateThreatState();
                OnReportSucceeded?.Invoke(matchedAnomaly);

                return ReportResult.Success(currentRoomIndex, selectedType);
            }

            StartReportLockout();
            OnReportFailed?.Invoke(falseReportLockoutSeconds, ReportFailureReason.NoMatchingAnomaly);

            return ReportResult.Failure(
                ReportFailureReason.NoMatchingAnomaly,
                currentRoomIndex,
                selectedType,
                falseReportLockoutSeconds,
                $"No active {selectedType} anomaly in {currentRoom.DisplayName}.");
        }

        /// <summary>
        /// Attempts to activate one random inactive anomaly from the registered pool.
        /// </summary>
        public bool TrySpawnRandomAnomaly()
        {
            if (!IsSpawning || IsOverloadWarningActive || activeAnomalies.Count >= maxConcurrentAnomalies)
            {
                return false;
            }

            candidateBuffer.Clear();
            for (int i = 0; i < allAnomalies.Count; i++)
            {
                AnomalyBase candidate = allAnomalies[i];
                if (candidate == null || candidate.IsActive || !candidate.isActiveAndEnabled)
                {
                    continue;
                }

                if (!TryEnsureOwnerRoom(candidate))
                {
                    continue;
                }

                candidateBuffer.Add(candidate);
            }

            while (candidateBuffer.Count > 0)
            {
                int randomIndex = UnityEngine.Random.Range(0, candidateBuffer.Count);
                AnomalyBase chosen = candidateBuffer[randomIndex];

                // Swap-remove so failed candidates are not re-picked within the same spawn attempt.
                int lastIndex = candidateBuffer.Count - 1;
                candidateBuffer[randomIndex] = candidateBuffer[lastIndex];
                candidateBuffer.RemoveAt(lastIndex);

                if (!IsConfiguredCameraRoom(chosen.OwnerRoom) || !chosen.Activate())
                {
                    continue;
                }

                activeAnomalies.Add(chosen);

                bool isViewedRoom = securityCameraRig != null &&
                                    securityCameraRig.CurrentRoom != null &&
                                    chosen.OwnerRoom == securityCameraRig.CurrentRoom;

                OnAnomalySpawned?.Invoke(chosen, isViewedRoom);
                UpdateThreatState();
                return true;
            }

            return false;
        }

        private IEnumerator SpawnLoopRoutine()
        {
            while (IsSpawning)
            {
                yield return new WaitForSecondsRealtime(spawnIntervalSeconds);

                if (!IsSpawning)
                {
                    yield break;
                }

                // Pause spawning while at max concurrent anomalies or during the Critical overload warning.
                if (IsOverloadWarningActive || activeAnomalies.Count >= maxConcurrentAnomalies)
                {
                    continue;
                }

                TrySpawnRandomAnomaly();
            }
        }

        private void UpdateThreatState()
        {
            int count = activeAnomalies.Count;
            CurrentThreatLevel = CalculateThreatLevel(count);
            OnThreatLevelChanged?.Invoke(CurrentThreatLevel, count);

            if (IsSpawning && count >= maxConcurrentAnomalies)
            {
                // Guard ensures only one overload warning coroutine can run at a time.
                if (overloadWarningCoroutine == null)
                {
                    overloadWarningCoroutine = StartCoroutine(CriticalOverloadRoutine());
                }
            }
            else
            {
                CancelOverloadWarning(notifyCancellation: true);
            }
        }

        private ThreatLevel CalculateThreatLevel(int activeCount)
        {
            if (activeCount >= maxConcurrentAnomalies)
            {
                return ThreatLevel.Critical;
            }

            switch (activeCount)
            {
                case 0:
                case 1:
                    return ThreatLevel.Low;
                case 2:
                    return ThreatLevel.Medium;
                case 3:
                    return ThreatLevel.High;
                default:
                    return ThreatLevel.Critical;
            }
        }

        private IEnumerator CriticalOverloadRoutine()
        {
            IsOverloadWarningActive = true;
            OnCriticalWarningStarted?.Invoke(criticalOverloadWarningSeconds);

            if (criticalOverloadWarningSeconds > 0f)
            {
                yield return new WaitForSecondsRealtime(criticalOverloadWarningSeconds);
            }

            overloadWarningCoroutine = null;
            IsOverloadWarningActive = false;

            if (IsSpawning && activeAnomalies.Count >= maxConcurrentAnomalies)
            {
                OnThreatOverload?.Invoke();
            }
        }

        private void CancelOverloadWarning(bool notifyCancellation)
        {
            if (overloadWarningCoroutine == null && !IsOverloadWarningActive)
            {
                return;
            }

            if (overloadWarningCoroutine != null)
            {
                StopCoroutine(overloadWarningCoroutine);
                overloadWarningCoroutine = null;
            }

            IsOverloadWarningActive = false;

            if (notifyCancellation)
            {
                OnCriticalWarningCancelled?.Invoke();
            }
        }

        private void ResolveActiveAnomaliesInternal(bool notifyThreatState)
        {
            bool hadActiveEntries = activeAnomalies.Count > 0;

            for (int i = activeAnomalies.Count - 1; i >= 0; i--)
            {
                AnomalyBase anomaly = activeAnomalies[i];
                if (anomaly != null && anomaly.IsActive)
                {
                    anomaly.Resolve();
                }
            }

            if (hadActiveEntries)
            {
                activeAnomalies.Clear();
            }

            if (notifyThreatState && (hadActiveEntries || CurrentThreatLevel != ThreatLevel.Low))
            {
                UpdateThreatState();
            }
        }

        private void StartReportLockout()
        {
            if (lockoutCoroutine != null)
            {
                StopCoroutine(lockoutCoroutine);
            }

            lockoutCoroutine = StartCoroutine(ReportLockoutRoutine());
        }

        private IEnumerator ReportLockoutRoutine()
        {
            IsReportLockedOut = true;

            if (falseReportLockoutSeconds > 0f)
            {
                yield return new WaitForSecondsRealtime(falseReportLockoutSeconds);
            }

            IsReportLockedOut = false;
            lockoutCoroutine = null;
        }

        private AnomalyBase FindActiveAnomalyInRoom(RoomController room, AnomalyType type)
        {
            for (int i = 0; i < activeAnomalies.Count; i++)
            {
                AnomalyBase anomaly = activeAnomalies[i];
                if (anomaly != null && anomaly.IsActive && anomaly.OwnerRoom == room && anomaly.Type == type)
                {
                    return anomaly;
                }
            }

            return null;
        }

        private void RebuildAnomalyPool()
        {
            allAnomalies.Clear();
            var seen = new HashSet<AnomalyBase>();

            for (int i = 0; i < registeredAnomalies.Count; i++)
            {
                AnomalyBase anomaly = registeredAnomalies[i];
                if (anomaly == null)
                {
                    Debug.LogWarning($"[AnomalyManager] Registered Anomalies contains a null entry at index {i}.", this);
                    continue;
                }

                TryAddOwnedAnomaly(anomaly, seen);
            }

            if (gatherAnomaliesFromCameraRigRooms && securityCameraRig != null)
            {
                IReadOnlyList<RoomController> rooms = securityCameraRig.Rooms;
                if (rooms != null)
                {
                    for (int r = 0; r < rooms.Count; r++)
                    {
                        RoomController room = rooms[r];
                        if (room == null)
                        {
                            continue;
                        }

                        IReadOnlyList<AnomalyBase> roomAnomalies = room.Anomalies;
                        if (roomAnomalies == null)
                        {
                            continue;
                        }

                        for (int a = 0; a < roomAnomalies.Count; a++)
                        {
                            TryAddOwnedAnomaly(roomAnomalies[a], seen);
                        }
                    }
                }
            }
        }

        private void TryAddOwnedAnomaly(AnomalyBase anomaly, HashSet<AnomalyBase> seen)
        {
            if (anomaly == null || !seen.Add(anomaly))
            {
                return;
            }

            if (!TryEnsureOwnerRoom(anomaly))
            {
                return;
            }

            allAnomalies.Add(anomaly);
        }

        private bool TryEnsureOwnerRoom(AnomalyBase anomaly)
        {
            if (anomaly == null)
            {
                return false;
            }

            if (securityCameraRig == null)
            {
                Debug.LogWarning(
                    $"[AnomalyManager] Rejecting anomaly '{anomaly.name}' ({anomaly.GetType().Name}): SecurityCameraRig is not assigned.",
                    anomaly);
                return false;
            }

            IReadOnlyList<RoomController> rooms = securityCameraRig.Rooms;
            if (rooms == null || rooms.Count == 0)
            {
                Debug.LogWarning(
                    $"[AnomalyManager] Rejecting anomaly '{anomaly.name}' ({anomaly.GetType().Name}): SecurityCameraRig has no configured rooms.",
                    anomaly);
                return false;
            }

            RoomController collectionRoom = FindUniqueCollectionRoom(anomaly, rooms, out RoomController conflictingRoom);
            if (conflictingRoom != null)
            {
                Debug.LogWarning(
                    $"[AnomalyManager] Rejecting anomaly '{anomaly.name}' ({anomaly.GetType().Name}): appears in conflicting room collections '{collectionRoom.DisplayName}' and '{conflictingRoom.DisplayName}'.",
                    anomaly);
                return false;
            }

            anomaly.TryResolveOwnerRoom();
            RoomController resolvedOwner = anomaly.OwnerRoom;

            if (resolvedOwner != null)
            {
                if (collectionRoom != null && resolvedOwner != collectionRoom)
                {
                    Debug.LogWarning(
                        $"[AnomalyManager] Rejecting anomaly '{anomaly.name}' ({anomaly.GetType().Name}): OwnerRoom '{resolvedOwner.DisplayName}' conflicts with room collection '{collectionRoom.DisplayName}'.",
                        anomaly);
                    return false;
                }

                if (!IsConfiguredCameraRoom(resolvedOwner))
                {
                    Debug.LogWarning(
                        $"[AnomalyManager] Rejecting anomaly '{anomaly.name}' ({anomaly.GetType().Name}): OwnerRoom '{resolvedOwner.DisplayName}' is not in SecurityCameraRig.Rooms.",
                        anomaly);
                    return false;
                }

                return true;
            }

            if (collectionRoom != null)
            {
                anomaly.AssignOwnerRoom(collectionRoom);
                return anomaly.OwnerRoom == collectionRoom && IsConfiguredCameraRoom(anomaly.OwnerRoom);
            }

            Debug.LogWarning(
                $"[AnomalyManager] Rejecting anomaly '{anomaly.name}' ({anomaly.GetType().Name}): no valid OwnerRoom could be resolved from hierarchy or SecurityCameraRig.Rooms.",
                anomaly);
            return false;
        }

        private static RoomController FindUniqueCollectionRoom(
            AnomalyBase anomaly,
            IReadOnlyList<RoomController> rooms,
            out RoomController conflictingRoom)
        {
            RoomController firstMatch = null;
            conflictingRoom = null;

            for (int r = 0; r < rooms.Count; r++)
            {
                RoomController room = rooms[r];
                if (room == null)
                {
                    continue;
                }

                IReadOnlyList<AnomalyBase> roomAnomalies = room.Anomalies;
                if (roomAnomalies == null)
                {
                    continue;
                }

                for (int a = 0; a < roomAnomalies.Count; a++)
                {
                    if (roomAnomalies[a] != anomaly)
                    {
                        continue;
                    }

                    if (firstMatch == null)
                    {
                        firstMatch = room;
                    }
                    else if (firstMatch != room)
                    {
                        conflictingRoom = room;
                        return firstMatch;
                    }

                    break;
                }
            }

            return firstMatch;
        }

        private bool IsConfiguredCameraRoom(RoomController room)
        {
            if (room == null || securityCameraRig == null || securityCameraRig.Rooms == null)
            {
                return false;
            }

            IReadOnlyList<RoomController> rooms = securityCameraRig.Rooms;
            for (int i = 0; i < rooms.Count; i++)
            {
                if (rooms[i] == room)
                {
                    return true;
                }
            }

            return false;
        }

        private void ValidateSettings()
        {
            if (securityCameraRig == null)
            {
                Debug.LogWarning("[AnomalyManager] SecurityCameraRig is not assigned.", this);
            }

            if (spawnIntervalSeconds <= 0f)
            {
                Debug.LogWarning("[AnomalyManager] Spawn Interval Seconds must be positive. Resetting to 18s.", this);
                spawnIntervalSeconds = 18f;
            }

            if (maxConcurrentAnomalies <= 0)
            {
                Debug.LogWarning("[AnomalyManager] Max Concurrent Anomalies must be positive. Resetting to 4.", this);
                maxConcurrentAnomalies = 4;
            }

            if (criticalOverloadWarningSeconds < 0f)
            {
                criticalOverloadWarningSeconds = 0f;
            }

            if (falseReportLockoutSeconds < 0f)
            {
                falseReportLockoutSeconds = 0f;
            }
        }
    }
}
