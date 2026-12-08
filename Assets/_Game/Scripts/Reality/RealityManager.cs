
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
