using UnityEngine;
using UnityEngine.Events;
using UnityEngine.AI;

// Clase que gestiona la colocación de la escalera sobre la estatua y después, la interacción
// para que Layla baje.
public class LadderPuzzle : MonoBehaviour
{
    #region Variables
    [Header("References")]
    [SerializeField] private PlayerHands _hands;
    [SerializeField] private GameObject _ladder;
    [SerializeField] private Transform _ladderPoint; // posición y rotación de la escalera sobre la estatua
    [SerializeField] private Collider _placementCollider; // collider que detecta dónde colocarla

    [Header("Ladder")]
    [SerializeField] private InteractableItem _ladderInteractable;
    [SerializeField] private string _interactionLayerName = "Interactable";
    [SerializeField] private Collider _ladderInteractionCollider;

    [Header("Layla")]
    [SerializeField] private ChildCompanion _layla;
    [SerializeField] private Transform _laylaGroundPoint;   // punto a los pies de la escalera
    [SerializeField, Min(0.1f)] private float _groundSampleDistance = 0.5f; // para el NavMesh
    [SerializeField] private Transform _laylaLookTarget;
    [SerializeField, Min(0.01f)] private float _lookTurnDuration = 0.6f;
    [SerializeField, Min(0f)] private float _lookHoldDuration = 1f;
    [SerializeField] private string _introMessage = "LAYLA: Dad! I'm up here!";
    [SerializeField] private UnityEvent _onLaylaIntroduced = new UnityEvent();
    [SerializeField] private UnityEvent _onLaylaAscended = new UnityEvent();
    [SerializeField, Min(0.1f)] private float _hideDistance = 2f;

    [Header("Feedback")]
    [SerializeField] private GameObject _glow;
    [SerializeField] private UnityEvent _onPlaced = new UnityEvent();
    [SerializeField] private UnityEvent _onLaylaDescended = new UnityEvent();

    [Header("Clue")]
    [SerializeField] private CluePanelUI _cluePanel;
    [SerializeField] private string _ladderClue = "I need a ladder to get Layla down.";
    [SerializeField, Min(0.5f)] private float _clueDuration = 2.5f;

    private InteractableItem _placementInteractable;    // punto de colocación de la escalera
    private InteractableItem _laylaInteractable;
    private NavMeshAgent _laylaAgent;
    private int _interactionLayer;

    private bool _isPlaced;         // indica si se ha colocado la escalera
    private bool _hasIntroduced;    // indica si Layla ya ha hablado con su padre
    private bool _hasDescended;     // indica si Layla ya ha bajado

    private Vector3 _laylaHiddenPosition;
    private Quaternion _laylaHiddenRotation;
    #endregion

    #region Unity
    private void Awake()
    {
        _interactionLayer = LayerMask.NameToLayer(_interactionLayerName);
        _placementInteractable = GetComponent<InteractableItem>();

        if (_ladderPoint == null || _placementCollider == null || _laylaGroundPoint == null)
        {
            Debug.LogError("[LadderPuzzle] Revisa las asignaciones en el Inspector.", this);
            enabled = false;
            return;
        }

        // Layla
        _laylaAgent = _layla.GetComponent<NavMeshAgent>();  // para el movimiento
        _laylaInteractable = _layla.GetComponent<InteractableItem>();   // para darle la mano

        if (_ladderPoint.IsChildOf(_ladder.transform) || _laylaGroundPoint.IsChildOf(_layla.transform))
        {
            Debug.LogError("[LadderPuzzle] Revisa las referencias de Layla en el Inspector.", this);
            enabled = false;
        }
    }

    private void Start()
    {
        // NO se puede interactuar con la escalera (solo recogerla), mientras no se
        // coloque en el punto correspondiente
        _ladderInteractable.SetInteractionEnabled(false);

        _laylaInteractable.SetInteractionEnabled(false);
        _laylaAgent.enabled = false;

        // se guarda la posición y rotación de Layla sobre la estatua
        _laylaHiddenPosition = _layla.transform.position;
        _laylaHiddenRotation = _layla.transform.rotation;

        // se activa el destello/brillo que da la pista sobre dónde colocar la escalera
        if (_glow != null)
            _glow.SetActive(true);
    }

    private void Update()
    {
        // si la escalera está colocada y Layla está en el suelo,
        // se comprueba si puede volver a esconderse
        if (_isPlaced && _hasDescended)
            _ladderInteractable.SetInteractionEnabled(CanHideLayla());
    }
    #endregion

    #region Ladder
    // Interacción del jugador con el punto de colocación de la escalera
    public void OnInteract()
    {
        if (!isActiveAndEnabled || _isPlaced || !_placementInteractable.CanInteract)
            return;

        // primero se comprueba si el jugador tiene la escalera
        if (_hands.LeftItem != _ladder && _hands.RightItem != _ladder)
        {
            // si no la tiene, se muestra la pista
            if (_cluePanel != null)
                _cluePanel.ShowTemporaryClue(_ladderClue, _clueDuration);

            return;
        }

        // se comprueba si el jugador está demasiado cerca y si es así, se le impide colocar la escalera
        if (!_hands.CanPlaceLargeItemAt(_ladder, _ladderPoint))
        {
            if (_cluePanel != null)
                _cluePanel.ShowTemporaryClue("Move back a little.", 2f);

            return;
        }

        // se intenta colocar la escalera en el punto
        if (!_hands.TryTransferTo(_ladder, _ladderPoint))
            return;

        _isPlaced = true;

        // se desactiva ese punto
        _placementInteractable.SetInteractionEnabled(false);
        _placementCollider.enabled = false;
        // su contorno
        if (_placementInteractable.InteractionOutline != null)
            _placementInteractable.InteractionOutline.SetHighlighted(false);
        // y su destello
        if (_glow != null)
            _glow.SetActive(false);

        // al transferir la escalera al punto, se desactivan sus colliders
        // por ello, se vuelven a habilitar para que se pueda interactuar
        // fácilmente con la escalera
        /*foreach (BoxCollider box in _ladder.GetComponentsInChildren<BoxCollider>())
        {
            if (box.isTrigger)
                continue;

            box.gameObject.layer = _interactionLayer;
            box.enabled = true;
        }*/

        // se habilita únicamente el collider central
        _ladderInteractionCollider.gameObject.layer = _interactionLayer;
        _ladderInteractionCollider.enabled = true;

        // y se muestra el mensaje de ayudarla
        _ladderInteractable.SetInteractionPrompt("[F] Help Layla down");
        _ladderInteractable.SetInteractionEnabled(true);

        _onPlaced?.Invoke();
    }

    // Interacción del jugador con la escalera una vez colocada
    public void OnLadderInteract()
    {
        if (!isActiveAndEnabled || !_isPlaced || !_ladderInteractable.CanInteract)
            return;

        // si Layla está en el suelo, se intenta volver a esconder
        if (_hasDescended)
        {
            if (CanHideLayla())
                HideLayla();

            return;
        }

        // se comprueba si Layla tiene un punto válido para bajar
        if (!TryMoveLaylaToGround())
            return;

        _hasDescended = true;
        _hasIntroduced = true;

        // se actualiza la interacción con la escalera
        _ladderInteractable.SetInteractionPrompt("[F] Help Layla back up");

        // el jugador ya le puede dar la mano a Layla
        _laylaInteractable.SetInteractionEnabled(true);

        _onLaylaDescended?.Invoke();
    }
    #endregion

    #region Layla
    // Comprueba si Layla puede bajar desde la estatua a un punto válido del suelo
    private bool TryMoveLaylaToGround()
    {
        NavMeshQueryFilter filter = new NavMeshQueryFilter
        {
            agentTypeID = _laylaAgent.agentTypeID,
            areaMask = _laylaAgent.areaMask
        };

        // se busca una posición válida dado el margen
        if (!NavMesh.SamplePosition(_laylaGroundPoint.position,
            out NavMeshHit hit, _groundSampleDistance, filter))
        {
            Debug.LogWarning("[LadderPuzzle] El punto de bajada no está cerca del NavMesh.", this);
            return false;
        }
        // y se guarda su posición/rotación originales por si acaso
        Vector3 previousPosition = _layla.transform.position;
        Quaternion previousRotation = _layla.transform.rotation;

        // se mueve a Layla
        _laylaAgent.enabled = false;
        _layla.transform.SetPositionAndRotation(hit.position, _laylaGroundPoint.rotation);
        _laylaAgent.enabled = true;

        // si Layla (su agente) no ha podido colocarse en el NavMesh del suelo, se vuelve
        // a poner sobre la estatua
        if (!_laylaAgent.isOnNavMesh)
        {
            _laylaAgent.enabled = false;
            _layla.transform.SetPositionAndRotation(previousPosition, previousRotation);
            Debug.LogWarning("[LadderPuzzle] No se ha podido situar a Layla sobre el NavMesh.", this);
            return false;
        }

        // finalmente, finaliza el puzzle :D
        _laylaAgent.isStopped = true;
        return true;
    }

    // Inicia la presentación de Layla la primera vez que el jugador entra en la sala donde se encuentra
    public void TryIntroduceLayla(FirstPersonCameraController cameraController)
    {
        // si la secuencia ya se ha ejecutado, sale
        if (!isActiveAndEnabled || _hasIntroduced || _hasDescended || cameraController == null)
            return;

        // se intenta orientar la cámara hacia Layla
        if (!cameraController.TryFocusOn(_laylaLookTarget, _lookTurnDuration, _lookHoldDuration))
            return;

        _hasIntroduced = true;

        // se muestra el diálogo
        if (_cluePanel != null)
        {
            _cluePanel.ShowTemporaryClue(_introMessage, _lookTurnDuration + _lookHoldDuration);
        }
        // y se reproduce la voz de Layla
        _onLaylaIntroduced?.Invoke();
    }

    // Comprueba si Layla puede volver a esconderse
    private bool CanHideLayla()
    {
        if (_layla == null || !_layla.gameObject.activeInHierarchy)
            return false;

        // si el jugador lleva a Layla de la mano, puede ayudarla a subir
        if (_hands.IsAccompanying(_layla))
            return true;

        // en caso contrario, Layla debe estar cerca de la escalera
        float distance = Vector3.Distance(
            _layla.transform.position,
            _laylaGroundPoint.position
        );

        return distance <= _hideDistance;
    }

    // Devuelve a Layla a su escondite sobre la estatua
    private void HideLayla()
    {
        // se libera la mano del jugador si lleva a Layla de la mano
        _layla.ReleaseHand();

        _laylaInteractable.SetInteractionEnabled(false);
        _laylaAgent.enabled = false;

        // Layla vuelve a su posición sobre la estatua
        _layla.transform.SetPositionAndRotation(
            _laylaHiddenPosition,
            _laylaHiddenRotation
        );

        _hasDescended = false;

        // se restablece la interacción con la escalera
        _ladderInteractable.SetInteractionPrompt("[F] Help Layla down");
        _ladderInteractable.SetInteractionEnabled(true);

        _onLaylaAscended?.Invoke();
    }
    #endregion
}
