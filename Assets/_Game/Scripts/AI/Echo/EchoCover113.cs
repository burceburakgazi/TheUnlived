using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Inspect both sides of the gallery walls. A wall must physically block
// the guard's view at head and chest height, not just be nearby.
internal sealed class EchoCover113
{
    readonly List<BoxCollider> walls=new List<BoxCollider>();
    readonly NavMeshPath route=new NavMeshPath();
    readonly Transform eyes;
    public EchoCover113(Transform guard,GameObject[] roots)
    {
        eyes=guard.Find("EyePoint");
        foreach(var root in roots)
            if(root.name=="MuseumWalls108")
                foreach(var box in root.GetComponentsInChildren<BoxCollider>(true))
                    if(box.name=="Plain wall") walls.Add(box);
    }
    static bool Blocks(BoxCollider wall,Vector3 start,Vector3 end)
    {
        var d=end-start;
        return wall.Raycast(new Ray(start,d.normalized),out _,d.magnitude);
    }
    public bool Choose(NavMeshAgent agent,Transform guard,Vector3 player,out Vector3 destination)
    {
        var origin=eyes?eyes.position:guard.position+Vector3.up*1.65f;
        float best=float.PositiveInfinity;
        destination=default;
        foreach(var wall in walls)
        {
            if(!wall || !wall.enabled || !wall.gameObject.activeInHierarchy)continue;
            var t=wall.transform;
            var center=t.TransformPoint(wall.center);
            var away=t.forward*(Vector3.Dot(t.forward,origin-center)>0?-1:1);
            foreach(float side in new[]{0f,-.52f,.52f})
            {
                Vector3 p=center+away*1.13f+t.right*side;
                p.y=agent.transform.position.y;
                if(!NavMesh.SamplePosition(p,out var hit,.56f,agent.areaMask))continue;
                p=hit.position;
                if(Vector3.Distance(p,player)<1.55f || !Blocks(wall,origin,p+Vector3.up*1.64f)
                    || !Blocks(wall,origin,p+Vector3.up*.95f)) continue;
                if(!agent.CalculatePath(p,route) || route.status!=NavMeshPathStatus.PathComplete)continue;
                Vector3 prev=agent.transform.position;
                float cost=0;
                foreach(var corner in route.corners)
                {
                    Vector3 segment=corner-prev;
                    float u=Mathf.Clamp01(Vector3.Dot(guard.position-prev,segment)/Mathf.Max(.001f,segment.sqrMagnitude));
                    float gap=Vector3.Distance(prev+segment*u,guard.position);
                    cost+=segment.magnitude+Mathf.Max(0,2.6f-gap)*5f;
                    prev=corner;
                }
                if(cost>=best)continue;
                best=cost;destination=p;
            }
        }
        return best<float.PositiveInfinity;
    }
}
