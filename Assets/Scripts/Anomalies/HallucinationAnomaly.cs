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

            if (OwnerRoom == null && targetRoomOverride != null)
            {
                AssignOwnerRoom(targetRoomOverride);
            }

            if (TargetRoom == null)
            {
                Debug.LogWarning($"[HallucinationAnomaly] '{name}' has no RoomController assigned.", this);
            }
        }

        protected override void OnActivateAnomaly()
        {
            RoomController room = TargetRoom;
            if (room == null)
            {
                Debug.LogWarning($"[HallucinationAnomaly] Cannot activate '{name}': RoomController is missing.", this);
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
