using System.Collections;
using TMPro;
using UnityEngine;

public class WinScreenFlasher : MonoBehaviour
{
    [Header("UI Reference")]
    [SerializeField] private TMP_Text winTimeText;

    [Header("Flash Settings")]
    [SerializeField] private string displayText = "6:00 AM";
    [SerializeField] private float flashInterval = 0.45f;

    private Coroutine flashRoutine;

    private void OnEnable()
    {
        if (winTimeText != null)
        {
            winTimeText.text = displayText;
            winTimeText.enabled = true;
        }

        flashRoutine = StartCoroutine(FlashTextRoutine());
    }

    private void OnDisable()
    {
        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        if (winTimeText != null)
        {
            winTimeText.enabled = true;
        }
    }

    private IEnumerator FlashTextRoutine()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(flashInterval);

            if (winTimeText != null)
            {
                winTimeText.enabled = !winTimeText.enabled;
            }
        }
    }
}