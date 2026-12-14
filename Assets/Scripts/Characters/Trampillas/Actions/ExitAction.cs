using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using BehaviourAPI.Core;

public class ExitAction
{
    private readonly GameObject _monstruo;
    private readonly GameObject _fuera;

    public ExitAction(GameObject monstruo, GameObject fuera)
    {
        _monstruo = monstruo;
        _fuera = fuera;
    }

    public void Begin() 
    { 
    _monstruo.transform.position = _fuera.transform.position;
    }
    public Status Tick()
    {
        return Status.Success;
    }
  
}
