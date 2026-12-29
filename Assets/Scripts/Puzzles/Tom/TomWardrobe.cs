using UnityEngine;
using UnityEngine.AI;
using System.Collections;

[DisallowMultipleComponent]
[RequireComponent(typeof(InteractableItem))]

// Clase que gestiona el comportamiento de Tom dentro del armario, hasta que el jugador le encuentra.
public class TomWardrobe : MonoBehaviour
{
    private enum WardrobeState
    {
        Hiding,     // Tom está escondido y reacciona cuando un personaje entra en la sala
        Revealing,  // Tom reconoce a su padre, cuando el jugador interactúa con el armario
        Released    // Tom está fuera del armario, y el jugador ya puede darle la mano
    }

    #region Variables
    [Header("References")]
    [SerializeField] private RoomPresenceZone _room;
    [SerializeField] private Animator _animator;
    [SerializeField] private ChildCompanion _tom;
    [SerializeField] private Transform _tomExitPoint;

    [Header("Door")]
    [SerializeField, Min(0.01f)] private float _halfOpeningDuration = 0.6f; // tiempo para abrirse o cerrarse el armario
    [SerializeField] private bool _blockInteractionWhileGuardInside = true; // no se puede interactuar con el armario si el guardia está en la sala

    [Header("Hide Tom")]
    [SerializeField, Min(0.1f)] private float _hideDistance = 2f;

    [Header("Message")]
    [SerializeField] private CluePanelUI _cluePanel;
    [SerializeField] private string _recognitionMessage = "TOM: <i>*gasp*</i> D-Dad...?";

    [Header("Audio")]
    [SerializeField] private SoundEmitter3D _doorCloseSound;
    [SerializeField] private SoundEmitter3D _doorOpenSound;
    [SerializeField] private SoundEmitter3D _crySound;          // Tom llora
    [SerializeField] private SoundEmitter3D _recognitionVoice;  // Tom habla con el jugador
    [SerializeField, Min(0f)] private float _recognitionDuration = 1.5f;  // tiempo para abrir del todo el armario

    [Header("Exit")]
    [SerializeField, Min(0.01f)] private float _navMeshSampleDistance = 0.35f;

    // para poder identificar los estados mediantes valores enteros, en lugar de por su nombre
    private static readonly int OpeningHalfHash = Animator.StringToHash("Base Layer.OpeningHalf");
    private static readonly int OpeningFullHash = Animator.StringToHash("Base Layer.OpeningFull");

    // grados de apertura del armario
    private const float Closed = 0f;
    private const float HalfOpen = 0.5f;
    private const float FullyOpen = 1f;

    private InteractableItem _interaction;
    private NavMeshAgent _tomAgent;
    private InteractableItem _tomInteractable;

    private WardrobeState _state = WardrobeState.Hiding;
    private float _opening;
    private bool _crying;

    private bool _openingDoor;
    private bool _closingDoor;

    private Vector3 _tomHiddenPosition;
    private Quaternion _tomHiddenRotation;

    #endregion

    public bool IsTomHidden => _state == WardrobeState.Hiding;

    #region Unity
    private void Awake()
    {
        _interaction = GetComponent<InteractableItem>();

        if (_tom != null)
        {
            _tomAgent = _tom.GetComponent<NavMeshAgent>();
            _tomInteractable = _tom.GetComponent<InteractableItem>();
        }
    }

    private void Start()
    {
        if (_room == null || _tom == null || _tomExitPoint == null)
        {
            Debug.LogError("[TomWardrobe] Asigna las referencias necesarias en el Inspector.", this);
            _interaction.SetInteractionEnabled(false);
            enabled = false;
            return;
        }

        // Tom empieza dentro del armario
        _tomInteractable.SetInteractionEnabled(false);
        _tomAgent.enabled = false;
        _tomHiddenPosition = _tom.transform.position;
        _tomHiddenRotation = _tom.transform.rotation;

        // y se comprueba si inicialmente ya hay un personaje en la sala para determinar la animación
        // del armario y qué hace Tom
        bool occupied = _room.IsPlayerInside || _room.IsGuardInside;
        SetOpening(occupied ? Closed : HalfOpen);
        UpdateHiding();
    }

    private void Update()
    {
        if (_state == WardrobeState.Hiding)
            UpdateHiding();
        else if (_state == WardrobeState.Released)
            UpdateReleased();
    }

    private void OnDisable()
    {
        SetCrying(false);
    }
    #endregion

    #region Hiding
    // Actualiza el estado de Tom y el armario
    private void UpdateHiding()
    {
        // se comprueba si hay un personaje dentro de la sala
        bool playerInside = _room.IsPlayerInside;
        bool guardInside = _room.IsGuardInside;
        bool occupied = playerInside || guardInside;

        // se actualiza el armario (puerta abierta o cerrada)
        MoveDoor(occupied ? Closed : HalfOpen);
        // y el estado de Tom
        SetCrying(!occupied && Mathf.Approximately(_opening, HalfOpen));

        // finalmente, se actualiza la interacción con el armario, si sólo está el jugador dentro
        // de la sala se activa
        _interaction.SetInteractionEnabled(playerInside && Mathf.Approximately(_opening, Closed)
                                                && (!_blockInteractionWhileGuardInside || !guardInside));
    }

    // Comienza o detiene los lloros de Tom
    private void SetCrying(bool crying)
    {
        // en caso de pausa, sale
        if (crying && AudioListener.pause)
            return;

        // si ya está llorando, sale
        if (_crying == crying)
            return;

        _crying = crying;

        if (_crySound == null)
            return;

        if (crying)
            _crySound.StartLoop();
        else
            _crySound.StopLoop();
    }

    // Comprueba si Tom puede volver a esconderse
    private bool CanHideTom()
    {
        if (_tom == null || !_tom.gameObject.activeInHierarchy)
            return false;

        // se comprueba si el jugador está dentro de la sala 10
        if (!_room.IsPlayerInside)
            return false;

        // si el jugador lleva a Tom de la mano, puede esconderlo
        if (_tom.IsAccompanying)
            return true;

        // en caso contrario, Tom debe estar cerca del armario
        float distance = Vector3.Distance(
            _tom.transform.position,
            _tomExitPoint.position
        );

        return distance <= _hideDistance;
    }

    private void HideTom()
    {
        // se libera la mano del jugador si lleva a Tom de la mano
        _tom.ReleaseHand();

        _tomInteractable.SetInteractionEnabled(false);
        _tomAgent.enabled = false;

        // Tom vuelve a su posición del armario
        _tom.transform.SetPositionAndRotation(
            _tomHiddenPosition,
            _tomHiddenRotation
        );
        // y se restablece su estado
        _state = WardrobeState.Hiding;

        _interaction.SetInteractionEnabled(false);
        _interaction.SetInteractionPrompt("[F] Open");

        // Tom aún no debe llorar
        SetCrying(false);
    }
    #endregion

    #region Door
    // Abre o cierra la puerta del armario (animaciones)
    private void SetOpening(float opening)
    {
        _opening = Mathf.Clamp01(opening);

        // se abre a la mitad
        if (_opening <= HalfOpen)
        {
            float normalizedTime = _opening / HalfOpen;
            _animator.Play(OpeningHalfHash, 0, normalizedTime);
        }
        // se abre por completo
        else
        {
            float normalizedTime = (_opening - HalfOpen) / HalfOpen;
            _animator.Play(OpeningFullHash, 0, normalizedTime);
        }
    }

    // Actualiza el progreso de la animación de la puerta, ya que se controla su velocidad
    private void MoveDoor(float target)
    {
        // se comprueba si las puertas deben abrirse o cerrarse
        bool opening = target > _opening;
        bool closing = target < _opening;

        // si acaba de comenzar la apertura, se reproduce su sonido
        if (opening && !_openingDoor && _doorOpenSound != null)
            _doorOpenSound.Play();

        // o si acaba de comenzar el cierre, se reproduce su sonido
        if (closing && !_closingDoor && _doorCloseSound != null)
            _doorCloseSound.Play();

        _closingDoor = closing;

        float speed = HalfOpen / Mathf.Max(0.01f, _halfOpeningDuration);
        SetOpening(Mathf.MoveTowards(_opening, target, speed * Time.deltaTime));

        // se comprueba si la puerta sigue moviéndose
        bool moving = !Mathf.Approximately(_opening, target);

        _openingDoor = opening && moving;
        _closingDoor = closing && moving;
    }

    // Corrutina que espera a que se complete una animación por completo (apertura o cierre)
    private IEnumerator OpenTo(float target)
    {
        while (!Mathf.Approximately(_opening, target))
        {
            MoveDoor(target);
            yield return null;
        }

        SetOpening(target);
    }
    #endregion

    #region Interaction
    // Interacción del jugador con el armario
    public void OnInteract()
    {
        if (!isActiveAndEnabled || Time.timeScale <= 0f)
            return;

        if (!_room.IsPlayerInside)
            return;

        // si Tom está fuera, se intenta volver a esconder
        if (_state == WardrobeState.Released)
        {
            if (CanHideTom())
                HideTom();
            return;
        }

        // se comprueba si se puede abrir el armario
        if (_state != WardrobeState.Hiding)
            return;
        if (!Mathf.Approximately(_opening, Closed))
            return;
        if (_blockInteractionWhileGuardInside && _room.IsGuardInside)
            return;

        // se comprueba si hay un punto válido en el suelo (navmesh) para que Tom salga del armario
        NavMeshQueryFilter filter = new NavMeshQueryFilter
        {
            agentTypeID = _tomAgent.agentTypeID,
            areaMask = _tomAgent.areaMask
        };
        if (!NavMesh.SamplePosition(_tomExitPoint.position, out NavMeshHit hit,
                _navMeshSampleDistance, filter))
        {
            Debug.LogWarning("[TomWardrobe] TomExitPoint no está sobre el NavMesh.", this);
            return;
        }

        // una vez que Tom ha salido, se desactiva la interacción con el armario
        _state = WardrobeState.Revealing;
        _interaction.SetInteractionEnabled(false);
        if (_interaction.InteractionOutline != null)
            _interaction.InteractionOutline.SetHighlighted(false);

        SetCrying(false);
        StartCoroutine(Reveal(hit.position));
    }

    // Corrutina para la salida de Tom del armario
    private IEnumerator Reveal(Vector3 exitPosition)
    {
        // primero Tom abre la puerta a la mitad
        yield return OpenTo(HalfOpen);

        // reconoce a su padre y habla
        if (_recognitionVoice != null)
            _recognitionVoice.Play();

        // se muestra el mensaje de Tom
        if (_cluePanel != null)
            _cluePanel.ShowTemporaryClue(_recognitionMessage, _recognitionDuration);

        yield return new WaitForSeconds(_recognitionDuration);

        // abre completamente la puerta
        yield return OpenTo(FullyOpen);

        // y aparece directamente en el suelo
        if (!TryMoveTomToGround(exitPosition))
        {
            _state = WardrobeState.Hiding;
            yield break;
        }

        // Tom se gira hacia su padre
        yield return _tom.TurnToFace(_room.Player);
        // y el jugador ya puede darle la mano
        _tomInteractable.SetInteractionEnabled(true);

        _state = WardrobeState.Released;

        _interaction.SetInteractionPrompt("[F] Hide Tom");
    }

    private bool TryMoveTomToGround(Vector3 exitPosition)
    {
        // se guardan la posición, rotación iniciales de Tom
        Vector3 previousPosition = _tom.transform.position;
        Quaternion previousRotation = _tom.transform.rotation;

        // se mueve a Tom
        _tomAgent.enabled = false;
        _tom.transform.SetPositionAndRotation(
            exitPosition,
            _tomExitPoint.rotation);
        _tomAgent.enabled = true;

        // si Tom (su agente) no ha podido colocarse en el NavMesh del suelo, se vuelve
        // a poner dentro del armario
        if (!_tomAgent.isOnNavMesh)
        {
            _tomAgent.enabled = false;
            _tom.transform.SetPositionAndRotation(
                previousPosition,
                previousRotation);
            Debug.LogWarning("[TomWardrobe] No se ha podido situar a Tom sobre el NavMesh.", this);
            return false;
        }

        _tomAgent.isStopped = true;
        _tomAgent.ResetPath();

        return true;
    }

    // Activa o desactiva la interacción con el armario
    private void UpdateReleased()
    {
        // Tom se puede volver a esconder
        _interaction.SetInteractionEnabled(CanHideTom());
    }
    #endregion
}
