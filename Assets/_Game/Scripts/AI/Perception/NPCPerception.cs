
using UnityEngine;

public class NPCPerception : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private NPCConfig config;

    [Header("References")]
    [SerializeField] private Transform eyePoint;
    [SerializeField] private Transform targetRoot;
    [SerializeField] private Transform visionTarget;

    [Header("Detection Settings")]
    [SerializeField] private LayerMask detectionMask = ~0;

    [Header("Runtime Debug")]
    [SerializeField] private bool targetInRange;
    [SerializeField] private bool targetInVisionCone;
    [SerializeField] private bool hasLineOfSight;
    [SerializeField] private bool canSeeTarget;

    [SerializeField] private float targetDistance;
    [SerializeField] private float targetAngle;
    [SerializeField] private Vector3 lastKnownPosition;

    private float perceptionTimer;
    private float customRange, customAngle;
    private float RangeLimit => customRange>0 ? customRange : config.visionRange;
    private float Cone => customAngle>0 ? customAngle : config.visionAngle;
    public void SetCuratorVision(float distance,float degrees)
    {
        customRange=distance;
        customAngle=degrees;
        perceptionTimer=0;
    }

    public bool CanSeeTarget => canSeeTarget;

    public Vector3 LastKnownPosition =>
        lastKnownPosition;

    public Transform TargetRoot => targetRoot;

    private void Start()
    {
        if (config == null ||
            eyePoint == null ||
            targetRoot == null ||
            visionTarget == null)
        {
            Debug.LogError(
                "NPC PERCEPTION: Missing references.",
                this
            );

            enabled = false;
            return;
        }

        Debug.Log(
            config.npcName +
            ": Perception initialized."
        );
    }

    private void Update()
    {
        perceptionTimer -= Time.deltaTime;

        if (perceptionTimer > 0f)
        {
            return;
        }

        perceptionTimer = Mathf.Max(
            0.05f,
            customRange>0 ? .1f : config.perceptionInterval
        );

        EvaluateTarget();
    }

    private void EvaluateTarget()
    {
        bool previouslyVisible = canSeeTarget;

        Vector3 direction =
            visionTarget.position - eyePoint.position;

        targetDistance = direction.magnitude;

        targetInRange =
            targetDistance <= RangeLimit;

        Vector3 flatDirection = direction;
        flatDirection.y = 0f;

        Vector3 flatForward = customRange>0 ? transform.forward : eyePoint.forward;
        flatForward.y = 0f;

        if (flatDirection.sqrMagnitude < 0.001f)
        {
            targetAngle = 0f;
        }
        else
        {
            targetAngle = Vector3.Angle(
                flatForward,
                flatDirection
            );
        }

        targetInVisionCone =
            targetInRange &&
            targetAngle <= Cone * 0.5f;

        hasLineOfSight =
            targetInVisionCone &&
            (CheckLineOfSight(direction) ||
             (customRange>0 && CheckLineOfSight(direction+Vector3.up*.18f)));

        canSeeTarget =
            targetInRange &&
            targetInVisionCone &&
            hasLineOfSight;

        if (canSeeTarget)
        {
            lastKnownPosition =
                targetRoot.position;
        }

        if (canSeeTarget != previouslyVisible)
        {
            Debug.Log(
                config.npcName +
                (canSeeTarget
                    ? ": TARGET DETECTED"
                    : ": TARGET LOST")
            );
        }
    }

    private bool CheckLineOfSight(
        Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.0001f)
        {
            return true;
        }

        RaycastHit[] hits = Physics.RaycastAll(
            eyePoint.position,
            direction.normalized,
            direction.magnitude,
            detectionMask,
            QueryTriggerInteraction.Ignore
        );

        System.Array.Sort(
            hits,
            (a, b) =>
                a.distance.CompareTo(b.distance)
        );

        foreach (RaycastHit hit in hits)
        {
            Transform hitTransform =
                hit.collider.transform;

            if (hitTransform == transform ||
                hitTransform.IsChildOf(transform))
            {
                continue;
            }

            if (hitTransform == targetRoot ||
                hitTransform.IsChildOf(targetRoot))
            {
                return true;
            }

            return false;
        }

        return true;
    }

    private void OnDisable()
    {
        canSeeTarget = false;
        hasLineOfSight = false;
    }

    private void OnDrawGizmosSelected()
    {
        if (config == null ||
            eyePoint == null ||
            !config.showDebugGizmos)
        {
            return;
        }

        Vector3 origin = eyePoint.position;

        Vector3 forward = customRange>0 ? transform.forward : eyePoint.forward;
        forward.y = 0f;
        forward.Normalize();

        float halfAngle =
            Cone * 0.5f;

        float range = RangeLimit;

        Gizmos.color = canSeeTarget
            ? Color.green
            : new Color(0.85f, 0.65f, 0.25f);

        Vector3 left =
            Quaternion.Euler(
                0f,
                -halfAngle,
                0f
            ) * forward;

        Vector3 right =
            Quaternion.Euler(
                0f,
                halfAngle,
                0f
            ) * forward;

        Gizmos.DrawLine(
            origin,
            origin + left * range
        );

        Gizmos.DrawLine(
            origin,
            origin + right * range
        );

        Vector3 previousPoint =
            origin + left * range;

        int segments = 32;

        for (int i = 1; i <= segments; i++)
        {
            float angle = Mathf.Lerp(
                -halfAngle,
                halfAngle,
                (float)i / segments
            );

            Vector3 point =
                origin +
                Quaternion.Euler(
                    0f,
                    angle,
                    0f
                ) * forward * range;

            Gizmos.DrawLine(
                previousPoint,
                point
            );

            previousPoint = point;
        }

        Gizmos.color = new Color(
            0.3f,
            0.7f,
            1f,
            0.4f
        );

        Gizmos.DrawWireSphere(
            origin,
            range
        );

        if (visionTarget != null)
        {
            Gizmos.color = canSeeTarget
                ? Color.green
                : Color.red;

            Gizmos.DrawLine(
                origin,
                visionTarget.position
            );
        }

        if (Application.isPlaying &&
            lastKnownPosition != Vector3.zero)
        {
            Gizmos.color = Color.cyan;

            Gizmos.DrawWireSphere(
                lastKnownPosition,
                0.35f
            );
        }
    }
}

