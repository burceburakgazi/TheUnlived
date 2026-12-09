
using System;
using System.Collections;
using UnityEngine;

public class RealityTransition : MonoBehaviour
{
    [Header("Transition References")]

    [SerializeField]
    private CanvasGroup transitionOverlay;

    [Header("Transition Settings")]

    [SerializeField, Min(0.01f)]
    private float fadeInDuration = 0.55f;

    [SerializeField, Min(0.01f)]
    private float fadeOutDuration = 0.75f;

    public bool IsTransitioning { get; private set; }

    private void Awake()
    {
        if (transitionOverlay != null)
        {
            transitionOverlay.alpha = 0f;
            transitionOverlay.interactable = false;
            transitionOverlay.blocksRaycasts = false;
        }
    }

    public void PlayTransition(Action onMidpoint)
    {
        if (IsTransitioning)
        {
            return;
        }

        if (transitionOverlay == null)
        {
            Debug.LogWarning(
                "Reality transition overlay is missing."
            );

            onMidpoint?.Invoke();

            return;
        }

        IsTransitioning = true;

        StartCoroutine(
            TransitionRoutine(onMidpoint)
        );
    }

    private IEnumerator TransitionRoutine(
        Action onMidpoint
    )
    {
        Debug.Log("REALITY TRANSITION STARTED");

        yield return FadeOverlay(
            0f,
            1f,
            fadeInDuration
        );

        onMidpoint?.Invoke();

        yield return FadeOverlay(
            1f,
            0f,
            fadeOutDuration
        );

        transitionOverlay.alpha = 0f;

        IsTransitioning = false;

        Debug.Log("REALITY TRANSITION COMPLETED");
    }

    private IEnumerator FadeOverlay(
        float startAlpha,
        float targetAlpha,
        float duration
    )
    {
        float elapsed = 0f;

        transitionOverlay.alpha = startAlpha;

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

            transitionOverlay.alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                smoothProgress
            );

            yield return null;
        }

        transitionOverlay.alpha = targetAlpha;
    }
}
