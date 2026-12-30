using BehaviourAPI.Core;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Acción del estado Investigar. El Golem permanece en la última posición
/// conocida buscando nuevos sonidos durante un tiempo.
/// </summary>
public class GolemInvestigarAction
{
    private readonly NavMeshAgent _agent;
    private readonly GolemMaterialFeedback _visual;
    private readonly float _arrivalTolerance;
    private Vector3 _targetPosition;
    private float _searchTimer;
    private readonly float _maxSearchTime;

    public GolemInvestigarAction(NavMeshAgent agent, GolemMaterialFeedback visual,
                                 float maxSearchTime = 5f, float arrivalTolerance = 0.5f)
    {
        _agent = agent;
        _visual = visual;
        _maxSearchTime = maxSearchTime;
        _arrivalTolerance = arrivalTolerance;
    }

    public void Begin(Vector3 targetPosition)
    {
        _targetPosition = targetPosition;
        _searchTimer = 0f;

        if (_agent.isOnNavMesh)
        {
            _agent.isStopped = false;
            _agent.SetDestination(_targetPosition);
        }
        _visual?.SetState(GolemMaterialFeedback.GolemVisualState.Investigando);
    }

    public Status Tick()
    {
        _searchTimer += Time.deltaTime;

        if (_agent.isOnNavMesh && !_agent.pathPending)
        {
            float dist = Vector3.Distance(_agent.transform.position, _targetPosition);
            if (dist <= _arrivalTolerance)
                return Status.Success;
        }

        return Status.Running;
    }
}