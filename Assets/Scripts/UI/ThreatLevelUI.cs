using UnityEngine;
using UnityEngine.UI;

public class ThreatLevelUI : MonoBehaviour
{
    [Header("4 Segmented Bars (Left to Right: Green, Yellow, Red, Dark Red)")]
    [SerializeField] private Image[] threatBars;

    [Header("Bar Visibility")]
    [Range(0f, 1f)]
    [SerializeField] private float inactiveAlpha = 0f;
    [Range(0f, 1f)]
    [SerializeField] private float activeAlpha = 1f;

    [Header("Threat Settings")]
    [SerializeField] private float maxThreat = 100f;
    [SerializeField] private float currentThreat = 0f;

    private void Start()
    {
        UpdateBarVisuals();
    }

    // Call this whenever an anomaly spawns (+25) or is fixed (-25)
    public void AddThreat(float amount)
    {
        SetThreat(currentThreat + amount);
    }

    // Set exact threat level (0 to 100)
    public void SetThreat(float newThreat)
    {
        currentThreat = Mathf.Clamp(newThreat, 0f, maxThreat);
        UpdateBarVisuals();

        if (currentThreat >= maxThreat)
        {
            Debug.Log("MAX THREAT REACHED - Trigger Game Over / Breach!");
        }
    }

    private void UpdateBarVisuals()
    {
        if (threatBars == null || threatBars.Length == 0) return;

        // Calculate how many bars (0 to 4) should be lit based on currentThreat
        float threatPerBar = maxThreat / threatBars.Length;
        int activeBarCount = Mathf.CeilToInt(currentThreat / threatPerBar);

        for (int i = 0; i < threatBars.Length; i++)
        {
            if (threatBars[i] == null) continue;

            Color c = threatBars[i].color;
            c.a = (i < activeBarCount) ? activeAlpha : inactiveAlpha;
            threatBars[i].color = c;
        }
    }
}