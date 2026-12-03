using UnityEngine;

public class RotatingPainting : MonoBehaviour
{
    #region Variables
    [Header("Rotation")]
    [SerializeField] private float _openAngle = -14f;       // movimiento de la rotación
    [SerializeField] private float _rotationSeconds = 1f;  // duración de la rotación

    [Header("Interaction")]
    [SerializeField] private InteractableItem _paintingInteraction; // componente del cuadro
    [SerializeField] private GameObject _codePanel;     // gameobject del panel para el código

    private Quaternion _closedRotation; // rotación para devolver el cuadro a su posición
    private float _progress;       // 0 = cerrado, 1 = abierto
    private bool _shouldOpen;      // estado al que debe llegar el cuadro
    #endregion

    #region Unity
    private void Awake()
    {
        // se guarda la rotación inicial
        _closedRotation = transform.localRotation;

        if (_codePanel != null)
            _codePanel.SetActive(false);
    }

    private void Update()
    {
        // se comprueba que movimiento hay que realizar, si para mostrar el panel o ocultarlo
        float target = _shouldOpen ? 1f : 0f;

        _progress = Mathf.MoveTowards(_progress, target,
                        Time.deltaTime / Mathf.Max(0.01f, _rotationSeconds));
        // el cambio se realiza de manera progresiva 
        float smoothProgress = Mathf.SmoothStep(0f, 1f, _progress);

        // se añade un giro sobre el eje Z del pivote
        transform.localRotation = _closedRotation *
                            Quaternion.AngleAxis(_openAngle * smoothProgress, Vector3.forward);

        // se mantiene visible el panel hasta que el cuadro vuelva a su posición inicial
        if (!_shouldOpen && _progress <= 0f && _codePanel != null)
            _codePanel.SetActive(false);
    }
    #endregion

    #region Interaction
    public void TogglePainting()
    {
        // se comprueba si se mueve para mostrar el panel o vuelve a su posición inicial
        _shouldOpen = !_shouldOpen;

        // si hay que mostrar el panel
        if (_shouldOpen)
        {
            // se muestra el panel
            if (_codePanel != null)
                _codePanel.SetActive(true);
            // y se actualiza el mensaje de interacción del cuadro
            if (_paintingInteraction != null)
                _paintingInteraction.SetInteractionPrompt("[F] Put back");
        }
        else
        {
            if (_paintingInteraction != null)
                _paintingInteraction.SetInteractionPrompt("[F] Examine");
        }
    }

    /*
    // Indica si el cuadro ha terminado de moverse para mostrar el panel
    public bool IsOpen()
    {
        return _progress >= 1f;
    }

    // Indica si el cuadro se está moviendo
    public bool IsMoving()
    {
        float target = _shouldOpen ? 1f : 0f;
        return _progress != target;
    }
    */
    #endregion
}
