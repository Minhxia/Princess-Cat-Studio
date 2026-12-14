using UnityEngine;
using UnityEngine.AI;
using BehaviourAPI.Core;
public class TrapAction
{
    private readonly NavMeshAgent _agent;
    private readonly GameObject _trampa;

    public TrapAction(NavMeshAgent agent, GameObject trampa) 
    { 
        _agent = agent;
        _trampa = trampa;
    }

    public void Begin()
    {
        Object.Instantiate(_trampa, _agent.transform.position, Quaternion.identity);
    }
    public Status Tick()
    {
        return Status.Success;
    }
}
