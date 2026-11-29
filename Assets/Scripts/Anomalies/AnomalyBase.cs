using System;
using GameJam.CameraSystem;
using UnityEngine;

namespace GameJam.Anomalies
{
    /// <summary>
    /// Base MonoBehaviour for all room anomaly controllers.
    /// Keep this component on an active GameObject so AnomalyManager can always reference and activate it.
    /// </summary>
    public abstract class AnomalyBase : MonoBehaviour
    {
        [Header("Anomaly Identity")]
        [SerializeField] private AnomalyType anomalyType;
        [SerializeField] private RoomController ownerRoom;

        public virtual AnomalyType Type => anomalyType;
        public RoomController OwnerRoom => ownerRoom;
        public bool IsActive { get; private set; }

        /// <summary>
        /// Expected category for concrete subclasses so Inspector defaults cannot silently mismatch.
        /// </summary>
        protected virtual AnomalyType ExpectedType => anomalyType;

        /// <summary>
        /// Fired when this anomaly transitions from inactive to active.
        /// </summary>
        public event Action<AnomalyBase> OnActivated;

        /// <summary>
        /// Fired when this anomaly is resolved back to its normal state.
        /// </summary>
        public event Action<AnomalyBase> OnResolved;

        protected virtual void Reset()
        {
            anomalyType = ExpectedType;
        }

        protected virtual void Awake()
        {
            if (anomalyType != ExpectedType)
            {
                Debug.LogWarning(
                    $"[{GetType().Name}] '{name}' had AnomalyType '{anomalyType}' in Inspector; correcting to '{ExpectedType}'.",
                    this);
                anomalyType = ExpectedType;
            }

            TryResolveOwnerRoom();
        }

        /// <summary>
        /// Assigns the owning RoomController when linked from a room collection.
        /// </summary>
        public void AssignOwnerRoom(RoomController room)
        {
            if (room != null)
            {
                ownerRoom = room;
            }
        }

        /// <summary>
        /// Attempts to resolve OwnerRoom from existing assignment or the parent hierarchy.
        /// </summary>
        public virtual bool TryResolveOwnerRoom()
        {
            if (ownerRoom == null)
            {
                ownerRoom = GetComponentInParent<RoomController>(true);
            }

            return ownerRoom != null;
        }

        /// <summary>
        /// Returns true if this anomaly is inactive, enabled, and passes subclass reference validation.
        /// </summary>
        public bool CanActivate(out string failureReason)
        {
            if (IsActive)
            {
                failureReason = "Anomaly is already active.";
                return false;
            }

            if (!isActiveAndEnabled)
            {
                failureReason = "Anomaly component or GameObject is inactive.";
                return false;
            }

            return ValidateActivation(out failureReason);
        }

        /// <summary>
        /// Activates this anomaly if it is not already active and passes reference validation.
        /// </summary>
        public bool Activate()
        {
            if (IsActive)
            {
                return false;
            }

            if (!CanActivate(out string failureReason))
            {
                Debug.LogWarning(
                    $"[{GetType().Name}] Cannot activate '{name}': {failureReason}",
                    this);
                return false;
            }

            IsActive = true;
            OnActivateAnomaly();
            OnActivated?.Invoke(this);
            return true;
        }

        /// <summary>
        /// Resolves this anomaly back to normal if it is currently active.
        /// </summary>
        public bool Resolve()
        {
            if (!IsActive)
            {
                return false;
            }

            IsActive = false;
            OnResolveAnomaly();
            OnResolved?.Invoke(this);
            return true;
        }

        /// <summary>
        /// Validates subclass-specific Inspector references before activation mutates state.
        /// </summary>
        protected virtual bool ValidateActivation(out string failureReason)
        {
            failureReason = null;
            return true;
        }

        protected abstract void OnActivateAnomaly();
        protected abstract void OnResolveAnomaly();
    }
}
