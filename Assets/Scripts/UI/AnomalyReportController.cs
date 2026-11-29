using System;
using System.Collections;
using GameJam.Anomalies;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AnomalyReportController : MonoBehaviour
{
    [Serializable]
    public class AnomalyCategoryOption
    {
        public AnomalyType anomalyType;    // Pick directly from your project's AnomalyType enum dropdown
        public Button categoryButton;      // The icon button inside your list
        public Image selectionHighlight;   // Optional highlight/frame Image (tints button Image if null)
    }

    [Header("Core System Reference")]
    [SerializeField] private AnomalyManager anomalyManager;

    [Header("Report Button")]
    [SerializeField] private Button reportButton;
    [SerializeField] private TMP_Text reportButtonText;
    [SerializeField] private string defaultButtonLabel = "Report Anomaly";
    [SerializeField] private string reportingLabel = "Reporting...";
    [SerializeField] private string jammedLabel = "SYSTEM JAMMED";

    [Header("Anomaly Category Buttons")]
    [SerializeField] private AnomalyCategoryOption[] categories;

    [Header("Selection Visuals")]
    [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.55f);
    [SerializeField] private Color selectedColor = Color.white;

    [Header("Timing Specs")]
    [Tooltip("Visual transmission delay before calling AnomalyManager.SubmitReport().")]
    [SerializeField] private float reportTransmissionSeconds = 1.0f;

    private int selectedIndex = -1;
    private bool isTransmitting = false;
    private Coroutine jamVisualCoroutine;

    private void OnEnable()
    {
        if (anomalyManager != null)
        {
            anomalyManager.OnReportFailed += HandleReportFailed;
        }
    }

    private void OnDisable()
    {
        if (anomalyManager != null)
        {
            anomalyManager.OnReportFailed -= HandleReportFailed;
        }
    }

    private void Start()
    {
        for (int i = 0; i < categories.Length; i++)
        {
            int index = i;
            if (categories[i].categoryButton != null)
            {
                categories[i].categoryButton.onClick.AddListener(() => SelectCategory(index));
            }
        }

        if (reportButton != null)
        {
            reportButton.onClick.AddListener(OnReportButtonClicked);
        }

        UpdateSelectionVisuals();
        UpdateButtonState();
    }

    private void Update()
    {
        // Keep button interactability synced with AnomalyManager.IsReportLockedOut
        UpdateButtonState();
    }

    public void SelectCategory(int index)
    {
        if (isTransmitting || IsLockedOut()) return;
        if (index < 0 || index >= categories.Length) return;

        selectedIndex = index;
        UpdateSelectionVisuals();
        UpdateButtonState();
    }

    public void OnReportButtonClicked()
    {
        if (isTransmitting || IsLockedOut() || selectedIndex < 0) return;

        AnomalyType chosenType = categories[selectedIndex].anomalyType;
        StartCoroutine(SubmitReportRoutine(chosenType));
    }

    private IEnumerator SubmitReportRoutine(AnomalyType chosenType)
    {
        isTransmitting = true;
        UpdateButtonState();

        if (reportButtonText != null)
            reportButtonText.text = reportingLabel;

        if (reportTransmissionSeconds > 0f)
            yield return new WaitForSecondsRealtime(reportTransmissionSeconds);

        isTransmitting = false;

        // Clear persistent selection once the report completes
        selectedIndex = -1;
        UpdateSelectionVisuals();

        if (anomalyManager != null)
        {
            ReportResult result = anomalyManager.SubmitReport(chosenType);

            // If it succeeded (or wasn't locked out), restore default label
            if (!IsLockedOut() && reportButtonText != null)
            {
                reportButtonText.text = defaultButtonLabel;
            }
        }
        else
        {
            Debug.LogWarning("[AnomalyReportController] AnomalyManager is not assigned.", this);
            if (reportButtonText != null) reportButtonText.text = defaultButtonLabel;
        }

        UpdateButtonState();
    }

    private void HandleReportFailed(float lockoutSeconds, ReportFailureReason reason)
    {
        if (lockoutSeconds <= 0f) return;

        if (jamVisualCoroutine != null)
            StopCoroutine(jamVisualCoroutine);

        jamVisualCoroutine = StartCoroutine(JamCountdownRoutine(lockoutSeconds));
    }

    private IEnumerator JamCountdownRoutine(float duration)
    {
        float remaining = duration;
        while (remaining > 0f)
        {
            if (reportButtonText != null)
                reportButtonText.text = $"{jammedLabel} ({remaining:0.0}s)";

            yield return null;
            remaining -= Time.unscaledDeltaTime;
        }

        if (reportButtonText != null)
            reportButtonText.text = defaultButtonLabel;

        jamVisualCoroutine = null;
        UpdateButtonState();
    }

    private bool IsLockedOut()
    {
        return anomalyManager != null && anomalyManager.IsReportLockedOut;
    }

    private void UpdateSelectionVisuals()
    {
        for (int i = 0; i < categories.Length; i++)
        {
            bool isSelected = (i == selectedIndex);
            Image targetGraphic = categories[i].selectionHighlight != null
                ? categories[i].selectionHighlight
                : (categories[i].categoryButton != null ? categories[i].categoryButton.image : null);

            if (targetGraphic != null)
            {
                targetGraphic.color = isSelected ? selectedColor : normalColor;
            }
        }
    }

    private void UpdateButtonState()
    {
        if (reportButton != null)
        {
            reportButton.interactable = (!isTransmitting && !IsLockedOut() && selectedIndex >= 0);
        }
    }
}