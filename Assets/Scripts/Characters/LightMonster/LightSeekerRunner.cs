using BehaviourAPI.Core;
using BehaviourAPI.Core.Actions;
using BehaviourAPI.Core.Perceptions;
using BehaviourAPI.StateMachines;
using BehaviourAPI.UnityToolkit;
using UnityEngine;
using UnityEngine.AI;

// Máquina de estados del Monstruo Fotosensible (LightSeeker).
// Prioridad: Contacto con jugador > Luz de distracción > Jugador detectado > Luz normal > Deambular
[RequireComponent(typeof(NavMeshAgent))]
public class LightSeekerRunner : BehaviourRunner
{
    #region Variables
    [Header("References")]
    [SerializeField] private Transform _player;
    [SerializeField] private Renderer _renderer;

    [Header("Movement")]
    [SerializeField, Min(0.1f)] private float _moveSpeed = 2f;
    [SerializeField, Min(0.05f)] private float _repathSeconds = 0.2f;
    [SerializeField, Min(0.05f)] private float _arrivalDistance = 0.5f;

    [Header("Wandering")]
    [SerializeField] private Transform[] _wanderPoints;
    [SerializeField, Range(0f, 1f)] private float _pauseChance = 0.3f;
    [SerializeField, Min(0f)] private float _minPauseDuration = 1.5f;
    [SerializeField, Min(0f)] private float _maxPauseDuration = 3.5f;

    [Header("Light detection")]
    [SerializeField, Min(0.1f)] private float _lightDetectionRadius = 12f;
    [SerializeField, Min(0f)] private float _minLightIntensity = 2f;
    [SerializeField, Min(0.01f)] private float _lightDetectionInterval = 0.1f;
    [SerializeField, Min(0.05f)] private float _lightArrivalDistance = 2f;
    [SerializeField] private Transform _lightDetectionOrigin;
    [SerializeField, Min(0.1f)] private float _lightNavMeshSampleRadius = 2f;
    [SerializeField] private LayerMask _obstacleLayers;

    [Header("Light consumption")]
    [SerializeField, Min(0.1f)] private float _minConsumeDuration = 0.7f;
    [SerializeField, Min(0.1f)] private float _maxConsumeDuration = 3.5f;
    [SerializeField, Min(0.1f)] private float _maxConsumeDistance = 5f;
    [SerializeField] private LightAbsorptionEffect _absorptionEffect;

    [Header("Light distraction")]
    [SerializeField, Min(0f)] private float _minChaseDistractionIntensity = 8f;

    [Header("Player detection")]
    [SerializeField, Min(0.1f)] private float _playerDetectionRadius = 5f;
    [SerializeField, Min(0.01f)] private float _playerDetectionInterval = 0.1f;
    [SerializeField, Min(0f)] private float _playerLostDelay = 2f;
    [SerializeField] private Transform _playerDetectionPoint;
    [SerializeField] private LayerMask _playerLayerMask;

    [Header("Chase")]
    [SerializeField, Min(0.1f)] private float _chaseSpeed = 3.5f;

    [Header("Status colors")]
    [SerializeField] private Color _idleColor = new Color(0.4f, 0.5f, 0.7f);   // gris azulado
    [SerializeField] private Color _lightColor = Color.yellow;                  // amarillo
    [SerializeField] private Color _chaseColor = Color.red;                     // rojo
    [SerializeField] private Color _killColor = Color.black;                    // oscuro

    private NavMeshAgent _agent;
    private bool _playerInContact;

    // luz actualmente perseguida
    private LightSourceMarker _currentLight;
    private NavMeshPath _lightPath;
    private float _nextLightCheckTime;

    // caché de percepciones para limitar la frecuencia de detección:
    private MonsterInvestigateLightAction _cachedInvestigateAction;
    private NavMeshPath _playerPath;
    private bool _cachedPlayerDetected;
    private bool _cachedPlayerInsideArea;
    private float _lastPlayerSeenTime;
    private float _nextPlayerCheckTime;

    private LightMonsterChaseAction _chaseAction;
    //indica que el monstruo deja de perseguir al jugador para centrarse en una luz
    private bool _isDistractedByLight;
    #endregion

    #region Getters
    // posición donde se detecta la luz
    private Vector3 LightDetectionPosition
    {
        get
        {
            if (_lightDetectionOrigin != null)
                return _lightDetectionOrigin.position;

            return transform.position + Vector3.up * 1.2f;
        }
    }

    // posición donde se detecta al jugador
    private Vector3 PlayerDetectionPosition
    {
        get
        {
            if (_playerDetectionPoint != null)
                return _playerDetectionPoint.position;

            return _player.position + Vector3.up;
        }
    }
    #endregion

    #region FSM
    protected override BehaviourGraph CreateGraph()
    {
        _agent = GetComponent<NavMeshAgent>();
        _lightPath = new NavMeshPath();
        _playerPath = new NavMeshPath();

        if (_renderer == null)
            _renderer = GetComponentInChildren<Renderer>();

        if (_player == null)
        {
            Debug.LogError("[LightSeeker] Hay que asignar Player en el Inspector.", this);
            return null;
        }

        if (_renderer == null)
            Debug.LogWarning("[LightSeeker] No hay Renderer, los cambios de color no se aplicarán.", this);

        if (_obstacleLayers.value == 0)
            Debug.LogWarning("[LightSeeker] Asigna Obstacle Layers en el Inspector.", this);

        // ACCIONES
        MonsterWanderAction wanderAction = new MonsterWanderAction(_agent, _wanderPoints, _moveSpeed,
                                    _arrivalDistance, _pauseChance, _minPauseDuration, _maxPauseDuration);
        MonsterInvestigateLightAction investigateAction = new MonsterInvestigateLightAction(_agent,
                                                    _moveSpeed, _repathSeconds, _lightArrivalDistance);
        _cachedInvestigateAction = investigateAction;
        MonsterConsumeLightAction consumeAction = new MonsterConsumeLightAction(_agent, _minConsumeDuration,
                                                                                    _maxConsumeDuration);
        _chaseAction = new LightMonsterChaseAction(_agent, _chaseSpeed, _repathSeconds);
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
            _isDistractedByLight = false;
            _nextLightCheckTime = 0f;

            idleColor.Begin();
            wanderAction.Begin();
        }, wanderAction.Tick, null));

        // Atraído por la luz: cambia color a amarillo + investiga luz
        State investigateLight = monster.CreateState("AtraidoLuz", new FunctionalAction(() =>
        {
            lightColorAction.Begin();
            investigateAction.Begin();
        }, investigateAction.Tick, null));

        State consumeLight = monster.CreateState("ConsumirLuz", new FunctionalAction(() =>
        {
            lightColorAction.Begin();

            consumeAction.SetTarget(_currentLight);
            consumeAction.Begin();

            // se inicia el efecto si ha comenzado el consumo
            if (_absorptionEffect != null && !consumeAction.HasFinished())
                _absorptionEffect.Play(_currentLight);
            
        }, consumeAction.Tick, () =>
        {
            // se detiene el efecto visual
            if (_absorptionEffect != null)
                _absorptionEffect.Stop();

            consumeAction.End();

            // se limpia el objetivo y permite una nueva búsqueda
            _currentLight = null;
            _nextLightCheckTime = 0f;

            _cachedInvestigateAction.SetTarget(null, Vector3.zero);
            _isDistractedByLight = false;
        }));

        // Perseguir jugador: cambia color a rojo + persigue
        State chase = monster.CreateState("PerseguirJugador", new FunctionalAction(() =>
        {
            _isDistractedByLight = false;
            _nextLightCheckTime = 0f;

            chaseColor.Begin();
            _chaseAction.Begin();
        }, _chaseAction.Tick, null));

        // Matar: cambia color a oscuro + derrota
        State kill = monster.CreateState("Matar", new FunctionalAction(() =>
        {
            killColorAction.Begin();
            killAction.Begin();
        }, killAction.Tick, null));


        /// PERCEPCIONES ///
        // Jugador detectado dentro del radio, prioridad máxima excepto con las linternas
        ConditionPerception playerDetected = new ConditionPerception(null, CheckPlayerDetected, null);
        // jugador perdido
        ConditionPerception playerLost = new ConditionPerception(null, CheckPlayerLost, null);
        // contacto físico con el jugador
        ConditionPerception playerContact = new ConditionPerception(null, CheckPlayerContact, null);
        // jugador fuera de la zona navegable
        ConditionPerception playerOutsideNavMesh = new ConditionPerception(null, CheckPlayerOutsideNavMesh, null);
        // jugador interrumpe el consumo de la luz
        ConditionPerception playerInterruptLight = new ConditionPerception(null, CheckPlayerInterruptLight, null);

        // luz válida detectada, hay alguna fuente dentro del radio y con intensidad suficiente
        ConditionPerception lightDetected = new ConditionPerception(null, CheckLightDetected, null);
        // luz perdida, la actual ya no es válida o ha desaparecido
        ConditionPerception lightLost = new ConditionPerception(null, CheckLightLost, null);
        // luz como distracción
        ConditionPerception lightDistraction = new ConditionPerception(null, CheckChaseDistraction, null);
        // luz alcanzada
        ConditionPerception lightReached = new ConditionPerception(
            null,
            () => investigateAction.HasReachedLight() && CanConsumeCurrentLight(),
            null
        );
        // consumo finalizado
        ConditionPerception consumptionFinished = new ConditionPerception(
            null,
            consumeAction.HasFinished,
            null
        );
        // consumo interrumpido
        ConditionPerception consumptionInterrupted = new ConditionPerception(
            null,
            () => !CanConsumeCurrentLight(),
            null
        );


        /// TRANSICIONES ///
        // --- Desde DEAMBULAR ---
        // Deambular -> Perseguir (prioridad: jugador)
        monster.CreateTransition("Deambular_Perseguir", wander, chase, playerDetected);
        // Deambular -> Atraído por luz
        monster.CreateTransition("Deambular_AtraidoLuz", wander, investigateLight, lightDetected);

        // --- Desde ATRAÍDO POR LA LUZ ---
        // Atraído -> Matar, si el jugador toca al monstruo mientras este se dirige a por la linterna
        monster.CreateTransition("Atraido_Matar", investigateLight, kill, playerContact);
        // Atraído -> Perseguir (prioridad: jugador interrumpe la luz)
        // NOTA: se crea ANTES que las demás para que tenga prioridad en el orden de evaluación.
        monster.CreateTransition("Atraido_Perseguir", investigateLight, chase, playerInterruptLight);
        // Atraído -> Consumir (luz alcanzada)
        monster.CreateTransition("Atraido_ConsumirLuz", investigateLight, consumeLight, lightReached);
        // Atraído -> Deambular (luz perdida)
        monster.CreateTransition("Atraido_LuzPerdida", investigateLight, wander, lightLost);

        // --- Desde CONSUMIR LA LUZ ---
        // Consumir -> Matar, si el jugador toca al monstruo mientras consume una luz
        monster.CreateTransition("Consumir_Matar", consumeLight, kill, playerContact);
        // Consumir -> Perseguir, se interrumpe el consumo si detecta al jugador
        monster.CreateTransition("Consumir_Perseguir", consumeLight, chase, playerInterruptLight);
        // Consumir (finalizado) -> Deambular
        monster.CreateTransition("Consumir_Deambular", consumeLight, wander, consumptionFinished);
        // Consumir (interrumpido) -> Deambular
        monster.CreateTransition("Consumir_Interrumpido", consumeLight, wander, consumptionInterrupted);

        // --- Desde PERSEGUIR AL JUGADOR ---
        // Perseguir -> Matar (contacto físico)
        monster.CreateTransition("Perseguir_Matar", chase, kill, playerContact);
        // Perseguir -> Atraido, el jugador tira la linterna
        monster.CreateTransition("Perseguir_AtraidoLuz", chase, investigateLight, lightDistraction);
        // Perseguir -> Deambular, el jugador sale del NavMesh
        monster.CreateTransition("Perseguir_FueraNavMesh", chase, wander, playerOutsideNavMesh);
        // Perseguir -> Deambular, pierde al jugador de vista
        monster.CreateTransition("Perseguir_JugadorPerdido", chase, wander, playerLost);

        monster.SetEntryState(wander);  // estado inicial

        return monster;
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
    #endregion

    #region Player
    // Comprueba si detecta al jugador
    private bool CheckPlayerDetected()
    {
        RefreshPlayerDetection();
        return _cachedPlayerDetected;
    }

    // Comprueba si el jugador ha salido de la zona de escultura
    private bool CheckPlayerOutsideNavMesh()
    {
        RefreshPlayerDetection();
        return !_cachedPlayerInsideArea;
    }

    // Comprueba si ha perdido de vista al jugador
    private bool CheckPlayerLost()
    {
        RefreshPlayerDetection();

        if (_cachedPlayerDetected)
            return false;

        return Time.time - _lastPlayerSeenTime >= _playerLostDelay;
    }

    // Actualiza la detección del jugador, comprueba si le sigue viendo/detectando
    private void RefreshPlayerDetection()
    {
        // se limita la frecuencia de detección
        if (Time.time < _nextPlayerCheckTime)
            return;

        _nextPlayerCheckTime = Time.time + _playerDetectionInterval;

        _cachedPlayerDetected = false;
        _cachedPlayerInsideArea = false;

        if (_player == null || !_agent.isOnNavMesh)
            return;

        // se comprueba si el jugador está en la zona de escultura
        if (!TryGetPlayerDestination(out Vector3 destination))
            return;

        _cachedPlayerInsideArea = true;

        // se comprueba la distancia horizontal
        Vector3 difference = _player.position - transform.position;
        difference.y = 0f;

        if (difference.sqrMagnitude > _playerDetectionRadius * _playerDetectionRadius)
            return;

        // se comprueba la capa del jugador
        if (_playerLayerMask.value != 0)
        {
            int playerLayerBit = 1 << _player.gameObject.layer;

            if ((_playerLayerMask.value & playerLayerBit) == 0)
                return;
        }

        // se comprueba que puede verlo
        if (Physics.Linecast(
                LightDetectionPosition,
                PlayerDetectionPosition,
                _obstacleLayers,
                QueryTriggerInteraction.Ignore))
            return;

        // y que existe una ruta completa
        if (!_agent.CalculatePath(destination, _playerPath))
            return;

        if (_playerPath.status != NavMeshPathStatus.PathComplete)
            return;

        // si el jugador ha sido detectado correctamente
        _cachedPlayerDetected = true;
        _lastPlayerSeenTime = Time.time;

        // y se actualiza su última posición conocida
        _chaseAction.SetTarget(destination);
    }

    // Comprueba si el jugador sigue en la zona de escultura para seguir persiguiéndole
    private bool TryGetPlayerDestination(out Vector3 destination)
    {
        destination = Vector3.zero;

        NavMeshQueryFilter filter = new NavMeshQueryFilter
        {
            agentTypeID = _agent.agentTypeID,
            areaMask = NavMesh.AllAreas
        };

        // se busca el NavMesh más cercano al jugador
        if (!NavMesh.SamplePosition(
                _player.position,
                out NavMeshHit hit,
                1.5f,
                filter))
            return false;

        // y se comprueba que pertenece al área permitida
        if ((hit.mask & _agent.areaMask) == 0)
            return false;

        destination = hit.position;
        return true;
    }

    // Comprueba si ha entrado en contacto con el jugador
    private bool CheckPlayerContact()
    {
        if (!_playerInContact || _player == null)
            return false;

        RefreshPlayerDetection();

        if (!_cachedPlayerInsideArea)
            return false;

        return !Physics.Linecast(LightDetectionPosition, PlayerDetectionPosition, _obstacleLayers,
                                    QueryTriggerInteraction.Ignore);
    }
    #endregion

    #region Light
    // Comprueba si el jugador lleva la luz en una mano
    private bool IsLightHeldByPlayer(LightSourceMarker light)
    {
        return _player != null && light != null && light.transform.IsChildOf(_player);
    }

    // Comprueba si se puede seguir consumiendo la luz
    private bool CanConsumeCurrentLight()
    {
        if (_currentLight == null || !_currentLight.IsActive)
            return false;

        // se comprueba si el jugador vuelve a coger la linterna que ha tirado para distraerle,
        // si es así, volverá a por él
        if (_isDistractedByLight && IsLightHeldByPlayer(_currentLight))
            return false;

        Vector3 difference = _currentLight.EmissionPosition - LightDetectionPosition;
        difference.y = 0f;

        if (difference.sqrMagnitude > _maxConsumeDistance * _maxConsumeDistance)
            return false;

        // se evita consumir luces a través de obstáculos
        return !Physics.Linecast(
                    LightDetectionPosition,
                    _currentLight.EmissionPosition,
                    _obstacleLayers,
                    QueryTriggerInteraction.Ignore
                );
    }

    // Calcula la intensidad efectiva
    private float GetEffectiveIntensity(LightSourceMarker marker)
    {
        float baseIntensity = marker.EffectiveIntensity;
        if (baseIntensity <= 0f)
            return 0f;

        float distance = Vector3.Distance(LightDetectionPosition, marker.EmissionPosition);

        // se atenua según el radio de detección del monstruo
        float attenuation = Mathf.Clamp01(1f - distance / _lightDetectionRadius);

        return baseIntensity * attenuation;
    }

    // Actualiza la luz más atractiva
    private void RefreshCurrentLight()
    {
        // se limita la frecuencia de buscar nuevas luces
        if (Time.time < _nextLightCheckTime)
            return;

        _nextLightCheckTime = Time.time + _lightDetectionInterval;

        // se busca la luz más atractiva que pueda alcanzar
        LightSourceMarker best;
        Vector3 destination = Vector3.zero;
        // comprueba si le distrae de perseguir al jugador
        if (_isDistractedByLight)
        {
            best = _currentLight;

            // se mantiene la linterna como objetivo mientras siga siendo válida
            if (!TryGetLightAttraction(best, out _) || IsLightHeldByPlayer(best) ||
                !TryGetLightDestination(best, out destination))
            {
                best = null;
            }
        }
        else
        {
            best = FindBestLightInRange(out destination);
        }

        // se muestra información únicamente si cambia de objetivo
        if (best != _currentLight)
        {
            if (best != null)
            {
                Debug.Log($"[LightMonster] Nueva luz: {best.name}. " +
                    $"Intensidad efectiva: {GetEffectiveIntensity(best):F2}");
            }
            else
            {
                Debug.Log("[LightMonster] Ha perdido la luz.");
            }
        }

        _currentLight = best;

        // se comunica a la acción la luz y su destino
        _cachedInvestigateAction.SetTarget(best, destination);
    }

    // Comprueba la luz detectada
    private bool CheckLightDetected()
    {
        RefreshCurrentLight();
        return _currentLight != null;
    }

    // Comprueba otra luz
    private bool CheckLightLost()
    {
        RefreshCurrentLight();
        return _currentLight == null;
    }

    // Comprueba si una luz puede interrumpir la persecución del jugador
    private bool CheckChaseDistraction()
    {
        if (Time.time < _nextLightCheckTime)
            return false;

        _nextLightCheckTime = Time.time + _lightDetectionInterval;

        LightSourceMarker light = FindBestLightInRange(
            out Vector3 destination,
            true
        );

        if (light == null)
            return false;

        _currentLight = light;
        _isDistractedByLight = true;

        _cachedInvestigateAction.SetTarget(light, destination);

        Debug.Log($"[LightMonster] Persecución interrumpida por {light.name}. " +
            $"Intensidad efectiva: {GetEffectiveIntensity(light):F2}"
        );

        return true;
    }

    // Comprueba si el jugador puede interrumpir la búsqueda o el consumo de una luz
    private bool CheckPlayerInterruptLight()
    {
        return !_isDistractedByLight && CheckPlayerDetected();
    }

    // Busca la luz más atractiva dentro del área, incluidas aquellas que pueden interrumpir
    // la persecución del jugador 
    private LightSourceMarker FindBestLightInRange(out Vector3 destination, bool onlyChaseDistractions = false)
    {
        LightSourceMarker best = null;
        float bestIntensity = float.NegativeInfinity;

        destination = Vector3.zero;

        foreach (LightSourceMarker light in LightSourceMarker.Sources)
        {
            // se comprueba si la luz resulta atractiva
            if (!TryGetLightAttraction(light, out float intensity))
                continue;

            // si está persiguiendo al jugador, solo se consideran las luces capaces
            // de interrumpir la persecución (de momento, solo la linterna)
            if (onlyChaseDistractions)
            {
                if (!light.CanInterruptChase)
                    continue;

                if (intensity < _minChaseDistractionIntensity)
                    continue;

                if (IsLightHeldByPlayer(light))
                    continue;
            }

            // se descarta si ya existe una luz mucho más atractiva
            if (intensity <= bestIntensity)
                continue;

            // y se comprueba que puede alcanzarla
            if (!TryGetLightDestination(light, out Vector3 target))
                continue;

            best = light;
            bestIntensity = intensity;
            destination = target;
        }

        return best;
    }

    // Comprueba si la luz cumple las condiciones y devuelve su intensidad efectiva
    private bool TryGetLightAttraction(LightSourceMarker light, out float intensity)
    {
        intensity = 0f;

        // primero se comprueba que es una fuente válida y está encendida
        if (light == null || !light.IsActive || !light.IsValidType)
            return false;

        // se comprueba que se encuentra dentro del radio de detección
        Vector3 difference = light.EmissionPosition - LightDetectionPosition;
        if (difference.sqrMagnitude > _lightDetectionRadius * _lightDetectionRadius)
            return false;

        // se calcula su intensidad
        intensity = GetEffectiveIntensity(light);
        if (intensity <= 0f || intensity < _minLightIntensity)
            return false;

        // finalmente, se comprueba que no hay obstáculos entre ambos
        if (Physics.Linecast(
                LightDetectionPosition,
                light.EmissionPosition,
                _obstacleLayers,
                QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return true;
    }

    // Comprueba que puede alcanzar la luz (está en la zona de escultura)
    private bool TryGetLightDestination(LightSourceMarker light, out Vector3 destination)
    {
        destination = Vector3.zero;

        if (!_agent.isOnNavMesh)
            return false;

        NavMeshQueryFilter filter = new NavMeshQueryFilter
        {
            agentTypeID = _agent.agentTypeID,
            areaMask = NavMesh.AllAreas
        };

        // se localiza la superficie navegable más cercana a la luz
        if (!NavMesh.SamplePosition(
                light.ApproachPosition,
                out NavMeshHit hit,
                _lightNavMeshSampleRadius,
                filter))
            return false;

        // se comprueba que pertenece a un área permitida (la de escultura)
        if ((hit.mask & _agent.areaMask) == 0)
            return false;

        // finalmente, se comprueba que existe una ruta
        if (!_agent.CalculatePath(hit.position, _lightPath))
            return false;

        if (_lightPath.status != NavMeshPathStatus.PathComplete)
            return false;

        destination = hit.position;

        return true;
    }
    #endregion

    #region Debug
    // para debug
    private void OnDrawGizmosSelected()
    {
        // radio de detección de luz (exterior)
        Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(LightDetectionPosition, _lightDetectionRadius);

        // radio de detección de jugador (interior)
        Gizmos.color = new Color(1f, 0f, 0f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, _playerDetectionRadius);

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