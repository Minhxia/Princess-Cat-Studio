using UnityEngine;
using UnityEngine.AI;
using BehaviourAPI.Core;

// Acción del estado Atraído por la luz. Se dirige hacia la fuente luminosa
// actual y actualiza el destino si esta se mueve.
public class MonsterInvestigateLightAction
{
    private readonly NavMeshAgent _agent;
    private readonly float _speed;
    private readonly float _repathSeconds;
    private readonly float _lightArrivalDistance;

    private LightSourceMarker _currentLight;
    private float _nextRepathTime;

    public LightSourceMarker CurrentLight
    {
        get => _currentLight;
        set => _currentLight = value;
    }

    public MonsterInvestigateLightAction(NavMeshAgent agent, float speed,
                                         float repathSeconds, float lightArrivalDistance)
    {
        _agent = agent;
        _speed = speed;
        _repathSeconds = repathSeconds;
        _lightArrivalDistance = lightArrivalDistance;
    }

    public void Begin()
    {
        if (!_agent.isOnNavMesh)
        {
            Debug.LogError("[MonsterInvestigateLightAction] El agente no está en el NavMesh.");
            return;
        }

        _agent.speed = _speed;
        _agent.isStopped = false;
        _nextRepathTime = 0f;

        if (_currentLight != null)
            SetDestinationToLight();
    }

    public Status Tick()
    {
        if (!_agent.isOnNavMesh || _currentLight == null)
            return Status.Running;

        // Actualizar destino periódicamente por si la luz se mueve
        if (Time.time >= _nextRepathTime)
        {
            _nextRepathTime = Time.time + _repathSeconds;
            SetDestinationToLight();
        }

        return Status.Running;
    }

    private void SetDestinationToLight()
    {
        Vector3 target = _currentLight.EmissionPosition;
        if (NavMesh.SamplePosition(target, out NavMeshHit hit, 2f, _agent.areaMask))
            _agent.SetDestination(hit.position);
        else
            _agent.SetDestination(target);
    }

    // Comprueba si el monstruo ha llegado a la fuente luminosa
    public bool HasReachedLight()
    {
        if (_currentLight == null || !_agent.isOnNavMesh)
            return false;

        Vector3 difference = _agent.transform.position - _currentLight.EmissionPosition;
        difference.y = 0f;

        return difference.sqrMagnitude <= _lightArrivalDistance * _lightArrivalDistance;
    }
}