using TMPro;
using UnityEngine;
using UnityEngine.UI;
using GameJam.CameraSystem;

public class CameraHUDController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SecurityCameraRig cameraRig;

    [Header("UI Controls")]
    [SerializeField] private Button prevCameraButton;
    [SerializeField] private Button nextCameraButton;
    [SerializeField] private TMP_Text cameraNameText;

    [Header("Optional Keyboard Shortcuts")]
    [SerializeField] private bool allowKeyboardSwitch = true;

    private void Awake()
    {
        if (prevCameraButton != null && cameraRig != null)
        {
            prevCameraButton.onClick.RemoveListener(cameraRig.PreviousCamera);
            prevCameraButton.onClick.AddListener(cameraRig.PreviousCamera);
        }

        if (nextCameraButton != null && cameraRig != null)
        {
            nextCameraButton.onClick.RemoveListener(cameraRig.NextCamera);
            nextCameraButton.onClick.AddListener(cameraRig.NextCamera);
        }
    }

    private void OnEnable()
    {
        if (cameraRig != null)
        {
            cameraRig.OnCameraChanged -= HandleCameraChanged;
            cameraRig.OnCameraChanged += HandleCameraChanged;

            // Sync UI immediately if SecurityCameraRig already initialized in Start()
            if (cameraRig.CurrentRoom != null)
            {
                HandleCameraChanged(cameraRig.CurrentRoomIndex, cameraRig.CurrentRoom);
            }
        }
    }

    private void OnDisable()
    {
        if (cameraRig != null)
        {
            cameraRig.OnCameraChanged -= HandleCameraChanged;
        }
    }

    private void Update()
    {
        if (!allowKeyboardSwitch || cameraRig == null) return;

        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
        {
            cameraRig.PreviousCamera();
        }
        else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
        {
            cameraRig.NextCamera();
        }
    }

    private void HandleCameraChanged(int roomIndex, RoomController selectedRoom)
    {
        if (cameraNameText != null && selectedRoom != null)
        {
            cameraNameText.text = selectedRoom.DisplayName;
        }
    }
}