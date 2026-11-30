using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GlobalButtonClickAudio : MonoBehaviour
{
    [Header("Menu Click Audio")]
    [SerializeField] private AudioSource uiAudioSource;
    [SerializeField] private AudioClip standardClickClip;

    [Header("Excluded Buttons (Handle Their Own SFX)")]
    [Tooltip("Drag the Report button and Reboot button(s) here so they don't play the standard click.")]
    [SerializeField] private List<Button> excludedButtons = new List<Button>();

    private bool listenersBound;

    private void Awake()
    {
        if (listenersBound) return;
        listenersBound = true;

        // Finds every Button inside this Canvas (including inactive panels like Maintenance or Game Over)
        Button[] allButtons = GetComponentsInChildren<Button>(includeInactive: true);

        foreach (Button btn in allButtons)
        {
            if (btn == null || excludedButtons.Contains(btn))
                continue;

            btn.onClick.RemoveListener(PlayStandardClick);
            btn.onClick.AddListener(PlayStandardClick);
        }
    }

    public void PlayStandardClick()
    {
        if (uiAudioSource != null && standardClickClip != null)
        {
            uiAudioSource.PlayOneShot(standardClickClip);
        }
    }
}