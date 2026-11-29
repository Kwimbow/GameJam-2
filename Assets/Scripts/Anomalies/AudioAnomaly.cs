using UnityEngine;

namespace GameJam.Anomalies
{
    /// <summary>
    /// Audio anomaly behavior: plays a room-specific anomaly clip (e.g., knocking, static, whispers)
    /// while respecting RoomController audibility and maintenance audio sabotage.
    /// </summary>
    public class AudioAnomaly : AnomalyBase
    {
        [Header("Audio References")]
        [SerializeField] private AudioSource targetAudioSource;
        [SerializeField] private AudioClip fixedClip;
        [SerializeField] private AudioClip[] anomalyClips;

        [Header("Playback")]
        [SerializeField] private bool loop = true;
        [SerializeField] private float volume = 1f;

        protected override AnomalyType ExpectedType => AnomalyType.Audio;

        private AudioClip originalClip;
        private bool originalLoop;
        private float originalVolume;
        private bool hasCachedSourceState;

        protected override void Awake()
        {
            base.Awake();
            EnsureTargetAudioSource();

            if (targetAudioSource == null)
            {
                Debug.LogWarning($"[AudioAnomaly] '{name}' has no Target AudioSource assigned.", this);
            }
        }

        private void OnDisable()
        {
            UnsubscribeRoomAudio();
            RestoreAudioSource();
        }

        protected override bool ValidateActivation(out string failureReason)
        {
            EnsureTargetAudioSource();

            if (targetAudioSource == null)
            {
                failureReason = "Target AudioSource is missing.";
                return false;
            }

            if (!HasUsableClip())
            {
                failureReason = "No usable AudioClip is assigned.";
                return false;
            }

            failureReason = null;
            return true;
        }

        protected override void OnActivateAnomaly()
        {
            EnsureTargetAudioSource();
            if (targetAudioSource == null)
            {
                return;
            }

            AudioClip clipToPlay = SelectClip();
            if (clipToPlay == null)
            {
                return;
            }

            CacheOriginalSourceState();

            targetAudioSource.clip = clipToPlay;
            targetAudioSource.loop = loop;
            targetAudioSource.volume = Mathf.Clamp01(volume);

            SubscribeRoomAudio();
            ApplyRoomAudibility(OwnerRoom == null || OwnerRoom.IsAudioAudible);
            targetAudioSource.Play();
        }

        protected override void OnResolveAnomaly()
        {
            UnsubscribeRoomAudio();
            RestoreAudioSource();
        }

        private void EnsureTargetAudioSource()
        {
            if (targetAudioSource == null)
            {
                TryGetComponent(out targetAudioSource);
            }

            if (targetAudioSource == null && OwnerRoom != null)
            {
                targetAudioSource = OwnerRoom.RoomAudioSource;
            }
        }

        private bool HasUsableClip()
        {
            if (fixedClip != null)
            {
                return true;
            }

            if (anomalyClips != null)
            {
                for (int i = 0; i < anomalyClips.Length; i++)
                {
                    if (anomalyClips[i] != null)
                    {
                        return true;
                    }
                }
            }

            return targetAudioSource != null && targetAudioSource.clip != null;
        }

        private AudioClip SelectClip()
        {
            if (fixedClip != null)
            {
                return fixedClip;
            }

            if (anomalyClips != null && anomalyClips.Length > 0)
            {
                int validCount = 0;
                for (int i = 0; i < anomalyClips.Length; i++)
                {
                    if (anomalyClips[i] != null)
                    {
                        validCount++;
                    }
                }

                if (validCount > 0)
                {
                    int pick = Random.Range(0, validCount);
                    int seen = 0;
                    for (int i = 0; i < anomalyClips.Length; i++)
                    {
                        if (anomalyClips[i] == null)
                        {
                            continue;
                        }

                        if (seen == pick)
                        {
                            return anomalyClips[i];
                        }

                        seen++;
                    }
                }
            }

            return targetAudioSource != null ? targetAudioSource.clip : null;
        }

        private void CacheOriginalSourceState()
        {
            if (hasCachedSourceState || targetAudioSource == null)
            {
                return;
            }

            originalClip = targetAudioSource.clip;
            originalLoop = targetAudioSource.loop;
            originalVolume = targetAudioSource.volume;
            hasCachedSourceState = true;
        }

        private void RestoreAudioSource()
        {
            if (targetAudioSource == null)
            {
                return;
            }

            targetAudioSource.Stop();

            if (hasCachedSourceState)
            {
                targetAudioSource.clip = originalClip;
                targetAudioSource.loop = originalLoop;
                targetAudioSource.volume = originalVolume;
            }
        }

        private void SubscribeRoomAudio()
        {
            if (OwnerRoom != null)
            {
                OwnerRoom.OnAudioAudibilityChanged -= ApplyRoomAudibility;
                OwnerRoom.OnAudioAudibilityChanged += ApplyRoomAudibility;
            }
        }

        private void UnsubscribeRoomAudio()
        {
            if (OwnerRoom != null)
            {
                OwnerRoom.OnAudioAudibilityChanged -= ApplyRoomAudibility;
            }
        }

        private void ApplyRoomAudibility(bool audible)
        {
            if (targetAudioSource != null)
            {
                targetAudioSource.mute = !audible;
            }
        }
    }
}
