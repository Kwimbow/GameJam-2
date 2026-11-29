using System;
using System.Collections;
using UnityEngine;

namespace GameJam.Core
{
    /// <summary>
    /// Handles triggering the jumpscare audio and optional visual/animator sequence on game loss.
    /// Safe to run even before a dedicated jumpscare rig/animator prefab is assigned.
    /// </summary>
    public class JumpscareController : MonoBehaviour
    {
        [Header("Optional Visual Rig")]
        [SerializeField] private GameObject jumpscareVisualRoot;
        [SerializeField] private Animator jumpscareAnimator;
        [SerializeField] private string triggerParameterName = "Jumpscare";

        [Header("Audio")]
        [SerializeField] private AudioSource jumpscareAudioSource;
        [SerializeField] private AudioClip jumpscareClip;

        [Header("Timing")]
        [SerializeField] private float jumpscareDurationSeconds = 2f;

        private Coroutine jumpscareCoroutine;

        public bool IsPlaying { get; private set; }

        /// <summary>
        /// Fired immediately when a jumpscare begins. Parameter: loss reason.
        /// </summary>
        public event Action<string> OnJumpscareStarted;

        /// <summary>
        /// Fired after the jumpscare duration completes. Parameter: loss reason.
        /// </summary>
        public event Action<string> OnJumpscareFinished;

        private void Awake()
        {
            if (jumpscareVisualRoot != null)
            {
                jumpscareVisualRoot.SetActive(false);
            }
        }

        private void OnDisable()
        {
            if (jumpscareCoroutine != null)
            {
                StopCoroutine(jumpscareCoroutine);
                jumpscareCoroutine = null;
            }

            IsPlaying = false;
        }

        /// <summary>
        /// Triggers the jumpscare sequence. Missing visual references log a warning without blocking audio or loss flow.
        /// </summary>
        public void TriggerJumpscare(string reason)
        {
            if (IsPlaying)
            {
                return;
            }

            IsPlaying = true;
            string safeReason = string.IsNullOrWhiteSpace(reason) ? "Unknown failure" : reason;

            if (jumpscareVisualRoot != null)
            {
                jumpscareVisualRoot.SetActive(true);
            }
            else
            {
                Debug.LogWarning(
                    $"[JumpscareController] Jumpscare visual rig is not assigned (reason: {safeReason}). Playing audio/loss state only.",
                    this);
            }

            if (jumpscareAnimator != null && !string.IsNullOrWhiteSpace(triggerParameterName))
            {
                jumpscareAnimator.SetTrigger(triggerParameterName);
            }

            PlayJumpscareAudio();
            OnJumpscareStarted?.Invoke(safeReason);
            jumpscareCoroutine = StartCoroutine(JumpscareFinishRoutine(safeReason));
        }

        /// <summary>
        /// Hides the optional jumpscare visual root if assigned.
        /// </summary>
        public void ResetVisual()
        {
            if (jumpscareVisualRoot != null)
            {
                jumpscareVisualRoot.SetActive(false);
            }
        }

        private void PlayJumpscareAudio()
        {
            if (jumpscareAudioSource == null)
            {
                Debug.LogWarning("[JumpscareController] Jumpscare AudioSource is not assigned.", this);
                return;
            }

            if (jumpscareClip != null)
            {
                jumpscareAudioSource.PlayOneShot(jumpscareClip);
            }
            else if (jumpscareAudioSource.clip != null)
            {
                jumpscareAudioSource.Play();
            }
            else
            {
                Debug.LogWarning("[JumpscareController] Jumpscare AudioClip is missing on both JumpscareController and AudioSource.", this);
            }
        }

        private IEnumerator JumpscareFinishRoutine(string reason)
        {
            if (jumpscareDurationSeconds > 0f)
            {
                yield return new WaitForSecondsRealtime(jumpscareDurationSeconds);
            }

            IsPlaying = false;
            jumpscareCoroutine = null;
            OnJumpscareFinished?.Invoke(reason);
        }
    }
}
