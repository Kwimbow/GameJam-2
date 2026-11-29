using GameJam.CameraSystem;
using UnityEngine;

namespace GameJam.Anomalies
{
    /// <summary>
    /// Hallucination anomaly behavior: switches its owning RoomController between its normal
    /// camera anchor and its off-map hallucination anchor.
    /// </summary>
    public class HallucinationAnomaly : AnomalyBase
    {
        [Header("Optional Room Override")]
        [SerializeField] private RoomController targetRoomOverride;

        protected override AnomalyType ExpectedType => AnomalyType.Hallucination;

        private RoomController TargetRoom => targetRoomOverride != null ? targetRoomOverride : OwnerRoom;

        protected override void Awake()
        {
            base.Awake();

            if (TargetRoom == null)
            {
                Debug.LogWarning($"[HallucinationAnomaly] '{name}' has no RoomController assigned.", this);
            }
        }

        /// <summary>
        /// Resolves OwnerRoom from explicit assignment, targetRoomOverride, or parent hierarchy.
        /// </summary>
        public override bool TryResolveOwnerRoom()
        {
            if (OwnerRoom == null && targetRoomOverride != null)
            {
                AssignOwnerRoom(targetRoomOverride);
            }

            return base.TryResolveOwnerRoom();
        }

        protected override bool ValidateActivation(out string failureReason)
        {
            TryResolveOwnerRoom();

            if (OwnerRoom == null)
            {
                failureReason = "Owning RoomController is missing.";
                return false;
            }

            if (targetRoomOverride != null && targetRoomOverride != OwnerRoom)
            {
                failureReason = $"Target Room Override '{targetRoomOverride.DisplayName}' does not match OwnerRoom '{OwnerRoom.DisplayName}'.";
                return false;
            }

            RoomController room = TargetRoom;
            if (room.HallucinationCameraAnchor == null)
            {
                failureReason = $"Room '{room.DisplayName}' is missing its Hallucination Camera Anchor.";
                return false;
            }

            failureReason = null;
            return true;
        }

        protected override void OnActivateAnomaly()
        {
            RoomController room = TargetRoom;
            if (room == null)
            {
                return;
            }

            room.SetHallucinationActive(true);
        }

        protected override void OnResolveAnomaly()
        {
            RoomController room = TargetRoom;
            if (room != null)
            {
                room.SetHallucinationActive(false);
            }
        }
    }
}
