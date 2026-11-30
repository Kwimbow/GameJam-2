using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using GameJam.Core;

public class UIFlowController : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private JumpscareController jumpscareController;
    [SerializeField] private MalwareSpawner malwareSpawner;

    [Header("Panels (Assign CanvasGroups)")]
    [SerializeField] private CanvasGroup mainMenuGroup;
    [SerializeField] private CanvasGroup blackBackdropGroup;
    [SerializeField] private CanvasGroup introGroup;
    [SerializeField] private CanvasGroup gameplayUIGroup;
    [SerializeField] private CanvasGroup blueBackdropGroup;
    [SerializeField] private CanvasGroup winScreenGroup;

    [Header("Win Screen Audio")]
    [SerializeField] private AudioSource winAudioSource;
    [SerializeField] private AudioClip winAudioClip;

    [Header("End State References")]
    [SerializeField] private TMP_Text lossReasonText;
    [SerializeField] private float blueScreenDuration = 4.0f;
    [Tooltip("Fallback duration if no Win Audio Clip is assigned.")]
    [SerializeField] private float winScreenFallbackDuration = 5.0f;

    [Header("Video Setup")]
    [SerializeField] private VideoPlayer introVideoPlayer;

    [Header("Buttons")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button quitButton;

    [Header("Boot Timing")]
    [SerializeField] private float bootBlackoutDelay = 0.5f;

    [Header("Debug / Testing")]
    [SerializeField] private bool skipIntroForTesting = false;

    private bool isTransitioningToGameplay = false;
    private bool hasStartedShift = false;
    private bool isEndingMatch = false;

    private void OnEnable()
    {
        if (jumpscareController != null)
        {
            jumpscareController.OnJumpscareStarted -= HandleJumpscareStarted;
            jumpscareController.OnJumpscareStarted += HandleJumpscareStarted;
            jumpscareController.OnJumpscareFinished -= HandleJumpscareFinished;
            jumpscareController.OnJumpscareFinished += HandleJumpscareFinished;
        }

        if (gameManager != null)
        {
            gameManager.OnGameWon -= HandleGameWon;
            gameManager.OnGameWon += HandleGameWon;
        }
    }

    private void OnDisable()
    {
        if (jumpscareController != null)
        {
            jumpscareController.OnJumpscareStarted -= HandleJumpscareStarted;
            jumpscareController.OnJumpscareFinished -= HandleJumpscareFinished;
        }

        if (gameManager != null)
        {
            gameManager.OnGameWon -= HandleGameWon;
        }

        StopWinAudio();
    }

    private void Start()
    {
        if (startButton != null)
            startButton.onClick.AddListener(OnStartClicked);

        if (quitButton != null)
            quitButton.onClick.AddListener(OnQuitClicked);

        if (introVideoPlayer != null)
        {
            introVideoPlayer.playOnAwake = false;
            introVideoPlayer.isLooping = false;
            introVideoPlayer.loopPointReached -= OnIntroVideoFinished;
            introVideoPlayer.loopPointReached += OnIntroVideoFinished;
        }

        SetPanelInstant(blackBackdropGroup, false);
        SetPanelInstant(blueBackdropGroup, false);
        SetPanelInstant(winScreenGroup, false);

        if (skipIntroForTesting)
        {
            SetPanelInstant(mainMenuGroup, false);
            SetPanelInstant(introGroup, false);
            SetPanelInstant(gameplayUIGroup, true);
            StartShiftOnce();
        }
        else
        {
            malwareSpawner?.StopSpawning();
            malwareSpawner?.ClearAllPopups();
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
        hasStartedShift = false;
        isEndingMatch = false;

        if (startButton != null)
            startButton.interactable = false;

        malwareSpawner?.StopSpawning();
        malwareSpawner?.ClearAllPopups();

        if (jumpscareController != null)
            jumpscareController.ResetVisual();

        StartCoroutine(BootSequenceRoutine());
    }

    private IEnumerator BootSequenceRoutine()
    {
        SetPanelInstant(mainMenuGroup, false);
        SetPanelInstant(blackBackdropGroup, true);

        if (introVideoPlayer != null)
        {
            introVideoPlayer.Stop();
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

        if (introVideoPlayer != null)
            introVideoPlayer.Stop();

        SetPanelInstant(introGroup, false);
        SetPanelInstant(blackBackdropGroup, false);
        SetPanelInstant(gameplayUIGroup, true);
        StartShiftOnce();
    }

    private void StartShiftOnce()
    {
        if (hasStartedShift) return;
        hasStartedShift = true;

        malwareSpawner?.ClearAllPopups();

        if (gameManager != null)
        {
            gameManager.StartGame();
        }

        malwareSpawner?.StartSpawning();
    }

    private void HandleGameWon(int reportedCount, int requiredQuota)
    {
        TriggerWin();
    }

    private void HandleJumpscareStarted(string lossReason)
    {
        // Hide gameplay HUD and clear active malware immediately when jumpscare begins
        malwareSpawner?.StopSpawning();
        malwareSpawner?.ClearAllPopups();
        SetPanelInstant(gameplayUIGroup, false);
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

        malwareSpawner?.StopSpawning();
        malwareSpawner?.ClearAllPopups();
        SetPanelInstant(gameplayUIGroup, false);
        SetPanelInstant(winScreenGroup, true);

        StartCoroutine(WinSequenceRoutine());
    }

    private IEnumerator WinSequenceRoutine()
    {
        if (winAudioSource != null && winAudioClip != null)
        {
            winAudioSource.Stop();
            winAudioSource.loop = false;
            winAudioSource.clip = winAudioClip;
            winAudioSource.Play();

            // Wait until the clip finishes playing (uses unscaled time so Time.timeScale doesn't stall it)
            yield return new WaitForSecondsRealtime(winAudioClip.length);
            while (winAudioSource != null && winAudioSource.isPlaying)
            {
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSecondsRealtime(winScreenFallbackDuration);
        }

        ResetToMainMenu();
    }

    private IEnumerator ReturnToMainMenuAfterDelay(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        ResetToMainMenu();
    }

    private void ResetToMainMenu()
    {
        Time.timeScale = 1f;
        isTransitioningToGameplay = false;
        hasStartedShift = false;
        isEndingMatch = false;
        StopWinAudio();

        if (introVideoPlayer != null)
        {
            introVideoPlayer.Stop();
        }

        malwareSpawner?.StopSpawning();
        malwareSpawner?.ClearAllPopups();

        if (jumpscareController != null)
        {
            jumpscareController.ResetVisual();
        }

        SetPanelInstant(blackBackdropGroup, false);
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

    private void StopWinAudio()
    {
        if (winAudioSource != null && winAudioSource.clip == winAudioClip)
        {
            winAudioSource.Stop();
            winAudioSource.clip = null;
        }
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