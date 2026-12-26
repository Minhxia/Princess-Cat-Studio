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
    [SerializeField] private Transform _playerVisionTarget;
    [SerializeField] private GameObject[] _trampillas;
    [SerializeField] private GameObject _trampa;
    [SerializeField] private GameObject _dentro;
    [SerializeField] private GameObject _fuera;

    [Header("Movement")]
    [SerializeField, Min(0.1f)] private float _range = 2f;
    [SerializeField, Min(0.1f)] private float _moveSpeed = 3f;
    [SerializeField, Min(0.05f)] private float _repathSeconds = 0.2f;
    [SerializeField, Min(0.05f)] private float _homeTolerance = 0.3f;
    [SerializeField, Min(0.1f)] private float _visionRange = 10f;   
    [SerializeField, Range(1f, 180f)] private float _visionAngle = 55f;
    [SerializeField] private LayerMask _sightObstacles = Physics.DefaultRaycastLayers;

    private NavMeshAgent _agent;
    private bool _playerInContact;
    public Transform _vision;
    public GameObject _taser;
    #endregion


    #region FSM
    protected override BehaviourGraph CreateGraph()
    {
        _agent = GetComponent<NavMeshAgent>();


        WaitAction waitAction = new WaitAction( _agent, _trampillas, this.gameObject, this,_dentro, _player);
        ChaseAction chaseAction = new ChaseAction(_agent, _player, _moveSpeed,
                                                                    _repathSeconds);
        TrapAction trapAction = new TrapAction(_agent, _trampa);
        EnterAction enterAction = new EnterAction(_agent, _trampillas,
                                                                    _moveSpeed, _homeTolerance, this.gameObject,_dentro);
        ExitAction exitAction = new ExitAction(this.gameObject, _fuera);
        StunAction stunAction = new StunAction(_agent, this);
        KillAction killAction = new KillAction(_agent);


        FSM monster = new FSM();

        State wait = monster.CreateState("Esperar", new FunctionalAction(waitAction.Begin, waitAction.Tick, waitAction.End));
        State chase = monster.CreateState("Perseguir", new FunctionalAction(chaseAction.Begin, chaseAction.Tick, null));
        State trap = monster.CreateState("Parar", new FunctionalAction(trapAction.Begin, trapAction.Tick, null));
        State enter = monster.CreateState("Reiniciar", new FunctionalAction(enterAction.Begin, enterAction.Tick, null));
        State kill = monster.CreateState("Matar", new FunctionalAction(killAction.Begin, killAction.Tick, null));
        State stun = monster.CreateState("Stunear", new FunctionalAction(stunAction.Begin, stunAction.Tick, null));
        State exit = monster.CreateState("Salir", new FunctionalAction(exitAction.Begin, exitAction.Tick, null));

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
        if (_player == null || Time.deltaTime <= 0f)
            return false;

        // se calcula desde dónde mira el guardia
        // posición del guardia
        Vector3 origin = _vision != null ? _vision.position : this.gameObject.transform.position + Vector3.up * 1.6f;
        // dirección hacia delante
        Vector3 forward = _vision != null ? _vision.forward : this.gameObject.transform.forward;
        // posición del jugador
        Vector3 target = _playerVisionTarget != null ? _playerVisionTarget.position : _player.position + Vector3.up * 1.1f;
        // y hacia qué punto
        Vector3 offset = target - origin;

        // para saber si el guardia ve al jugador, primero se comprueba si se encuentra a una
        // distancia dentro del alcance y si entra dentro del cono de visión
        bool visible = offset.sqrMagnitude <= _visionRange*_visionRange
                            && Vector3.Angle(forward, offset) <= _visionAngle*0.5f;
        // si está dentro del campo de visión, se comprueba si hay algún obstáculo
        // delante del jugador
        if (visible && Physics.Linecast(origin, target, out RaycastHit hit, _sightObstacles,
                QueryTriggerInteraction.Ignore))
            visible = hit.transform.IsChildOf(_player);

        return !visible;
    }
    private bool CheckPlayerTaser()
    {
        CheckTaserDebug();
        return _taser != null &&
          _taser.activeSelf &&
          _playerInContact;
    }
    private bool CheckPlayerContact()
    {
        CheckTaserDebug();
        return (_taser == null || !_taser.activeSelf)
          && _playerInContact;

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

    private void CheckTaserDebug()
    {
        Debug.Log("Taser activo: " + _taser.activeSelf);
        Debug.Log("Jugador en contacto: " + _playerInContact);
    }
}
