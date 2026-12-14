using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using BehaviourAPI.Core;

public class StunAction
{
    private readonly NavMeshAgent _agent;

    public StunAction(NavMeshAgent agent)
    {
        _agent = agent;
    }

    public void Begin()
    {
        DelayedAction(3f);
    }

    IEnumerator DelayedAction(float delay1)
    {
        float i = _agent.speed;
        _agent.speed = 0;
        yield return new WaitForSeconds(delay1);
        _agent.speed = i;
        
    }

    public Status Tick()
    {
        return Status.Success;
    }
}
