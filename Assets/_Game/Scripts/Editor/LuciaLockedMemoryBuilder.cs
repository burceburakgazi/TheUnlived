#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;

public static class LuciaLockedMemoryBuilder
{
    const string Label = "Install Locked Memory";
    static Material Mat(string name) =>
        AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/LuciaDesk/" + name + ".mat");

    static Transform Node(Transform parent, string name, Vector3 position)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent,false);
        t.localPosition = position;
        return t;
    }

    static Transform Box(Transform parent, string name, Material mat, Vector3 position, Vector3 size)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        obj.name = name;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition = position;
        obj.transform.localScale = size;
        obj.GetComponent<Renderer>().sharedMaterial = mat;
        return obj.transform;
    }

    static void Prompt(Interactable item, string text)
    {
        var data = new SerializedObject(item);
        data.FindProperty("interactionPrompt").stringValue = "[E] " + text;
        data.ApplyModifiedProperties();
    }

    static void Fail(string message) => EditorUtility.DisplayDialog(Label,message,"OK");

    [MenuItem("The Unlived/Lucia/Install Locked Memory")]
    static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Fail("Stop Play Mode first."); return; }
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        var desks = roots.SelectMany(x => x.GetComponentsInChildren<LuciaDeskView>(true)).ToArray();
        if (desks.Length != 1 || !desks[0].writer || !desks[0].bookseller || !desks[0].manager)
        { Fail("Open Museum and check LuciaDeskSpot references."); return; }
        var desk = desks[0];
        if (!desk.GetComponent<LuciaJournal>()) { Fail("Install Memory Archive first."); return; }
        if (desk.GetComponent<LuciaLockedMemory>()) { Fail("Already installed."); return; }
        var key = desk.writer.transform.Find("PersonalBelongings/TravelStand/BookstoreKey");
        var drawer = desk.bookseller.transform.Find("PersonalBelongings/LockedDrawer");
        var exhibit = desk.writer.transform.parent;
        var panel = desk.GetComponentInChildren<LuciaEvidencePanel>(true);
        if (!key || !drawer || !panel || !key.GetComponent<LuciaExhibitClue>() ||
            !drawer.GetComponent<LuciaExhibitClue>() || !drawer.GetComponent<BoxCollider>() ||
            !key.GetComponent<BoxCollider>() || key.GetComponent<Rigidbody>() ||
            !Mat("Walnut") || !Mat("Pages") || !Mat("Plum") || !Mat("Brass"))
        { Fail("Check Step 97 belongings, materials and original drawer/key."); return; }
        var fronts = exhibit.Cast<Transform>().Where(t =>
            (t.name == "DrawerFront" || t.name == "Handle") && Mathf.Abs(t.localPosition.x)<.01f).ToArray();
        if (fronts.Length != 2) { Fail("Could not identify the centre drawer and handle."); return; }

        var orbs = roots.SelectMany(x => x.GetComponentsInChildren<DecisionOrb>(true))
            .Where(x => x.Type == OrbType.Causality && x.GetComponent<PickupObject>() &&
                !x.GetComponentInParent<OrbSocket>(true)).ToArray();
        var matches = orbs.Where(x => string.Equals(x.OrbId,"amethyst",System.StringComparison.OrdinalIgnoreCase)).ToArray();
        var selected = Selection.activeGameObject ? Selection.activeGameObject.GetComponentInParent<DecisionOrb>(true) : null;
        var orb = matches.Length == 1 ? matches[0] : selected && orbs.Contains(selected) ? selected : null;
        if (!orb) { Fail("Select the purple Causality DecisionOrb in the Hierarchy and run again."); return; }
        if (!EditorUtility.DisplayDialog(Label,"Use this existing purple Causality orb?\n" +
            orb.name + "  /  " + orb.OrbId + "\nIt will move above Lucia's desk and unlock after reading the offer.",
            "Install","Cancel")) return;
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Label);
        try
        {
            var p = Undo.AddComponent<LuciaLockedMemory>(desk.gameObject);
            Undo.RecordObject(p,Label);
            p.desk = desk;
            p.drawer = drawer;
            p.opportunity = orb;
            Undo.SetTransformParent(orb.transform,desk.transform,Label);
            Undo.RecordObject(orb.transform,Label);
            orb.transform.position = exhibit.TransformPoint(0,1.29f,-.04f);
            var ball = orb.GetComponent<Rigidbody>();
            if (ball) { Undo.RecordObject(ball,Label); ball.isKinematic = true; ball.useGravity = false; }
            Undo.RecordObject(orb.gameObject,Label);
            orb.gameObject.SetActive(false);

            Undo.DestroyObjectImmediate(key.GetComponent<LuciaExhibitClue>());
            var rb = Undo.AddComponent<Rigidbody>(key.gameObject);
            rb.isKinematic = true;
            rb.useGravity = false;
            p.key = Undo.AddComponent<PickupObject>(key.gameObject);
            Prompt(p.key,"Take brass key");
            Undo.AddComponent<LuciaBrassKey>(key.gameObject).puzzle = p;
            Undo.DestroyObjectImmediate(drawer.GetComponent<LuciaExhibitClue>());
            var lockTarget = Undo.AddComponent<LuciaLockedDrawer>(drawer.gameObject);
            lockTarget.puzzle = p;
            Prompt(lockTarget,"Inspect lock");
            p.frontHit = drawer.GetComponent<BoxCollider>();
            Undo.RecordObject(p.frontHit,Label);
            ((BoxCollider)p.frontHit).size = new Vector3(.65f,.155f,.145f);
            foreach (var part in fronts) Undo.SetTransformParent(part,drawer,Label);

            var tray = Node(drawer,"LetterTray",Vector3.zero);
            Undo.RegisterCreatedObjectUndo(tray.gameObject,Label);
            foreach (int i in new[]{-1,1})
                Box(tray,"Book engraving",Mat("Pages"),new Vector3(.20f+i*.012f,.025f,.028f),
                    new Vector3(.021f,.016f,.004f)).localRotation = Quaternion.Euler(0,0, i*12);
            var engraving = Node(tray,"BookSpine",new Vector3(.20f,.025f,.026f));
            Box(engraving,"Seam",Mat("Walnut"),Vector3.zero,new Vector3(.003f,.019f,.003f));
            var wood = Mat("Walnut");
            Box(tray,"Base",wood,new Vector3(0,-.052f,.28f),new Vector3(.62f,.018f,.39f));
            foreach (int sign in new[]{-1,1})
                Box(tray,"Side",wood,new Vector3(sign*.302f,-.012f,.28f),new Vector3(.015f,.09f,.39f));
            var socket = Node(tray,"Turn",new Vector3(.20f,0,.03f));
            p.keySlot = Node(socket,"KeySlot",new Vector3(0,0,-.084f));
            p.keySlot.localRotation = Quaternion.Euler(0,-90,0);
            // Rotate the pivot, keeping the shaft aligned with the keyhole.
            var letter = Node(tray,"PublishingOffer",new Vector3(0,-.034f,.235f));
            p.letter = letter.gameObject;
            Box(letter,"Envelope",Mat("Pages"),Vector3.zero,new Vector3(.34f,.013f,.195f));
            foreach (int side in new[]{-1,1})
                Box(letter,"Fold",Mat("Brass"),new Vector3(.079f*side,.007f,.041f),
                    new Vector3(.18f,.002f,.005f)).localRotation = Quaternion.Euler(0,-side*27,0);
            Box(letter,"Seal",Mat("Plum"),new Vector3(0,.011f,0),new Vector3(.042f,.009f,.042f))
                .localRotation = Quaternion.Euler(0,45,0);
            var hit = letter.gameObject.AddComponent<BoxCollider>();
            hit.center = new Vector3(0,.023f,-.065f);
            hit.size = new Vector3(.55f,.12f,.31f);
            var read = letter.gameObject.AddComponent<LuciaLockedDrawer>();
            read.puzzle = p;
            Prompt(read,"Read publishing offer");
            p.hint = Note(tray,panel,"LOCKED DRAWER","An open book on the lock. Did Lucia pack the key when she left?");
            p.offer = Note(tray,panel,"WESTBRIDGE PUBLISHING   /   LONDON","Dear Lucia, we offer you a contract for The Unlived. Please come to London by October 31.");
            p.letter.SetActive(false);
            EditorUtility.SetDirty(p);
            foreach (var obj in new Object[]{orb,orb.transform,orb.gameObject,ball})
                if (obj && PrefabUtility.IsPartOfPrefabInstance(obj))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = desk.gameObject;
            Debug.Log("LUCIA: Locked Memory installed",desk);
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }

    static LuciaExhibitClue Note(Transform parent, LuciaEvidencePanel panel, string title, string message)
    {
        var note = Node(parent,title,Vector3.zero).gameObject.AddComponent<LuciaExhibitClue>();
        note.panel = panel;
        note.writer = false;
        note.caption = title;
        note.detail = message;
        return note;
    }
}
#endif
