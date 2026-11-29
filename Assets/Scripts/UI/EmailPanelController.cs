using UnityEngine;
using UnityEngine.UI;

public class EmailPanelController : MonoBehaviour
{
    [Header("Panel & Pages")]
    [Tooltip("Drag 'email holder' here.")]
    [SerializeField] private GameObject emailPanelRoot;
    [Tooltip("Drag 'page 1', 'page 2', and 'page 3' here in order.")]
    [SerializeField] private GameObject[] pages;

    [Header("Buttons")]
    [SerializeField] private Button openEmailButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;

    [Header("Options")]
    [Tooltip("If true, hides 'prev button' on Page 1 and 'next button' on Page 3.")]
    [SerializeField] private bool hideDisabledNavButtons = false;

    private int currentPageIndex = 0;

    private void Start()
    {
        if (openEmailButton != null) openEmailButton.onClick.AddListener(OpenEmailPanel);
        if (closeButton != null) closeButton.onClick.AddListener(CloseEmailPanel);
        if (prevButton != null) prevButton.onClick.AddListener(PreviousPage);
        if (nextButton != null) nextButton.onClick.AddListener(NextPage);

        // Hide email holder at start
        if (emailPanelRoot != null) emailPanelRoot.SetActive(false);
    }

    public void OpenEmailPanel()
    {
        if (emailPanelRoot != null) emailPanelRoot.SetActive(true);
        ShowPage(0); // Reset to Page 1
    }

    public void CloseEmailPanel()
    {
        if (emailPanelRoot != null) emailPanelRoot.SetActive(false);
    }

    public void NextPage()
    {
        if (pages == null || currentPageIndex >= pages.Length - 1) return;
        ShowPage(currentPageIndex + 1);
    }

    public void PreviousPage()
    {
        if (pages == null || currentPageIndex <= 0) return;
        ShowPage(currentPageIndex - 1);
    }

    private void ShowPage(int index)
    {
        if (pages == null || pages.Length == 0) return;

        currentPageIndex = Mathf.Clamp(index, 0, pages.Length - 1);

        for (int i = 0; i < pages.Length; i++)
        {
            if (pages[i] != null)
                pages[i].SetActive(i == currentPageIndex);
        }

        UpdateNavigationButtons();
    }

    private void UpdateNavigationButtons()
    {
        bool canGoPrev = currentPageIndex > 0;
        bool canGoNext = currentPageIndex < pages.Length - 1;

        if (prevButton != null)
        {
            if (hideDisabledNavButtons) prevButton.gameObject.SetActive(canGoPrev);
            else prevButton.interactable = canGoPrev;
        }

        if (nextButton != null)
        {
            if (hideDisabledNavButtons) nextButton.gameObject.SetActive(canGoNext);
            else nextButton.interactable = canGoNext;
        }
    }
}