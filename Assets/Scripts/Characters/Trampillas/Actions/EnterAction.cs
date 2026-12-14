using UnityEngine;
using UnityEngine.AI;
using BehaviourAPI.Core;

public class EnterAction
{
    private readonly NavMeshAgent _agent;
    private readonly GameObject[] _trampillas;
    private readonly float _speed;
    private readonly float _homeTolerance;

    private readonly GameObject _monstruo;
    private readonly GameObject _dentro;

    public EnterAction(NavMeshAgent agent, GameObject[] trampillas, float speed,
                               float homeTolerance, GameObject monstruo, GameObject dentro)
    {
        _agent = agent;
        _trampillas = trampillas;
        _speed = speed;
        _homeTolerance = homeTolerance;
        _monstruo = monstruo;
        _dentro = dentro;
    }

    // Inicia el recorrido de vuelta
    public void Begin()
    {
        if (!_agent.isOnNavMesh)
        {
            Debug.LogError("[EnterAction] No puede volver, el agente no está en el NavMesh.");
            return;
        }

        // se asginan los valores
        _agent.speed = _speed;
        _agent.isStopped = false;
        if (!_agent.SetDestination(_trampillas[0].transform.position))
            Debug.LogWarning("[EnterAction] No se ha podido calcular el regreso a la posición inicial.");
    }

    // Indica que ha llegado a la posición inicial
    public Status Tick()
    {
        if (!_agent.isOnNavMesh || _agent.pathPending)
            return Status.Running;

        // se comprueba su posición actual
        Vector3 difference = _agent.transform.position - _trampillas[0].transform.position;
        difference.y = 0f;
        float arrivalDistance = Mathf.Max(_agent.stoppingDistance, _homeTolerance);

        // si la diferencia entre su posición actual y la inicial es lo suficientemente pequeña,
        // ha llegado
        if (difference.sqrMagnitude <= arrivalDistance * arrivalDistance
            && _agent.remainingDistance <= arrivalDistance
            && (!_agent.hasPath || _agent.velocity.sqrMagnitude < 0.01f))
        {
            _monstruo.transform.position = _dentro.transform.position;
            return Status.Success;
        }
        return Status.Running;
    }
}
