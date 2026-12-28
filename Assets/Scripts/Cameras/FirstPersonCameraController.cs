using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

[DisallowMultipleComponent]

// Orden de ejecución del script:
[DefaultExecutionOrder(-1)] // para evitar que el script de las manos lea el fotograma anterior

[RequireComponent(typeof(CharacterController))]
// Clase que controla la cámara en primera persona, con head bob
public class FirstPersonCameraController : MonoBehaviour
{
    #region Variables
    [Header("Camera")]
    [SerializeField] private Transform _firstPersonCamera;
    [SerializeField, Range(0.5f, 0.9f)] private float _eyeHeightRatio = 0.8f;

    [Header("Look")]
    [SerializeField] private float _mouseSensitivity = 0.1f;
    [SerializeField, Range(0f, 90f)] private float _maxLookUpAngle = 80f;
    [SerializeField, Range(0f, 90f)] private float _maxLookDownAngle = 87f;

    [Header("Head Bob")]
    [SerializeField] private float _walkBobFrequency = 1.6f;
    [SerializeField] private float _walkBobAmplitude = 0.02f;
    [SerializeField] private float _runBobFrequency = 2.6f;
    [SerializeField] private float _runBobAmplitude = 0.035f;
    [SerializeField] private float _runSpeedThreshold = 4.5f;
    [SerializeField] private float _bobReturnSpeed = 0.15f;

    private float _bobPhase;
    private float _bobOffset;

    private CharacterController _characterController;
    private float _verticalAngle;

    private bool _waitingForCaptureClickRelease = true;
    private bool _isPaused;

    private Coroutine _focusRoutine;

    public bool CanUseHandObjects { get; private set; }

    // indica si la cámara está orientándose automáticamente
    public bool IsFocusing => _focusRoutine != null;
    #endregion

    #region Unity
    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();

#if !UNITY_EDITOR && UNITY_WEBGL
            // se sincroniza el estado del cursor en Unity con el del navegador, es decir,
            // si el cursor se desbloquea en el navegador al pulsar ESC, se desbloquea también en Unity
            WebGLInput.stickyCursorLock = false;
#endif
        Camera cam = _firstPersonCamera.GetComponent<Camera>();

        Debug.Log("Cámara encontrada: " + (cam != null));

        if (cam != null)
        {
            Debug.Log("Cámara activa: " + cam.enabled);
            Debug.Log("GameObject activo: " + cam.gameObject.activeInHierarchy);
            Debug.Log("Render Texture: " + cam.targetTexture);
            Debug.Log("Target Display: " + cam.targetDisplay);
        }

        UnlockCursor();
    }

    private void Update()
    {
        // si el menú de pausa está abierto, sale
        if (_isPaused)
            return;

        // mientras la cámara se orienta automáticamente, se ignora la entrada del ratón
        if (IsFocusing)
        {
            CanUseHandObjects = false;
            return;
        }

        Mouse mouse = Mouse.current;
        // en caso de que no haya un ratón conectado, se desactiva usar objetos con las manos
        if (mouse == null)
        {
            CanUseHandObjects = false;
            return;
        }

        // si el cursor está desbloqueado, se espera a que se haga click izquierdo
        // antes de capturarlo / bloquearlo
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            CanUseHandObjects = false;
            if (mouse.leftButton.wasPressedThisFrame)
            {
                LockCursor();
            }
            return;
        }

        // se espera a que se suelte el click izquierdo antes de permitir usar 
        // objetos con las manos, así se evita que se active el objeto sin querer
        if (_waitingForCaptureClickRelease)
        {
            CanUseHandObjects = false;

            if (!mouse.leftButton.isPressed)
            {
                _waitingForCaptureClickRelease = false;
            }
        }
        else
        {
            CanUseHandObjects = true;
        }

        // se lee cuánto se ha movido el ratón desde el último fotograma (acumulado)
        Vector2 mouseMovement = mouse.delta.ReadValue();
        // se rota la cámara mediante el transform del padre (personaje)
        // en el eje Y (izda/dcha)
        transform.Rotate(0f, mouseMovement.x * _mouseSensitivity, 0f);
        // se rota la propia cámara en el eje X (arriba/abajo)
        _verticalAngle -= mouseMovement.y * _mouseSensitivity;
        _verticalAngle = Mathf.Clamp(_verticalAngle, -_maxLookUpAngle, _maxLookDownAngle);
        _firstPersonCamera.localRotation = Quaternion.Euler(_verticalAngle, 0f, 0f);
    }

    private void LateUpdate()
    {
        // si el menú de pausa está abierto, sale
        if (_isPaused) return;

        // se ajusta la cámara a la altura de los ojos del personaje, que cambia al agacharse
        float feetHeight = _characterController.center.y - _characterController.height / 2f;
        float eyeHeight = feetHeight + _characterController.height * _eyeHeightRatio;

        UpdateHeadBob();

        // se conserva la posición local de la cámara en X y Z, y se ajusta solo la Y
        Vector3 cameraPosition = _firstPersonCamera.localPosition;
        cameraPosition.y = eyeHeight + _bobOffset;
        _firstPersonCamera.localPosition = cameraPosition;
    }

    private void OnDisable()
    {
        if (_focusRoutine != null)
        {
            StopCoroutine(_focusRoutine);
            _focusRoutine = null;
        }

        UnlockCursor();
    }
    #endregion

    #region Cursor
    // Cursor bloqueado: el cursor se oculta y al mover el ratón se gira la cámara.
    // Cursor desbloqueado/liberado: el cursor se muestra y se puede hacer click en los menús.

    // Bloquea el cursor y lo hace invisible
    private void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        _waitingForCaptureClickRelease = true;
        CanUseHandObjects = false;

        Debug.Log("[FirstPersonCameraController] Cursor bloqueado y oculto. Se puede usar objetos con las manos? " + CanUseHandObjects);
    }

    // Desbloquea el cursor y lo hace visible
    private void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        _waitingForCaptureClickRelease = true;
        CanUseHandObjects = false;

        Debug.Log("[FirstPersonCameraController] Cursor desbloqueado y visible. Se puede usar objetos con las manos? " + CanUseHandObjects);
    }
    #endregion

    #region Focus
    // Intenta orientar la cámara automáticamente hacia un objetivo
    public bool TryFocusOn(Transform target, float turnDuration, float holdDuration)
    {
        if (!isActiveAndEnabled || _isPaused || IsFocusing || target == null || _firstPersonCamera == null
                || Time.timeScale <= 0f)
            return false;

        CanUseHandObjects = false;

        _focusRoutine = StartCoroutine(FocusOn(target, Mathf.Max(0.01f, turnDuration), Mathf.Max(0f, holdDuration)));

        return true;
    }

    // Orienta la cámara hacia el objetivo
    private IEnumerator FocusOn(Transform target, float turnDuration, float holdDuration)
    {
        Quaternion startYaw = transform.rotation;   // rotación horizontal inicial
        float startPitch = _verticalAngle;          // inclinación vertical inicial

        float elapsed = 0f; // contador
        while (target != null && elapsed < turnDuration + holdDuration)
        {
            // si se pausa el juego, se detiene la secuencia
            if (_isPaused || Time.timeScale <= 0f)
            {
                yield return null;
                continue;
            }

            elapsed += Time.deltaTime;

            // se actualiza el progreso del giro
            float progress = Mathf.Clamp01(elapsed / turnDuration);
            progress = Mathf.SmoothStep(0f, 1f, progress);

            // primero se calcula dirección desde la cámara hacia el objetivo
            Vector3 direction = target.position - _firstPersonCamera.position;
            // y la dirección horizontal final
            Vector3 horizontalDirection = new Vector3(direction.x, 0f, direction.z);

            Quaternion targetYaw = transform.rotation;
            // si existe una dirección horizontal válida, se calcula la rotación
            if (horizontalDirection.sqrMagnitude > 0.0001f)
            {
                targetYaw = Quaternion.LookRotation(horizontalDirection, Vector3.up);
            }

            // después se calcula la inclinación vertical final
            float targetPitch = -Mathf.Atan2(direction.y, horizontalDirection.magnitude) * Mathf.Rad2Deg;
            targetPitch = Mathf.Clamp(targetPitch, -_maxLookUpAngle, _maxLookUpAngle);

            // finalmente, se gira y se inclina verticalmente la cámara
            transform.rotation = Quaternion.Slerp(startYaw, targetYaw, progress);
            _verticalAngle = Mathf.Lerp(startPitch, targetPitch, progress);
            _firstPersonCamera.localRotation = Quaternion.Euler(_verticalAngle, 0f, 0f);

            yield return null;
        }

        // se le devuelve el control de la cámara al jugador
        _focusRoutine = null;
    }
    #endregion

    #region Auxiliar
    // Libera o captura el ratón en función de si la partida está pausada
    public void SetPaused(bool paused)
    {
        _isPaused = paused;

        if (paused)
        {
            UnlockCursor();
        }
        else
        {
            LockCursor();
        }
    }

    // Actualiza el efecto "head bob" (movimiento de la cabeza al caminar/correr)
    private void UpdateHeadBob()
    {
        Vector3 horizontalVelocity = _characterController.velocity;
        horizontalVelocity.y = 0f;

        float horizontalSpeed = horizontalVelocity.magnitude;

        // se aplica el efecto solo si el personaje está en el suelo y se mueve
        if (_characterController.isGrounded && horizontalSpeed > 0.1f)
        {
            bool isRunning = horizontalSpeed > _runSpeedThreshold;
            float frequency = isRunning ? _runBobFrequency : _walkBobFrequency;
            float amplitude = isRunning ? _runBobAmplitude : _walkBobAmplitude;

            // el seno produce una pequeña oscilación de la cámara
            _bobPhase += Time.deltaTime * frequency * 2f * Mathf.PI;
            _bobOffset = Mathf.Sin(_bobPhase) * amplitude;
        }
        // si el personaje se para o salta, la oscilación vuelve a 0 de manera gradual
        else
        {
            _bobPhase = 0f;
            _bobOffset = Mathf.MoveTowards(
                _bobOffset,
                0f,
                _bobReturnSpeed * Time.deltaTime
            );
        }
    }
    #endregion
}
