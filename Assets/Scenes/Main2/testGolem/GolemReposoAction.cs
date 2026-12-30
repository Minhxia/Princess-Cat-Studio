using UnityEngine.AI;
using BehaviourAPI.Core;

/// <summary>
/// Acción del estado Reposo. El Golem está inmóvil como una estatua.
/// </summary>
public class GolemReposoAction
{
    private readonly NavMeshAgent _agent;
    private readonly GolemMaterialFeedback _visual;

    public GolemReposoAction(NavMeshAgent agent, GolemMaterialFeedback visual)
    {
        _agent = agent;
        _visual = visual;
    }

    public void Begin()
    {
        if (_agent.isOnNavMesh)
        {
            _agent.isStopped = true;
            _agent.ResetPath();
        }

        _visual?.SetState(GolemMaterialFeedback.GolemVisualState.Reposo);
    }

    public Status Tick()
    {
        return Status.Running;
    }
}