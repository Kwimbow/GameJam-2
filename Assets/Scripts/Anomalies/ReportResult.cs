namespace GameJam.Anomalies
{
    /// <summary>
    /// Reason why a player anomaly report failed validation.
    /// </summary>
    public enum ReportFailureReason
    {
        None = 0,
        GameNotPlaying = 1,
        LockedOut = 2,
        InvalidRoom = 3,
        NoMatchingAnomaly = 4
    }

    /// <summary>
    /// Outcome returned by AnomalyManager.SubmitReport for UI and feedback integration.
    /// </summary>
    public readonly struct ReportResult
    {
        public bool Succeeded { get; }
        public ReportFailureReason FailureReason { get; }
        public int RoomIndex { get; }
        public AnomalyType ReportedType { get; }
        public float LockoutDurationSeconds { get; }
        public string Message { get; }

        private ReportResult(
            bool succeeded,
            ReportFailureReason failureReason,
            int roomIndex,
            AnomalyType reportedType,
            float lockoutDurationSeconds,
            string message)
        {
            Succeeded = succeeded;
            FailureReason = failureReason;
            RoomIndex = roomIndex;
            ReportedType = reportedType;
            LockoutDurationSeconds = lockoutDurationSeconds;
            Message = message;
        }

        public static ReportResult Success(int roomIndex, AnomalyType reportedType)
        {
            return new ReportResult(
                true,
                ReportFailureReason.None,
                roomIndex,
                reportedType,
                0f,
                $"Resolved {reportedType} anomaly in room index {roomIndex}.");
        }

        public static ReportResult Failure(
            ReportFailureReason reason,
            int roomIndex,
            AnomalyType reportedType,
            float lockoutDurationSeconds,
            string message)
        {
            return new ReportResult(
                false,
                reason,
                roomIndex,
                reportedType,
                lockoutDurationSeconds,
                message);
        }
    }
}
