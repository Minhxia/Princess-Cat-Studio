using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]

// Clase que gestiona la colocación del proyector en el trípode, y después, de la diapositiva
// en el proyector.,
public class ProjectorPuzzle : MonoBehaviour
{
    #region Variables
    [Header("References")]
    [SerializeField] private PlayerHands _hands;
    [SerializeField] private GameObject _projector;
    [SerializeField] private Transform _projectorPoint;

    [Header("Projector slide")]
    [SerializeField] private GameObject _slide;
    [SerializeField] private Transform _slidePoint;
    [SerializeField] private InteractableItem _projectorInteractable;
    [SerializeField] private Collider _projectorInteractionCollider;
    [SerializeField] private string _interactionLayerName = "Interactable";

    [Header("Feedback")]
    [SerializeField] private GameObject _glow;  // brillo/destello del trípode
    [SerializeField] private UnityEvent _onPlaced = new UnityEvent();   // qué ocurre cuando se coloca el proyector
    [SerializeField] private UnityEvent _onSlideInserted = new UnityEvent(); // qué ocurre cuando se inserta la diapositiva

    [Header("Tripod clue")]
    [SerializeField] private CluePanelUI _cluePanel;
    [SerializeField] private string _tripodClue = "A projector could fit here."; // pista
    [SerializeField, Min(0.5f)] private float _clueDuration = 4f;  // tiempo para leerla

    private InteractableItem _tripodInteractable;

    private bool _isPlaced;         // indica si se ha colocado el proyector en el trípode
    private bool _isSlideInserted;  // indica si se ha insertado la diapositiva
    private int _interactionLayer;  // capa de los objetos interactuables
    #endregion

    private void Awake()
    {
        _interactionLayer = LayerMask.NameToLayer(_interactionLayerName);
        _tripodInteractable = GetComponent<InteractableItem>();

        if (_interactionLayer < 0)
            Debug.LogError("[ProjectorPuzzle] No existe la capa indicada para interactuar con el proyector.", this);
    }

    private void Start()
    {
        if (!enabled)
            return;

        // se activa el destello/brillo que da la pista del trípode
        if (_glow != null)
            _glow.SetActive(true);
    }

    // Interacción del jugador con el trípode
    public void OnInteract()
    {
        if (!isActiveAndEnabled || _isPlaced || _interactionLayer < 0 || !_tripodInteractable.CanInteract)
            return;

        // si el proyector no está en ninguna mano, se muestra la pista
        if (_hands.LeftItem != _projector && _hands.RightItem != _projector)
        {
            if (_cluePanel != null)
                _cluePanel.ShowTemporaryClue(_tripodClue, _clueDuration);

            return;
        }

        // se intenta colocar el proyector en el punto correspondiente
        if (!_hands.TryTransferTo(_projector, _projectorPoint))
            return;

        // si se coloca
        _isPlaced = true;
        // ahora, se desactiva la interacción del trípode
        _tripodInteractable.SetInteractionEnabled(false);
        // su contorno
        if (_tripodInteractable.InteractionOutline != null)
            _tripodInteractable.InteractionOutline.SetHighlighted(false);
        // y su destello
        if (_glow != null)
            _glow.SetActive(false);

        // al "transferir" el proyector al trípode, se desactivan sus colliders
        // por ello, se habilita uno de ellos para que se puede interactuar con
        // el proyector
        _projectorInteractionCollider.gameObject.layer = _interactionLayer;
        _projectorInteractionCollider.enabled = true;
        _projectorInteractable.SetInteractionEnabled(true);
        // para algún sonido, por ejemplo, cuando se coloque
        _onPlaced?.Invoke();
    }

    // Interacción del jugador con el proyector
    public void OnProjectorInteract()
    {
        if (!isActiveAndEnabled || !_isPlaced || _isSlideInserted || !_projectorInteractable.CanInteract)
            return;

        // si la diapositiva no está en ninguna mano, sale
        if (_hands.LeftItem != _slide && _hands.RightItem != _slide)
            return;

        // se intenta colocar la diapositiva en el hueco del proyector
        if (!_hands.TryTransferTo(_slide, _slidePoint))
            return;

        // si se coloca
        _isSlideInserted = true;
        // ahora se desactiva la interacción con el proyector
        _projectorInteractable.SetInteractionEnabled(false);
        if (_projectorInteractable.InteractionOutline != null)
            _projectorInteractable.InteractionOutline.SetHighlighted(false);

        // para que se muestre la proyección con la pista
        _onSlideInserted?.Invoke();
    }
}
