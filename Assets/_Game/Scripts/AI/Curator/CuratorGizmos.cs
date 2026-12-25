using UnityEngine;

// Scene-view drawing of the Curator's state, targets and route.
public static class CuratorGizmos
{
    public static void Draw(CuratorAI curator, NPCConfig config, Transform[] patrolWaypoints, bool showFacing)
    {
        if (config == null || !config.showDebugGizmos)
            return;

        switch (curator.CurrentState)
        {
            case CuratorState.Patrol:
                Gizmos.color = Color.cyan;
                break;

            case CuratorState.Investigate:
                Gizmos.color = Color.yellow;
                break;

            case CuratorState.Chase:
                Gizmos.color = Color.red;
                break;

            case CuratorState.Contain:
                Gizmos.color = Color.magenta;
                break;

            case CuratorState.Return:
                Gizmos.color = Color.green;
                break;
        }

        Gizmos.DrawWireSphere(
            curator.transform.position,
            config.interactionDistance
        );

        if (Application.isPlaying)
        {
            if (curator.CurrentState == CuratorState.Investigate)
            {
                Gizmos.DrawWireSphere(
                    curator.InvestigationPosition,
                    0.5f
                );

                Gizmos.DrawLine(
                    curator.transform.position,
                    curator.InvestigationPosition
                );
            }

            if (curator.CurrentState == CuratorState.Chase)
            {
                Gizmos.DrawWireSphere(
                    curator.LastKnownTargetPosition,
                    0.5f
                );

                Gizmos.DrawLine(
                    curator.transform.position,
                    curator.LastKnownTargetPosition
                );
            }
        }

        if (patrolWaypoints == null)
            return;

        Gizmos.color = new Color(
            0.85f, 0.65f, 0.25f
        );

        foreach (Transform waypoint in patrolWaypoints)
        {
            if (waypoint != null)
            {
                Gizmos.DrawWireSphere(
                    waypoint.position,
                    0.35f
                );
                if (showFacing)
                    Gizmos.DrawRay(waypoint.position + Vector3.up * .4f, waypoint.forward * 1.6f);
            }
        }
        }
}
