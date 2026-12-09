
using UnityEngine;

public enum RealityType
{
    A,
    B
}

public class RealityManager : MonoBehaviour
{
    [Header("Reality References")]
    [SerializeField] private GameObject realityA;
    [SerializeField] private GameObject realityB;

    [Header("Transition Reference")]
    [SerializeField]
    private RealityTransition realityTransition;

    [Header("Reality Settings")]
    [SerializeField] private RealityType startingReality =
        RealityType.A;

    public RealityType CurrentReality { get; private set; }

    public bool IsTransitioning =>
        realityTransition != null &&
        realityTransition.IsTransitioning;

    private void Start()
    {
        SetReality(startingReality);
    }

    public void SwitchReality()
    {
        if (IsTransitioning)
        {
            return;
        }

        RealityType nextReality =
            CurrentReality == RealityType.A
                ? RealityType.B
                : RealityType.A;

        if (realityTransition != null)
        {
            realityTransition.PlayTransition(
                () => SetReality(nextReality)
            );
        }
        else
        {
            Debug.LogWarning(
                "Reality Transition reference is missing."
            );

            SetReality(nextReality);
        }
    }

    public bool IsParentInReality(
        Transform parent,
        RealityType reality
    )
    {
        if (parent == null)
        {
            return true;
        }

        if (realityA == null || realityB == null)
        {
            return false;
        }

        Transform targetRoot =
            reality == RealityType.A
                ? realityA.transform
                : realityB.transform;

        Transform otherRoot =
            reality == RealityType.A
                ? realityB.transform
                : realityA.transform;

        if (parent == targetRoot ||
            parent.IsChildOf(targetRoot))
        {
            return true;
        }

        if (parent == otherRoot ||
            parent.IsChildOf(otherRoot))
        {
            return false;
        }

        return true;
    }

    public void SetReality(RealityType targetReality)
    {
        if (realityA == null || realityB == null)
        {
            Debug.LogError(
                "Reality references are missing."
            );

            return;
        }

        realityA.SetActive(
            targetReality == RealityType.A
        );

        realityB.SetActive(
            targetReality == RealityType.B
        );

        CurrentReality = targetReality;

        Debug.Log(
            "Active reality: " + CurrentReality
        );
    }
}
