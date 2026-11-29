using System.Collections;
using UnityEngine;

namespace GameJam.Anomalies
{
    /// <summary>
    /// Displacement anomaly behavior: moves/rotates an existing prop to an alternate target Transform
    /// (instantly or smoothly) and restores its original transform on resolution.
    /// </summary>
    public class DisplacementAnomaly : AnomalyBase
    {
        [Header("Displacement Targets")]
        [SerializeField] private Transform targetTransform;
        [SerializeField] private Transform alternateTransform;

        [Header("Transition")]
        [SerializeField] private float moveDurationSeconds = 0f;
        [SerializeField] private bool useLocalSpace = false;

        protected override AnomalyType ExpectedType => AnomalyType.Displacement;

        private Vector3 originalPosition;
        private Quaternion originalRotation;
        private bool hasCachedOriginal;
        private Coroutine moveCoroutine;

        protected override void Awake()
        {
            base.Awake();
            CacheOriginalTransform();

            if (targetTransform == null)
            {
                Debug.LogWarning($"[DisplacementAnomaly] '{name}' has no Target Transform assigned.", this);
            }

            if (alternateTransform == null)
            {
                Debug.LogWarning($"[DisplacementAnomaly] '{name}' has no Alternate Transform assigned.", this);
            }
            else if (targetTransform == alternateTransform)
            {
                Debug.LogWarning(
                    $"[DisplacementAnomaly] '{name}' has the same Transform assigned to Target Transform and Alternate Transform.",
                    this);
            }
        }

        private void OnDisable()
        {
            StopMoveCoroutine();
        }

        protected override bool ValidateActivation(out string failureReason)
        {
            if (targetTransform == null)
            {
                failureReason = "Target Transform is missing.";
                return false;
            }

            if (alternateTransform == null)
            {
                failureReason = "Alternate Transform is missing.";
                return false;
            }

            if (targetTransform == alternateTransform)
            {
                failureReason = "Target Transform and Alternate Transform cannot be the same Transform.";
                return false;
            }

            failureReason = null;
            return true;
        }

        protected override void OnActivateAnomaly()
        {
            if (targetTransform == null || alternateTransform == null)
            {
                return;
            }

            CacheOriginalTransform();

            Vector3 destPos = useLocalSpace ? alternateTransform.localPosition : alternateTransform.position;
            Quaternion destRot = useLocalSpace ? alternateTransform.localRotation : alternateTransform.rotation;
            MoveTargetTo(destPos, destRot);
        }

        protected override void OnResolveAnomaly()
        {
            if (targetTransform == null || !hasCachedOriginal)
            {
                return;
            }

            MoveTargetTo(originalPosition, originalRotation);
        }

        private void CacheOriginalTransform()
        {
            if (hasCachedOriginal || targetTransform == null)
            {
                return;
            }

            originalPosition = useLocalSpace ? targetTransform.localPosition : targetTransform.position;
            originalRotation = useLocalSpace ? targetTransform.localRotation : targetTransform.rotation;
            hasCachedOriginal = true;
        }

        private void MoveTargetTo(Vector3 destinationPosition, Quaternion destinationRotation)
        {
            StopMoveCoroutine();

            if (moveDurationSeconds <= 0f)
            {
                ApplyTransform(destinationPosition, destinationRotation);
                return;
            }

            moveCoroutine = StartCoroutine(InterpolateTransformRoutine(destinationPosition, destinationRotation));
        }

        private IEnumerator InterpolateTransformRoutine(Vector3 destinationPosition, Quaternion destinationRotation)
        {
            Vector3 startPos = useLocalSpace ? targetTransform.localPosition : targetTransform.position;
            Quaternion startRot = useLocalSpace ? targetTransform.localRotation : targetTransform.rotation;
            float elapsed = 0f;

            while (elapsed < moveDurationSeconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / moveDurationSeconds);
                ApplyTransform(
                    Vector3.Lerp(startPos, destinationPosition, t),
                    Quaternion.Slerp(startRot, destinationRotation, t));
                yield return null;
            }

            ApplyTransform(destinationPosition, destinationRotation);
            moveCoroutine = null;
        }

        private void ApplyTransform(Vector3 position, Quaternion rotation)
        {
            if (targetTransform == null)
            {
                return;
            }

            if (useLocalSpace)
            {
                targetTransform.SetLocalPositionAndRotation(position, rotation);
            }
            else
            {
                targetTransform.SetPositionAndRotation(position, rotation);
            }
        }

        private void StopMoveCoroutine()
        {
            if (moveCoroutine != null)
            {
                StopCoroutine(moveCoroutine);
                moveCoroutine = null;
            }
        }
    }
}
