using UnityEngine;
using UnityEngine.AI;
using BehaviourAPI.Core;

// Acción del estado "Consumir luz". Absorbe la energía de una fuente de luz, acelerando el
// consumo de su duración y reduciendo su intensidad visualmente.
public class MonsterConsumeLightAction
{
    #region Variables
    private readonly NavMeshAgent _agent;
    private readonly float _minConsumeDuration;
    private readonly float _maxConsumeDuration;

    private LightSourceMarker _currentLight;
    private LightDuration _lightDuration;
    private Light _light;

    private float _initialIntensity;
    private float _initialRemainingSeconds;

    private float _consumeDuration;
    private float _startTime;

    private bool _isConsuming;
    private bool _finished;
    #endregion

    public MonsterConsumeLightAction(NavMeshAgent agent, float minConsumeDuration, float maxConsumeDuration)
    {
        _agent = agent;
        _minConsumeDuration = minConsumeDuration;
        _maxConsumeDuration = Mathf.Max(minConsumeDuration, maxConsumeDuration);
    }

    public void Begin()
    {        
        _finished = false;
        _isConsuming = false;

        if (!_agent.isOnNavMesh || _currentLight == null || !_currentLight.IsActive)
        {
            _finished = true;
            return;
        }

        // se detiene
        _agent.ResetPath();

        _light = _currentLight.Light;

        // se busca si la luz tiene duración
        _lightDuration = _currentLight.GetComponentInParent<LightDuration>();

        // se guardan los datos iniciales
        _initialIntensity = _light.intensity;
        _consumeDuration = _maxConsumeDuration;

        // luces con duración (se pueden recargar)
        if (_lightDuration != null)
        {
            // si no le queda duración que consumir, sale
            if (!_lightDuration.HasDurationRemaining)
            {
                _finished = true;
                return;
            }

            // duración restante de la luz
            _initialRemainingSeconds = _lightDuration.RemainingSeconds;

            // cuanta más energía tenga, más tardará en consumirla
            _consumeDuration = Mathf.Lerp(
                _minConsumeDuration,
                _maxConsumeDuration,
                Mathf.Clamp01(_lightDuration.FillAmount)
            );

            // se empieza a consumir más rápido
            _lightDuration.StartConsumption(_consumeDuration);
        }

        // se inicia el consumo como tal
        _startTime = Time.time;
        _isConsuming = true;

        Debug.Log($"[LightMonster] Consumiendo {_currentLight.name} "
                    + $"durante {_consumeDuration:F2} segundos.");
    }

    public Status Tick()
    {
        if (_finished)
            return Status.Running;

        // se comprueba si se ha agotado una luz recargable
        if (_lightDuration != null && !_lightDuration.HasDurationRemaining)
        {
            FinishConsumption();
            return Status.Running;
        }

        //  se comprueba si la luz sigue disponible
        if (_currentLight == null || !_currentLight.IsActive)
        {
            _finished = true;
            return Status.Running;
        }

        float remainingFraction;    // cuánto queda por consumir
        // luces recargables
        if (_lightDuration != null)
        {
            // proporción de energía restante respecto al momento en que comenzó el consumo
            remainingFraction = Mathf.Clamp01(_lightDuration.RemainingSeconds / _initialRemainingSeconds);
        }
        else
        {
            // luces estáticas sin duración
            remainingFraction = 1f - Mathf.Clamp01((Time.time - _startTime) / _consumeDuration);
        }

        // se reduce visualmente la intensidad de la luz (feedback visual)
        _light.intensity = _initialIntensity * remainingFraction;

        // se apagan de manera permanente las luces estáticas
        if (_lightDuration == null && remainingFraction <= 0f)
        {
            ExtinguishStaticLight();
            FinishConsumption();
        }

        return Status.Running;
    }

    #region Auxiliar
    // Almacena la fuente de luz que debe consumir
    public void SetTarget(LightSourceMarker light)
    {
        _currentLight = light;
    }

    // Apaga una fuente de luz estática
    private void ExtinguishStaticLight()
    {
        LightController controller = _currentLight.GetComponentInParent<LightController>();

        if (controller != null)
            controller.SetLit(false);
        else
            _light.enabled = false;

        // se evita que le vuelva a atraer
        _currentLight.SetActive(false);
    }

    // Indica que el consumo de la luz ha finalizado
    private void FinishConsumption()
    {
        _finished = true;

        Debug.Log("[MonsterConsumeLightAction] Luz consumida.");
    }

    // Indica que la acción de consumo ha finalizado
    public bool HasFinished()
    {
        return _finished;
    }

    // Restaura el funcionamiento de la luz
    public void End()
    {
        if (_isConsuming)
        {
            // se recupera la velocidad normal de consumo
            if (_lightDuration != null)
                _lightDuration.StopConsumption();

            // se recupera la intensidad original
            if (_light != null)
                _light.intensity = _initialIntensity;
        }

        // se limpian las referencias
        _isConsuming = false;
        _currentLight = null;
        _lightDuration = null;
        _light = null;
    }
    #endregion
}
