using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]

// Clase que gestiona las partículas de luz cuando el monstruo consume una fuente de luz.
public class LightAbsorptionEffect : MonoBehaviour
{
    #region Variables
    [Header("Configuration")]
    [SerializeField] private Transform[] _absorptionPoints; // receptores, caras del monstruo
    [SerializeField, Min(0.05f)] private float _travelTime = 0.9f;
    [SerializeField, Min(0.01f)] private float _arrivalDistance = 0.03f;

    private ParticleSystem _particleSystem;
    private ParticleSystem.Particle[] _particles;
    private LightSourceMarker _source;  // emisor, fuente de luz

    private float _initialLightIntensity;
    private float _initialEmissionRate;
    private Color _initialParticleColor;
    #endregion

    private void Awake()
    {
        _particleSystem = GetComponent<ParticleSystem>();
        // se reserva memoria para las partículas
        _particles = new ParticleSystem.Particle[_particleSystem.main.maxParticles];

        // se guarda la emisión original
        _initialEmissionRate = _particleSystem.emission.rateOverTime.constant;

        Stop();
    }

    private void LateUpdate()
    {
        if (_source == null || !_source.IsActive)
        {
            if (_particleSystem.isPlaying)
                Stop();

            return;
        }

        // se selecciona el punto de absorción más cercano
        Transform target = GetClosestAbsorptionPoint(transform.position);
        if (target == null)
        {
            Stop();
            return;
        }

        Vector3 destination = target.position;

        // se ajusta la velocidad según la distancia
        float distance = Vector3.Distance(transform.position, destination);
        float speed = Mathf.Max(0.1f, distance / _travelTime);

        // se calcula proporción de intensidad luminosa restante
        float remainingFraction = Mathf.Clamp01(
            _source.Light.intensity / _initialLightIntensity
        );

        // se reduce la cantidad de partículas emitidas
        ParticleSystem.EmissionModule emission = _particleSystem.emission;
        emission.rateOverTime = _initialEmissionRate * remainingFraction;

        // y también se reduce progresivamente su opacidad
        Color particleColor = _initialParticleColor;
        particleColor.a *= remainingFraction;

        ParticleSystem.MainModule main = _particleSystem.main;
        main.startColor = particleColor;

        // se obtienen las partículas activas
        int count = _particleSystem.GetParticles(_particles);

        for (int i = 0; i < count; i++)
        {
            _particles[i].startColor = particleColor;

            // se mueve cada partícula hacia el monstruo
            _particles[i].position = Vector3.MoveTowards(
                _particles[i].position,
                destination,
                speed * Time.deltaTime
            );

            // al alcanzar el monstruo, desaparecen
            if (Vector3.Distance(_particles[i].position, destination) <= _arrivalDistance)
            {
                _particles[i].remainingLifetime = -1f; // al ser = -1 se eliminan inmediatamente
            }
        }

        _particleSystem.SetParticles(_particles, count);
    }

    #region Auxiliar
    // Sitúa el emisor en la luz, adapta su color e inicia el efecto
    public void Play(LightSourceMarker source)
    {
        if (source == null || !source.IsActive || _absorptionPoints == null
                || _absorptionPoints.Length == 0)
            return;

        if (GetClosestAbsorptionPoint(source.EmissionPosition) == null)
            return;

        Stop();

        _source = source;
        transform.position = source.EmissionPosition;

        // se almacena la intensidad inicial de la luz
        _initialLightIntensity = Mathf.Max(source.Light.intensity, 0.0001f);
        // y se almacena el color inicial de las partículas
        _initialParticleColor = Color.Lerp(
            Color.white,
            source.Light.color,
            0.65f
        );

        // se adapta el color de las partículas al color de la luz
        ParticleSystem.MainModule main = _particleSystem.main;
        main.startColor = _initialParticleColor;

        // se recupera la tasa de emisión original
        ParticleSystem.EmissionModule emission = _particleSystem.emission;
        emission.rateOverTime = _initialEmissionRate;

        _particleSystem.Play();
    }

    // Selecciona el punto más cercano hacia el que dirigir las partículas
    private Transform GetClosestAbsorptionPoint(Vector3 sourcePosition)
    {
        Transform closest = null;
        float minDistance = float.PositiveInfinity;

        foreach (Transform point in _absorptionPoints)
        {
            if (point == null)
                continue;

            float distance = (point.position - sourcePosition).sqrMagnitude;

            if (distance < minDistance)
            {
                minDistance = distance;
                closest = point;
            }
        }

        return closest;
    }

    // Detiene y elimina las partículas restantes
    public void Stop()
    {
        _source = null;
        _particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
    #endregion
}
