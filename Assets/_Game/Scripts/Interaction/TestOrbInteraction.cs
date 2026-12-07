
using UnityEngine;

public class TestOrbInteraction : Interactable
{
    private int interactionCount = 0;

    public override void Interact()
    {
        interactionCount++;

        Debug.Log(
            "Orb interacted with. Total interactions: "
            + interactionCount
        );
    }
}
