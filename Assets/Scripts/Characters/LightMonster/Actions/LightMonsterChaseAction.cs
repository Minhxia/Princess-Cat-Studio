using UnityEngine;
using UnityEngine.AI;
using BehaviourAPI.Core;

// Acción del estado Perseguir. Persigue la última posición conocida del jugador.
public class LightMonsterChaseAction
{
    private readonly NavMeshAgent _agent;
    private readonly float _speed;
    private readonly float _repathSeconds;

    private Vector3 _targetPosition;
    private bool _hasTarget;

    private float _nextRepathTime;

    public LightMonsterChaseAction(NavMeshAgent agent, float speed, float repathSeconds)
    {
        _agent = agent;
        _speed = speed;
        _repathSeconds = repathSeconds;
    }

    public void Begin()
    {
        if (!_agent.isOnNavMesh)
        {
            Debug.LogError("[LightMonsterChaseAction] El agente no está en el NavMesh.");
            return;
        }

        // se elimina la ruta del estado anterior
        _agent.ResetPath();

        _agent.speed = _speed;
        _agent.isStopped = false;

        _nextRepathTime = 0f;

        if (_hasTarget)
            UpdateDestination();
    }

    public Status Tick()
    {
        if (!_agent.isOnNavMesh || !_hasTarget)
            return Status.Running;

        // se actualiza periódicamente el destino
        if (!_agent.pathPending &&
            Time.time >= _nextRepathTime)
        {
            UpdateDestination();
        }

        return Status.Running;
    }

    #region Auxiliar
    // Actualiza la última posición conocida del jugador
    public void SetTarget(Vector3 position)
    {
        _targetPosition = position;
        _hasTarget = true;
    }

    // Actualiza el destino al que dirigirse
    private void UpdateDestination()
    {
        _nextRepathTime = Time.time + _repathSeconds;

        _agent.SetDestination(_targetPosition);
    }
    #endregion
}