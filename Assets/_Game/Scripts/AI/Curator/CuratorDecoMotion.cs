using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
public sealed class CuratorDecoMotion : MonoBehaviour
{
    public Animator animator;
    public Renderer[] luminousParts;
    public NPCConfig config;
    private NavMeshAgent agent;
    private CuratorAI brain;
    private MaterialPropertyBlock block;
    private static readonly int Speed = Animator.StringToHash("Speed");
    private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
    private static readonly int Tint = Shader.PropertyToID("_BaseColor");

    private void Awake()
    {
        brain = GetComponentInParent<CuratorAI>();
        agent = GetComponentInParent<NavMeshAgent>();
        block = new MaterialPropertyBlock();
        if (!agent || !brain || !animator || !config || luminousParts == null)
        {
            Debug.LogError("Curator visual references missing.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        float speed = agent.isActiveAndEnabled && agent.isOnNavMesh
            ? agent.velocity.magnitude : 0f;
        animator.SetFloat(Speed, speed, config.animationDampTime, Time.deltaTime);
        CuratorState state = brain.CurrentState;
        Color color;
        switch (state)
        {
            case CuratorState.Investigate: color = new Color(1f,.16f,.008f); break;
            case CuratorState.Chase: color = new Color(1f,.015f,.008f); break;
            case CuratorState.Contain: color = new Color(.56f,.025f,1f); break;
            case CuratorState.Return: color = new Color(.035f,.55f,1f); break;
            default: color = new Color(1f,.56f,.045f); break;
        }
        float pulse = Mathf.Sin(Time.time * (state == CuratorState.Chase ? 11f : 3f));
        foreach (Renderer part in luminousParts)
        {
            if (!part) continue;
            part.GetPropertyBlock(block);
            block.SetColor(Tint, color);
            block.SetColor(Emission, color * (2.3f + .85f * pulse));
            part.SetPropertyBlock(block);
        }
    }
}
