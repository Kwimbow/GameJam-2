using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using GameJam.Core;

public class UIFlowController : MonoBehaviour
{
    [Header("Panels (Assign CanvasGroups)")]
    [SerializeField] private CanvasGroup mainMenuGroup;
    [SerializeField] private CanvasGroup introGroup;
    [SerializeField] private CanvasGroup gameplayUIGroup;
    [SerializeField] private CanvasGroup blueBackdropGroup;
    [SerializeField] private CanvasGroup winScreenGroup;

    [Header("End State References")]
    [SerializeField] private JumpscareController jumpscareController;
    [SerializeField] private TMP_Text lossReasonText;
    [SerializeField] private float blueScreenDuration = 4.0f;
    [SerializeField] private float winScreenDuration = 5.0f;

    [Header("Video Setup")]
    [SerializeField] private VideoPlayer introVideoPlayer;

    [Header("Buttons")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button quitButton;

    [Header("Boot Timing")]
    [SerializeField] private float bootBlackoutDelay = 0.5f;

    [Header("Debug / Testing")]
    [SerializeField] private bool skipIntroForTesting = true;

    private bool isTransitioningToGameplay = false;
    private bool isEndingMatch = false;

    private void OnEnable()
    {
        if (jumpscareController != null)
        {
            jumpscareController.OnJumpscareFinished += HandleJumpscareFinished;
        }
    }

    private void OnDisable()
    {
        if (jumpscareController != null)
        {
            jumpscareController.OnJumpscareFinished -= HandleJumpscareFinished;
        }
    }

    private void Start()
    {
        startButton.onClick.AddListener(OnStartClicked);
        quitButton.onClick.AddListener(OnQuitClicked);

        if (introVideoPlayer != null)
        {
            introVideoPlayer.playOnAwake = false;
            introVideoPlayer.isLooping = false;
            introVideoPlayer.loopPointReached += OnIntroVideoFinished;
        }

        SetPanelInstant(blueBackdropGroup, false);
        SetPanelInstant(winScreenGroup, false);

        if (skipIntroForTesting)
        {
            SetPanelInstant(mainMenuGroup, false);
            SetPanelInstant(introGroup, false);
            SetPanelInstant(gameplayUIGroup, true);
        }
        else
        {
            SetPanelInstant(mainMenuGroup, true);
            SetPanelInstant(introGroup, false);
            SetPanelInstant(gameplayUIGroup, false);
        }
    }

    private void OnDestroy()
    {
        if (introVideoPlayer != null)
            introVideoPlayer.loopPointReached -= OnIntroVideoFinished;
    }

    public void OnStartClicked()
    {
        isTransitioningToGameplay = false;
        isEndingMatch = false;
        startButton.interactable = false;
        StartCoroutine(BootSequenceRoutine());
    }

    private IEnumerator BootSequenceRoutine()
    {
        SetPanelInstant(mainMenuGroup, false);

        if (introVideoPlayer != null)
        {
            introVideoPlayer.Prepare();
            while (!introVideoPlayer.isPrepared)
                yield return null;
        }

        yield return new WaitForSeconds(bootBlackoutDelay);

        if (introVideoPlayer != null)
            introVideoPlayer.Play();

        SetPanelInstant(introGroup, true);
    }

    private void OnIntroVideoFinished(VideoPlayer vp)
    {
        if (isTransitioningToGameplay) return;
        isTransitioningToGameplay = true;

        SetPanelInstant(introGroup, false);
        SetPanelInstant(gameplayUIGroup, true);
    }

    private void HandleJumpscareFinished(string lossReason)
    {
        if (isEndingMatch) return;
        isEndingMatch = true;

        if (jumpscareController != null)
        {
            jumpscareController.ResetVisual();
        }

        if (lossReasonText != null)
        {
            lossReasonText.text = lossReason;
        }

        SetPanelInstant(gameplayUIGroup, false);
        SetPanelInstant(blueBackdropGroup, true);

        StartCoroutine(ReturnToMainMenuAfterDelay(blueScreenDuration));
    }

    [ContextMenu("Test Trigger Win")]
    public void TriggerWin()
    {
        if (isEndingMatch) return;
        isEndingMatch = true;

        SetPanelInstant(gameplayUIGroup, false);
        SetPanelInstant(winScreenGroup, true);

        StartCoroutine(ReturnToMainMenuAfterDelay(winScreenDuration));
    }

    private IEnumerator ReturnToMainMenuAfterDelay(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);

        Time.timeScale = 1f;

        SetPanelInstant(blueBackdropGroup, false);
        SetPanelInstant(winScreenGroup, false);
        SetPanelInstant(gameplayUIGroup, false);
        SetPanelInstant(introGroup, false);

        if (startButton != null)
        {
            startButton.interactable = true;
        }

        SetPanelInstant(mainMenuGroup, true);
    }

    public void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void SetPanelInstant(CanvasGroup group, bool isVisible)
    {
        if (group == null) return;
        group.gameObject.SetActive(isVisible);
        group.alpha = isVisible ? 1f : 0f;
        group.blocksRaycasts = isVisible;
        group.interactable = isVisible;
    }
}