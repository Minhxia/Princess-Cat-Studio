using UnityEngine;
using UnityEngine.AI;
using BehaviourAPI.Core;

// Acción del estado Deambular. El monstruo se mueve a destinos aleatorios
// dentro de un radio alrededor de su posición inicial.
public class MonsterWanderAction
{
    private readonly NavMeshAgent _agent;
    private readonly Vector3 _homePosition;
    private readonly float _wanderRadius;
    private readonly float _speed;
    private readonly float _arrivalDistance;

    private Vector3 _currentDestination;
    private bool _hasDestination;

    public MonsterWanderAction(NavMeshAgent agent, Vector3 homePosition,
                               float wanderRadius, float speed, float arrivalDistance)
    {
        _agent = agent;
        _homePosition = homePosition;
        _wanderRadius = wanderRadius;
        _speed = speed;
        _arrivalDistance = arrivalDistance;
    }

    public void Begin()
    {
        if (!_agent.isOnNavMesh)
        {
            Debug.LogError("[MonsterWanderAction] El agente no está en el NavMesh.");
            return;
        }

        _agent.speed = _speed;
        _agent.isStopped = false;
        _hasDestination = false;
        PickNewDestination();
    }

    public Status Tick()
    {
        if (!_agent.isOnNavMesh)
            return Status.Running;

        // Si no hay destino o ya ha llegado, elegir uno nuevo
        if (!_hasDestination || HasArrived())
        {
            PickNewDestination();
        }

        return Status.Running;
    }

    private bool HasArrived()
    {
        if (_agent.pathPending) return false;
        if (_agent.remainingDistance > _arrivalDistance) return false;
        return !_agent.hasPath || _agent.velocity.sqrMagnitude < 0.01f;
    }

    private void PickNewDestination()
    {
        // Intentar varias veces encontrar un punto válido en el NavMesh
        for (int i = 0; i < 10; i++)
        {
            Vector2 random2D = Random.insideUnitCircle * _wanderRadius;
            Vector3 candidate = _homePosition + new Vector3(random2D.x, 0f, random2D.y);

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, _agent.areaMask))
            {
                _currentDestination = hit.position;
                _agent.SetDestination(_currentDestination);
                _hasDestination = true;
                return;
            }
        }

        // Si no se encontró ningún punto, quedarse en casa
        _currentDestination = _homePosition;
        _agent.SetDestination(_currentDestination);
        _hasDestination = true;
    }
}