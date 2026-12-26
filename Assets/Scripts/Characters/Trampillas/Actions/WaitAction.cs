using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using BehaviourAPI.Core;

public class WaitAction
{
    private readonly MonoBehaviour _coroutineRunner;
    private readonly NavMeshAgent _agent;
    private readonly GameObject[] _trampillas;
    private readonly GameObject _monstruo;
    private readonly GameObject _dentro;
    private Coroutine _Coroutine;
    private readonly Transform _player;

    public WaitAction(NavMeshAgent agent, GameObject[] trampillas, GameObject monstruo, MonoBehaviour coroutineRunner, GameObject dentro, Transform player)
    {
        _agent = agent;
        _trampillas = trampillas;
        _monstruo = monstruo;
        _coroutineRunner = coroutineRunner;
        _dentro = dentro;
        _player = player;
    }

    public void Begin()
    {
       _monstruo.GetComponent<Renderer>().enabled = false;
        if (!_agent.isOnNavMesh)
            return;
        _agent.isStopped = true;
        _agent.ResetPath();
        if (_Coroutine == null)
            _Coroutine =_coroutineRunner.StartCoroutine(DelayedAction(5f, 10f));
    }

    IEnumerator DelayedAction(float delay1, float delay2)
    {
        yield return new WaitForSeconds(delay1); 
        for (int i = 0; i < _trampillas.Length+1; i++) {
        Debug.Log("1" + i);
        if (i == _trampillas.Length) { i = 0; }
        Debug.Log("2" + i);
        _monstruo.transform.position = _trampillas[i].transform.position;
        Vector3 direction = _player.position - _monstruo.transform.position;
        _monstruo.transform.rotation = Quaternion.LookRotation(direction);
        yield return new WaitForSeconds(delay2);
        Debug.Log("3" + i);
        }
        _Coroutine = null;
        Debug.Log("Empieza9");

    }
    public void End()
    {
        if (_Coroutine != null)
        {
            _coroutineRunner.StopCoroutine(_Coroutine);
            _Coroutine = null;
        }
    }
    public Status Tick()
    {
        return Status.Running;
    }
}
