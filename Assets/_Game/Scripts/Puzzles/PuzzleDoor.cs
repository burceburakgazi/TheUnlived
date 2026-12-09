
using System.Collections;
using UnityEngine;

public class PuzzleDoor : MonoBehaviour
{
    [Header("Door References")]
    [SerializeField] private Transform leftDoor;
    [SerializeField] private Transform rightDoor;

    [Header("Animation Settings")]
    [SerializeField, Min(0.01f)]
    private float slideDistance = 1.15f;

    [SerializeField, Min(0.01f)]
    private float openingDuration = 2f;

    [Header("Audio Settings")]
    [SerializeField] private AudioSource openingSound;

    private Vector3 leftClosedPosition;
    private Vector3 rightClosedPosition;

    public bool IsOpen { get; private set; }
    public bool IsOpening { get; private set; }

    private void Awake()
    {
        if (leftDoor != null)
            leftClosedPosition = leftDoor.localPosition;

        if (rightDoor != null)
            rightClosedPosition = rightDoor.localPosition;
    }

    public void OpenDoor()
    {
        if (IsOpen || IsOpening)
            return;

        if (leftDoor == null || rightDoor == null)
        {
            Debug.LogWarning(
                "Puzzle door references are missing."
            );

            return;
        }

        IsOpening = true;

        if (openingSound != null)
            openingSound.Play();

        StartCoroutine(OpenDoorRoutine());
    }

    private IEnumerator OpenDoorRoutine()
    {
        Vector3 leftTarget =
            leftClosedPosition +
            Vector3.left * slideDistance;

        Vector3 rightTarget =
            rightClosedPosition +
            Vector3.right * slideDistance;

        float elapsed = 0f;

        while (elapsed < openingDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / openingDuration
            );

            float smoothT =
                Mathf.SmoothStep(0f, 1f, t);

            leftDoor.localPosition = Vector3.Lerp(
                leftClosedPosition,
                leftTarget,
                smoothT
            );

            rightDoor.localPosition = Vector3.Lerp(
                rightClosedPosition,
                rightTarget,
                smoothT
            );

            yield return null;
        }

        leftDoor.localPosition = leftTarget;
        rightDoor.localPosition = rightTarget;

        IsOpening = false;
        IsOpen = true;

        Debug.Log("PUZZLE DOOR UNLOCKED");
    }
}
