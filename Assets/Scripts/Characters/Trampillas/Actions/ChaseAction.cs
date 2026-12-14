using UnityEngine;
using UnityEngine.AI;
using BehaviourAPI.Core;

public class ChaseAction
{
    private readonly NavMeshAgent _agent;
    private readonly Transform _player;
    private readonly float _speed;
    private readonly float _repathSeconds;


    private float _nextRepathTime;

    public ChaseAction(NavMeshAgent agent, Transform player, float speed, float repathSeconds)
    {
        _agent = agent;
        _player = player;
        _speed = speed;
        _repathSeconds = repathSeconds;
    }

    public void Begin()
    {
        if (!_agent.isOnNavMesh)
        {
            Debug.LogError("[MonsterChaseAction] No puede perseguir, el agente no está en el NavMesh.");
            return;
        }

        // reseteo de los valores
        _agent.speed = _speed;
        _agent.isStopped = false;
        _nextRepathTime = 0f;
    }

    public Status Tick()
    {
        if (_player == null || !_agent.isOnNavMesh)
            return Status.Running;

        // cuando ha transcurrido un tiempo, vuelve a buscar la posición
        if (Time.time >= _nextRepathTime)
        {
            _nextRepathTime = Time.time + _repathSeconds;
            _agent.SetDestination(_player.position);
        }

        return Status.Running;
    }
}
