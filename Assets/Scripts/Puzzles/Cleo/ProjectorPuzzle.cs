using UnityEngine;
using UnityEngine.Events;
using System.Collections;

[DisallowMultipleComponent]

// Clase que gestiona la colocación del proyector en el trípode, y después, de la diapositiva
// en el proyector.
public class ProjectorPuzzle : MonoBehaviour
{
    #region Variables
    [Header("References")]
    [SerializeField] private PlayerHands _hands;
    [SerializeField] private GameObject _projector;
    [SerializeField] private Transform _projectorPoint;

    [Header("Projector slide")]
    [SerializeField] private GameObject _slide;
    [SerializeField] private Transform _slidePoint;  // punto donde se coloca la diapositiva inicialmente
    [SerializeField] private Transform _slideInsertedPoint;  // punto donde termina colocada
    [SerializeField, Min(0.01f)] private float _slideInsertionDuration = 0.4f;  // duración de su "animación"
    [SerializeField] private InteractableItem _projectorInteractable; // componente interactuable del proyector
    [SerializeField] private Collider _projectorInteractionCollider;  // collider del proyector
    [SerializeField] private string _interactionLayerName = "Interactable";

    [Header("Projection")]
    [SerializeField] private ProjectionCloth _cloth;        // lona
    [SerializeField] private GameObject _projectedImage;    // imagen que se proyecta
    [SerializeField] private Light _projectorLight;         // foco de luz del proyector
    [SerializeField] private GameObject _lightBeam;         // haz de luz

    [Header("Feedback")]
    [SerializeField] private GameObject _glow;  // brillo/destello del trípode
    [SerializeField] private UnityEvent _onPlaced = new UnityEvent();   // qué ocurre cuando se coloca el proyector
    [SerializeField] private UnityEvent _onSlideInserted = new UnityEvent(); // qué ocurre cuando se inserta la diapositiva

    [Header("Audio")]
    [SerializeField] private SoundEmitter3D _projectorSound;

    [Header("Tripod clue")]
    [SerializeField] private CluePanelUI _cluePanel;
    [SerializeField] private string _tripodClue = "A projector could fit here."; // pista
    [SerializeField, Min(0.5f)] private float _clueDuration = 4f;  // tiempo para leerla

    private InteractableItem _tripodInteractable;   // componente interactuable del trípode

    private bool _isPlaced;         // indica si se ha colocado el proyector en el trípode
    private bool _isInsertingSlide; // indica si la diapositiva se está insertando
    private bool _isSlideInserted;  // indica si ya se ha insertado la diapositiva
    private bool _isOn;             // indica si el proyector está encendido
    private int _interactionLayer;  // capa de los objetos interactuables
    #endregion

    #region Unity
    private void Awake()
    {
        _interactionLayer = LayerMask.NameToLayer(_interactionLayerName);
        _tripodInteractable = GetComponent<InteractableItem>();

        // comprobaciones
        if (_interactionLayer < 0)
        {
            Debug.LogError("[ProjectorPuzzle] No existe la capa indicada para interactuar con el proyector.", this);
            enabled = false;
            return;
        }

        if (_slideInsertedPoint.IsChildOf(_slide.transform))
        {
            Debug.LogError("[ProjectorPuzzle] El punto final no puede ser hijo de la diapositiva.", this);
            enabled = false;
        }

        // se apaga la luz del proyector hasta que se inserte la diapositiva
        if (_projectorLight != null && _lightBeam != null)
        {
            _projectorLight.enabled = false;
            _lightBeam.SetActive(false);
        }
        else
            Debug.LogWarning("[ProjectorPuzzle] Asigna el foco y el haz del proyector.", this);
    }

    private void OnEnable()
    {
        // suscripción al evento
        if (_cloth != null)
            _cloth.CoverChanged += UpdateProjection;
    }

    private void Start()
    {
        if (!enabled)
            return;

        // NO se puede usar el proyector para insertar la diapositiva hasta
        // que se coloque en el trípode
        _projectorInteractable.SetInteractionEnabled(false);

        UpdateProjection(_cloth.IsFullyCovered);

        // se activa el destello/brillo que da la pista del trípode
        if (_glow != null)
            _glow.SetActive(true);
    }

    private void OnDisable()
    {
        // desuscripción del evento
        if (_cloth != null)
            _cloth.CoverChanged -= UpdateProjection;
    }
    #endregion

    #region Tripod
    // Interacción del jugador con el trípode
    public void OnInteract()
    {
        if (!isActiveAndEnabled || _isPlaced || _interactionLayer < 0 || !_tripodInteractable.CanInteract)
            return;

        // si el proyector no está en ninguna mano, el jugador puede examinar el trípode 
        // y se muestra la pista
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
        // se desactiva la interacción del trípode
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
    #endregion

    #region Projector
    // Interacción del jugador con el proyector ya colocado
    public void OnProjectorInteract()
    {
        if (!isActiveAndEnabled || !_isPlaced || _isInsertingSlide
                || !_projectorInteractable.CanInteract)
            return;

        // una vez insertada, F enciende o apaga el proyector
        if (_isSlideInserted)
        {
            SetPower(!_isOn);
            return;
        }

        // si la diapositiva no está en ninguna mano, sale
        if (_hands.LeftItem != _slide && _hands.RightItem != _slide)
            return;

        // se intenta colocar la diapositiva en el hueco del proyector
        if (!_hands.TryTransferTo(_slide, _slidePoint))
            return;

        // si se coloca
        _isInsertingSlide = true;
        // ahora se desactiva la interacción con el proyector
        _projectorInteractable.SetInteractionEnabled(false);
        if (_projectorInteractable.InteractionOutline != null)
            _projectorInteractable.InteractionOutline.SetHighlighted(false);

        // se realiza la "animación" de la diapositiva
        StartCoroutine(InsertSlide());
    }

    // Corrutina que realiza la animación de la diapositiva, bajándola desde
    // el punto inicial al final
    private IEnumerator InsertSlide()
    {
        Vector3 startPosition = _slide.transform.localPosition;
        // se usan las coordenadas locales del punto
        Vector3 endPosition = _slidePoint.InverseTransformPoint(_slideInsertedPoint.position);

        float elapsed = 0f;

        // baja la diapositiva progresivamente
        while (elapsed < _slideInsertionDuration)
        {
            elapsed += Time.deltaTime;

            // se actualiza el progreso
            float progress = Mathf.Clamp01(elapsed / _slideInsertionDuration);

            // se comienza y termina el movimiento de forma suave
            progress = Mathf.SmoothStep(0f, 1f, progress);

            _slide.transform.localPosition = Vector3.Lerp(startPosition, endPosition, progress);

            yield return null;
        }

        _slide.transform.localPosition = endPosition;

        _isInsertingSlide = false;
        _isSlideInserted = true;

        // vuelve a permitir la interacción y enciende el proyector por primera vez
        _projectorInteractable.SetInteractionEnabled(true);
        SetPower(true);

        _onSlideInserted?.Invoke();
    }
    #endregion

    #region Auxiliar
    // Actualiza la imagen proyectada cuando el jugador cambia la lona
    private void UpdateProjection(bool isFullyCovered)
    {
        // solo se muestra con diapositiva, proyector encendido y lona completa
        if (_projectedImage != null)
            _projectedImage.SetActive(_isSlideInserted && _isOn && isFullyCovered);
    }

    // Enciende o apaga el proyector
    private void SetPower(bool on)
    {
        _isOn = on; // proyector encendido

        // se enciende la luz
        if (_projectorLight != null)
            _projectorLight.enabled = on;
        if (_lightBeam != null)
            _lightBeam.SetActive(on);

        // se reproduce o detiene el sonido del proyector
        if (_projectorSound != null)
        {
            if (on)
                _projectorSound.StartLoop();
            else
                _projectorSound.StopLoop();
        }

        // se actualiza el mensaje
        _projectorInteractable.SetInteractionPrompt(on ? "[F] Turn off" : "[F] Turn on");
        // y la imagen proyectada
        UpdateProjection(_cloth.IsFullyCovered);
    }
    #endregion
}
