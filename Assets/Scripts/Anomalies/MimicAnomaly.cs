using UnityEngine;

namespace GameJam.Anomalies
{
    /// <summary>
    /// Mimic anomaly behavior: activates a pre-placed inactive duplicate object on spawn
    /// and deactivates it on resolution while keeping this controller GameObject active.
    /// </summary>
    public class MimicAnomaly : AnomalyBase
    {
        [Header("Mimic Visual Target")]
        [SerializeField] private GameObject mimicDuplicateObject;

        protected override AnomalyType ExpectedType => AnomalyType.Mimic;

        protected override void Awake()
        {
            base.Awake();

            if (mimicDuplicateObject == null)
            {
                Debug.LogWarning($"[MimicAnomaly] '{name}' has no Mimic Duplicate Object assigned.", this);
                return;
            }

            if (mimicDuplicateObject == gameObject)
            {
                Debug.LogWarning(
                    $"[MimicAnomaly] '{name}' references its own GameObject as Mimic Duplicate Object. Attach this component to an active hook object instead.",
                    this);
                return;
            }

            if (!IsActive)
            {
                mimicDuplicateObject.SetActive(false);
            }
        }

        protected override bool ValidateActivation(out string failureReason)
        {
            if (mimicDuplicateObject == null)
            {
                failureReason = "Mimic Duplicate Object is missing.";
                return false;
            }

            if (mimicDuplicateObject == gameObject)
            {
                failureReason = "Mimic Duplicate Object cannot reference the controller's own GameObject.";
                return false;
            }

            failureReason = null;
            return true;
        }

        protected override void OnActivateAnomaly()
        {
            if (mimicDuplicateObject != null && mimicDuplicateObject != gameObject)
            {
                mimicDuplicateObject.SetActive(true);
            }
        }

        protected override void OnResolveAnomaly()
        {
            if (mimicDuplicateObject != null && mimicDuplicateObject != gameObject)
            {
                mimicDuplicateObject.SetActive(false);
            }
        }
    }
}
