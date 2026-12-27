using BehaviourAPI.Core;
using BehaviourAPI.Core.Actions;
using BehaviourAPI.Core.Perceptions;
using BehaviourAPI.StateMachines;
using BehaviourAPI.UnityToolkit;
using UnityEngine;
using UnityEngine.AI;


[RequireComponent(typeof(NavMeshAgent))] // Exige tener un NavMeshAgent


public class StatueMonsterRunner : BehaviourRunner
{
	#region Variables


	[SerializeField] private Transform _player;


	[Header("Moviminto")]
	// Tienen minimos para evitar errores de calculo con cero o negativos
	[SerializeField, Min(0.05f)] private float tiempoDesinteres = 3f;
	private float tiempoDesinteresActual;
	[SerializeField, Min(0.1f)] private float velPersecucion = 5f;
	[SerializeField, Min(0.05f)] private float tiempoRecalcularRuta = 0.2f;
	private float tiempoRecalcularRutaActual;
	[SerializeField, Min(0.1f)] private float distanciaActivacion = 5f;	
	[SerializeField, Min(0.1f)] private float distanciaEvasion = 12f;
	[SerializeField, Min(0.1f)] private float distanciaMaxPersecucion = 22f;


	[SerializeField] private bool _playerConTaser;


	private NavMeshAgent _agent;
	private FSM _fsm;

	private bool _playerContacto;
	private bool alertadoPorGuardia;


	// Variables de estados
	private State _idleState;
	private State _persecucionState;


	#endregion

	




	#region Estados
	protected override BehaviourGraph CreateGraph()
	{

		_agent = GetComponent<NavMeshAgent>();

		if (_player == null)
		{
			Debug.LogError("No se ha añadido al jugador", this);
			return null;

		}

		_fsm = new FSM();

		// Estados
		_idleState = _fsm.CreateState("Vigilar", new FunctionalAction(BeginVigilar, TickVigilar, null));
		_persecucionState = _fsm.CreateState("Perseguir", new FunctionalAction(BeginChase, TickChase, null));

		// Percepciones
		ConditionPerception jugadorCerca = new ConditionPerception(null, CheckJugadorCerca, null);
		ConditionPerception jugadorPerdido = new ConditionPerception(null, CheckJugadorPerdido, null);

		// Transiciones
		_fsm.CreateTransition("Vigilar -> Perseguir", _idleState, _persecucionState, jugadorCerca);
		_fsm.CreateTransition("Perseguir -> Vigilar", _persecucionState, _idleState, jugadorPerdido);

		// Entrada
		_fsm.SetEntryState(_idleState);
		return _fsm;
	}
	#endregion

	#region Acciones
	private void BeginVigilar()
	{
		alertadoPorGuardia = false;
		tiempoDesinteresActual = 0f;

		if (_agent != null && _agent.isOnNavMesh)
		{
			_agent.isStopped = true;
			_agent.ResetPath();
		}
	}

	private Status TickVigilar() // Se mantiene en el estado pese a no hacer nada
	{
		return Status.Running;
	}


	private void BeginChase()
	{
		tiempoDesinteresActual = 0f;
		tiempoRecalcularRutaActual = 0f;

		if (_agent != null && _agent.isOnNavMesh)
		{
			_agent.speed = velPersecucion;
			_agent.isStopped = false;
		}
	}

	private Status TickChase()
	{
		if (_agent == null || !_agent.isOnNavMesh || _player == null)
		{
			return Status.Running;
		}


		if (Time.time >= tiempoRecalcularRutaActual) // Si ha pasado cierto tiempo se recalcula la ruta a seguir
		{
			tiempoRecalcularRutaActual = Time.time + tiempoRecalcularRuta;
			_agent.SetDestination(_player.position);
		}

		return Status.Running;
	}

	#endregion


	#region Percepciones

	public void AlertaGuardia() // --- NO SE USA ---
	{

		alertadoPorGuardia = true;


		/*
		if (_fsm != null && _fsm.CurrentState == _idleState)
		{
			_fsm.ChangeState(_persecucionState);
		}
		*/

	}

	public void SetPlayerTaser(bool _playerTieneTaser)
	{
		_playerConTaser = _playerTieneTaser;
	}


	public bool CheckJugadorCerca()
	{

		if (alertadoPorGuardia) // Para evitar errores
		{
			return true;
		}


		if (_player == null)
		{
			return false;
		}


		Vector3 diff = _player.position - transform.position;
		diff.y = 0f;

		if (diff.sqrMagnitude <= distanciaActivacion * distanciaActivacion) // Compara si el jugador está lo suficientemente cerca
		{
			return true;
		}
		else
		{
			return false;
		}

	}

	public bool CheckJugadorLejos()
	{
		if (_player == null)
		{
			return false;
		}


		Vector3 diff = _player.position - transform.position;
		diff.y = 0f;

		if (diff.sqrMagnitude >= distanciaEvasion * distanciaEvasion)
		{
			return true;
		}
		else
		{
			return false;
		}

	}

	public bool CheckJugadorPerdido()
	{
		if (_player == null)
		{
			return true;
		}


		Vector3 diff = _player.position - transform.position;
		diff.y = 0f;

		if (diff.sqrMagnitude > distanciaMaxPersecucion * distanciaMaxPersecucion)
		{
			tiempoDesinteresActual += Time.deltaTime;
			return tiempoDesinteresActual >= tiempoDesinteres;
		}

		tiempoDesinteresActual = 0f;
		return false;
	}

	public bool CheckJugadorTaser() => _playerConTaser && _playerContacto;

	public bool CheckJugadorAtrapado() => !_playerConTaser && _playerContacto;

	#endregion


	#region Collider


	private void OnTriggerEnter(Collider other)
	{
		actualizarContacto(other, true);
	}

	private void OnTriggerStay(Collider other)
	{
		actualizarContacto(other, true);
	}

	private void OnTriggerExit(Collider other)
	{
		actualizarContacto(other, false);
	}


	private void actualizarContacto(Collider other, bool entered)
	{
		if (_player == null)
		{
			return;
		}


		if (other.transform == _player || other.transform.IsChildOf(_player))
		{
			_playerContacto = entered;
		}

	}

	#endregion


	private void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.yellow;
		Gizmos.DrawWireSphere(transform.position, distanciaActivacion);

		Gizmos.color = Color.cyan;
		Gizmos.DrawWireSphere(transform.position, distanciaEvasion);

		Gizmos.color = Color.red;
		Gizmos.DrawWireSphere(transform.position, distanciaMaxPersecucion);
	}
}