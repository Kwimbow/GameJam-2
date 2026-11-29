using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GameJam.Anomalies
{
    /// <summary>
    /// Electronic anomaly behavior: flickers assigned scene Lights while active
    /// and restores each light's original enabled state and intensity on resolution.
    /// </summary>
    public class ElectronicAnomaly : AnomalyBase
    {
        private struct CachedLightState
        {
            public Light Light;
            public bool OriginalEnabled;
            public float OriginalIntensity;
        }

        [Header("Target Lights")]
        [SerializeField] private List<Light> targetLights = new List<Light>();

        [Header("Flicker Settings")]
        [SerializeField] private float minFlickerInterval = 0.05f;
        [SerializeField] private float maxFlickerInterval = 0.22f;
        [SerializeField] private float minIntensityMultiplier = 0.05f;
        [SerializeField] private float maxIntensityMultiplier = 1.15f;
        [SerializeField] private bool allowFullLightOff = true;

        protected override AnomalyType ExpectedType => AnomalyType.Electronic;

        private readonly List<CachedLightState> cachedLights = new List<CachedLightState>();
        private Coroutine flickerCoroutine;
        private bool hasCachedLights;

        protected override void Awake()
        {
            base.Awake();
            CacheLightStates();

            if (cachedLights.Count == 0)
            {
                Debug.LogWarning($"[ElectronicAnomaly] '{name}' has no valid Light references assigned.", this);
            }
        }

        private void OnDisable()
        {
            StopFlickerAndRestore();
        }

        protected override bool ValidateActivation(out string failureReason)
        {
            CacheLightStates();

            if (!HasValidCachedLight())
            {
                failureReason = "No valid Light references are assigned.";
                return false;
            }

            failureReason = null;
            return true;
        }

        protected override void OnActivateAnomaly()
        {
            CacheLightStates();

            if (!HasValidCachedLight())
            {
                return;
            }

            if (flickerCoroutine != null)
            {
                StopCoroutine(flickerCoroutine);
            }

            flickerCoroutine = StartCoroutine(FlickerRoutine());
        }

        protected override void OnResolveAnomaly()
        {
            StopFlickerAndRestore();
        }

        private void CacheLightStates()
        {
            if (hasCachedLights && cachedLights.Count > 0)
            {
                return;
            }

            cachedLights.Clear();
            if (targetLights != null)
            {
                for (int i = 0; i < targetLights.Count; i++)
                {
                    Light lightComp = targetLights[i];
                    if (lightComp == null)
                    {
                        continue;
                    }

                    cachedLights.Add(new CachedLightState
                    {
                        Light = lightComp,
                        OriginalEnabled = lightComp.enabled,
                        OriginalIntensity = lightComp.intensity
                    });
                }
            }

            hasCachedLights = cachedLights.Count > 0;
        }

        private bool HasValidCachedLight()
        {
            for (int i = 0; i < cachedLights.Count; i++)
            {
                if (cachedLights[i].Light != null)
                {
                    return true;
                }
            }

            return false;
        }

        private IEnumerator FlickerRoutine()
        {
            float minInterval = Mathf.Max(0.02f, minFlickerInterval);
            float maxInterval = Mathf.Max(minInterval, maxFlickerInterval);
            float minMult = Mathf.Max(0f, minIntensityMultiplier);
            float maxMult = Mathf.Max(minMult, maxIntensityMultiplier);

            while (IsActive)
            {
                for (int i = 0; i < cachedLights.Count; i++)
                {
                    CachedLightState state = cachedLights[i];
                    if (state.Light == null)
                    {
                        continue;
                    }

                    bool turnOff = allowFullLightOff && Random.value < 0.35f;
                    state.Light.enabled = !turnOff;
                    if (!turnOff)
                    {
                        state.Light.intensity = state.OriginalIntensity * Random.Range(minMult, maxMult);
                    }
                }

                yield return new WaitForSeconds(Random.Range(minInterval, maxInterval));
            }

            RestoreLights();
            flickerCoroutine = null;
        }

        private void StopFlickerAndRestore()
        {
            if (flickerCoroutine != null)
            {
                StopCoroutine(flickerCoroutine);
                flickerCoroutine = null;
            }

            RestoreLights();
        }

        private void RestoreLights()
        {
            for (int i = 0; i < cachedLights.Count; i++)
            {
                CachedLightState state = cachedLights[i];
                if (state.Light == null)
                {
                    continue;
                }

                state.Light.enabled = state.OriginalEnabled;
                state.Light.intensity = state.OriginalIntensity;
            }
        }
    }
}
