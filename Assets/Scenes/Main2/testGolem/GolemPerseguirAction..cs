using UnityEngine;
using UnityEngine.AI;
using BehaviourAPI.Core;

/// <summary>
/// Acción del estado Perseguir. Actualiza el destino del NavMeshAgent hacia
/// la última posición conocida del jugador (o del sonido).
/// </summary>
public class GolemPerseguirAction
{
    private readonly NavMeshAgent _agent;
    private readonly GolemMaterialFeedback _visual;
    private readonly float _speed;
    private readonly float _repathSeconds;

    private float _nextRepathTime;

    public GolemPerseguirAction(NavMeshAgent agent, GolemMaterialFeedback visual,
                                float speed, float repathSeconds)
    {
        _agent = agent;
        _visual = visual;
        _speed = speed;
        _repathSeconds = repathSeconds;
    }

    public void Begin(Vector3 target)
    {
        if (!_agent.isOnNavMesh) return;

        _agent.speed = _speed;
        _agent.isStopped = false;
        _nextRepathTime = 0f;

        _visual?.SetState(GolemMaterialFeedback.GolemVisualState.Persiguiendo);
        _agent.SetDestination(target);
    }

    public Status Tick(Vector3 target)
    {
        if (!_agent.isOnNavMesh) return Status.Running;

        if (Time.time >= _nextRepathTime)
        {
            _nextRepathTime = Time.time + _repathSeconds;
            _agent.SetDestination(target);
        }

        // Si hemos llegado al destino, salimos con éxito
        if (!_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance
            && (!_agent.hasPath || _agent.velocity.sqrMagnitude < 0.01f))
            return Status.Success;

        return Status.Running;
    }
}