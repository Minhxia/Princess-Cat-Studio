using UnityEngine;

[DefaultExecutionOrder(5)]

// Clase que gestiona el movimiento hacia atrás de los brazos del jugador para que no atraviesen un
// obstáculo, como una pared.
public class PlayerArmsRetraction : MonoBehaviour
{
    #region Variables
    [Header("References")]
    [SerializeField] private Camera _firstPersonCamera;
    [SerializeField] private Transform _handsVisualRoot;  // objeto vacío que contiene el modelo de los brazos
    [SerializeField] private PlayerHands _playerHands;
    [SerializeField] private Transform _leftGrip;
    [SerializeField] private Transform _rightGrip;

    [Header("Obstacles")]
    [SerializeField] private LayerMask _obstacleLayers;
    [SerializeField] private float _handRadius = 0.12f;    // radio por defecto, cada objeto lo puede cambiar
    [SerializeField] private float _extraRadius = 0.02f;   // extra para el radio de seguridad
    [SerializeField] private float _returnSpeed = 2f;      // velocidad a la que los brazos vuelven a su posición

    private Vector3 _restLocalPosition; // posición original de los brazos
    private float _currentRetraction;   // distancia que han retrocedido
    #endregion

    #region Unity
    private void Awake()
    {
        // se comprueba que las referencias estén asignadas
        if (_firstPersonCamera == null || _handsVisualRoot == null || _playerHands == null
                || _leftGrip == null || _rightGrip == null)
        {
            Debug.LogError("[PlayerArmsRetraction] Faltan referencias.", this);
            enabled = false;
        }

        // se guarda la posición original
        if (_handsVisualRoot != null)
            _restLocalPosition = _handsVisualRoot.localPosition;
    }

    private void LateUpdate()
    {
        float targetRetraction = 0f;

        // primero se comprueban los objetos, porque como son de distintos tamaños, alguno de ellos
        // puede sobresalir más
        targetRetraction = GetItemRetraction(_playerHands.LeftItem, targetRetraction);
        targetRetraction = GetItemRetraction(_playerHands.RightItem, targetRetraction);

        // después se comprueban las manos
        targetRetraction = GetHandRetraction(_leftGrip, targetRetraction);
        targetRetraction = GetHandRetraction(_rightGrip, targetRetraction);

        // los brazos retroceden
        if (targetRetraction > _currentRetraction)
        {
            _currentRetraction = targetRetraction;
        }
        // o recuperan su posición original progresivamente
        else
        {
            _currentRetraction = Mathf.MoveTowards(_currentRetraction,
                                    targetRetraction, _returnSpeed * Time.deltaTime);
        }

        // finalmente, se desplazan los brazos
        _handsVisualRoot.localPosition = _restLocalPosition + Vector3.back * _currentRetraction;
    }

    private void OnDisable()
    {
        // los brazos a su posición original
        if (_handsVisualRoot != null)
            _handsVisualRoot.localPosition = _restLocalPosition;

        _currentRetraction = 0f;
    }
    #endregion

    #region Retraction
    // Calcula el retroceso de una mano u objeto
    private float CalculateRetraction(Vector3 origin, float distance, float radius)
    {
        // se calcula el radio de seguridad, el que ya tenía el objeto + el extra, para mantener
        // una pequeña separación con respecto a la pared por ejemplo
        float checkRadius = radius + _extraRadius;

        // se comprueba si el objeto/manos ya han atravesado un obstáculo al comenzar la comprobación
        if (Physics.CheckSphere(origin, checkRadius, _obstacleLayers, QueryTriggerInteraction.Ignore))
        {
            return distance;
        }

        // se detectan los obstáculos que pueda haber
        if (Physics.SphereCast(
            origin,
            checkRadius,
            _firstPersonCamera.transform.forward,
            out RaycastHit hit, // impacto/s
            distance,
            _obstacleLayers,
            QueryTriggerInteraction.Ignore))
        {
            // si hay un impacto, se calcula cuánto tienen que retroceder los brazos
            return Mathf.Max(0f, distance - hit.distance);
        }

        // si no hay ningún osbtáculo
        return 0f;
    }

    // Obtiene los datos de una mano para calcular su retroceso
    private float GetHandRetraction(Transform grip, float currentMax)
    {
        if (grip == null)
            return currentMax;

        return GetRetractionFromCenter(grip.position, _handRadius, currentMax);
    }

    // Obtiene los datos de un objeto para calcular su retroceso
    private float GetItemRetraction(GameObject item, float currentMax)
    {
        if (item == null)
            return currentMax;

        ItemDropSettings settings = item.GetComponent<ItemDropSettings>();

        Vector3 center = item.transform.position;
        float radius = _handRadius;

        if (settings != null)
        {
            center = settings.Center;
            radius = settings.Radius;
        }

        return GetRetractionFromCenter(center, radius, currentMax);
    }

    // Calcula el origen y la distancia para calcular el retroceso
    private float GetRetractionFromCenter(Vector3 center, float radius, float currentMax)
    {
        Transform camera = _firstPersonCamera.transform;

        // se calcula la diferencia entre la posición original y la actual
        Vector3 offset = _restLocalPosition - _handsVisualRoot.localPosition;

        center += camera.TransformVector(offset);

        // se calcula la profundidad respecto a la cámara
        float distance = Vector3.Dot(center - camera.position, camera.forward);
        // si no supera el retroceso máximo que ya se ha obtenido,
        // no es necesario realizar ninguna comprobación física
        if (distance <= currentMax)
            return currentMax;

        // se calcula dónde empieza la comprobación, su origen
        Vector3 origin = center - camera.forward * distance;

        float retraction = CalculateRetraction(origin, distance, radius);

        return Mathf.Max(currentMax, retraction);
    }
    #endregion

    #region Debug
    #if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (_firstPersonCamera == null || _handsVisualRoot == null)
            return;

        DrawHandGizmo(_leftGrip);
        DrawHandGizmo(_rightGrip);
    }

    // Dibuja la comprobación que se realiza desde la cámara a las manos/objetos
    private void DrawHandGizmo(Transform grip)
    {
        if (grip == null)
            return;

        Transform camera = _firstPersonCamera.transform;
        Vector3 offset = _restLocalPosition - _handsVisualRoot.localPosition;
        Vector3 center = grip.position + camera.TransformVector(offset);
        float distance = Vector3.Dot(center - camera.position, camera.forward);

        if (distance <= 0f)
            return;

        Vector3 origin = center - camera.forward * distance;

        Gizmos.color = Color.blueViolet;

        Gizmos.DrawLine(origin, center);
        Gizmos.DrawWireSphere(origin, _handRadius + _extraRadius);
        Gizmos.DrawWireSphere(center, _handRadius + _extraRadius);
    }
    #endif
    #endregion
}
