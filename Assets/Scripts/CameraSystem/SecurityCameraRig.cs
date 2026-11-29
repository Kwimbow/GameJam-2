using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameJam.CameraSystem
{
    /// <summary>
    /// Controls the single active gameplay Camera and AudioListener, switching between
    /// configured RoomController anchors and routing audio to the viewed room only.
    /// </summary>
    public class SecurityCameraRig : MonoBehaviour
    {
        [Header("Active Gameplay Camera")]
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private AudioListener audioListener;

        [Header("Configured Room Feeds")]
        [SerializeField] private List<RoomController> rooms = new List<RoomController>();
        [SerializeField] private int startingRoomIndex = 0;

        public int CurrentRoomIndex { get; private set; } = -1;
        public RoomController CurrentRoom =>
            CurrentRoomIndex >= 0 && CurrentRoomIndex < rooms.Count ? rooms[CurrentRoomIndex] : null;
        public IReadOnlyList<RoomController> Rooms => rooms;
        public int RoomCount => rooms.Count;
        public bool IsAudioSabotaged { get; private set; }

        /// <summary>
        /// Fired whenever the active security camera feed changes.
        /// Parameters: (roomIndex, selectedRoom).
        /// </summary>
        public event Action<int, RoomController> OnCameraChanged;

        private void Awake()
        {
            ValidateReferences();
        }

        private void OnEnable()
        {
            SubscribeToRooms();
        }

        private void OnDisable()
        {
            UnsubscribeFromRooms();
        }

        private void Start()
        {
            if (CurrentRoomIndex < 0 && rooms.Count > 0)
            {
                int initialIndex = Mathf.Clamp(startingRoomIndex, 0, rooms.Count - 1);
                SelectCamera(initialIndex);
            }
        }

        /// <summary>
        /// Advances to the next configured camera feed, wrapping around to index 0.
        /// </summary>
        public void NextCamera()
        {
            if (rooms.Count == 0)
            {
                Debug.LogWarning("[SecurityCameraRig] Cannot switch to next camera: no rooms are configured.", this);
                return;
            }

            int nextIndex = CurrentRoomIndex < 0 ? 0 : (CurrentRoomIndex + 1) % rooms.Count;
            SelectCamera(nextIndex);
        }

        /// <summary>
        /// Moves to the previous configured camera feed, wrapping around to the last index.
        /// </summary>
        public void PreviousCamera()
        {
            if (rooms.Count == 0)
            {
                Debug.LogWarning("[SecurityCameraRig] Cannot switch to previous camera: no rooms are configured.", this);
                return;
            }

            int previousIndex = CurrentRoomIndex < 0 ? 0 : (CurrentRoomIndex - 1 + rooms.Count) % rooms.Count;
            SelectCamera(previousIndex);
        }

        /// <summary>
        /// Selects a specific room camera feed by index.
        /// </summary>
        public void SelectCamera(int index)
        {
            if (rooms.Count == 0)
            {
                Debug.LogWarning("[SecurityCameraRig] Cannot select camera: no rooms are configured.", this);
                return;
            }

            if (index < 0 || index >= rooms.Count)
            {
                Debug.LogWarning($"[SecurityCameraRig] Camera index {index} is out of range (0..{rooms.Count - 1}).", this);
                return;
            }

            if (rooms[index] == null)
            {
                Debug.LogWarning($"[SecurityCameraRig] RoomController at index {index} is null.", this);
                return;
            }

            CurrentRoomIndex = index;
            RefreshCurrentCameraTransform();
            UpdateRoomAudioRouting();
            OnCameraChanged?.Invoke(CurrentRoomIndex, CurrentRoom);
        }

        /// <summary>
        /// Moves and rotates the single active gameplay Camera to match the current room's active anchor.
        /// </summary>
        public void RefreshCurrentCameraTransform()
        {
            if (gameplayCamera == null || CurrentRoom == null)
            {
                return;
            }

            Transform anchor = CurrentRoom.ActiveCameraAnchor;
            if (anchor == null)
            {
                Debug.LogWarning($"[SecurityCameraRig] Room '{CurrentRoom.DisplayName}' has no valid ActiveCameraAnchor.", CurrentRoom);
                return;
            }

            gameplayCamera.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
        }

        /// <summary>
        /// Enables or disables audio sabotage from Person 3's maintenance system.
        /// When sabotaged, all room audio is muted regardless of the viewed camera.
        /// </summary>
        public void SetAudioSabotaged(bool sabotaged)
        {
            if (IsAudioSabotaged == sabotaged)
            {
                return;
            }

            IsAudioSabotaged = sabotaged;
            UpdateRoomAudioRouting();
        }

        private void UpdateRoomAudioRouting()
        {
            for (int i = 0; i < rooms.Count; i++)
            {
                if (rooms[i] == null)
                {
                    continue;
                }

                bool shouldBeAudible = !IsAudioSabotaged && i == CurrentRoomIndex;
                rooms[i].SetAudioAudible(shouldBeAudible);
            }
        }

        private void HandleRoomAnchorChanged(RoomController room, Transform _)
        {
            if (room != null && room == CurrentRoom)
            {
                RefreshCurrentCameraTransform();
            }
        }

        private void SubscribeToRooms()
        {
            for (int i = 0; i < rooms.Count; i++)
            {
                if (rooms[i] != null)
                {
                    rooms[i].OnActiveAnchorChanged -= HandleRoomAnchorChanged;
                    rooms[i].OnActiveAnchorChanged += HandleRoomAnchorChanged;
                }
            }
        }

        private void UnsubscribeFromRooms()
        {
            for (int i = 0; i < rooms.Count; i++)
            {
                if (rooms[i] != null)
                {
                    rooms[i].OnActiveAnchorChanged -= HandleRoomAnchorChanged;
                }
            }
        }

        private void ValidateReferences()
        {
            if (gameplayCamera == null)
            {
                Debug.LogWarning("[SecurityCameraRig] Gameplay Camera is not assigned.", this);
            }
            else if (!gameplayCamera.enabled)
            {
                gameplayCamera.enabled = true;
            }

            if (audioListener == null && gameplayCamera != null)
            {
                gameplayCamera.TryGetComponent(out audioListener);
            }

            if (audioListener == null)
            {
                Debug.LogWarning("[SecurityCameraRig] AudioListener is not assigned.", this);
            }
            else if (!audioListener.enabled)
            {
                audioListener.enabled = true;
            }

            if (rooms.Count == 0)
            {
                Debug.LogWarning("[SecurityCameraRig] Rooms list is empty. Assign the RoomController components in the Inspector.", this);
            }
        }
    }
}
