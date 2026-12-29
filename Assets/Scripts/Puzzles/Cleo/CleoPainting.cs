using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using UnityEngine.Events;

[DisallowMultipleComponent]

// Clase que controla la salida de Cleo de debajo del cuadro donde está escondida.
public class CleoPainting : MonoBehaviour
{
    #region Variables
    private enum PaintingState
    {
        Hiding,     // Cleo está escondida detrás del cuadro
        Revealing,  // Cleo está saliendo
        Released,   // Cleo está fuera, y el jugador le puede dar la mano
        Returning   // Cleo está volviendo a esconderse
    }

    [Header("References")]
    [SerializeField] private ChildCompanion _cleo;
    [SerializeField] private Transform _cleoExitPoint;
    [SerializeField] private Transform _father;         // jugador
    [SerializeField] private CluePanelUI _cluePanel;

    [Header("Hide Cleo")]
    [SerializeField, Min(0.1f)] private float _hideDistance = 2f;

    [Header("Message")]
    [SerializeField] private string _message = "CLEO: Daddy...?";
    [SerializeField, Min(0.1f)] private float _messageDuration = 2f;
    [SerializeField] private UnityEvent _onDialogue = new UnityEvent();

    [Header("Exit")]
    [SerializeField, Min(0.01f)] private float _navMeshSampleDistance = 0.35f;
    [SerializeField, Min(0.1f)] private float _maxExitTime = 8f;

    private InteractableItem _paintingInteraction;
    private NavMeshAgent _cleoAgent;
    private NavMeshPath _exitPath;
    private CapsuleCollider _cleoInteractionCollider;

    private PaintingState _state = PaintingState.Hiding;

    private Vector3 _cleoHiddenPosition;
    private Quaternion _cleoHiddenRotation;
    private string _originalPrompt;
    #endregion

    #region Unity
    private void Awake()
    {
        _paintingInteraction = GetComponent<InteractableItem>();

        if (_cleo == null)
        {
            Debug.LogError("[CleoPainting] Asigna a Cleo en el Inspector.", this);
            return;
        }

        // componentes necesarios de Cleo
        _cleoAgent = _cleo.GetComponent<NavMeshAgent>();
        _cleoInteractionCollider = _cleo.GetComponent<CapsuleCollider>();
        _exitPath = new NavMeshPath();

        // mientras esté escondida, no se puede interactuar con ella
        if (_cleoInteractionCollider != null)
            _cleoInteractionCollider.enabled = false;

        // se guarda la posición y rotación de Cleo dentro de su escondite
        _cleoHiddenPosition = _cleo.transform.position;
        _cleoHiddenPosition.y = 0f;
        _cleoHiddenRotation = _cleo.transform.rotation;

        // se guarda el mensaje original de interacción
        _originalPrompt = _paintingInteraction.InteractionPrompt;
    }

    private void Update()
    {
        if (_state == PaintingState.Released)
            _paintingInteraction.SetInteractionEnabled(CanHideCleo());
    }
    #endregion

    #region Interaction
    // Interacción del jugador con el cuadro
    public void OnInteract()
    {
        if (!isActiveAndEnabled || Time.timeScale <= 0f
        || !_paintingInteraction.CanInteract)
            return;

        if (!_cleo.gameObject.activeInHierarchy)
            return;

        // se comprueba si Cleo ya está desplazándose
        if (_state == PaintingState.Revealing || _state == PaintingState.Returning)
            return;

        // se determina si Cleo debe salir o volver a esconderse
        bool returning = _state == PaintingState.Released;

        if (returning && !CanHideCleo())
            return;

        // se elige el punto al que debe desplazarse
        Vector3 destination = returning
            ? _cleoHiddenPosition
            : _cleoExitPoint.position;

        if (!TryCalculatePath(destination))
            return;

        // se desactiva la interacción con el cuadro
        _paintingInteraction.SetInteractionEnabled(false);

        if (_paintingInteraction.InteractionOutline != null)
            _paintingInteraction.InteractionOutline.SetHighlighted(false);

        // si vuelve a esconderse, se libera la mano del jugador
        if (returning)
            _cleo.ReleaseHand();

        // mientras se desplaza, no se puede interactuar con Cleo
        _cleoInteractionCollider.enabled = false;

        _state = returning
            ? PaintingState.Returning
            : PaintingState.Revealing;

        StartCoroutine(MoveCleo(returning));

    }

    // Corrutina para la salida o el regreso de Cleo a su escondite
    private IEnumerator MoveCleo(bool returning)
    {
        // Cleo habla con su padre cuando sale del escondite
        if (!returning)
        {
            if (_cluePanel != null)
                _cluePanel.ShowTemporaryClue(_message, _messageDuration);

            // se reproduce su voz
            _onDialogue?.Invoke();

            yield return new WaitForSeconds(_messageDuration);
        }

        Vector3 previousPosition = _cleo.transform.position;
        Quaternion previousRotation = _cleo.transform.rotation;

        // se asigna el camino calculado
        if (!_cleoAgent.isOnNavMesh || !_cleoAgent.SetPath(_exitPath))
        {
            FinishMovement(!returning);
            yield break;
        }

        _cleoAgent.isStopped = false;
        float elapsed = 0f;

        // se espera un frame para actualizar la distancia restante
        yield return null;

        // Cleo comienza a desplazarse
        while (_cleoAgent.isOnNavMesh && elapsed < _maxExitTime)
        {
            float arrivalDistance = Mathf.Max(
                _cleoAgent.stoppingDistance + 0.05f, 0.1f);

            // se comprueba si ha llegado a su destino
            if (!_cleoAgent.pathPending &&
                _cleoAgent.remainingDistance <= arrivalDistance)
                break;

            // se comprueba si ha perdido el camino
            if (!_cleoAgent.pathPending &&
                (!_cleoAgent.hasPath ||
                 _cleoAgent.pathStatus != NavMeshPathStatus.PathComplete))
                break;

            elapsed += Time.deltaTime;
            yield return null;
        }

        // se comprueba si Cleo ha llegado a su destino
        bool arrived = _cleoAgent.isOnNavMesh &&
            !_cleoAgent.pathPending &&
            _cleoAgent.remainingDistance <=
            Mathf.Max(_cleoAgent.stoppingDistance + 0.05f, 0.1f);

        // se detiene su movimiento
        if (_cleoAgent.isOnNavMesh)
        {
            _cleoAgent.isStopped = true;
            _cleoAgent.ResetPath();
        }

        // si no ha llegado, se intenta recuperar su posición anterior
        if (!arrived)
        {
            bool restored = _cleoAgent.isOnNavMesh &&
                            _cleoAgent.Warp(previousPosition);

            if (restored)
                _cleo.transform.rotation = previousRotation;

            FinishMovement(restored && !returning);
            yield break;
        }

        // se recupera su rotación original al esconderse
        if (returning)
            _cleo.transform.rotation = _cleoHiddenRotation;
        else
            yield return _cleo.TurnToFace(_father);

        FinishMovement(returning);
    }
    #endregion

    #region Cleo
    // Comprueba si Cleo puede volver a esconderse
    private bool CanHideCleo()
    {
        if (_cleo == null || !_cleo.gameObject.activeInHierarchy)
            return false;

        // si el jugador lleva a Cleo de la mano, puede esconderla
        if (_cleo.IsAccompanying)
            return true;

        // en caso contrario, Cleo debe estar cerca del cuadro
        float distance = Vector3.Distance(
            _cleo.transform.position,
            _cleoExitPoint.position
        );

        return distance <= _hideDistance;
    }

    // Comprueba si Cleo puede llegar al punto indicado
    private bool TryCalculatePath(Vector3 destination)
    {
        if (!_cleoAgent.isOnNavMesh)
            return false;

        NavMeshQueryFilter filter = new NavMeshQueryFilter
        {
            agentTypeID = _cleoAgent.agentTypeID,
            areaMask = _cleoAgent.areaMask
        };

        // se busca un punto navegable
        if (!NavMesh.SamplePosition(destination, out NavMeshHit hit, _navMeshSampleDistance, filter))
            return false;

        // se calcula la ruta hasta el destino
        return _cleoAgent.CalculatePath(hit.position, _exitPath)
                && _exitPath.status == NavMeshPathStatus.PathComplete;
    }

    // Restablece la interacción una vez finalizado el desplazamiento
    private void FinishMovement(bool hidden)
    {
        _state = hidden ? PaintingState.Hiding : PaintingState.Released;

        // solo se le puede dar la mano cuando está fuera
        _cleoInteractionCollider.enabled = !hidden;

        // se actualiza el mensaje de interacción con el cuadro
        _paintingInteraction.SetInteractionPrompt(hidden ? _originalPrompt : "[F] Hide Cleo");

        _paintingInteraction.SetInteractionEnabled(hidden || CanHideCleo());
    }
    #endregion
}
