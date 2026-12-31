using BehaviourAPI.Core;
using BehaviourAPI.Core.Actions;
using BehaviourAPI.Core.Perceptions;
using BehaviourAPI.StateMachines;
using BehaviourAPI.UnityToolkit;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

// Máquina de estados del Monstruo Fotosensible (LightSeeker).
// Prioridad: Jugador > Luz > Deambular.
[RequireComponent(typeof(NavMeshAgent))]
public class LightSeekerRunner : BehaviourRunner
{
    #region Variables
    [Header("Referencias")]
    [SerializeField] private Transform _player;
    [SerializeField] private Renderer _renderer; // elemento visual básico

    [Header("Movimiento")]
    [SerializeField, Min(0.1f)] private float _moveSpeed = 2f;
    [SerializeField, Min(0.05f)] private float _repathSeconds = 0.2f;
    [SerializeField, Min(0.05f)] private float _arrivalDistance = 0.5f;

    [Header("Deambulación")]
    //[SerializeField, Min(0.1f)] private float _wanderRadius = 4f;
    [SerializeField] private Transform[] _wanderPoints;

    [Header("Detección de luz")]
    [SerializeField, Min(0.1f)] private float _lightDetectionRadius = 12f;
    [SerializeField, Min(0f)] private float _minLightIntensity = 2f;
    [SerializeField, Min(0.01f)] private float _lightDetectionInterval = 0.1f;
    [SerializeField, Min(0.05f)] private float _lightArrivalDistance = 1f;
    [SerializeField] private LayerMask _lightLayerMask;
    [SerializeField] private LayerMask _obstacleLayers;

    [Header("Detección del jugador")]
    [SerializeField, Min(0.1f)] private float _playerDetectionRadius = 5f;
    [SerializeField] private LayerMask _playerLayerMask;

    [Header("Colores de estado")]
    [SerializeField] private Color _idleColor = new Color(0.4f, 0.5f, 0.7f);   // gris azulado
    [SerializeField] private Color _lightColor = Color.yellow;                  // amarillo
    [SerializeField] private Color _chaseColor = Color.red;                     // rojo
    [SerializeField] private Color _killColor = Color.black;                    // oscuro

    private NavMeshAgent _agent;
    private Vector3 _homePosition;
    private bool _playerInContact;

    // Luz actualmente perseguida
    private LightSourceMarker _currentLight;
    private float _nextLightCheckTime;

    // Caché de percepciones (para no llamar a OverlapSphere en cada transición)
    private bool _cachedPlayerDetected;
    private float _nextPlayerCheckTime;
    #endregion

    #region FSM
    protected override BehaviourGraph CreateGraph()
    {
        _agent = GetComponent<NavMeshAgent>();
        _homePosition = transform.position;

        if (_renderer == null)
            _renderer = GetComponentInChildren<Renderer>();

        if (_player == null)
        {
            Debug.LogError("[LightSeeker] Hay que asignar Player en el Inspector.", this);
            return null;
        }

        if (_renderer == null)
            Debug.LogWarning("[LightSeeker] No hay Renderer; los cambios de color no se aplicarán.", this);

        if (_lightLayerMask.value == 0)
            Debug.LogWarning("[LightSeeker] Asigna Light Layer Mask en el Inspector.", this);

        if (_obstacleLayers.value == 0)
            Debug.LogWarning("[LightSeeker] Asigna Obstacle Layers en el Inspector.", this);

        // ACCIONES
        MonsterWanderAction wanderAction = new MonsterWanderAction(_agent, _wanderPoints, _moveSpeed, _arrivalDistance);

        MonsterInvestigateLightAction investigateAction = new MonsterInvestigateLightAction(
            _agent, _moveSpeed, _repathSeconds, _lightArrivalDistance);

        MonsterChaseAction chaseAction = new MonsterChaseAction(
            _agent, _player, _moveSpeed, _repathSeconds);

        MonsterStopAction stopAction = new MonsterStopAction(_agent);
        MonsterKillAction killAction = new MonsterKillAction(_agent);

        // Acciones de color (una por estado)
        MonsterChangeColorAction idleColor = new MonsterChangeColorAction(_renderer, _idleColor);
        MonsterChangeColorAction lightColorAction = new MonsterChangeColorAction(_renderer, _lightColor);
        MonsterChangeColorAction chaseColor = new MonsterChangeColorAction(_renderer, _chaseColor);
        MonsterChangeColorAction killColorAction = new MonsterChangeColorAction(_renderer, _killColor);

        // FSM
        FSM monster = new FSM();

        // ESTADOS
        // Deambular: cambia color a idle + deambula
        State wander = monster.CreateState("Deambular", new FunctionalAction(() =>
        {
            idleColor.Begin();
            wanderAction.Begin();
        }, wanderAction.Tick, null));

        // Atraído por la luz: cambia color a amarillo + investiga luz
        State investigateLight = monster.CreateState("AtraidoLuz", new FunctionalAction(() =>
        {
            lightColorAction.Begin();
            investigateAction.Begin();
        }, investigateAction.Tick, null));

        // Perseguir jugador: cambia color a rojo + persigue
        State chase = monster.CreateState("PerseguirJugador", new FunctionalAction(() =>
        {
            chaseColor.Begin();
            chaseAction.Begin();
        }, chaseAction.Tick, null));

        // Matar: cambia color a oscuro + derrota
        State kill = monster.CreateState("Matar", new FunctionalAction(() =>
        {
            killColorAction.Begin();
            killAction.Begin();
        }, killAction.Tick, null));

        // PERCEPCIONES
        // Jugador detectado dentro del radio (prioridad máxima)
        ConditionPerception playerDetected = new ConditionPerception(
            null, CheckPlayerDetected, null);

        // Contacto físico con el jugador
        ConditionPerception playerContact = new ConditionPerception(
            null, CheckPlayerContact, null);

        // Luz válida detectada (hay alguna fuente dentro del radio y con intensidad suficiente)
        ConditionPerception lightDetected = new ConditionPerception(
            null, CheckLightDetected, null);

        // Luz perdida (la actual ya no es válida o ha desaparecido)
        ConditionPerception lightLost = new ConditionPerception(
            null, CheckLightLost, null);

        // Luz alcanzada
        ConditionPerception lightReached = new ConditionPerception(
            null, () => investigateAction.HasReachedLight(), null);

        // Jugador fuera de la zona navegable
        ConditionPerception playerOutsideNavMesh = new ConditionPerception(
            null, CheckPlayerOutsideNavMesh, null);

        // TRANSICIONES
        // --- Desde DEAMBULAR ---
        // Deambular -> Perseguir (prioridad: jugador)
        monster.CreateTransition("Deambular_Perseguir", wander, chase, playerDetected);

        // Deambular -> Atraído por luz
        monster.CreateTransition("Deambular_AtraidoLuz", wander, investigateLight, lightDetected);

        // --- Desde ATRAÍDO POR LA LUZ ---
        // Atraído -> Perseguir (prioridad: jugador interrumpe la luz)
        // NOTA: se crea ANTES que las demás para que tenga prioridad en el orden de evaluación.
        monster.CreateTransition("Atraido_Perseguir", investigateLight, chase, playerDetected);

        // Atraído -> Deambular (luz perdida)
        monster.CreateTransition("Atraido_LuzPerdida", investigateLight, wander, lightLost);

        // Atraído -> Deambular (luz alcanzada)
        monster.CreateTransition("Atraido_LuzAlcanzada", investigateLight, wander, lightReached);

        // --- Desde PERSEGUIR ---
        // Perseguir -> Matar (contacto físico)
        monster.CreateTransition("Perseguir_Matar", chase, kill, playerContact);

        // Perseguir -> Deambular (jugador sale del NavMesh)
        monster.CreateTransition("Perseguir_FueraNavMesh", chase, wander, playerOutsideNavMesh);

        // Estado inicial
        monster.SetEntryState(wander);

        return monster;
    }
    #endregion

    #region Percepciones
    // --- Jugador ---

    private bool CheckPlayerDetected()
    {
        // Cache para no hacer OverlapSphere en cada tick de evaluación
        if (Time.time < _nextPlayerCheckTime)
            return _cachedPlayerDetected;

        _nextPlayerCheckTime = Time.time + _lightDetectionInterval;
        _cachedPlayerDetected = false;

        if (_player == null) return false;

        Vector3 difference = _player.position - transform.position;
        difference.y = 0f;

        if (difference.sqrMagnitude > _playerDetectionRadius * _playerDetectionRadius)
            return false;

        // Comprobar capa del jugador
        if (_playerLayerMask.value != 0)
        {
            int playerLayerBit = 1 << _player.gameObject.layer;
            if ((_playerLayerMask.value & playerLayerBit) == 0)
                return false;
        }

        _cachedPlayerDetected = true;
        return true;
    }

    private bool CheckPlayerContact()
    {
        if (!_playerInContact || _player == null)
            return false;

        // Evitar derrota a través de paredes
        Vector3 from = transform.position + Vector3.up;
        Vector3 to = _player.position + Vector3.up;
        return !Physics.Linecast(from, to, _obstacleLayers, QueryTriggerInteraction.Ignore);
    }

    private bool CheckPlayerOutsideNavMesh()
    {
        if (_player == null || !_agent.isOnNavMesh)
            return true;

        // ¿La posición del jugador se puede proyectar sobre el NavMesh del agente?
        if (!NavMesh.SamplePosition(_player.position, out NavMeshHit _, 1.5f, _agent.areaMask))
            return true;

        // ¿Existe una ruta completa hacia el jugador?
        NavMeshPath path = new NavMeshPath();
        if (!_agent.CalculatePath(_player.position, path))
            return true;

        if (path.status != NavMeshPathStatus.PathComplete)
            return true;

        return false;
    }

    // --- Luz ---

    private bool CheckLightDetected()
    {
        // Cache para no hacer OverlapSphere en cada transición
        if (Time.time < _nextLightCheckTime && _currentLight == null)
            return false;

        // Si ya tenemos una luz actual válida, no hace falta buscar otra
        if (_currentLight != null && IsLightStillValid(_currentLight))
            return true;

        _nextLightCheckTime = Time.time + _lightDetectionInterval;

        LightSourceMarker best = FindBestLightInRange();
        if (best == null)
        {
            _currentLight = null;
            return false;
        }

        _currentLight = best;
        // Propagar la luz a la acción de investigación
        // (la acción la lee en su Begin, pero si ya estamos en el estado,
        //  el Tick la usará en el siguiente repath)
        UpdateInvestigateActionLight(best);
        return true;
    }

    private bool CheckLightLost()
    {
        if (_currentLight == null)
            return true;

        if (!IsLightStillValid(_currentLight))
        {
            // Intentar buscar otra luz antes de dar por perdida la atracción
            LightSourceMarker best = FindBestLightInRange();
            if (best != null)
            {
                _currentLight = best;
                UpdateInvestigateActionLight(best);
                return false;
            }

            _currentLight = null;
            return true;
        }

        return false;
    }

    private bool IsLightStillValid(LightSourceMarker light)
    {
        if (light == null || !light.IsActive || !light.IsValidType)
            return false;

        // Intensidad efectiva
        if (GetEffectiveIntensity(light) < _minLightIntensity)
            return false;

        // Distancia
        Vector3 difference = light.EmissionPosition - transform.position;
        if (difference.sqrMagnitude > _lightDetectionRadius * _lightDetectionRadius)
            return false;

        // Línea de visión (sin obstáculos)
        Vector3 origin = transform.position + Vector3.up * 1.2f;
        if (Physics.Linecast(origin, light.EmissionPosition, _obstacleLayers,
                             QueryTriggerInteraction.Ignore))
            return false;

        return true;
    }

    private LightSourceMarker FindBestLightInRange()
    {
        Collider[] hits = Physics.OverlapSphere(
            transform.position, _lightDetectionRadius, _lightLayerMask,
            QueryTriggerInteraction.Collide);

        LightSourceMarker best = null;
        float bestIntensity = float.NegativeInfinity;

        foreach (Collider hit in hits)
        {
            LightSourceMarker marker = hit.GetComponentInParent<LightSourceMarker>();
            if (marker == null || !IsLightStillValid(marker))
                continue;

            float intensity = GetEffectiveIntensity(marker);
            if (intensity > bestIntensity)
            {
                bestIntensity = intensity;
                best = marker;
            }
        }

        return best;
    }

    // Intensidad efectiva considerando distancia y alcance de la fuente
    private float GetEffectiveIntensity(LightSourceMarker marker)
    {
        float baseIntensity = marker.EffectiveIntensity;
        if (baseIntensity <= 0f) return 0f;

        Vector3 difference = marker.EmissionPosition - transform.position;
        float distance = difference.magnitude;

        // Atenuación simple: a mayor distancia, menor intensidad efectiva
        // (para Point/Spot, el alcance de la luz limita la contribución)
        float range = marker.Range;
        if (range > 0f && distance > range)
            return 0f;

        float attenuation = range > 0f ? 1f - (distance / range) : 1f;
        attenuation = Mathf.Clamp01(attenuation);

        return baseIntensity * attenuation;
    }

    // Actualiza la luz en la acción de investigación (se llama antes de Begin
    // o durante el estado para que el Tick use la nueva luz)
    private MonsterInvestigateLightAction _cachedInvestigateAction;

    private void UpdateInvestigateActionLight(LightSourceMarker light)
    {
        // La acción se crea en CreateGraph; guardamos la referencia
        if (_cachedInvestigateAction == null)
        {
            // Buscar en el grafo: guardamos la referencia cuando se crea
            // (ver CreateGraph: asignamos _cachedInvestigateAction = investigateAction)
            return;
        }
        _cachedInvestigateAction.CurrentLight = light;
    }
    #endregion

    #region Triggers
    private void OnTriggerEnter(Collider other) => UpdatePlayerContact(other);
    private void OnTriggerStay(Collider other) => UpdatePlayerContact(other);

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

    private void OnDrawGizmosSelected()
    {
        // Radio de detección de luz (exterior)
        Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(Application.isPlaying ? _homePosition : transform.position,
                              _lightDetectionRadius);

        // Radio de detección de jugador (interior)
        Gizmos.color = new Color(1f, 0f, 0f, 0.5f);
        Gizmos.DrawWireSphere(Application.isPlaying ? _homePosition : transform.position,
                              _playerDetectionRadius);

        // puntos por los que deambula
        Gizmos.color = Color.cyan;

        if (_wanderPoints != null)
        {
            foreach (Transform point in _wanderPoints)
            {
                if (point != null)
                    Gizmos.DrawWireSphere(point.position, 0.3f);
            }
        }
    }
    #endregion
}