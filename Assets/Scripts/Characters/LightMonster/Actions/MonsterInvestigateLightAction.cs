using UnityEngine;
using UnityEngine.AI;
using BehaviourAPI.Core;

// Acción del estado "Atraído por la luz". Se dirige hacia la fuente luminosa actual
// y actualiza el destino si ésta se mueve.
public class MonsterInvestigateLightAction
{
    #region Variables
    private readonly NavMeshAgent _agent;
    private readonly float _speed;
    private readonly float _repathSeconds;
    private readonly float _lightArrivalDistance;

    private LightSourceMarker _currentLight;
    private Vector3 _destination;
    private float _nextRepathTime;
    private bool _hasReachedLight;
    #endregion

    #region Getters
    public bool HasReachedLight()
    {
        return _hasReachedLight;
    }
    #endregion

    public MonsterInvestigateLightAction(NavMeshAgent agent, float speed, float repathSeconds,
                                            float lightArrivalDistance)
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
        // se elimina la ruta del estado anterior
        _agent.ResetPath();

        _nextRepathTime = 0f;
        _hasReachedLight = false;

        if (_currentLight != null && !IsCloseToLight())
            SetDestinationToLight();
    }

    public Status Tick()
    {
        if (!_agent.isOnNavMesh)
            return Status.Running;

        // si pierde la luz, se detiene
        if (_currentLight == null || !_currentLight.IsActive)
        {
            if (_agent.hasPath || _agent.pathPending)
                _agent.ResetPath();

            return Status.Running;
        }

        // si ha alcanzado la luz, se detiene
        if (IsCloseToLight())
        {
            if (!_hasReachedLight)
            {
                _agent.ResetPath();
                _hasReachedLight = true;

                Debug.Log($"[LightMonster] Ha alcanzado la luz: " + $"{_currentLight.name}");
            }

            return Status.Running;
        }

        _hasReachedLight = false;

        // si no, se actualiza el destino periódicamente
        if (!_agent.pathPending && Time.time >= _nextRepathTime)
        {
            SetDestinationToLight();
        }

        return Status.Running;
    }

    #region Auxiliar
    // Actualiza la luz seleccionada y su destino navegable
    public void SetTarget(LightSourceMarker light, Vector3 destination)
    {
        if (_currentLight != light)
        {
            _nextRepathTime = 0f;
            _hasReachedLight = false;
        }

        _currentLight = light;
        _destination = destination;
    }

    // Asigna como destino la posición de la luz
    private void SetDestinationToLight()
    {
        _nextRepathTime = Time.time + _repathSeconds;

        _agent.SetDestination(_destination);
    }

    // Comprueba ha llegado a la fuente luminosa
    private bool IsCloseToLight()
    {
        if (_currentLight == null || !_agent.isOnNavMesh || _agent.pathPending)
            return false;

        float arrivalDistance = Mathf.Max(_lightArrivalDistance, _agent.stoppingDistance);

        Vector3 difference = _agent.nextPosition - _destination;
        difference.y = 0f;

        if (difference.sqrMagnitude > arrivalDistance * arrivalDistance)
            return false;

        return !_agent.hasPath || _agent.remainingDistance <= arrivalDistance;
    }
    #endregion
}