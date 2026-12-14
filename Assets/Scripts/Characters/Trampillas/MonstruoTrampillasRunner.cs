using BehaviourAPI.Core;
using BehaviourAPI.Core.Actions;
using BehaviourAPI.Core.Perceptions;
using BehaviourAPI.StateMachines;
using BehaviourAPI.UnityToolkit;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using static UnityEngine.GraphicsBuffer;

[RequireComponent(typeof(NavMeshAgent))]
public class MonstruoTrampillasRunner : BehaviourRunner
{
    #region Variables
    [Header("References")]
    [SerializeField] private Transform _player;
    [SerializeField] private GameObject[] _trampillas;
    [SerializeField] private GameObject _trampa;
    [SerializeField] private GameObject _dentro;
    [SerializeField] private GameObject _fuera;

    [Header("Movement")]
    [SerializeField, Min(0.1f)] private float _range = 1f;
    [SerializeField, Min(0.1f)] private float _moveSpeed = 3f;
    [SerializeField, Min(0.05f)] private float _repathSeconds = 0.2f;
    [SerializeField, Min(0.05f)] private float _homeTolerance = 0.3f;

    private NavMeshAgent _agent;
    private bool _playerInContact;
    public GameObject _vision;
    public GameObject _taser;
    #endregion


    #region FSM
    protected override BehaviourGraph CreateGraph()
    {
        _agent = GetComponent<NavMeshAgent>();


        WaitAction waitAction = new WaitAction(_agent, _trampillas, this.gameObject);
        ChaseAction chaseAction = new ChaseAction(_agent, _player, _moveSpeed,
                                                                    _repathSeconds);
        TrapAction trapAction = new TrapAction(_agent, _trampa);
        EnterAction enterAction = new EnterAction(_agent, _trampillas,
                                                                    _moveSpeed, _homeTolerance, this.gameObject,_dentro);
        ExitAction exitAction = new ExitAction(this.gameObject, _fuera);
        StunAction stunAction = new StunAction(_agent);
        KillAction killAction = new KillAction(_agent);


        FSM monster = new FSM();

        State wait = monster.CreateState("Esperar", new FunctionalAction(waitAction.Begin, waitAction.Tick, null));
        State chase = monster.CreateState("Perseguir", new FunctionalAction(chaseAction.Begin, chaseAction.Tick, null));
        State trap = monster.CreateState("Parar", new FunctionalAction(trapAction.Begin, trapAction.Tick, null));
        State enter = monster.CreateState("Reiniciar", new FunctionalAction(enterAction.Begin, enterAction.Tick, null));
        State kill = monster.CreateState("Matar", new FunctionalAction(killAction.Begin, killAction.Tick, null));
        State stun = monster.CreateState("Matar", new FunctionalAction(stunAction.Begin, stunAction.Tick, null));
        State exit = monster.CreateState("Matar", new FunctionalAction(exitAction.Begin, exitAction.Tick, null));

        ConditionPerception playerinRange = new ConditionPerception(null, CheckPlayerinRange, null);
        ConditionPerception playerLost = new ConditionPerception(null, CheckPlayerLost, null);
        ConditionPerception playerTaser = new ConditionPerception(null, CheckPlayerTaser, null);
        ConditionPerception playerContact = new ConditionPerception(null, CheckPlayerContact, null);

        StateTransition waitToExit = monster.CreateTransition("SaleDeTrampilla", wait, exit,
                                                                    playerinRange);
        StateTransition exitToChase = monster.CreateTransition("JugadorPerseguido", exit, chase,
                                                                    statusFlags: StatusFlags.Success);
        StateTransition chaseToKill = monster.CreateTransition("JugadorAtacado", chase, kill,
                                                                    playerContact);
        StateTransition chaseToTrap = monster.CreateTransition("JugadorPerdido", chase, trap,
                                                                    playerLost);
        StateTransition trapToEnter = monster.CreateTransition("VuelveaTrampilla", trap, enter,
                                                                    statusFlags: StatusFlags.Success);
        StateTransition enterToWait = monster.CreateTransition("EntraEnTrampilla", enter, wait,
                                                                    statusFlags: StatusFlags.Success);
        StateTransition chaseToStun = monster.CreateTransition("MonstruoStuneado", chase, stun,
                                                                    playerTaser);
        StateTransition stunToChase = monster.CreateTransition("MonstruoNoStuneado", stun, chase,
                                                                    statusFlags: StatusFlags.Success);

        monster.SetEntryState(wait);
        return monster;
    }
    #endregion
    #region Auxiliar

    private bool CheckPlayerinRange() 
    {
        if (_player == null)
            return false;

        // diferencia entre la posición del jugador y la zona del monstruo
        Vector3 difference = _player.position - this.gameObject.transform.position;
        difference.y = 0f;

        return difference.sqrMagnitude <= _range*_range;
    }
    private bool CheckPlayerLost()
    {
        Collider col1 = _player.GetComponent<Collider>();
        Collider col2 = _vision.GetComponent<Collider>();

        if (col1 == null || col2 == null)
            return false;

        return col1.bounds.Intersects(col2.bounds);
    }
    private bool CheckPlayerTaser()
    {
        if (_taser.activeSelf == true && _playerInContact == true)
        {
            return true;
        }
        else { return false; }
    }
    private bool CheckPlayerContact()
    {
        return _playerInContact;
    }


    // Control del contacto con el jugador:
    private void OnTriggerEnter(Collider other)
    {
        UpdatePlayerContact(other);
    }

    private void OnTriggerStay(Collider other)
    {
        UpdatePlayerContact(other);
    }

    private void OnTriggerExit(Collider other)
    {
        if (_player != null && other.transform.IsChildOf(_player))
            _playerInContact = false;
    }

    private void UpdatePlayerContact(Collider other)
    {
        if (_player != null && other.transform.IsChildOf(_player))
            _playerInContact = true;
    }
    #endregion
}
