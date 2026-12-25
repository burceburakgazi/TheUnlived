
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class MemoryInspectionUI : MonoBehaviour
{
    [Header("UI References")]

    [SerializeField]
    private GameObject memoryBackground;

    [SerializeField]
    private RectTransform memoryContent;

    [SerializeField]
    private CanvasGroup memoryCanvasGroup;

    [SerializeField]
    private TMP_Text memoryTitleText;

    [SerializeField]
    private TMP_Text memoryDescriptionText;

    [Header("Animation Settings")]

    [SerializeField, Min(0.01f)]
    private float openingDuration = 0.30f;

    [SerializeField, Min(0.01f)]
    private float closingDuration = 0.20f;

    [SerializeField, Range(0.5f, 1f)]
    private float initialScale = 0.95f;

    public bool IsOpen { get; private set; }

    public GameObject Panel => memoryBackground;

    public bool IsAnimating { get; private set; }

    public int ClosedFrame { get; private set; } = -1;

    private int openedFrame = -1;

    private void Awake()
    {
        IsOpen = false;
        IsAnimating = false;

        if (memoryCanvasGroup != null)
        {
            memoryCanvasGroup.alpha = 0f;
            memoryCanvasGroup.interactable = false;
            memoryCanvasGroup.blocksRaycasts = false;
        }

        if (memoryContent != null)
        {
            memoryContent.localScale = Vector3.one;
        }

        if (memoryBackground != null)
        {
            memoryBackground.SetActive(false);
        }
    }

    private void Update()
    {
        if (!IsOpen || IsAnimating)
        {
            return;
        }

        if (Time.frameCount == openedFrame)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
        {
            return;
        }

        if (keyboard.eKey.wasPressedThisFrame ||
            keyboard.escapeKey.wasPressedThisFrame)
        {
            CloseMemory();
        }
    }

    public void OpenMemory(
        string memoryTitle,
        string memoryDescription)
    {
        if (IsOpen || IsAnimating)
        {
            return;
        }

        if (memoryBackground == null ||
            memoryContent == null ||
            memoryCanvasGroup == null ||
            memoryTitleText == null ||
            memoryDescriptionText == null)
        {
            Debug.LogWarning(
                "Memory Inspection UI references are missing."
            );

            return;
        }

        memoryTitleText.text = memoryTitle;
        memoryDescriptionText.text = memoryDescription;

        memoryCanvasGroup.alpha = 0f;

        memoryContent.localScale =
            Vector3.one * initialScale;

        IsOpen = true;
        IsAnimating = true;

        openedFrame = Time.frameCount;

        memoryBackground.SetActive(true);

        StartCoroutine(OpenRoutine());

        Debug.Log(
            "Memory opened: " + memoryTitle
        );
    }

    private IEnumerator OpenRoutine()
    {
        yield return AnimatePanel(
            0f,
            1f,
            initialScale,
            1f,
            openingDuration
        );

        IsAnimating = false;
    }

    public void CloseMemory()
    {
        if (!IsOpen || IsAnimating)
        {
            return;
        }

        IsAnimating = true;

        StartCoroutine(CloseRoutine());
    }

    private IEnumerator CloseRoutine()
    {
        yield return AnimatePanel(
            1f,
            0f,
            1f,
            initialScale,
            closingDuration
        );

        memoryBackground.SetActive(false);

        memoryContent.localScale = Vector3.one;

        IsOpen = false;
        IsAnimating = false;

        ClosedFrame = Time.frameCount;

        Debug.Log("Memory closed.");
    }

    private IEnumerator AnimatePanel(
        float startAlpha,
        float targetAlpha,
        float startScale,
        float targetScale,
        float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(
                elapsed / duration
            );

            float smoothProgress = Mathf.SmoothStep(
                0f,
                1f,
                progress
            );

            memoryCanvasGroup.alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                smoothProgress
            );

            float currentScale = Mathf.Lerp(
                startScale,
                targetScale,
                smoothProgress
            );

            memoryContent.localScale =
                Vector3.one * currentScale;

            yield return null;
        }

        memoryCanvasGroup.alpha = targetAlpha;

        memoryContent.localScale =
            Vector3.one * targetScale;
    }
}
