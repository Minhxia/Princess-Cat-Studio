using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using BehaviourAPI.Core;

public class StunAction
{
    private readonly NavMeshAgent _agent;
    private float stun = 3f;
    private float stuntime;
    private bool stunacaba;

    private float speed;
    public StunAction(NavMeshAgent agent, MonoBehaviour coroutineRunner)
    {
        _agent = agent;
    }

    public void Begin()
    {
        Debug.Log("Llega");
        speed = _agent.speed;
        _agent.isStopped = true;
        stuntime = Time.time + stun;
        stunacaba = false;
    }

    
    public Status Tick()
    {
        if (Time.time >= stuntime) 
        { 
            stunacaba = true;
            _agent.speed = speed;
            return Status.Success;
        }
        return Status.Running;
    }
}
