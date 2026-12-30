using UnityEngine;

/// <summary>
/// Caja de música: trampa sonora con batería limitada que emite ruido continuo
/// con prioridad absoluta sobre cualquier otro sonido del entorno.
/// </summary>
[DisallowMultipleComponent]
public class MusicBox : MonoBehaviour
{
    [Header("Battery")]
    [SerializeField, Min(1f)] private float _batterySeconds = 12f;

    [Header("Noise")]
    [SerializeField, Min(0f)] private float _noiseRadius = 15f;
    [SerializeField, Range(0f, 1f)] private float _noiseLoudness = 1f;

    [Header("Audio (opcional)")]
    [SerializeField] private AudioSource _audioSource;

    private float _remainingBattery;
    private bool _isActive;
    [SerializeField, Min(0.05f)] private float _noiseInterval = 0.25f;
    private float _nextNoiseTime;

    public bool IsActive => _isActive;
    public float RemainingBattery => _remainingBattery;
    public float BatterySeconds => _batterySeconds;
    public Vector3 Position => transform.position;

    private void Awake()
    {
        _remainingBattery = _batterySeconds;
        _isActive = false;
    }

    /// <summary>Activa la caja de música (la enciende).</summary>
    public void Activate()
    {
        if (_isActive) return;

        _isActive = true;
        _remainingBattery = _batterySeconds;
        _nextNoiseTime = Time.time + _noiseInterval;

        if (_audioSource != null)
        {
            _audioSource.loop = true;
            _audioSource.Play();
        }

        // Emitimos el primer evento de ruido prioritario
        EmitPriorityNoise();
    }

    private void Update()
    {
        if (!_isActive) return;

        _remainingBattery -= Time.deltaTime;

        if (_remainingBattery <= 0f)
        {
            Deactivate();
            return;
        }

        // Emitimos ruido periódicamente para que el Golem sepa que sigue activa
        // (el sistema de ruido es push; si el Golem entra en rango después,
        // necesita recibir el evento)
        if (Time.time >= _nextNoiseTime)
        {
            _nextNoiseTime = Time.time + _noiseInterval;
            EmitPriorityNoise();
        }
    }

    private void EmitPriorityNoise()
    {
        NoiseEvent.NoiseSystem.EmitNoise(
            transform.position,
            _noiseRadius,
            _noiseLoudness,
            gameObject
        );
    }

    /// <summary>Apaga la caja de música (batería agotada o desactivación manual).</summary>
    public void Deactivate()
    {
        if (!_isActive) return;

        _isActive = false;
        _remainingBattery = 0f;

        if (_audioSource != null)
            _audioSource.Stop();

        // Avisamos al sistema de que esta fuente ya no es válida.
        // El Golem comprobará IsActive antes de seguir con la distracción.
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.4f, 0.9f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, _noiseRadius);
    }
}