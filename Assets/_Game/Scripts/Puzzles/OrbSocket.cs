
using System;
using UnityEngine;

public class OrbSocket : MonoBehaviour
{
    [Header("Socket Identity")]

    [SerializeField] private string socketId = "socket_a";

    [SerializeField] private string expectedOrbId;

    [SerializeField]
    private OrbType acceptedOrbType = OrbType.Causality;

    [Header("Socket References")]

    [SerializeField] private Transform snapPoint;

    private DecisionOrb currentOrb;

    public string SocketId => socketId;
    public string ExpectedOrbId => expectedOrbId;
    public OrbType AcceptedOrbType => acceptedOrbType;
    public DecisionOrb CurrentOrb => currentOrb;

    public Transform SnapPoint =>
        snapPoint != null ? snapPoint : transform;

    public bool IsOccupied => currentOrb != null;

    public bool IsLocked { get; private set; }

    public event Action<OrbSocket> OnSocketChanged;

    public void LockSocket()
    {
        if (!IsOccupied || IsLocked)
            return;

        IsLocked = true;

        Debug.Log("Socket locked: " + socketId);
    }

    public bool IsCompatibleOrb(DecisionOrb orb)
    {
        return orb != null &&
               orb.Type == acceptedOrbType;
    }

    public bool CanAcceptOrb(DecisionOrb orb)
    {
        return IsCompatibleOrb(orb) &&
               !IsOccupied &&
               !IsLocked;
    }

    public bool HasCorrectOrb()
    {
        return IsOccupied &&
               IsCompatibleOrb(currentOrb) &&
               currentOrb.MatchesId(expectedOrbId);
    }

    public bool TryRegisterOrb(DecisionOrb orb)
    {
        if (!CanAcceptOrb(orb))
        {
            return false;
        }

        currentOrb = orb;

        Debug.Log(
            "Orb placed: " + orb.OrbId +
            " | Socket: " + socketId
        );

        OnSocketChanged?.Invoke(this);

        return true;
    }

    public DecisionOrb ReleaseOrb()
    {
        if (!IsOccupied || IsLocked)
        {
            return null;
        }

        DecisionOrb releasedOrb = currentOrb;

        currentOrb = null;

        Debug.Log(
            "Orb removed: " + releasedOrb.OrbId +
            " | Socket: " + socketId
        );

        OnSocketChanged?.Invoke(this);

        return releasedOrb;
    }

    public string GetInteractionPrompt(
        DecisionOrb heldOrb
    )
    {
        if (IsLocked)
        {
            return "Orb Locked - Terminal Activated";
        }

        if (IsOccupied)
        {
            if (heldOrb != null)
            {
                return "Socket is Occupied";
            }

            return "Press E to Remove Orb";
        }

        if (heldOrb != null)
        {
            if (!IsCompatibleOrb(heldOrb))
            {
                return "Incompatible Orb Type";
            }

            return "Press E to Place Orb";
        }

        return "Socket is Empty";
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = IsLocked
            ? Color.cyan
            : IsOccupied
                ? Color.green
                : Color.magenta;

        Gizmos.DrawWireSphere(
            SnapPoint.position,
            0.15f
        );

        Gizmos.DrawLine(
            SnapPoint.position,
            SnapPoint.position + Vector3.up * 0.25f
        );
    }
}
