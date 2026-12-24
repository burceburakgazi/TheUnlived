#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System.Linq;
using System.Collections.Generic;

public static class LuciaEngineOrder
{
    const string Title = "Lucia - Engine Order";
    static T[] InScene<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

    static void Stop(string message) => EditorUtility.DisplayDialog(Title,message,"OK");

    [MenuItem("The Unlived/Lucia/Fix Engine Order 123")]
    static void Fix()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        { Stop("Stop Play Mode first."); return; }
        var scene=SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || scene.name!="Museum")
        { Stop("Open the Museum scene first."); return; }
        var engines=InScene<CausalityEngine>(scene);
        var journals=InScene<LuciaJournal>(scene);
        if (engines.Length!=1 || journals.Length!=1)
        { Stop("Expected one CausalityEngine and one LuciaJournal in Museum."); return; }
        var desk=journals[0];
        var first=desk.GetComponent<LuciaLockedMemory>();
        var second=desk.GetComponent<LuciaStationClock>();
        var third=desk.GetComponent<LuciaLastWord>();
        if (!first || !second || !third)
        { Stop("Check LuciaDeskSpot for the three memory scripts."); return; }
        DecisionOrb[] orbs={first.opportunity,second.amber,third.sapphire};
        if (orbs.Any(o=>!o || o.Type!=OrbType.Causality || string.IsNullOrWhiteSpace(o.OrbId))
            || orbs.Select(o=>o.OrbId).Distinct().Count()!=3)
        { Stop("Check the three memory orb references and unique IDs."); return; }

        var engine=new SerializedObject(engines[0]);
        var sockets=new List<OrbSocket>();
        foreach (var field in new[]{"socketA","socketB","socketC"})
        {
            var socket=engine.FindProperty(field)?.objectReferenceValue as OrbSocket;
            if (!socket || socket.gameObject.scene!=scene || sockets.Contains(socket)
                || socket.AcceptedOrbType!=OrbType.Causality)
            { Stop("Check the engine's socket references. No changes made."); return; }
            sockets.Add(socket);
        }
        // Middle snap point is opposite the longest edge. The reported 213
        // and the target 123 both have sapphire at the right endpoint.
        float Span(OrbSocket s) {
            var ends=sockets.Where(x=>x!=s).ToArray();
            return Vector3.Distance(ends[0].SnapPoint.position,ends[1].SnapPoint.position);
        }
        var sorted=sockets.OrderByDescending(Span).ToArray();
        if (Span(sorted[0]) <= 1.1f*Span(sorted[1]))
        { Stop("Cannot identify the middle socket. No changes made."); return; }
        var mid=sorted[0];
        var endsOnly=sorted.Skip(1).ToArray();
        var left=endsOnly.FirstOrDefault(s=>s.ExpectedOrbId!=orbs[2].OrbId);
        string report=string.Join("\n",sockets.Select(s=>s.name+" = "+s.ExpectedOrbId));
        if (!left || endsOnly.Count(s=>s.ExpectedOrbId==orbs[2].OrbId)!=1)
        { Stop("Sapphire must already be on the right. No changes made.\n"+report); return; }
        if (left.ExpectedOrbId==orbs[0].OrbId && mid.ExpectedOrbId==orbs[1].OrbId)
        { Stop("Already configured as I / II / III.\n"+report); return; }
        if (left.ExpectedOrbId!=orbs[1].OrbId || mid.ExpectedOrbId!=orbs[0].OrbId)
        { Stop("Expected II / I / III. No changes made.\n"+report); return; }
        var a=new SerializedObject(left);
        var b=new SerializedObject(mid);
        var ap=a.FindProperty("expectedOrbId");
        var bp=b.FindProperty("expectedOrbId");
        if(ap==null || bp==null) { Stop("Missing expectedOrbId field."); return; }
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Title);
        ap.stringValue=orbs[0].OrbId;
        bp.stringValue=orbs[1].OrbId;
        a.ApplyModifiedProperties();
        b.ApplyModifiedProperties();
        if(left.ExpectedOrbId!=orbs[0].OrbId || mid.ExpectedOrbId!=orbs[1].OrbId)
        { Undo.RevertAllDownToGroup(group); Stop("Change failed and was reverted."); return; }
        Undo.CollapseUndoOperations(group);
        Debug.Log("LUCIA: Engine I / II / III. "+left.name+" = "+orbs[0].OrbId+
            ", "+mid.name+" = "+orbs[1].OrbId+", III = "+orbs[2].OrbId,engines[0]);
        Stop("I / II / III configured. Save Museum with Ctrl+S.");
    }
}
#endif
