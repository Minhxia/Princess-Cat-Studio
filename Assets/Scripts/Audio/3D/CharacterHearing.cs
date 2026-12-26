using UnityEngine;

[DisallowMultipleComponent]

// Clase que determina si un personaje es capaz de detectar un ruido y almacenar la posición
// desde la que se ha producido. Recibe los avisos de ruido.
// Esta clase se aplica a los ENEMIGOS, NO al jugador!
public class CharacterHearing : MonoBehaviour
{
    #region Variables
    [Header("Listener")]
    [SerializeField, Range(0f, 2f)] private float _hearingSensitivity = 1f; // multiplicador
    /* Sensibilidad     Resultado
            0           no detecta ruidos
            0.5         detecta hasta la mitad del alcance dado
            1           mantiente el alcance dado
            2           detecta hasta el doble del alcance dado
    */
    // punto desde el que se comprueba si hay obstáculos (desde la cabeza, por ejemplo)
    [SerializeField] private Transform _hearingPoint;

    [Header("Obstacles")]
    [SerializeField] private LayerMask _soundObstaclesLayer;
    // cuánto se reduce el alcance si hay obstáculos
    [SerializeField, Range(0f, 1f)] private float _blockedRadiusMultiplier = 0.35f;
    
    private NoiseEvent _lastHeardNoise; // último ruido detectado
    private bool _hasHeardNoise;        // indica si hay un aviso de ruido por procesar
    #endregion

    public NoiseEvent LastHeardNoise => _lastHeardNoise;
    public bool HasHeardNoise => _hasHeardNoise;

    #region Events
    // Suscripción del personaje al sistema de ruido
    private void OnEnable()
    {
        NoiseEvent.NoiseSystem.OnNoiseEmited += HearNoise;
    }
    // Desuscripción del personaje al sistema de ruido
    private void OnDisable()
    {
        NoiseEvent.NoiseSystem.OnNoiseEmited -= HearNoise;
    }
    #endregion

    #region Noise
    // Indica que el último aviso por ruido ya se ha procesado
    public void ClearHeardNoise()
    {
        _hasHeardNoise = false;
    }

    // Comprueba el ruido
    private void HearNoise(NoiseEvent noise)
    {
        if (noise.Radius <= 0f || noise.Loudness <= 0f)
            return;

        // se ignoran los sonidos propios, incluido cuando la fuente está en un objeto hijo
        if (noise.ASource != null && (noise.ASource == gameObject || noise.ASource.transform.IsChildOf(transform)))
            return;

        // se utiliza la posición del punto de escucha (como decía antes, desde la cabeza por ejemplo)
        Vector3 earPosition = _hearingPoint != null ? _hearingPoint.position : transform.position + Vector3.up;

        // se calcula la distancia entre el personaje y el ruido, en este caso no se usa la posición
        // del punto de escucha por si el personaje es demasiado alto y no detecta al jugador ni aunque
        // lo tenga delante (como pasaría con el golem)
        float distance = Vector3.Distance(transform.position, noise.Position);
        // y el alcance de éste en función de la sensibilidad del personaje
        float efectiveRadius = noise.Radius * _hearingSensitivity;

        // si el ruido está demasiado lejos, sale
        if (efectiveRadius <= 0f || distance > efectiveRadius)
            return;

        // se comprueba si hay un obstáculos entre el personaje y el ruido
        bool blocked = Physics.Linecast(
            earPosition,            // punto de escucha
            noise.Position,         // punto desde donde se ha producido el ruido
            _soundObstaclesLayer,
            QueryTriggerInteraction.Ignore
        );

        // en caso de que haya un obstáculo, se reduce el alcance
        if (blocked)
            efectiveRadius *= _blockedRadiusMultiplier;
        // y se vuelve a comprobar la distancia, porque quizás por ese obstáculo, ya no oye el ruido
        if (distance > efectiveRadius)
            return;

        // si finalmente el ruido sí se detecta, se registra (ya es la máquina de estados del personaje
        // la encargada de responder al ruido)
        _lastHeardNoise = noise;
        _hasHeardNoise = true;
    }
    #endregion
}
