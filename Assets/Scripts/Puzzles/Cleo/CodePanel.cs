using UnityEngine;
using UnityEngine.Events;
using TMPro;
using System.Collections;

// Clase que gestiona el funcionamiento del panel para introducir el código y abrir el pasadizo.
public class CodePanel : MonoBehaviour
{
    #region Variables
    private const int CodeLength = 4;   // números de cifras del código

    [Header("Panel")]
    [SerializeField] private GameObject _panel;        // panel con botones en el canvas
    [SerializeField] private TMP_Text _codeDisplay;    // ventanita donde se muestran los números pulsados

    [Header("Visual feedback")]
    [SerializeField] private GameObject _normalScreen;      // color normal de la ventanita
    [SerializeField] private GameObject _incorrectScreen;   // color rojo
    [SerializeField] private GameObject _correctScreen;     // color verde
    [SerializeField] private float _correctScreenSeconds = 0.8f; // se deja un momento antes de cerrar el panel con el código correcto

    [Header("Code")]
    [SerializeField] private string _correctCode = "5110";  // código numérico correcto
    [SerializeField] private SecretDoorSensor _secretDoorSensor;

    [Header("Player controls")]
    [SerializeField] private Behaviour[] _playerInputComponents;  // para desactivarlos, como en la pausa

    [Header("Events")]
    [SerializeField] private UnityEvent _onPanelOpened = new UnityEvent();
    [SerializeField] private UnityEvent _onPanelClosed = new UnityEvent();
    [SerializeField] private UnityEvent _onCodeAccepted = new UnityEvent();

    private string _enteredCode = "";   // cifras que lleva introducidas hasta el momento
    private bool _isOpen;               // indica si se está mostrando el panel de código
    private bool _isSolved;             // indica si ya se ha resuelto, para no volver a mostrarlo
    private bool _successPending;       // indica si se está esperando para mostrar el feedback

    private bool[] _previousComponentStates;    // para devolver al jugador sus controles
    private CursorLockMode _previousCursorLock; // para capturar/liberar el cursor
    private bool _previousCursorVisible;        // para mostrar/ocultar el cursor
    private Coroutine _successCoroutine;        // corrutina para mostrar el feedback de código correcto
    #endregion

    public bool IsOpen => _isOpen;

    private void Awake()
    {
        if (_panel != null)
            _panel.SetActive(false);

        // se limpian el código y el feedback
        UpdateCodeDisplay();
        ShowFeedback(_normalScreen);
    }

    #region Public
    // Muestra el panel del canvas al interactuar con el panel en la pared
    public void OpenPanel()
    {
        if (_panel == null || _isOpen || _isSolved) return;

        _isOpen = true;
        _enteredCode = "";  // se eliminan las cifras introducidas anteriormente
        _successPending = false;

        // se guarda el estado del cursor
        _previousCursorLock = Cursor.lockState;
        _previousCursorVisible = Cursor.visible;

        // se bloquean los controles
        DisablePlayerInput();

        // se libera el cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // se actualiza la información
        _panel.SetActive(true);
        UpdateCodeDisplay();
        ShowFeedback(_normalScreen);
        
        _onPanelOpened.Invoke();
    }

    // Oculta el panel del canvas al salir
    public void ClosePanel()
    {
        if (!_isOpen) return;

        _isOpen = false;
        _panel.SetActive(false);

        // se restablecen los controles del jugador
        RestorePlayerInput();

        Cursor.lockState = _previousCursorLock;
        Cursor.visible = _previousCursorVisible;

        _onPanelClosed.Invoke();
    }

    // Registra la cifra en función del botón pulsado por el jugador
    public void PressDigit(int digit)
    {
        // no se pueden introducir números fuera del rango
        if (!_isOpen || _successPending || digit < 0 || digit > 9) return;
        // y no se puede superar el límite de cifras
        if (_enteredCode.Length >= CodeLength) return;

        // se añade la cifra al código
        _enteredCode += digit.ToString();
        UpdateCodeDisplay();
        ShowFeedback(_normalScreen);

        // en caso de haber introducido las 4 cifras, se comprueba el código
        if (_enteredCode.Length == CodeLength)
        {
            CheckCode();
        }
    }

    // Elimina la última cifra que se ha introducido
    public void DeleteLastDigit()
    {
        if (!_isOpen || _successPending || _enteredCode.Length == 0)    return;

        // se elimina
        _enteredCode = _enteredCode.Substring(0, _enteredCode.Length - 1);
        // y se actualiza la información
        UpdateCodeDisplay();
        ShowFeedback(_normalScreen);
    }
    #endregion

    // Comprueba si el código introducido en el panel es el correcto
    private void CheckCode()
    {
        if (_enteredCode != _correctCode)
        {
            ShowFeedback(_incorrectScreen);
            return;
        }

        // se marca el puzzle como resuelto
        _isSolved = true;
        // y se desbloque la puerta secreta   
        _secretDoorSensor.Unlock();
        _successPending = true;

        // se muestra el feedback durante un momento
        ShowFeedback(_correctScreen);
        _successCoroutine = StartCoroutine(CloseAfterSuccess());
    }

    // Corrutina para la cuenta atrás
    private IEnumerator CloseAfterSuccess()
    {
        yield return new WaitForSecondsRealtime(_correctScreenSeconds);

        _successCoroutine = null;
        ClosePanel();
        _onCodeAccepted.Invoke();
    }

    // Actualiza los números introducidos en la ventanita
    private void UpdateCodeDisplay()
    {
        if (_codeDisplay != null)
            _codeDisplay.text = _enteredCode;
    }

    // Actualiza el mensaje que muestra el feedback al introducir el código
    private void ShowFeedback(GameObject activeScreen)
    {
        if (activeScreen == null || _normalScreen == null || _incorrectScreen == null
                || _correctScreen == null)
        {
            Debug.Log("[CodePanel] No hay gameobjects que mostrar para el feedback del código.");
            return;
        }

        // se muestra la ventanita que corresponda
        _normalScreen.SetActive(activeScreen == _normalScreen);
        _incorrectScreen.SetActive(activeScreen == _incorrectScreen);
        _correctScreen.SetActive(activeScreen == _correctScreen);
    }

    #region Player
    // Desactiva los controles del jugador
    private void DisablePlayerInput()
    {
        if (_playerInputComponents == null)
        {
            Debug.Log("[CodePanel] Asigna los componentes del jugador en el Inspector.");
            return;
        }

        _previousComponentStates = new bool[_playerInputComponents.Length];
        // se guarda el estado de los componentes
        for (int i = 0; i < _playerInputComponents.Length; i++)
        {
            Behaviour component = _playerInputComponents[i];

            if (component == null || component == this) continue;

            _previousComponentStates[i] = component.enabled;
            component.enabled = false;
        }
    }

    // Restablece los controles del jugador
    private void RestorePlayerInput()
    {
        if (_playerInputComponents == null || _previousComponentStates == null)
        {
            Debug.Log("[CodePanel] No hay componentes que restaurar para el jugador.");
            return;
        }

        // devuelve su estado a los componentes
        for (int i = 0; i < _playerInputComponents.Length; i++)
        {
            Behaviour component = _playerInputComponents[i];

            if (component == null || component == this) continue;

            component.enabled = _previousComponentStates[i];

        }
    }
    #endregion
}
