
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

    [Header("Reality Settings")]
    [SerializeField] private RealityType startingReality =
        RealityType.A;

    public RealityType CurrentReality { get; private set; }

    private void Start()
    {
        SetReality(startingReality);
    }

    public void SwitchReality()
    {
        RealityType nextReality =
            CurrentReality == RealityType.A
                ? RealityType.B
                : RealityType.A;

        SetReality(nextReality);
    }

    public bool IsParentInReality(
        Transform parent, RealityType reality)
    {
        if (parent == null)
            return true;

        Transform targetRoot = reality == RealityType.A
            ? realityA.transform
            : realityB.transform;

        Transform otherRoot = reality == RealityType.A
            ? realityB.transform
            : realityA.transform;

        if (parent == targetRoot ||
            parent.IsChildOf(targetRoot))
            return true;

        if (parent == otherRoot ||
            parent.IsChildOf(otherRoot))
            return false;

        return true;
    }

    public void SetReality(RealityType targetReality)
    {
        if (realityA == null || realityB == null)
        {
            Debug.LogError("Reality references are missing.");
            return;
        }

        realityA.SetActive(targetReality == RealityType.A);
        realityB.SetActive(targetReality == RealityType.B);

        CurrentReality = targetReality;

        Debug.Log("Active reality: " + CurrentReality);
    }
}
