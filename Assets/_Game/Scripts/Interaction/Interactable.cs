
using UnityEngine;

public abstract class Interactable : MonoBehaviour
{
    [SerializeField]
    private string interactionPrompt = "Press E to Interact";

    public virtual string InteractionPrompt => interactionPrompt;

    public abstract void Interact();
}
