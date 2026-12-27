using BehaviourAPI.Core;
using BehaviourAPI.Core.Actions;
using BehaviourAPI.Core.Perceptions;
using BehaviourAPI.StateMachines;
using BehaviourAPI.UnityToolkit;
using UnityEngine;
using UnityEngine.AI;



[RequireComponent(typeof(NavMeshAgent))]


public class StatueMonsterRunner : BehaviourRunner
{
	#region Variables
	[Header("References")]
	[SerializeField] private Transform _player;

	[Header("Movement & Ranges")]
	[SerializeField, Min(0.1f)] private float _velPersecucion = 5f;
	[SerializeField, Min(0.05f)] private float _repathSeconds = 0.2f;
	[SerializeField, Min(0.1f)] private float _distanciaActivacion = 5f;
	[SerializeField, Min(0.1f)] private float _distanciaEvasion = 12f;
	[SerializeField, Min(0.1f)] private float _distanciaMaxPersecucion = 22f;
	[SerializeField, Min(0.05f)] private float _tiempoDesinteres = 3f;

	[Header("Combat")]
	[SerializeField] private bool _playerHasTaser;

	private NavMeshAgent _agent;
	private FSM _fsm;
	private State _idleDetectState;
	private State _chaseState;

	private float _outOfRangeTimer;
	private float _nextRepathTime;
	private bool _playerInContact;
	private bool _alertedByGuard;
	#endregion

	#region Unity
	protected override void Awake()
	{
		_agent = GetComponent<NavMeshAgent>();
		base.Awake();
	}
	#endregion

	#region FSM
	protected override BehaviourGraph CreateGraph()
	{
		if (_player == null)
		{
			Debug.LogError("[StatueMonsterRunner] Asigna Player en el Inspector.", this);
			return null;
		}

		_fsm = new FSM();

		_idleDetectState = _fsm.CreateState("Vigilar", new FunctionalAction(BeginVigilar, TickVigilar, null));
		_chaseState = _fsm.CreateState("Perseguir", new FunctionalAction(BeginChase, TickChase, null));

		ConditionPerception jugadorCerca = new ConditionPerception(null, CheckJugadorCerca, null);
		ConditionPerception jugadorPerdido = new ConditionPerception(null, CheckJugadorPerdido, null);

		_fsm.CreateTransition("Vigilar -> Perseguir", _idleDetectState, _chaseState, jugadorCerca);
		_fsm.CreateTransition("Perseguir -> Vigilar", _chaseState, _idleDetectState, jugadorPerdido);

		_fsm.SetEntryState(_idleDetectState);
		return _fsm;
	}
	#endregion

	#region State Actions
	private void BeginVigilar()
	{
		_alertedByGuard = false;
		_outOfRangeTimer = 0f;

		if (_agent != null && _agent.isOnNavMesh)
		{
			_agent.isStopped = true;
			_agent.ResetPath();
		}
	}

	private Status TickVigilar() => Status.Running;

	private void BeginChase()
	{
		_outOfRangeTimer = 0f;
		_nextRepathTime = 0f;

		if (_agent != null && _agent.isOnNavMesh)
		{
			_agent.speed = _velPersecucion;
			_agent.isStopped = false;
		}
	}

	private Status TickChase()
	{
		if (_player == null || _agent == null || !_agent.isOnNavMesh)
			return Status.Running;

		if (Time.time >= _nextRepathTime)
		{
			_nextRepathTime = Time.time + _repathSeconds;
			_agent.SetDestination(_player.position);
		}

		return Status.Running;
	}
	#endregion

	#region Perceptions & Push API
	public void AlertaGuardia()
	{
		_alertedByGuard = true;
		if (_fsm != null && _fsm.CurrentState == _idleDetectState)
			_fsm.ChangeState(_chaseState);
	}

	public void SetPlayerTaser(bool hasTaser) => _playerHasTaser = hasTaser;

	public bool CheckJugadorCerca()
	{
		if (_alertedByGuard)
			return true;

		if (_player == null)
			return false;

		Vector3 diff = _player.position - transform.position;
		diff.y = 0f;
		return diff.sqrMagnitude <= _distanciaActivacion * _distanciaActivacion;
	}

	public bool CheckJugadorLejos()
	{
		if (_player == null)
			return false;

		Vector3 diff = _player.position - transform.position;
		diff.y = 0f;
		return diff.sqrMagnitude >= _distanciaEvasion * _distanciaEvasion;
	}

	public bool CheckJugadorPerdido()
	{
		if (_player == null)
			return true;

		Vector3 diff = _player.position - transform.position;
		diff.y = 0f;

		if (diff.sqrMagnitude > _distanciaMaxPersecucion * _distanciaMaxPersecucion)
		{
			_outOfRangeTimer += Time.deltaTime;
			return _outOfRangeTimer >= _tiempoDesinteres;
		}

		_outOfRangeTimer = 0f;
		return false;
	}

	public bool CheckJugadorTaser() => _playerHasTaser && _playerInContact;

	public bool CheckJugadorAtrapado() => !_playerHasTaser && _playerInContact;
	#endregion

	#region Triggers & Gizmos
	private void OnTriggerEnter(Collider other) => UpdateContact(other, true);
	private void OnTriggerStay(Collider other) => UpdateContact(other, true);
	private void OnTriggerExit(Collider other) => UpdateContact(other, false);

	private void UpdateContact(Collider other, bool entered)
	{
		if (_player == null)
			return;

		if (other.transform == _player || other.transform.IsChildOf(_player))
			_playerInContact = entered;
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.yellow;
		Gizmos.DrawWireSphere(transform.position, _distanciaActivacion);

		Gizmos.color = Color.cyan;
		Gizmos.DrawWireSphere(transform.position, _distanciaEvasion);

		Gizmos.color = Color.red;
		Gizmos.DrawWireSphere(transform.position, _distanciaMaxPersecucion);
	}
	#endregion
}