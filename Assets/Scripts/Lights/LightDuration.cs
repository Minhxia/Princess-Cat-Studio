using UnityEngine;

[DisallowMultipleComponent]

[RequireComponent(typeof(LightController))]
// Clase que gestiona la duración limitada de una fuente de luz
public class LightDuration : MonoBehaviour
{
    #region Variables
    public enum RefillType
    {
        None,
        Battery,
        Oil
    }

    [SerializeField, Min(0.1f)] private float _maxDurationSeconds = 180f;
    [SerializeField] private RefillType _refillType = RefillType.None;

    private LightController _lightController;
    private float _remainingSeconds;
    private float _initialDurationSeconds;

    private float _consumptionMultiplier = 1f;
    private bool _isBeingConsumed;
    #endregion

    #region Getters
    public float RemainingSeconds => _remainingSeconds;
    public bool HasDurationRemaining => _remainingSeconds > 0f;
    public float FillAmount => _remainingSeconds / _initialDurationSeconds;
    #endregion

    #region Unity
    private void Awake()
    {
        _lightController = GetComponent<LightController>();
        _initialDurationSeconds = Mathf.Max(0.1f, _maxDurationSeconds);
        _remainingSeconds = _initialDurationSeconds;
    }

    private void Update()
    {
        // si no está encendida o no le queda duración, sale
        if (!_lightController.IsLit || !HasDurationRemaining) return;

        // se calculan los segundos restantes
        _remainingSeconds = Mathf.Max(0f, _remainingSeconds - (Time.deltaTime * _consumptionMultiplier));
        //Debug.Log("[LightDuration] Segundos restantes: " + _remainingSeconds);

        // en caso de que se agoten, se apaga
        if (!HasDurationRemaining)
        {
            _lightController.SetLit(false);
        }
    }
    #endregion

    #region Auxiliar
    // Indica si se ha recuperado algo de duración
    public bool TryRestore(RefillType type, float seconds)
    {
        // no se puede recargar si el monstruo la está consumiendo, entre otros
        if (_isBeingConsumed || type == RefillType.None || type != _refillType ||
                seconds < 0f || _remainingSeconds >= _initialDurationSeconds)
        {
            return false;
        }

        // se suman los segundos, siempre y cuando no superen el máximo de duración
        _remainingSeconds = Mathf.Min(
            _initialDurationSeconds,
            _remainingSeconds + seconds
        );
        Debug.Log("[LightDuration] Recarga realizada. Remaining seconds: " + _remainingSeconds);

        return true;
    }

    // Acelera el consumo para agotar la energía restante en el tiempo indicado (para el monstruo)
    public void StartConsumption(float duration)
    {
        _isBeingConsumed = true;

        _consumptionMultiplier = Mathf.Max(1f, _remainingSeconds / Mathf.Max(0.01f, duration));
    }

    // Recupera la velocidad de consumo normal
    public void StopConsumption()
    {
        _isBeingConsumed = false;
        _consumptionMultiplier = 1f;
    }
    #endregion
}
