using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Builds the four-stop loop through the west gallery during Play, without changing the saved scene.
// Returns false, keeping the authored route, if the gallery or the baked NavMesh is different.
public static class CuratorGalleryRoute
{
    public static bool TryBuild(NavMeshAgent agent, float longPause, float shortPause,
        out GameObject root, out Transform[] markers, out float[] waits)
    {
        root = null;
        markers = null;
        waits = null;
        var desk = GameObject.Find("LuciaDeskSpot");
        if (!desk || desk.transform.position.x < 6f ||
            desk.transform.position.z < 33f || desk.transform.position.z > 40f)
            return false;

        var filter = new NavMeshQueryFilter
        {
            agentTypeID = agent.agentTypeID,
            areaMask = agent.areaMask
        };
        float y = desk.transform.position.y;
        // South aisle, west gallery, north-west gallery, north aisle.
        // Both long stops look toward the western exhibits, away from Lucia.
        var goals = new[]
        {
            new Vector3(1.2f, y, 29.8f),
            new Vector3(-5.8f, y, 31.4f),
            new Vector3(-5.8f, y, 39.7f),
            new Vector3(1.2f, y, 41.0f)
        };
        var directions = new[]
        {
            Vector3.left, Vector3.left, Vector3.left, Vector3.back
        };
        waits = new[]
        {
            shortPause, longPause, longPause, shortPause
        };
        var names = new[]
        {
            "01 - South aisle", "02 - West exhibits (long pause)",
            "03 - North-west exhibits (long pause)", "04 - North aisle"
        };

        var choices = new List<Vector3>[goals.Length];
        for (int i = 0; i < goals.Length; i++)
        {
            choices[i] = new List<Vector3>();
            foreach (float dz in new[] { 0f, -1.1f, 1.1f, -2.1f, 2.1f })
            foreach (float dx in new[] { 0f, -1.2f, 1.2f, -2.4f, 2.4f })
            {
                Vector3 requested = goals[i] + new Vector3(dx, 0f, dz);
                if (!NavMesh.SamplePosition(requested, out var hit, .65f, filter))
                    continue;
                Vector3 p = hit.position;
                if (Mathf.Abs(p.y - y) > .65f || p.z < 28f || p.z > 42.4f ||
                    p.x < -9.5f || p.x > 3.5f)
                    continue;
                if ((i == 1 || i == 2) && p.x > -3.5f)
                    continue;
                if (!NavMesh.FindClosestEdge(p, out var edge, filter) ||
                    edge.distance < .2f)
                    continue;
                if (choices[i].Exists(q => (p - q).sqrMagnitude < .35f * .35f))
                    continue;
                choices[i].Add(p);
            }
            choices[i].Sort((a,b) =>
                (a-goals[i]).sqrMagnitude.CompareTo((b-goals[i]).sqrMagnitude));
            if (choices[i].Count > 12)
                choices[i].RemoveRange(12, choices[i].Count - 12);
            if (choices[i].Count == 0)
            {
                Debug.LogWarning("CURATOR PATROL: No clear gallery stop " + names[i] +
                                 ". Keeping existing route.", agent);
                return false;
            }
        }

        var selected = new Vector3[goals.Length];
        var path = new NavMeshPath();
        var connections = new Dictionary<(Vector3, Vector3), bool>();
        bool Connected(Vector3 from, Vector3 to)
        {
            if (connections.TryGetValue((from, to), out bool valid)) return valid;
            valid = Vector3.Distance(from,to) >= 3.0f &&
                NavMesh.CalculatePath(from, to, filter, path) &&
                path.status == NavMeshPathStatus.PathComplete;
            if (valid)
            {
                float length = 0f;
                var corners = path.corners;
                for (int k = 0; k < corners.Length; k++)
                {
                    var corner = corners[k];
                    // A route must not take a detour through Lucia's desk
                    // or the neighbouring hall.
                    if (corner.x > 4.0f || corner.z < 27.5f || corner.z > 43f)
                    { valid = false; break; }
                    if (k > 0) length += Vector3.Distance(corners[k-1], corner);
                }
                valid &= length <= Vector3.Distance(from,to) * 2.0f + 1.0f;
            }
            connections[(from,to)] = valid;
            return valid;
        }
        bool Select(int i)
        {
            if (i == selected.Length)
                return Connected(selected[i-1], selected[0]);
            foreach (var candidate in choices[i])
            {
                if (i > 0 && !Connected(selected[i-1], candidate)) continue;
                if (i == 0 && (!agent.CalculatePath(candidate, path) ||
                                path.status != NavMeshPathStatus.PathComplete)) continue;
                selected[i] = candidate;
                if (Select(i+1)) return true;
            }
            return false;
        }
        if (!Select(0))
        {
            Debug.LogWarning("CURATOR PATROL: No complete west gallery loop. Keeping existing route.", agent);
            return false;
        }

        root = new GameObject("CuratorPatrolRoute_116_1");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, agent.gameObject.scene);
        markers = new Transform[selected.Length];
        for (int i = 0; i < selected.Length; i++)
        {
            var marker = new GameObject(names[i]).transform;
            marker.SetParent(root.transform, false);
            marker.SetPositionAndRotation(selected[i],
                Quaternion.LookRotation(directions[i], Vector3.up));
            markers[i] = marker;
        }
        Debug.Log("CURATOR PATROL 116.1: West gallery loop ready. Four stops, two long outward pauses.", agent);
        return true;
    }

    public static int Nearest(NavMeshAgent agent, Transform[] stops)
    {
        int nearest = 0;
        float best = float.PositiveInfinity;
        var path = new NavMeshPath();
        for (int i = 0; i < stops.Length; i++)
        {
            if (!stops[i] ||
                !agent.CalculatePath(stops[i].position, path) ||
                path.status != NavMeshPathStatus.PathComplete)
                continue;
            float distance = 0f;
            var corners = path.corners;
            for (int k = 1; k < corners.Length; k++)
                distance += Vector3.Distance(corners[k-1], corners[k]);
            if (distance < best)
            {
                best = distance;
                nearest = i;
            }
        }
        return nearest;
    }
}
