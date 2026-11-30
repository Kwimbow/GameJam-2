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
        public AnomalyType anomalyType;
        public Button categoryButton;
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

    [Header("Button Image Colors")]
    [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.55f);
    [SerializeField] private Color selectedColor = Color.white;

    [Header("Timing Specs")]
    [Tooltip("Visual transmission delay before calling AnomalyManager.SubmitReport().")]
    [SerializeField] private float reportTransmissionSeconds = 1.0f;

    [Header("Report Audio SFX")]
    [SerializeField] private AudioSource reportAudioSource;
    [SerializeField] private AudioClip reportSubmitClip;   // Plays when clicking Report
    [SerializeField] private AudioClip hardwareJamBuzzClip;  // Plays when report fails / jams

    private int selectedIndex = -1;
    private bool isTransmitting = false;
    private Coroutine transmitCoroutine;
    private Coroutine jamVisualCoroutine;

    private void OnEnable()
    {
        if (anomalyManager != null)
        {
            anomalyManager.OnReportFailed -= HandleReportFailed;
            anomalyManager.OnReportFailed += HandleReportFailed;
        }
    }

    private void OnDisable()
    {
        if (anomalyManager != null)
        {
            anomalyManager.OnReportFailed -= HandleReportFailed;
        }

        if (transmitCoroutine != null)
        {
            StopCoroutine(transmitCoroutine);
            transmitCoroutine = null;
        }

        if (jamVisualCoroutine != null)
        {
            StopCoroutine(jamVisualCoroutine);
            jamVisualCoroutine = null;
        }

        isTransmitting = false;
        selectedIndex = -1;
        if (reportButtonText != null)
            reportButtonText.text = defaultButtonLabel;

        UpdateSelectionVisuals();
        UpdateButtonState();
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
        
        if (reportAudioSource != null && reportSubmitClip != null)
            reportAudioSource.PlayOneShot(reportSubmitClip);

        if (transmitCoroutine != null)
            StopCoroutine(transmitCoroutine);

        transmitCoroutine = StartCoroutine(SubmitReportRoutine(chosenType));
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
        transmitCoroutine = null;

        // Clear persistent selection once the report completes
        selectedIndex = -1;
        UpdateSelectionVisuals();

        if (anomalyManager != null)
        {
            anomalyManager.SubmitReport(chosenType);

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
        if (reportAudioSource != null && hardwareJamBuzzClip != null)
            reportAudioSource.PlayOneShot(hardwareJamBuzzClip);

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
            if (categories[i].categoryButton == null || categories[i].categoryButton.image == null)
                continue;

            categories[i].categoryButton.image.color = (i == selectedIndex) ? selectedColor : normalColor;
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