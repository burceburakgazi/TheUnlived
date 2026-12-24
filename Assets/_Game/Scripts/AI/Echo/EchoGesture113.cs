using UnityEngine;
using System.Collections.Generic;

// Overlay the gesture after the locomotion blend tree has evaluated.
internal sealed class EchoGesture113
{
    readonly Transform arm;
    readonly Renderer[] lights;
    readonly MaterialPropertyBlock tint=new MaterialPropertyBlock();
    readonly int color=Shader.PropertyToID("_BaseColor");
    float weight;
    bool alarm;
    Vector3 aim;
    Quaternion basePose;
    bool applied;
    public void ResetPose()
    {
        if(arm && applied)arm.localRotation=basePose;
        applied=false;
    }
    public EchoGesture113(Transform figure)
    {
        arm=figure.Find("Body/Right");
        var glow=new List<Renderer>();
        foreach(var r in figure.GetComponentsInChildren<Renderer>(true))
            if(r.name=="Eye" || r.name=="Memory" || r.name=="Halo" || r.name=="Hand") glow.Add(r);
        lights=glow.ToArray();
    }
    public void Apply(bool danger,Transform focus)
    {
        if(alarm!=danger)
        {
            alarm=danger;
            tint.SetColor(color,new Color(3.2f,.085f,.038f,1));
            foreach(var r in lights)if(r)r.SetPropertyBlock(alarm?tint:null);
        }
        if(!arm)return;
        if(focus)aim=focus.position;
        weight=Mathf.MoveTowards(weight,focus?1:0,Time.deltaTime*4);
        if(weight<=0 || (aim-arm.position).sqrMagnitude<.01f)return;
        basePose=arm.localRotation;applied=true;
        var axis=arm.TransformDirection(new Vector3(.12f,-.59f,.046f));
        var delta=Quaternion.FromToRotation(axis,aim-arm.position);
        arm.rotation=Quaternion.Slerp(Quaternion.identity,delta,weight)*arm.rotation;
    }
}
