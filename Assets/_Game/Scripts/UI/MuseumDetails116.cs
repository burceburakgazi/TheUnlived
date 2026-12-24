using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(850)]
public sealed class MuseumDetails116 : MonoBehaviour
{
    LuciaJournal journal;
    Camera lens;
    MouseLook look;
    float normalFov, previousFov;
    bool zoom;
    Material portrait;
    void Start()
    {
        journal=Object.FindAnyObjectByType<LuciaJournal>();
        lens=Camera.main;
        if(lens){look=lens.GetComponent<MouseLook>();normalFov=lens.fieldOfView;}
        if(!journal)return;
        var photo=Resources.Load<Texture2D>("Museum116/Portrait");
        if(photo && journal.desk && journal.desk.bookseller)
        {
            foreach(var t in journal.desk.bookseller.GetComponentsInChildren<Transform>(true))
            {
                if(t.name!="Portrait" || !t.Find("Print"))continue;
                foreach(Transform child in t)
                    if(child.name=="Sun" || child.name=="Face" || child.name=="Coat")child.gameObject.SetActive(false);
                var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name="Lucia and Jason photo";
                quad.transform.SetParent(t,false);
                quad.transform.localPosition=new Vector3(0,0,-.044f);
                quad.transform.localScale=new Vector3(.232f*photo.width/photo.height,.232f,1);
                quad.GetComponent<Collider>().enabled=false;
                var shader=Shader.Find("Universal Render Pipeline/Unlit");
                if(shader)
                {
                    portrait=new Material(shader);
                    portrait.mainTexture=photo;
                    quad.GetComponent<Renderer>().sharedMaterial=portrait;
                }
                else quad.SetActive(false);
                break;
            }
        }
    }
    void LateUpdate()
    {
        if(!lens || !look)return;
        bool free=Time.timeScale>0 && look.isActiveAndEnabled && Cursor.lockState==CursorLockMode.Locked &&
            !MuseumFlow116.Protected && journal && journal.interaction.isActiveAndEnabled;
        if(!free)
        {
            if(zoom && Mathf.Abs(lens.fieldOfView-previousFov)<.1f)lens.fieldOfView=normalFov;
            zoom=false;return;
        }
        bool held=Keyboard.current!=null && Keyboard.current.zKey.isPressed;
        if(!zoom && !held)normalFov=lens.fieldOfView;
        zoom=held || Mathf.Abs(lens.fieldOfView-normalFov)>.1f;
        if(!zoom)lens.fieldOfView=normalFov;
        if(zoom)
        {
            lens.fieldOfView=Mathf.Lerp(lens.fieldOfView,held?normalFov*.55f:normalFov,1-Mathf.Exp(-12*Time.deltaTime));
            previousFov=lens.fieldOfView;
        }
    }
    void OnDestroy(){if(portrait)Destroy(portrait);}
}
