using UnityEngine;
using UnityEngine.AI;
using BehaviourAPI.Core;

/// <summary>
/// Acción del estado Atacar. Ejecuta la onda expansiva que atrapa al jugador
/// si está en rango.
/// </summary>
public class GolemAtacarAction
{
    private readonly NavMeshAgent _agent;
    private readonly GolemMaterialFeedback _visual;
    private readonly Transform _player;
    
    private readonly float _attackRadius;
    private readonly float _attackDuration;

    private float _elapsed;
    private bool _appliedEffect;
    private readonly System.Action _onAttackFinished;

    public GolemAtacarAction(NavMeshAgent agent, GolemMaterialFeedback visual,
                             Transform player, float attackRadius,
                             float attackDuration = 0.6f,
                             System.Action onAttackFinished = null)
    {
        _agent = agent;
        _visual = visual;
        _player = player;
        _attackRadius = attackRadius;
        _attackDuration = attackDuration;
        _onAttackFinished = onAttackFinished;
    }

    public void Begin()
    {
        if (_agent.isOnNavMesh)
        {
            _agent.isStopped = true;
            _agent.ResetPath();
        }

        _visual?.SetState(GolemMaterialFeedback.GolemVisualState.Atacando);
        _elapsed = 0f;
        _appliedEffect = false;
    }

    public Status Tick()
    {
        _elapsed += Time.deltaTime;

        // A mitad de la acción aplicamos el efecto de la onda
        if (!_appliedEffect && _elapsed >= _attackDuration * 0.5f)
        {
            _appliedEffect = true;
            ApplyWave();
        }

        if (_elapsed >= _attackDuration)
        {
            _onAttackFinished?.Invoke();
            return Status.Success;
        }

        return Status.Running;
    }

    private void ApplyWave()
    {
        if (_player == null) return;

        float distance = Vector3.Distance(_agent.transform.position, _player.position);
        if (distance <= _attackRadius)
        {
            if (GameManager.Instance != null)
                GameManager.Instance.Lose();
            else
                Debug.LogError("[GolemAtacarAction] No hay GameManager en la escena.");
        }
    }
}