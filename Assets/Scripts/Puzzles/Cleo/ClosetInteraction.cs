using UnityEngine;

[RequireComponent(typeof(Animator))]

// Clase que gestiona la apertura/cierre del armario de la garita cuando el jugador
// interactúa con él.
public class ClosetInteraction : MonoBehaviour
{
    #region Variables

    [Header("References")]
    [SerializeField] private InteractableItem _interactable;
    [SerializeField] private PickupOutline _openOutline;    // contorno de las puertas al estar abierto
    [SerializeField] private PickupOutline _closedOutline;  // contorno del armario al estar cerrado

    [Header("Interaction prompts")]
    [SerializeField] private string _openPrompt = "[F] Open closet";
    [SerializeField] private string _closePrompt = "[F] Close closet";

    private Animator _animator;
    private bool _isOpen;
    private bool _isMoving;     // indica si está en mitad de una animación, para no interrumpirla
    #endregion

    #region Unity
    private void Awake()
    {
        _animator = GetComponent<Animator>();
        //_interactable = GetComponent<InteractableItem>();

        if (_interactable == null || _animator.runtimeAnimatorController == null)
        {
            Debug.LogError("[ClosetInteraction] Asigna InteractableItem y AnimatorController.", this);
            enabled = false;
        }
    }

    private void Start()
    {
        if (!enabled)
            return;

        _animator.SetBool("IsOpen", false);
        _interactable.SetInteractionPrompt(_openPrompt);
        // se muestra el contorno del armario iluminado
        _interactable.SetInteractionOutline(_closedOutline);
    }
    #endregion

    #region Animation
    // Controla la interacción del jugador con el armario
    public void OnInteract()
    {
        if (!isActiveAndEnabled || _isMoving || !_interactable.CanInteract)
            return;

        // se indica que está realizando una animación
        _isMoving = true;
        _interactable.SetInteractionEnabled(false);
        _animator.SetBool("IsOpen", !_isOpen);
    }

    // Termina de abrirse
    public void OnOpenFinished()
    {
        if (_isMoving && _animator.GetBool("IsOpen"))
            FinishMovement(true);
    }

    // Termina de cerrarse
    public void OnCloseFinished()
    {
        if (_isMoving && !_animator.GetBool("IsOpen"))
            FinishMovement(false);
    }

    // Indica que la animación de apertura/cierre ha terminado
    private void FinishMovement(bool open)
    {
        _isOpen = open;
        _isMoving = false;

        // se muestra el mensaje correspondiente
        _interactable.SetInteractionPrompt(_isOpen ? _closePrompt : _openPrompt);
        // se activa el contorno en función de si está abierto o cerrado
        _interactable.SetInteractionOutline(_isOpen ? _openOutline : _closedOutline);
        // y se permite una nueva interacción
        _interactable.SetInteractionEnabled(true);
    }
    #endregion
}
