
using System;
using UnityEngine;

public class OrbSocket : MonoBehaviour
{
    [Header("Socket Identity")]

    [SerializeField] private string socketId = "socket_a";

    [SerializeField] private string expectedOrbId;

    [Header("Socket References")]

    [SerializeField] private Transform snapPoint;

    private DecisionOrb currentOrb;

    public string SocketId => socketId;

    public string ExpectedOrbId => expectedOrbId;

    public DecisionOrb CurrentOrb => currentOrb;

    public Transform SnapPoint =>
        snapPoint != null ? snapPoint : transform;

    public bool IsOccupied => currentOrb != null;

    public event Action<OrbSocket> OnSocketChanged;

    public bool CanAcceptOrb(DecisionOrb orb)
    {
        return orb != null && !IsOccupied;
    }

    public bool HasCorrectOrb()
    {
        return IsOccupied &&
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
        if (!IsOccupied)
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
        if (IsOccupied)
        {
            if (heldOrb != null)
            {
                return "Socket is occupied";
            }

            return "Press E to Remove Orb";
        }

        if (heldOrb != null)
        {
            return "Press E to Place Orb";
        }

        return "Socket is empty";
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = IsOccupied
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
