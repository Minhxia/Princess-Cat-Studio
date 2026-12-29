using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource), typeof(SoundEmitter3D))]

// Clase que gestiona la "propagación" de los lloros de Tom por la zona de arqueología hasta la sala 10.
public class TomCryPropagation : MonoBehaviour
{
    #region Variables
    [Header("References")]
    [SerializeField] private Transform _player;
    [SerializeField] private Transform _destination;            // destino (entrada de la sala 10)
    [SerializeField] private NavMeshAgent _navigationAgent;
    [SerializeField] private RoomPresenceZone[] _audibleRooms;  // salas en las que se pueden escuchar los lloros

    [Header("Position")]
    [SerializeField, Min(0.1f)] private float _leadDistance = 4f;   // distancia por delante del jugador
    [SerializeField, Min(0f)] private float _emitterHeight = 1.5f;  // altura respecto al NavMesh
    [SerializeField, Min(0.1f)] private float _positionSpeed = 12f; // velocidad a la que se desplaza

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)] private float _minVolume = 0.1f;    // volumen mínimo dentro de la zona
    [SerializeField, Range(0f, 1f)] private float _maxVolume = 0.5f;    // volumen máximo al llegar al destino
    [SerializeField, Min(0.1f)] private float _volumeDistance = 20f;    // distancia a partir de la que se empieza a aumentar el volumen
    [SerializeField, Min(0.01f)] private float _volumeChangeSpeed = 2f; // velocidad a la que se modifica el volumen

    [Header("NavMesh")]
    [SerializeField, Min(0.01f)] private float _sampleDistance = 0.75f;    // distancia máxima para buscar un punto sobre el NavMesh
    [SerializeField, Min(0.05f)] private float _pathUpdateInterval = 0.2f; // cada cuánto se vuelve a calcular la ruta
    [SerializeField] private bool _drawPath;  // indica si se muestra la ruta en la escena

    private AudioSource _audioSource;
    private NavMeshPath _path;      // camino desde el jugador hasta la entrada de la sala 10
    private float _nextPathUpdate;  // momento en el que toca volver a calcular la ruta

    private Vector3 _targetPosition;  // posición a la que debe llegar el emisor
    private float _targetVolume;      // volumen según la distancia restante
    private bool _hasValidPath;       // indica si se ha encontrado un camino completo
    private bool _hasPosition;        // indica si ya se ha colocado el emisor
    #endregion

    #region Unity
    private void Awake()
    {
        if (_player == null || _destination == null || _navigationAgent == null || _audibleRooms == null
                || _audibleRooms.Length == 0)
        {
            Debug.LogError("[TomCryPropagation] Asigna todas las referencias en el Inspector.", this);
            enabled = false;
        }

        _audioSource = GetComponent<AudioSource>();
        _audioSource.volume = 0f;

        // se crea el camino que se reutilizará para los cálculos de la ruta
        _path = new NavMeshPath();
    }

    private void Update()
    {
        // si el audio está pausado, sale
        if (AudioListener.pause)
            return;

        // si Tom no está llorando o el jugador está fuera de las salas
        if (!_audioSource.isPlaying || !IsPlayerInsideAudibleRoom())
        {
            // se resetea el estado
            _hasValidPath = false;
            _hasPosition = false;
            _nextPathUpdate = 0f;
            // y se reduce el volumen a 0
            ChangeVolume(0f);
            return;
        }

        // se comprueba si ha pasado el intervalo de tiempo establecido
        if (Time.time >= _nextPathUpdate)
        {
            _nextPathUpdate = Time.time + _pathUpdateInterval;
            // se intenta calcular la nueva posición y volumen del emisor
            _hasValidPath = TryUpdatePropagation();
        }

        // si no se ha encontrado una ruta válida, se reduce el volumen a 0 y sale
        if (!_hasValidPath)
        {
            ChangeVolume(0f);
            return;
        }

        // si todavía no se ha colocado el emisor al iniciar la propagación,
        // se coloca directamente en su posición
        if (!_hasPosition)
        {
            transform.position = _targetPosition;
            _hasPosition = true;
        }
        else
        {
            // si ya estaba colocado, se va desplazando hacia la nueva posición
            transform.position = Vector3.MoveTowards(
                transform.position,     // origen
                _targetPosition,        // destino
                _positionSpeed * Time.deltaTime
            );
        }

        // finalmente, se modifica progresivamente el volumen
        ChangeVolume(_targetVolume);
    }

    private void OnDisable()
    {
        if (_audioSource != null)
            _audioSource.volume = 0f;
    }
    #endregion



    #region NavMesh
    // Intenta calcular un camino desde el jugador hasta la entrada de la sala 10,
    // y calcula la posición y el volumen del emisor
    private bool TryUpdatePropagation()
    {
        NavMeshQueryFilter filter = new NavMeshQueryFilter
        {
            agentTypeID = _navigationAgent.agentTypeID,
            areaMask = _navigationAgent.areaMask
        };

        // se buscan puntos navegables cerca del jugador (origen) y al destino,
        // si no se encuentra alguno, sale
        if (!NavMesh.SamplePosition(_player.position, out NavMeshHit origin, _sampleDistance, filter)
                || !NavMesh.SamplePosition(_destination.position, out NavMeshHit destination, _sampleDistance, filter))
            return false;

        // se calcula la ruta entre ambos puntos, si no existe o no es completa, sale
        if (!NavMesh.CalculatePath(origin.position, destination.position, filter, _path)
                || _path.status != NavMeshPathStatus.PathComplete)
            return false;

        // se obtienen los puntos que forman la ruta
        Vector3[] corners = _path.corners;
        // si no hay ningún punto, no se puede calcular la posición del emisor
        if (corners == null || corners.Length == 0)
            return false;

        // se calcula la longitud total del camino hasta el destino
        float pathLength = GetPathLength(corners);

        // se indica a qué distancia por delante del jugador debe estar el emisor,
        // si el destino está más cerca, no se permite que el emisor lo sobrepase
        float distanceAlongPath = Mathf.Min(_leadDistance, pathLength);

        // se obtiene el punto correspondiente a esa distancia, siguiendo la ruta
        Vector3 soundPoint = GetPointAlongPath(corners, distanceAlongPath);

        // se eleva el emisor para que los lloros no se oigan por el suelo
        _targetPosition = soundPoint + Vector3.up * _emitterHeight;

        // se calcula la distancia que le queda al emisor para llegar a la sala 10
        float remainingDistance = pathLength - distanceAlongPath;
        float proximity = 1f - Mathf.InverseLerp(
            0f, _volumeDistance, remainingDistance);

        // se obtiene el volumen para ese punto, manteniéndolo entre el mínimo y el máximo
        _targetVolume = Mathf.Lerp(_minVolume, _maxVolume, proximity);

        // para debug
        if (_drawPath)
        {
            for (int i = 1; i < corners.Length; i++)
                Debug.DrawLine(corners[i - 1], corners[i],
                    Color.cyan, _pathUpdateInterval);

            Debug.DrawLine(soundPoint, _targetPosition,
                Color.yellow, _pathUpdateInterval);
        }

        return true;
    }

    // Calcula la longitud total de una ruta
    private float GetPathLength(Vector3[] corners)
    {
        float length = 0f;

        for (int i = 1; i < corners.Length; i++)
            length += Vector3.Distance(corners[i - 1], corners[i]);

        return length;
    }

    // Obtiene el punto de una ruta situado a una distancia determinada desde su origen
    private Vector3 GetPointAlongPath(Vector3[] corners, float distance)
    {
        for (int i = 1; i < corners.Length; i++)
        {
            // se obtiene el punto inicial y final del segmento
            Vector3 start = corners[i - 1];
            Vector3 end = corners[i];
            // y su longitud
            float segmentLength = Vector3.Distance(start, end);

            if (segmentLength <= 0.001f)
                continue;

            // si la distancia restante cabe dentro del segmento, se interpola
            if (distance <= segmentLength)
                return Vector3.Lerp(start, end, distance / segmentLength);

            // si no, se resta la longitud ya recorrida
            distance -= segmentLength;
        }

        // finalmente, se devuelve el punto final
        return corners[corners.Length - 1];
    }
    #endregion

    #region Auxiliar
    // Comprueba si el jugador se encuentra en alguna de las salas desde las que se pueden escuchar
    // los lloros de Tom
    private bool IsPlayerInsideAudibleRoom()
    {
        foreach (RoomPresenceZone room in _audibleRooms)
        {
            // si el jugador está dentro de alguna de ellas
            if (room != null && room.IsPlayerInside)
                return true;
        }

        return false;
    }

    // Modifica progresivamente el volumen hasta alcanzar el valor correspondiente
    private void ChangeVolume(float target)
    {
        _audioSource.volume = Mathf.MoveTowards(
            _audioSource.volume,    // inicial
            target,                 // final
            _volumeChangeSpeed * Time.deltaTime
        );
    }
    #endregion
}
