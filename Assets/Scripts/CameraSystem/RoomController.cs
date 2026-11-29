using System;
using System.Collections.Generic;
using GameJam.Anomalies;
using UnityEngine;

namespace GameJam.CameraSystem
{
    /// <summary>
    /// Represents a single physical security-camera location, its normal and hallucination
    /// camera anchors, room audio routing, and registered anomalies.
    /// </summary>
    public class RoomController : MonoBehaviour
    {
        [Header("Room Identity")]
        [SerializeField] private string roomId;
        [SerializeField] private string displayName;

        [Header("Camera Anchors")]
        [SerializeField] private Transform normalCameraAnchor;
        [SerializeField] private Transform hallucinationCameraAnchor;

        [Header("Audio")]
        [SerializeField] private AudioSource roomAudioSource;

        [Header("Anomalies")]
        [SerializeField] private List<AnomalyBase> roomAnomalies = new List<AnomalyBase>();

        public string RoomId => string.IsNullOrWhiteSpace(roomId) ? gameObject.name : roomId;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? gameObject.name : displayName;
        public Transform NormalCameraAnchor => normalCameraAnchor;
        public Transform HallucinationCameraAnchor => hallucinationCameraAnchor;
        public AudioSource RoomAudioSource => roomAudioSource;
        public bool IsHallucinating { get; private set; }
        public bool IsAudioAudible { get; private set; }
        public IReadOnlyList<AnomalyBase> Anomalies => roomAnomalies;

        /// <summary>
        /// Returns the hallucination anchor while hallucinating (if assigned), otherwise the normal anchor.
        /// </summary>
        public Transform ActiveCameraAnchor =>
            IsHallucinating && hallucinationCameraAnchor != null
                ? hallucinationCameraAnchor
                : normalCameraAnchor;

        /// <summary>
        /// Fired whenever this room's active camera anchor changes (e.g., entering or exiting hallucination).
        /// </summary>
        public event Action<RoomController, Transform> OnActiveAnchorChanged;

        /// <summary>
        /// Fired whenever camera switching or audio sabotage changes whether this room's audio is audible.
        /// </summary>
        public event Action<bool> OnAudioAudibilityChanged;

        private void Awake()
        {
            if (normalCameraAnchor == null)
            {
                Debug.LogWarning($"[RoomController] '{DisplayName}' is missing its Normal Camera Anchor.", this);
            }

            // Ensure every non-null anomaly assigned to this room points back to this RoomController
            // without masking an explicit or parent-hierarchy OwnerRoom conflict.
            for (int i = 0; i < roomAnomalies.Count; i++)
            {
                AnomalyBase anomaly = roomAnomalies[i];
                if (anomaly == null)
                {
                    Debug.LogWarning($"[RoomController] '{DisplayName}' has a null entry in Room Anomalies at index {i}.", this);
                    continue;
                }

                anomaly.TryResolveOwnerRoom();
                if (anomaly.OwnerRoom == null)
                {
                    anomaly.AssignOwnerRoom(this);
                }
                else if (anomaly.OwnerRoom != this)
                {
                    Debug.LogWarning(
                        $"[RoomController] '{DisplayName}' lists anomaly '{anomaly.name}' in Room Anomalies, but its OwnerRoom is '{anomaly.OwnerRoom.DisplayName}'.",
                        anomaly);
                }
            }
        }

        /// <summary>
        /// Switches this room between its normal camera anchor and its off-map hallucination anchor.
        /// </summary>
        public void SetHallucinationActive(bool active)
        {
            if (IsHallucinating == active)
            {
                return;
            }

            if (active && hallucinationCameraAnchor == null)
            {
                Debug.LogWarning($"[RoomController] '{DisplayName}' cannot switch to hallucination anchor because it is unassigned.", this);
                return;
            }

            IsHallucinating = active;
            OnActiveAnchorChanged?.Invoke(this, ActiveCameraAnchor);
        }

        /// <summary>
        /// Controls whether audio from this room should be audible to the player.
        /// </summary>
        public void SetAudioAudible(bool audible)
        {
            IsAudioAudible = audible;

            if (roomAudioSource != null)
            {
                roomAudioSource.mute = !audible;
            }

            OnAudioAudibilityChanged?.Invoke(audible);
        }
    }
}
