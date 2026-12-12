using UnityEngine;

// Clase que gestiona la apertura/cierre de los cajones del escritorio de la garita
// cuando el jugador interactúa con ellos.
public class DrawerInteraction : MonoBehaviour
{
    #region Variables
    // representa a cada cajón
    [System.Serializable]
    private class Drawer
    {
        public InteractableItem interactable;
        public GameObject[] drawerObjects;
    }

    [Header("Drawers")]
    [SerializeField] private Drawer[] _drawers = new Drawer[3];

    [Header("Interaction prompts")]
    [SerializeField] private string _openPrompt = "[F] Open drawer";
    [SerializeField] private string _closePrompt = "[F] Close drawer";
    private Animator _animator;
    // parámetro de cada cajón
    private static readonly string[] OpenParameters =
    {
        "Drawer1Open",
        "Drawer2Open",
        "Drawer3Open"
    };
    // estados de cada cajón
    private bool[] _isOpen;
    private bool[] _isMoving;
    #endregion

    // comprueba si el índice del cajón es correcto
    private bool IsValidIndex(int index) => index >= 0 && index < _drawers.Length;

    #region Unity
    private void Awake()
    {
        _animator = GetComponent<Animator>();

        for (int i = 0; i < _drawers.Length; i++)
        {
            if (_drawers[i] == null || _drawers[i].interactable == null)
            {
                Debug.LogError("[DrawerInteraction] Revisa las referencias del cajón: " + (i + 1), this);
                enabled = false;
                return;
            }
        }

        _isOpen = new bool[_drawers.Length];
        _isMoving = new bool[_drawers.Length];
    }

    private void Start()
    {
        if (!enabled)
            return;

        // se inicializan todos los cajones
        for (int i = 0; i < _drawers.Length; i++)
        {
            _animator.SetBool(OpenParameters[i], false);
            _drawers[i].interactable.SetInteractionPrompt(_openPrompt);
            SetDrawerObjectsActive(i, false);
        }
    }
    #endregion

    #region Animation
    // Controla la interacción del jugador con cada cajón
    public void OnInteract(int index)
    {
        if (!isActiveAndEnabled || !IsValidIndex(index) || _isMoving[index])
            return;

        // se indica que está realizando una animación
        _isMoving[index] = true;
        _drawers[index].interactable.SetInteractionEnabled(false);

        // si el cajón está cerrado y se va a abrir, se activan los objetos
        // que estén dentro
        if (!_isOpen[index])
            SetDrawerObjectsActive(index, true);

        _animator.SetBool(OpenParameters[index], !_isOpen[index]);

        _animator.SetBool(OpenParameters[index], !_isOpen[index]);

        Debug.Log(
            $"Cajón {index}: {OpenParameters[index]} = " +
            $"{_animator.GetBool(OpenParameters[index])}. " +
            $"Controller: {_animator.runtimeAnimatorController.name}",
            this);
    }

    // Termina de abrirse
    public void OnOpenFinished(int index)
    {
        if (IsValidIndex(index) && _isMoving[index] && _animator.GetBool(OpenParameters[index]))
        {
            FinishMovement(index, true);
        }
    }

    // Termina de cerrarse
    public void OnCloseFinished(int index)
    {
        if (IsValidIndex(index) && _isMoving[index] && !_animator.GetBool(OpenParameters[index]))
        {
            FinishMovement(index, false);
        }
    }

    // Indica que la animación de apertura/cierre ha terminado
    private void FinishMovement(int index, bool open)
    {
        _isOpen[index] = open;
        _isMoving[index] = false;

        // se actualiza el mensaje
        _drawers[index].interactable.SetInteractionPrompt(open ? _closePrompt : _openPrompt);
        _drawers[index].interactable.SetInteractionEnabled(true);

        // si se ha cerrado el cajón, se desactivan los objetos que estén dentro
        if (!open)
            SetDrawerObjectsActive(index, false);
        
        Debug.Log(
    $"Cajón {index + 1}: {(open ? "abierto" : "cerrado")}. " +
    $"Interactuable activo: {_drawers[index].interactable.gameObject.activeInHierarchy}",
    this);
    }
    #endregion

    #region Setters
    // Activa/desactiva los objetos del armario
    private void SetDrawerObjectsActive(int index, bool active)
    {
        GameObject[] objects = _drawers[index].drawerObjects;

        // si la lista está vacía, sale
        if (objects == null)
            return;

        foreach (GameObject item in objects)
        {
            if (item != null)
                item.SetActive(active);
        }
    }
    #endregion
}
