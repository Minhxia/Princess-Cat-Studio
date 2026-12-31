using UnityEngine;
using UnityEngine.AI;
using BehaviourAPI.Core;

// Acción del estado Deambular. El monstruo se mueve a puntos aleatorios dentro de su área,
// la zona de escultura (salas 1, 2 y 6).
public class MonsterWanderAction
{
    private readonly NavMeshAgent _agent;
    private readonly Transform[] _wanderPoints;

    //private readonly Vector3 _homePosition;
    //private readonly float _wanderRadius;

    private readonly float _speed;
    private readonly float _arrivalDistance;

    private readonly NavMeshPath _path = new NavMeshPath();
    private bool _hasDestination;
    private float _nextRetryTime;

    //private Vector3 _currentDestination;

    public MonsterWanderAction(NavMeshAgent agent, Transform[] wanderPoints, float speed,
                                    float arrivalDistance)
    {
        _agent = agent;
        _wanderPoints = wanderPoints;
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

        // se elimina el punto del estado anterior
        _agent.ResetPath();

        _hasDestination = false;
        _nextRetryTime = 0f;

        PickNewDestination();
    }

    public Status Tick()
    {
        if (!_agent.isOnNavMesh || _agent.pathPending)
            return Status.Running;

        // si no hay destino o ya ha llegado, se elige uno nuevo
        if (!_hasDestination || !_agent.hasPath || _agent.pathStatus != NavMeshPathStatus.PathComplete
                || HasArrived())
        {
            if (Time.time >= _nextRetryTime)
                PickNewDestination();
        }

        return Status.Running;
    }

    // Indica si ha llegado al punto
    private bool HasArrived()
    {
        float arrivalDistance = Mathf.Max(
            _arrivalDistance, _agent.stoppingDistance);

        return _agent.remainingDistance <= arrivalDistance;
    }

    private void PickNewDestination()
    {
        _hasDestination = false;

        if (_wanderPoints != null && _wanderPoints.Length > 0)
        {
            // se selecciona un punto aleatorio
            int startIndex = Random.Range(0, _wanderPoints.Length);
            // y se comprueba si es un punto válido
            for (int i = 0; i < _wanderPoints.Length; i++)
            {
                int index = (startIndex + i) % _wanderPoints.Length;
                Transform point = _wanderPoints[index];

                if (point == null)
                    continue;

                // se comprueba que el punto pertenece al NavMesh
                if (!NavMesh.SamplePosition(point.position, out NavMeshHit hit, 1f, _agent.areaMask))
                    continue;

                // se evita seleccionar un punto demasiado cerca de la posición actual
                Vector3 difference = hit.position - _agent.nextPosition;
                difference.y = 0f;

                float minDistance = Mathf.Max(
                    _arrivalDistance, _agent.stoppingDistance);

                if (difference.sqrMagnitude <= minDistance * minDistance)
                    continue;

                // se comprueba que existe una ruta completa
                if (!_agent.CalculatePath(hit.position, _path))
                    continue;

                if (_path.status != NavMeshPathStatus.PathComplete)
                    continue;

                // finalmente, se le asigna la ruta
                if (!_agent.SetPath(_path))
                    continue;

                _hasDestination = true;
                return;
            }
        }

        // si no se encuentra ningún punto válido, se vuelve a intentar
        _agent.ResetPath();
        _nextRetryTime = Time.time + 1f;
    }
}