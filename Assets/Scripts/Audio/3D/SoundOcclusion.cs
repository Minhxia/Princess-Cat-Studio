using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]

// Clase que determina cómo escucha el jugador los sonidos del escenario. Simula cómo cambia
// un sonido cuando hay un obstáculo entre medias, haciendo que se oiga amortiguado.
// Esta clase se aplica a los OBJETOS/PERSONAJES que emiten sonidos, NO al jugador!
// ADAPTADO a WebGL, ya que los filtros no servían.
public class SoundOcclusion : MonoBehaviour
{
    #region Variables
    [Header("Listener")]
    [SerializeField] private Transform _listener; // receptor (el jugador con su cámara)
    [SerializeField, Min(0.1f)] private float _maxDistanceVolume = 20f;  // distancia máxima a la que se escucha

    [Header("Sound without obstacles")]
    [SerializeField, Range(0f, 1f)] private float _clearVolumen = 1f;   // sin obstáculos

    [Header("Sound with obstacles")]
    [SerializeField] private LayerMask _occlusionLayer;
    [SerializeField, Range(0f, 1f)] private float _blockedVolumen = 0.3f;   // con obstáculos

    [Header("Transition")]
    [SerializeField, Min(0.1f)] private float _smoothingSpeed = 5f; // velocidad a la que cambia el volumen
    [SerializeField, Min(0.02f)] private float _checkInterval = 0.15f; // cada cuánto se comprueba si hay obstáculos

    private AudioSource _audioSource;
    private float _originalVolume;
    private float _targetVolume;    // multiplicador del volumen
    private float _nextCheck;       // momento en que se vuelve a realizar otra comprobación
    #endregion

    #region Unity
    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();

        _originalVolume = _audioSource.volume;
        _targetVolume = _clearVolumen;
    }
    private void Start()
    {
        // se comprueba la oclusión
        RefreshImmediately();
    }

    private void Update()
    {
        if (!_audioSource.isPlaying || AudioListener.pause)
            return;

        // se comprueba si hay obstáculos
        if (Time.unscaledTime >= _nextCheck)
            UpdateOcclusion();

        // se modifica progresivamente el volumen
        float blend = Mathf.Clamp01(Time.deltaTime * _smoothingSpeed);
        _audioSource.volume = Mathf.Lerp(
            _audioSource.volume,                // valor actual
            _originalVolume * _targetVolume,    // valor objetivo
            blend
        );
    }

    private void OnDisable()
    {
        if (_audioSource != null)
            _audioSource.volume = _originalVolume;
    }
    #endregion

    #region Occlusion
    // Actualiza la oclusión
    public void RefreshImmediately()
    {
        if (_audioSource == null)
            return;

        UpdateOcclusion();
        _audioSource.volume = _originalVolume * _targetVolume;
    }

    // Calcula los valores del sonido según la distancia y los obstáculos
    private void UpdateOcclusion()
    {
        _nextCheck = Time.unscaledTime + _checkInterval;    // siguiente comprobación

        // si no se ha asignado un receptor, se busca la cámara en 1a persona del jugador
        if (_listener == null && Camera.main != null)
            _listener = Camera.main.transform;
        // si no lo encuentra, sale
        if (_listener == null)
        {
            _targetVolume = _clearVolumen;
            return;
        }

        // se comprueba la distancia
        Vector3 origin = transform.position;        // emisor
        Vector3 destination = _listener.position;   // receptor
        float distance = Vector3.Distance(origin, destination);
        // en caso de que el emisor y el receptor estén demasiado lejos, sale
        if (distance > _maxDistanceVolume)
        {
            _targetVolume = 0f;
            return;
        }

        // se comprueban los obstáculos
        bool blocked = Physics.Linecast(
            origin,
            destination,
            _occlusionLayer,
            QueryTriggerInteraction.Ignore);

        _targetVolume = blocked ? _blockedVolumen : _clearVolumen;
    }
    #endregion
}
