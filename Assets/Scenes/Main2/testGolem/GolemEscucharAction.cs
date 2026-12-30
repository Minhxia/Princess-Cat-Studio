using UnityEngine.AI;
using BehaviourAPI.Core;

/// <summary>
/// Acción del estado Escuchar. El Golem permanece atento a los sonidos
/// sin desplazarse. Sale por percepciones.
/// </summary>
public class GolemEscucharAction
{
    private readonly NavMeshAgent _agent;
    private readonly GolemMaterialFeedback _visual;

    public GolemEscucharAction(NavMeshAgent agent, GolemMaterialFeedback visual)
    {
        _agent = agent;
        _visual = visual;
    }

    public void Begin()
    {
        if (_agent.isOnNavMesh)
        {
            _agent.isStopped = true;
            _agent.ResetPath();
        }

        _visual?.SetState(GolemMaterialFeedback.GolemVisualState.Escuchando);
    }

    public Status Tick()
    {
        return Status.Running;
    }
}