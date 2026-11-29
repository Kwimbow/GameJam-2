using UnityEngine;

namespace GameJam.Anomalies
{
    /// <summary>
    /// Entity anomaly behavior: enables an existing pre-placed entity visual GameObject on spawn
    /// and disables it on resolution while keeping this controller GameObject active.
    /// </summary>
    public class EntityAnomaly : AnomalyBase
    {
        [Header("Entity Visual Target")]
        [SerializeField] private GameObject entityVisualObject;

        protected override AnomalyType ExpectedType => AnomalyType.Entity;

        protected override void Awake()
        {
            base.Awake();

            if (entityVisualObject == null)
            {
                Debug.LogWarning($"[EntityAnomaly] '{name}' has no Entity Visual Object assigned.", this);
                return;
            }

            if (entityVisualObject == gameObject)
            {
                Debug.LogWarning(
                    $"[EntityAnomaly] '{name}' references its own GameObject as Entity Visual Object. Move this component to an active hook object.",
                    this);
                return;
            }

            if (!IsActive)
            {
                entityVisualObject.SetActive(false);
            }
        }

        protected override void OnActivateAnomaly()
        {
            if (entityVisualObject == null)
            {
                Debug.LogWarning($"[EntityAnomaly] Cannot activate '{name}': Entity Visual Object is missing.", this);
                return;
            }

            entityVisualObject.SetActive(true);
        }

        protected override void OnResolveAnomaly()
        {
            if (entityVisualObject != null && entityVisualObject != gameObject)
            {
                entityVisualObject.SetActive(false);
            }
        }
    }
}
