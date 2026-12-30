using UnityEngine;
using UnityEngine.AI;
using BehaviourAPI.Core;

/// <summary>
/// Acción del estado Volver. Lleva al Golem de vuelta a su pedestal.
/// </summary>
public class GolemVolverAction
{
    private readonly NavMeshAgent _agent;
    private readonly GolemMaterialFeedback _visual;
    private readonly Vector3 _homePosition;
    private readonly float _speed;
    private readonly float _tolerance;

    public GolemVolverAction(NavMeshAgent agent, GolemMaterialFeedback visual,
                             Vector3 homePosition, float speed, float tolerance)
    {
        _agent = agent;
        _visual = visual;
        _homePosition = homePosition;
        _speed = speed;
        _tolerance = tolerance;
    }

    public void Begin()
    {
        if (!_agent.isOnNavMesh) return;

        _agent.speed = _speed;
        _agent.isStopped = false;
        _agent.SetDestination(_homePosition);

        _visual?.SetState(GolemMaterialFeedback.GolemVisualState.Volviendo);
    }

    public Status Tick()
    {
        if (!_agent.isOnNavMesh || _agent.pathPending)
            return Status.Running;

        Vector3 diff = _agent.transform.position - _homePosition;
        diff.y = 0f;
        float arrival = Mathf.Max(_agent.stoppingDistance, _tolerance);

        if (diff.sqrMagnitude <= arrival * arrival
            && _agent.remainingDistance <= arrival
            && (!_agent.hasPath || _agent.velocity.sqrMagnitude < 0.01f))
            return Status.Success;

        return Status.Running;
    }
}