using UnityEngine;

[RequireComponent(typeof(Animator))]

// Clase que gestiona la apertura/cierre del armario de la garita cuando el jugador
// interactúa con él.
public class ClosetInteraction : MonoBehaviour
{
    #region Variables

    [Header("References")]
    [SerializeField] private InteractableItem _bodyInteractable;    // armario entero
    [SerializeField] private InteractableItem[] _doorInteractables; // solo puertas
    [SerializeField] private GameObject[] _closetObjects;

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

        if (_animator.runtimeAnimatorController == null)
        {
            Debug.LogError("[ClosetInteraction] Asigna un AnimatorController.", this);
            enabled = false;
            return;
        }
    }

    private void Start()
    {
        if (!enabled)
            return;

        _animator.SetBool("IsOpen", false);

        // el armario muestra el mensaje de apertura
        _bodyInteractable.SetInteractionPrompt(_openPrompt);
        // y las puertas, el mensaje de cierre
        foreach (InteractableItem door in _doorInteractables)
        {
            if (door != null)
                door.SetInteractionPrompt(_closePrompt);
        }

        // se comprueba con qué interactúa el jugador
        UpdateInteractionTargets();

        // se desactivan los objetos que están dentro del armario
        SetClosetObjectsActive(false);
    }
    #endregion

    #region Animation
    // Controla la interacción del jugador con el armario
    public void OnInteract()
    {
        if (!isActiveAndEnabled || _isMoving)
            return;

        // se indica que está realizando una animación
        _isMoving = true;
        UpdateInteractionTargets();

        // si el armario está cerrado y se va a abrir, se activan los objetos
        // que estén dentro
        if (!_isOpen)
            SetClosetObjectsActive(true);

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

        // se actualiza con qué interactúa el jugador
        UpdateInteractionTargets();

        // si se ha cerrado el armario, se desactivan los objetos que estén dentro
        if (!open)
            SetClosetObjectsActive(false);
    }
    #endregion

    #region Auxiliar
    // Activa/desactiva los objetos del armario
    private void SetClosetObjectsActive(bool active)
    {
        foreach (GameObject item in _closetObjects)
        {
            if (item != null && item.transform.IsChildOf(transform))
                item.SetActive(active);
        }
    }

    // Activa/desactiva la interacción con todo el armario y/o con las puertas
    private void UpdateInteractionTargets()
    {
        // sólo se puede interactuar con el "cuerpo" del armario para abrirlo 
        if (_bodyInteractable != null)
            _bodyInteractable.SetInteractionPrompt(_openPrompt);
        _bodyInteractable.SetInteractionEnabled(!_isOpen && !_isMoving);

        // se puede interactuar con las puertas del armario tanto para abrirlo como para cerrarlo
        foreach (InteractableItem door in _doorInteractables)
        {
            if (door != null)
            {
                door.SetInteractionPrompt(_isOpen ? _closePrompt : _openPrompt);
                door.SetInteractionEnabled(!_isMoving);
            }
        }
    }
    #endregion
}
