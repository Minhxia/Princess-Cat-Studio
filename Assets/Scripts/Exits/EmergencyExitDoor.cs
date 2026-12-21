using UnityEngine;

[RequireComponent(typeof(Animator), typeof(BoxCollider), typeof(Rigidbody))]

// Clase que gestiona la apertura de las puertas de salida.
public class EmergencyExitDoor : MonoBehaviour
{
    #region Variables
    [SerializeField] private GameManager _gameManager;
    [SerializeField] private Collider _playerCollider;

    private Animator _animator;
    private bool _wantsOpen;
    private bool _fullyOpen;
    private bool _isUnlocked;
    private bool _playerInside;
    #endregion

    public bool IsFullyOpen => _fullyOpen;  // indica si la puerta está abierta por completo
    public bool IsUnlocked => _isUnlocked;  // indica si la puerta está desbloqueada


    private void Awake()
    {
        // se guardan las referencias
        _animator = GetComponent<Animator>();
        _animator.SetBool("Open", false);

        BoxCollider approachTrigger = GetComponent<BoxCollider>();
        approachTrigger.isTrigger = true;

        Rigidbody body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    #region Triggers
    // Apertura de la puerta cuando el jugador está dentro del collider
    private void OnTriggerEnter(Collider other)
    {
        if (other != _playerCollider)
            return;

        _playerInside = true;

        TryOpenForPlayer();
    }

    // Cierre de la puerta cuando el jugador sale del collider
    private void OnTriggerExit(Collider other)
    {
        if (other != _playerCollider)
            return;

        _playerInside = false;

        SetOpen(false);
    }
    #endregion

    // Comprueba si se puede abrir la puerta
    private void TryOpenForPlayer()
    {
        if (_playerInside && _gameManager != null
            && _gameManager.IsPlaying && _isUnlocked)
        {
            SetOpen(true);
        }
    }

    // Abre la puerta
    private void SetOpen(bool open)
    {
        if (_wantsOpen == open)
            return;

        _wantsOpen = open;

        if (!open)
            _fullyOpen = false;

        _animator.SetBool("Open", open);
    }

    // Desbloquea la puerta para siempre (solo una cada vez)
    public bool Unlock()
    {
        if (!isActiveAndEnabled || _gameManager == null
            || !_gameManager.IsPlaying)
            return false;

        if (_isUnlocked)
            return true;

        _isUnlocked = true;
        // si el jugador ya está dentro del trigger, se abre directamente
        TryOpenForPlayer();

        Debug.Log("[EmergencyExitDoor] Puerta de emergencia desbloqueada.", this);
        return true;
    }

    #region Events
    // Evento de animación para el final del clip de apertura
    public void OnFinishedOpening()
    {
        _fullyOpen = _wantsOpen && _isUnlocked;
    }

    // Evento de animación para el final del clip de cierre
    public void OnFinishedClosing()
    {
        _fullyOpen = false;
    }
    #endregion
}
