using UnityEngine;

public sealed class LuciaGallery110 : MonoBehaviour
{
    public RealityManager manager;
    public Renderer painting;
    public Material writer, bookseller;
    void LateUpdate()
    {
        if(!manager || !painting) return;
        var art=manager.CurrentReality==RealityType.A ? writer : bookseller;
        if(art && painting.sharedMaterial!=art) painting.sharedMaterial=art;
    }
}
