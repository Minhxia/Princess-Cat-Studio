using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using BehaviourAPI.Core;

public class WaitAction
{
    private readonly NavMeshAgent _agent;
    private readonly GameObject[] _trampillas;
    private readonly GameObject _monstruo;

    public WaitAction(NavMeshAgent agent, GameObject[] trampillas, GameObject monstruo)
    {
        _agent = agent;
        _trampillas = trampillas;
        _monstruo = monstruo;
    }

    public void Begin()
    {
        if (!_agent.isOnNavMesh)
            return;

        _agent.isStopped = true;
        _agent.ResetPath();
        DelayedAction(10f, 20f);
    }

    IEnumerator DelayedAction(float delay1, float delay2)
    {
        yield return new WaitForSeconds(delay1); 
        for (int i = 0; i < _trampillas.Length; i++) {
        _monstruo.transform.position = _trampillas[i].transform.position;
        yield return new WaitForSeconds(delay2);
        i++;
        if(i == _trampillas.Length) { i = 0;}
        }

    }

    public Status Tick()
    {
        return Status.Running;
    }
}
