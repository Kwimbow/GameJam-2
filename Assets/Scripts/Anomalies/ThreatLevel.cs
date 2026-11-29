namespace GameJam.Anomalies
{
    /// <summary>
    /// Facility-wide threat severity derived from the number of concurrent active anomalies.
    /// </summary>
    public enum ThreatLevel
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Critical = 3
    }
}
