
using UnityEngine;

public class PlayerNoiseEmitter : MonoBehaviour
{
    [Header("Noise Settings")]
    [SerializeField, Min(0f)]
    private float walkingNoiseRadius = 3f;

    [SerializeField, Min(0f)]
    private float sprintNoiseRadius = 7f;

    [Header("Movement Thresholds")]
    [SerializeField, Min(0.01f)]
    private float minimumMovementSpeed = 0.2f;

    [SerializeField, Min(0.1f)]
    private float sprintSpeedThreshold = 5.5f;

    [Header("Footstep Timing")]
    [SerializeField, Min(0.1f)]
    private float walkingInterval = 0.65f;

    [SerializeField, Min(0.1f)]
    private float sprintInterval = 0.35f;

    [Header("Debug")]
    [SerializeField]
    private bool logNoiseEvents = false;

    [SerializeField]
    private bool showNoiseGizmos = true;

    [Header("Runtime Debug")]
    [SerializeField]
    private float currentSpeed;

    [SerializeField]
    private bool isMoving;

    [SerializeField]
    private bool isSprinting;

    [SerializeField]
    private float lastNoiseRadius;

    private Vector3 previousPosition;
    private Vector3 lastNoisePosition;

    private float footstepTimer;
    private float lastNoiseTime = -100f;

    private CharacterController controller;

    private void OnEnable()
    {
        controller = GetComponent<CharacterController>();

        previousPosition = transform.position;
        footstepTimer = 0f;
    }

    private void LateUpdate()
    {
        Vector3 displacement =
            transform.position - previousPosition;

        previousPosition = transform.position;

        displacement.y = 0f;

        if (Time.deltaTime <= 0f)
        {
            return;
        }

        currentSpeed =
            displacement.magnitude / Time.deltaTime;

        isMoving =
            currentSpeed >= minimumMovementSpeed;

        isSprinting =
            currentSpeed >= sprintSpeedThreshold;

        if (!isMoving)
        {
            footstepTimer = 0f;
            return;
        }

        if (controller != null &&
            !controller.isGrounded)
        {
            return;
        }

        if (displacement.magnitude > 2f)
        {
            footstepTimer = 0f;
            return;
        }

        footstepTimer -= Time.deltaTime;

        if (footstepTimer > 0f)
        {
            return;
        }

        EmitFootstep();

        footstepTimer = isSprinting
            ? sprintInterval
            : walkingInterval;
    }

    private void EmitFootstep()
    {
        float radius = isSprinting
            ? sprintNoiseRadius
            : walkingNoiseRadius;

        NoiseType type = isSprinting
            ? NoiseType.Sprint
            : NoiseType.Footstep;

        lastNoisePosition = transform.position;
        lastNoiseRadius = radius;
        lastNoiseTime = Time.time;

        NoiseSystem.EmitNoise(
            lastNoisePosition,
            radius,
            gameObject,
            type
        );

        if (logNoiseEvents)
        {
            Debug.Log(
                "PLAYER NOISE: " +
                type +
                " | Radius: " +
                radius.ToString("F1")
            );
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!showNoiseGizmos ||
            !Application.isPlaying)
        {
            return;
        }

        if (Time.time - lastNoiseTime > 0.5f)
        {
            return;
        }

        Gizmos.color =
            new Color(1f, 0.75f, 0.2f, 0.8f);

        Gizmos.DrawWireSphere(
            lastNoisePosition,
            lastNoiseRadius
        );
    }
}
