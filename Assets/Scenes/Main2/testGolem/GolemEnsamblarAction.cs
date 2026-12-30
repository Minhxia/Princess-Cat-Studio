using UnityEngine;
using UnityEngine.AI;
using BehaviourAPI.Core;

/// <summary>
/// Acción del estado Ensamblar. Reproduce la animación de ensamblaje
/// (por ahora solo cambia el color) y espera a que termine.
/// </summary>
public class GolemEnsamblarAction
{
    private readonly NavMeshAgent _agent;
    private readonly GolemMaterialFeedback _visual;
    private readonly float _duration;

    private float _elapsed;

    public GolemEnsamblarAction(NavMeshAgent agent, GolemMaterialFeedback visual,
                                float duration = 1.5f)
    {
        _agent = agent;
        _visual = visual;
        _duration = duration;
    }

    public void Begin()
    {
        if (_agent.isOnNavMesh)
        {
            _agent.isStopped = true;
            _agent.ResetPath();
        }

        _visual?.SetState(GolemMaterialFeedback.GolemVisualState.Ensamblando);
        _elapsed = 0f;
    }

    public Status Tick()
    {
        _elapsed += Time.deltaTime;
        return _elapsed >= _duration ? Status.Success : Status.Running;
    }
}