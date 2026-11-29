using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class UIFlowController : MonoBehaviour
{
    [Header("Panels (Assign CanvasGroups)")]
    [SerializeField] private CanvasGroup mainMenuGroup;
    [SerializeField] private CanvasGroup introGroup;
    [SerializeField] private CanvasGroup gameplayUIGroup;

    [Header("Video Setup")]
    [SerializeField] private VideoPlayer introVideoPlayer;

    [Header("Buttons")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button quitButton;

    [Header("Boot Timing")]
    [SerializeField] private float bootBlackoutDelay = 0.5f; // Brief black screen pause before boot video starts

    [Header("Debug / Testing")]
    [SerializeField] private bool skipIntroForTesting = true;

    private bool isTransitioningToGameplay = false;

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

        if (skipIntroForTesting)
        {
            // Testing state: Gameplay UI active immediately
            SetPanelInstant(mainMenuGroup, false);
            SetPanelInstant(introGroup, false);
            SetPanelInstant(gameplayUIGroup, true);
        }
        else
        {
            // Normal state: Main Menu active, Intro and Gameplay hidden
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
        startButton.interactable = false;
        StartCoroutine(BootSequenceRoutine());
    }

    private IEnumerator BootSequenceRoutine()
    {
        // 1. Instantly black out the Main Menu
        SetPanelInstant(mainMenuGroup, false);

        // 2. Prepare the video while the screen sits in black
        if (introVideoPlayer != null)
        {
            introVideoPlayer.Prepare();
            while (!introVideoPlayer.isPrepared)
                yield return null;
        }

        // 3. Hold the black screen briefly to sell the "monitor powering on" feel
        yield return new WaitForSeconds(bootBlackoutDelay);

        // 4. Start playing the video and snap the Intro panel on
        if (introVideoPlayer != null)
            introVideoPlayer.Play();

        SetPanelInstant(introGroup, true);
    }

    // Automatically called the exact frame the video ends
    private void OnIntroVideoFinished(VideoPlayer vp)
    {
        if (isTransitioningToGameplay) return;
        isTransitioningToGameplay = true;

        // Hard cut from Intro video directly to the live Gameplay UI
        SetPanelInstant(introGroup, false);
        SetPanelInstant(gameplayUIGroup, true);

        // Ready for Person 2's GameManager hook later:
        // GameManager.Instance.StartShift();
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
        group.gameObject.SetActive(isVisible);
        group.alpha = isVisible ? 1f : 0f;
        group.blocksRaycasts = isVisible;
        group.interactable = isVisible;
    }
}