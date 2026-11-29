using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MaintenanceController : MonoBehaviour
{
    public enum MaintenanceSubsystem
    {
        Audio = 0,
        Camera = 1
    }

    [Header("Reboot Action Button")]
    [SerializeField] private Button rebootSystemButton;
    [SerializeField] private TMP_Text rebootSystemButtonText;
    [SerializeField] private string defaultButtonLabel = "Reboot System";
    [SerializeField] private string rebootingLabel = "Rebooting...";

    [Header("AudioReboot")]
    [SerializeField] private Button audioRebootButton;
    [SerializeField] private GameObject audioErrorSign;

    [Header("CameraReboot")]
    [SerializeField] private Button cameraRebootButton;
    [SerializeField] private GameObject cameraErrorSign;

    [Header("Timing")]
    [SerializeField] private float rebootDurationSeconds = 2.0f;

    public event Action<MaintenanceSubsystem, bool> OnSubsystemStateChanged;

    private Button[] buttons;
    private GameObject[] errorSigns;
    private int selectedIndex = -1;
    private bool isRebooting = false;
    private readonly bool[] isSystemDown = new bool[2];

    public bool IsAudioDown => isSystemDown[(int)MaintenanceSubsystem.Audio];
    public bool IsCameraDown => isSystemDown[(int)MaintenanceSubsystem.Camera];

    private void Awake()
    {
        buttons = new[] { audioRebootButton, cameraRebootButton };
        errorSigns = new[] { audioErrorSign, cameraErrorSign };

        for (int i = 0; i < errorSigns.Length; i++)
        {
            if (errorSigns[i] != null)
                errorSigns[i].SetActive(false);
        }
    }

    private void Start()
    {
        if (audioRebootButton != null)
            audioRebootButton.onClick.AddListener(() => SelectSubsystem((int)MaintenanceSubsystem.Audio));

        if (cameraRebootButton != null)
            cameraRebootButton.onClick.AddListener(() => SelectSubsystem((int)MaintenanceSubsystem.Camera));

        if (rebootSystemButton != null)
            rebootSystemButton.onClick.AddListener(OnRebootSystemClicked);

        UpdateButtonState();
    }

    private void Update()
    {
        if (selectedIndex >= 0 && EventSystem.current != null && buttons[selectedIndex] != null)
        {
            GameObject targetObj = buttons[selectedIndex].gameObject;
            if (EventSystem.current.currentSelectedGameObject != targetObj)
            {
                EventSystem.current.SetSelectedGameObject(targetObj);
            }
        }

        UpdateButtonState();
    }

    public void SelectSubsystem(int index)
    {
        if (isRebooting) return;
        if (index < 0 || index >= buttons.Length) return;

        selectedIndex = index;
        UpdateButtonState();
    }

    public void OnRebootSystemClicked()
    {
        if (isRebooting || selectedIndex < 0) return;
        StartCoroutine(RebootRoutine(selectedIndex));
    }

    private IEnumerator RebootRoutine(int index)
    {
        isRebooting = true;
        UpdateButtonState();

        if (rebootSystemButtonText != null)
            rebootSystemButtonText.text = rebootingLabel;

        if (rebootDurationSeconds > 0f)
            yield return new WaitForSecondsRealtime(rebootDurationSeconds);

        SetSubsystemDown((MaintenanceSubsystem)index, false);

        isRebooting = false;
        selectedIndex = -1;

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        if (rebootSystemButtonText != null)
            rebootSystemButtonText.text = defaultButtonLabel;

        UpdateButtonState();
    }

    public void SetSubsystemDown(MaintenanceSubsystem subsystem, bool isDown)
    {
        int idx = (int)subsystem;
        if (idx < 0 || idx >= errorSigns.Length) return;

        isSystemDown[idx] = isDown;

        if (errorSigns[idx] != null)
            errorSigns[idx].SetActive(isDown);

        OnSubsystemStateChanged?.Invoke(subsystem, isDown);
    }

    [ContextMenu("Test: Break Audio")]
    private void DebugBreakAudio() => SetSubsystemDown(MaintenanceSubsystem.Audio, true);

    [ContextMenu("Test: Break Camera")]
    private void DebugBreakCamera() => SetSubsystemDown(MaintenanceSubsystem.Camera, true);

    private void UpdateButtonState()
    {
        if (rebootSystemButton != null)
        {
            rebootSystemButton.interactable = (!isRebooting && selectedIndex >= 0);
        }
    }
}