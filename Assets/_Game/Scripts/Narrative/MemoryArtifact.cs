
using UnityEngine;

public class MemoryArtifact : Interactable
{
    [Header("Memory Identity")]

    [SerializeField]
    private string memoryId = "memory_001";

    [SerializeField]
    private string memoryTitle = "Unknown Memory";

    [TextArea(5, 20)]
    [SerializeField]
    private string memoryDescription;

    [Header("Memory References")]

    [SerializeField]
    private MemoryInspectionUI memoryInspectionUI;

    public string MemoryId => memoryId;

    public string MemoryTitle => memoryTitle;

    public string MemoryDescription => memoryDescription;

    public bool HasBeenInspected { get; private set; }

    public override void Interact()
    {
        if (memoryInspectionUI == null)
        {
            Debug.LogWarning(
                "Memory Inspection UI is missing on " + name
            );

            return;
        }

        memoryInspectionUI.OpenMemory(
            memoryTitle,
            memoryDescription
        );

        if (!memoryInspectionUI.IsOpen)
        {
            return;
        }

        if (!HasBeenInspected)
        {
            HasBeenInspected = true;

            Debug.Log(
                "Memory discovered: " + memoryId
            );
        }
    }
}
