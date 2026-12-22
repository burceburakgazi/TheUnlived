using System.Collections;
using UnityEngine;
using TMPro;

public class CuratorContainment : MonoBehaviour
{
    [Header("Curator")]
    [SerializeField] private CuratorAI curator;

    [Header("Player References")]
    [SerializeField] private Transform player;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private Behaviour movementController;
    [SerializeField] private Behaviour interactionController;
    [SerializeField] private Behaviour noiseEmitter;
    [SerializeField] private Behaviour cameraController;

    [Header("Checkpoint")]
    [SerializeField] private Transform respawnPoint;

    [Header("Containment UI")]
    [SerializeField] private CanvasGroup containmentCanvas;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text subtitleText;

    [Header("Timing")]
    [SerializeField] private float captureDelay = 0.5f;
    [SerializeField] private float fadeInDuration = 0.8f;
    [SerializeField] private float messageDuration = 2.5f;
    [SerializeField] private float fadeOutDuration = 1f;

    [Header("Runtime Debug")]
    [SerializeField] private bool isProcessing;

    private bool movementWasEnabled;
    private bool interactionWasEnabled;
    private bool noiseWasEnabled;
    private bool cameraWasEnabled;

    public bool IsProcessing => isProcessing;

    private void Awake()
    {
        if (containmentCanvas != null)
        {
            containmentCanvas.alpha = 0f;
            containmentCanvas.interactable = false;
            containmentCanvas.blocksRaycasts = false;
        }
    }

    private void OnEnable()
    {
        if (curator != null)
            curator.OnPlayerContained += HandleContainment;
    }

    private void OnDisable()
    {
        if (curator != null)
            curator.OnPlayerContained -= HandleContainment;
    }

    private void HandleContainment()
    {
        if (isProcessing)
            return;

        if (player == null ||
            characterController == null ||
            respawnPoint == null ||
            movementController == null ||
            interactionController == null ||
            containmentCanvas == null)
        {
            Debug.LogError(
                "CONTAINMENT: Missing required references.",
                this
            );

            curator.ResetCurator();
            return;
        }

        StartCoroutine(ContainmentSequence());
    }

    private IEnumerator ContainmentSequence()
    {
        isProcessing = true;

        Debug.Log("CONTAINMENT: Sequence started.");

        LockPlayer();

        yield return new WaitForSecondsRealtime(captureDelay);

        if (titleText != null)
            titleText.text = "MEMORY LOST";

        if (subtitleText != null)
        {
            subtitleText.text =
                "Some choices refuse to be remembered.";
        }

        containmentCanvas.blocksRaycasts = true;

        yield return FadeCanvas(1f, fadeInDuration);

        yield return new WaitForSecondsRealtime(messageDuration);

        RespawnPlayer();

        curator.ResetCurator();

        yield return FadeCanvas(0f, fadeOutDuration);

        containmentCanvas.blocksRaycasts = false;

        UnlockPlayer();

        isProcessing = false;

        Debug.Log("CONTAINMENT: Player restored.");
    }

    private void LockPlayer()
    {
        movementWasEnabled = movementController.enabled;
        interactionWasEnabled = interactionController.enabled;

        movementController.enabled = false;
        interactionController.enabled = false;

        if (noiseEmitter != null)
        {
            noiseWasEnabled = noiseEmitter.enabled;
            noiseEmitter.enabled = false;
        }

        if (cameraController != null)
        {
            cameraWasEnabled = cameraController.enabled;
            cameraController.enabled = false;
        }

        Debug.Log("CONTAINMENT: Player controls locked.");
    }

    private void UnlockPlayer()
    {
        movementController.enabled = movementWasEnabled;
        interactionController.enabled = interactionWasEnabled;

        if (noiseEmitter != null)
            noiseEmitter.enabled = noiseWasEnabled;

        if (cameraController != null)
            cameraController.enabled = cameraWasEnabled;
    }

    private void RespawnPlayer()
    {
        characterController.enabled = false;

        player.SetPositionAndRotation(
            respawnPoint.position,
            respawnPoint.rotation
        );

        Physics.SyncTransforms();

        characterController.enabled = true;

        Debug.Log("CONTAINMENT: Checkpoint restored.");
    }

    private IEnumerator FadeCanvas(
        float targetAlpha,
        float duration)
    {
        float startAlpha = containmentCanvas.alpha;
        float elapsed = 0f;

        duration = Mathf.Max(0.01f, duration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(
                elapsed / duration
            );

            containmentCanvas.alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                Mathf.SmoothStep(0f, 1f, progress)
            );

            yield return null;
        }

        containmentCanvas.alpha = targetAlpha;
    }
}
