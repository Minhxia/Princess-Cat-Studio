using BehaviourAPI.Core;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Acción del estado Desmontar. Reproduce la animación inversa al ensamblaje.
/// </summary>
public class GolemDesmontarAction
{
    private readonly NavMeshAgent _agent;
    private readonly GolemMaterialFeedback _visual;
    private readonly float _duration;

    private float _elapsed;

    public GolemDesmontarAction(NavMeshAgent agent, GolemMaterialFeedback visual,
                                float duration = 1.2f)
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

        _elapsed = 0f;
    }

    public Status Tick()
    {
        _elapsed += Time.deltaTime;
        if (_elapsed >= _duration)
        {
            _visual?.SetState(GolemMaterialFeedback.GolemVisualState.Reposo);
            return Status.Success;
        }
        return Status.Running;
    }
}