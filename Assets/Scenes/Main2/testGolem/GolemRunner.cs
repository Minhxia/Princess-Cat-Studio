using BehaviourAPI.Core;
using BehaviourAPI.Core.Actions;
using BehaviourAPI.Core.Perceptions;
using BehaviourAPI.StateMachines;
using BehaviourAPI.UnityToolkit;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Máquina de estados del Golem Cabeza de Pascua.
/// Incluye el comportamiento base (reposo, escucha, persecución, ataque, vuelta)
/// y la ampliación de la caja de música como distracción prioritaria.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class GolemRunner : BehaviourRunner
{
    #region Variables
    [Header("References")]
    [SerializeField] private Transform _player;
    [SerializeField] private Transform _pedestal;
    [SerializeField] private GolemMaterialFeedback _visual;

    [Header("Activation Zone")]
    [SerializeField, Min(0.5f)] private float _activationRadius = 8f;

    [Header("Movement")]
    [SerializeField, Min(0.1f)] private float _moveSpeed = 2.5f;
    [SerializeField, Min(0.05f)] private float _repathSeconds = 0.25f;
    [SerializeField, Min(0.05f)] private float _homeTolerance = 0.4f;

    [Header("Hearing")]
    [SerializeField] private CharacterHearing _hearing;
    [SerializeField, Min(0.1f)] private float _hearingRange = 14f;

    [Header("Search")]
    [SerializeField, Min(0.1f)] private float _searchSeconds = 5f;

    [Header("Attack")]
    [SerializeField, Min(0.5f)] private float _attackRadius = 2.5f;
    [SerializeField, Min(0.1f)] private float _attackCooldown = 3f;

    [Header("Music Box")]
    [SerializeField, Min(0.1f)] private float _musicBoxDetectionRange = 16f;

    // Runtime
    private NavMeshAgent _agent;
    private Vector3 _homePosition;
    private Vector3 _lastKnownPlayerPosition;
    private float _lastHeardTime = float.NegativeInfinity;
    private float _lastAttackTime = float.NegativeInfinity;
    private MusicBox _detectedMusicBox;
    private bool _isDistracted;
    private Vector3 _musicBoxTargetPosition;

    // Percepciones de sonido
    private NoiseEvent _lastNoise;
    private bool _hasNoise;
    private bool _isMusicBoxNoise;
    #endregion

    #region Unity
    private void OnEnable()
    {
        NoiseEvent.NoiseSystem.OnNoiseEmited += OnNoiseReceived;
    }

    private void OnDisable()
    {
        NoiseEvent.NoiseSystem.OnNoiseEmited -= OnNoiseReceived;
    }

    private void OnNoiseReceived(NoiseEvent noise)
    {
        if (noise.ASource == gameObject) return;
        if (noise.ASource != null && noise.ASource.transform.IsChildOf(transform)) return;

        // ¿Es una caja de música?
        MusicBox box = noise.ASource != null
            ? noise.ASource.GetComponentInParent<MusicBox>()
            : null;

        if (box != null && box.IsActive)
        {
            float dist = Vector3.Distance(transform.position, box.Position);
            if (dist <= _musicBoxDetectionRange)
            {
                _lastNoise = noise;
                _hasNoise = true;
                _isMusicBoxNoise = true;
                _detectedMusicBox = box;
                return;
            }
        }

        // Ruido normal
        float distance = Vector3.Distance(transform.position, noise.Position);
        float effectiveRange = Mathf.Min(_hearingRange, noise.Radius);
        if (distance > effectiveRange) return;



        _lastNoise = noise;
        _hasNoise = true;
        _isMusicBoxNoise = false;
        _lastHeardTime = Time.time;
        if (!_isDistracted)
            _lastKnownPlayerPosition = noise.Position;
    }
    #endregion

    #region FSM
    protected override BehaviourGraph CreateGraph()
    {
        _agent = GetComponent<NavMeshAgent>();
        if (_visual == null) _visual = GetComponent<GolemMaterialFeedback>();
        if (_hearing == null) _hearing = GetComponent<CharacterHearing>();
        if (_pedestal != null) _homePosition = _pedestal.position;
        else _homePosition = transform.position;

        if (_player == null)
        {
            Debug.LogError("[GolemRunner] Asigna el Player en el Inspector.", this);
            return null;
        }

        // ---- ACCIONES ----
        var reposoAction = new GolemReposoAction(_agent, _visual);
        var ensamblarAction = new GolemEnsamblarAction(_agent, _visual);
        var escucharAction = new GolemEscucharAction(_agent, _visual);
        var investigarAction = new GolemInvestigarAction(_agent, _visual);
        var perseguirAction = new GolemPerseguirAction(_agent, _visual, _moveSpeed, _repathSeconds);
        var atacarAction = new GolemAtacarAction(_agent, _visual, _player, _attackRadius,
            onAttackFinished: () => _lastAttackTime = Time.time);
        var volverAction = new GolemVolverAction(_agent, _visual, _homePosition, _moveSpeed, _homeTolerance);
        var desmontarAction = new GolemDesmontarAction(_agent, _visual);

        // ---- ESTADOS ----
        FSM golem = new FSM();

        State reposo = golem.CreateState("Reposo",
            new FunctionalAction(reposoAction.Begin, reposoAction.Tick, null));

        State ensamblar = golem.CreateState("Ensamblar",
            new FunctionalAction(ensamblarAction.Begin, ensamblarAction.Tick, null));

        State escuchar = golem.CreateState("Escuchar",
            new FunctionalAction(escucharAction.Begin, escucharAction.Tick, null));
        State investigar = golem.CreateState("Investigar",
            new FunctionalAction(
                () =>
                {
                    if (!_isDistracted) ConsumePendingNoise();
                    investigarAction.Begin(
                        _isDistracted ? _musicBoxTargetPosition : _lastKnownPlayerPosition);
                },
                () => investigarAction.Tick(),
                null));

        // Estado nuevo: parado en la última posición conocida, esperando sonidos
        var rastrearAction = new GolemEscucharAction(_agent, _visual); // reutilizamos Escuchar
        State rastrear = golem.CreateState("Rastrear",
            new FunctionalAction(rastrearAction.Begin, rastrearAction.Tick, null));

        State perseguir = golem.CreateState("Perseguir",
            new FunctionalAction(
                () => perseguirAction.Begin(_lastKnownPlayerPosition),
                () => perseguirAction.Tick(_lastKnownPlayerPosition),
                null));

        State atacar = golem.CreateState("Atacar",
            new FunctionalAction(atacarAction.Begin, atacarAction.Tick, null));

        State volver = golem.CreateState("Volver",
            new FunctionalAction(volverAction.Begin, volverAction.Tick, null));

        State desmontar = golem.CreateState("Desmontar",
            new FunctionalAction(desmontarAction.Begin, desmontarAction.Tick, null));

        // ---- PERCEPCIONES ----
        var jugadorEnZona = new ConditionPerception(null, CheckPlayerInActivationZone, null);
        var jugadorFueraZona = new ConditionPerception(null, CheckPlayerOutsideZone, null);
        var sonidoDetectado = new ConditionPerception(null, CheckNoiseDetected, null);
        var cajaMusicaDetectada = new ConditionPerception(null, CheckMusicBoxDetected, null);
        var cajaMusicaActiva = new ConditionPerception(null, CheckMusicBoxActive, null);
        var cajaMusicaAgotada = new ConditionPerception(null, CheckMusicBoxDepleted, null);
        var jugadorEnRangoAtaque = new ConditionPerception(null, CheckPlayerInAttackRange, null);
        var ataqueDisponible = new ConditionPerception(null, CheckAttackAvailable, null);
        var tiempoBusquedaAgotado = new ConditionPerception(null, CheckSearchTimeOut, null);
        var puedeAtacar = new AndPerception(jugadorEnRangoAtaque, ataqueDisponible);

        // ---- TRANSICIONES ----

        // Reposo -> Ensamblar (jugador entra en zona)
        golem.CreateTransition("DespertarPorZona", reposo, ensamblar, jugadorEnZona);

        // Ensamblar -> Escuchar (al terminar la animación)
        golem.CreateTransition("EnsamblajeTerminado", ensamblar, escuchar,
            statusFlags: StatusFlags.Success);

        // Escuchar -> Investigar (se oye un ruido normal)
        golem.CreateTransition("SonidoDetectado", escuchar, investigar, sonidoDetectado);

        // Escuchar -> Investigar (caja de música detectada)
        golem.CreateTransition("CajaMusicaDetectada", escuchar, investigar, cajaMusicaDetectada);

        

        // Investigar -> Rastrear (ha llegado al destino)
        golem.CreateTransition("LlegaAlDestino", investigar, rastrear,
            statusFlags: StatusFlags.Success);

        // Rastrear -> Investigar (nuevo sonido mientras rastrea)
        golem.CreateTransition("SonidoMientrasRastrea", rastrear, investigar, sonidoDetectado);

        // Rastrear -> Investigar (caja detectada mientras rastrea)
        golem.CreateTransition("CajaMientrasRastrea", rastrear, investigar, cajaMusicaDetectada);

        // Rastrear -> Volver (tiempo agotado)
        golem.CreateTransition("BusquedaAgotada", rastrear, volver, tiempoBusquedaAgotado);

        // Rastrear -> Volver (jugador sale)
        golem.CreateTransition("JugadorSaleDeZona", rastrear, volver, jugadorFueraZona);

        // Rastrear -> Atacar (jugador en rango mientras rastrea)
        golem.CreateTransition("AtacarDesdeRastreo", rastrear, atacar, puedeAtacar);

        // Perseguir -> Atacar
        golem.CreateTransition("AtacarPerseguiendo", perseguir, atacar, puedeAtacar);

        // Perseguir -> Investigar (pierde rastro)
        golem.CreateTransition("PierdeRastro", perseguir, rastrear, tiempoBusquedaAgotado);

        // Perseguir -> Volver
        golem.CreateTransition("JugadorHuye", perseguir, volver, jugadorFueraZona);

        // Investigar -> Atacar (jugador en rango)
        golem.CreateTransition("AtacarDesdeInvestigacion", investigar, atacar, puedeAtacar);

        // Atacar -> Rastrear (tras el ataque)
        golem.CreateTransition("AtaqueTerminado", atacar, rastrear,
            statusFlags: StatusFlags.Success);

        // Volver -> Desmontar (llega al pedestal)
        golem.CreateTransition("LlegaAlPedestal", volver, desmontar,
            statusFlags: StatusFlags.Success);

        // Desmontar -> Reposo
        golem.CreateTransition("DesmontajeTerminado", desmontar, reposo,
            statusFlags: StatusFlags.Success);

        // ---- TRANSICIONES DE CAJA DE MÚSICA (prioridad absoluta) ----
        // Desde Escuchar, Investigar o Perseguir -> Investigar (distracción)
        // La caja de música tiene prioridad sobre cualquier otro sonido.
        golem.CreateTransition("DistraccionDesdeEscuchar", escuchar, investigar,
    cajaMusicaDetectada);
        golem.CreateTransition("DistraccionDesdePerseguir", perseguir, investigar,
            cajaMusicaActiva);
        golem.CreateTransition("DistraccionDesdeRastrear", rastrear, investigar,
            cajaMusicaActiva);
        golem.CreateTransition("DistraccionDesdeInvestigar", investigar, rastrear,
            cajaMusicaActiva); // si ya está en Investigar pero aparece caja, pasa a Rastrear (parado junto a la caja)

        // La distracción termina cuando la batería se agota -> Escuchar
        golem.CreateTransition("CajaMusicaAgotada", investigar, escuchar,
            cajaMusicaAgotada);
        golem.CreateTransition("CajaMusicaAgotadaRastrear", rastrear, escuchar,
            cajaMusicaAgotada);

        // Estado inicial
        golem.SetEntryState(reposo);

        return golem;
    }
    #endregion

    #region Percepciones
    private bool CheckPlayerInActivationZone()
    {
        if (_player == null) return false;
        Vector3 diff = _player.position - _homePosition;
        diff.y = 0f;
        return diff.sqrMagnitude <= _activationRadius * _activationRadius;
    }

    private bool CheckPlayerOutsideZone()
    {
        return !CheckPlayerInActivationZone();
    }

    private bool CheckNoiseDetected()
    {
        if (!_hasNoise) return false;
        if (_isMusicBoxNoise) return false;
        return true;
    }
    /// <summary>
    /// Consume el ruido pendiente. Llamar desde el Begin de la acción destino,
    /// NO desde la percepción.
    /// </summary>
    private void ConsumePendingNoise()
    {
        if (!_hasNoise) return;
        if (_isMusicBoxNoise) return;

        _lastKnownPlayerPosition = _lastNoise.Position;
        _lastHeardTime = Time.time;
        _hasNoise = false;
    }


    private bool CheckMusicBoxDetected()
    {
        if (_detectedMusicBox == null) return false;
        if (!_detectedMusicBox.IsActive)
        {
            _detectedMusicBox = null;
            return false;
        }

        float dist = Vector3.Distance(transform.position, _detectedMusicBox.Position);
        if (dist > _musicBoxDetectionRange)
        {
            _detectedMusicBox = null;
            return false;
        }

        // Guardamos la posición del jugador antes de distraernos
        _musicBoxTargetPosition = _detectedMusicBox.Position;
        _lastHeardTime = Time.time;
        return true;
    }

    private bool CheckMusicBoxActive()
    {
        if (_detectedMusicBox == null) return false;
        if (!_detectedMusicBox.IsActive)
        {
            _isDistracted = false;
            return false;
        }

        // Actualizamos el destino hacia la caja
        _lastKnownPlayerPosition = _detectedMusicBox.Position;
        return true;
    }

    private bool CheckMusicBoxDepleted()
    {
        if (_detectedMusicBox == null)
        {
            // Si no hay caja detectada pero estábamos distraídos,
            // la distracción ha terminado
            if (_isDistracted)
            {
                _isDistracted = false;
                return true;
            }
            return false;
        }

        if (!_detectedMusicBox.IsActive)
        {
            _detectedMusicBox = null;
            _isDistracted = false;
            _lastHeardTime = Time.time;
            return true;
        }

        return false;
    }

    private bool CheckPlayerInAttackRange()
    {
        if (_player == null) return false;
        float dist = Vector3.Distance(transform.position, _player.position);
        return dist <= _attackRadius;
    }

    private bool CheckAttackAvailable()
    {
        return Time.time - _lastAttackTime >= _attackCooldown;
    }

    private bool CheckSearchTimeOut()
    {
        if (_isDistracted) return false;
        return Time.time - _lastHeardTime >= _searchSeconds;
    }
    #endregion

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(Application.isPlaying ? _homePosition : transform.position,
                              _activationRadius);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, _attackRadius);
        Gizmos.color = new Color(0.9f, 0.2f, 0.9f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, _musicBoxDetectionRange);
    }
}