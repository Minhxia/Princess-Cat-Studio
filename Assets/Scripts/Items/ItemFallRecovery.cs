using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[DisallowMultipleComponent]

// Clase que gestiona la recuperación de un objeto cuando cae fuera del escenario.
public class ItemFallRecovery : MonoBehaviour
{
    #region Variables
    [Header("Recovery settings")]
    [SerializeField] private float _minimumY = -1.5f;   // altura a la que se considera que el objeto cae al vacío
    [SerializeField] private float _recoveryRayHeight = 2f; // punto desde donde lanzar el raycast para comprobar el suelo
    [SerializeField] private float _recoveryMargin = 0.05f; // separación de seguridad con el suelo
    [SerializeField] private LayerMask _floorMask;
    [SerializeField] private LayerMask _obstacleMask;

    private Rigidbody _body;

    private Vector3 _initialPosition;       // posición inicial
    private Quaternion _initialRotation;    // rotación inicial

    private Vector3 _lastSafePosition;      // última posición válida
    private Quaternion _lastSafeRotation;   // última rotación válida

    private bool _hasSafePosition;  // indica si tiene una posición válida a la que volver
    private bool _verticalRecoveryAttempted;  // indica si el objeto ya se ha intentado recuperar verticalmente
    #endregion

    #region Unity
    private void Awake()
    {
        _body = GetComponent<Rigidbody>();

        // se guarda la posición inicial del objeto
        _initialPosition = transform.position;
        _initialRotation = transform.rotation;
    }

    private void FixedUpdate()
    {
        // si al objeto no le afectan las físicas, sale
        if (_body.isKinematic || !_body.useGravity)
        {
            _verticalRecoveryAttempted = false;
            return;
        }

        // se comprueba si el objeto ha caído al vacío
        if (_body.position.y < _minimumY)
        {
            RecoverItem();
            return;
        }

        // si el objeto está en reposo se guarda su posición, es decir, cuando dejan de
        // afectarle las físicas de caída por ejemplo, porque ya está tumbado en el suelo
        if (_body.IsSleeping())
        {
            _lastSafePosition = _body.position;
            _lastSafeRotation = _body.rotation;
            _hasSafePosition = true;

            _verticalRecoveryAttempted = false;
        }
    }
    #endregion

    #region Recovery
    // Recupera el objeto
    private void RecoverItem()
    {
        Vector3 position;
        Quaternion rotation;

        // se intenta recuperar el objeto verticalmente, es decir, cambiando solo la Y
        if (!_verticalRecoveryAttempted && TryVerticalRecovery(out position))
        {
            rotation = _body.rotation;
            _verticalRecoveryAttempted = true;
        }
        // se intenta utilizar la última posición válida
        else if (_hasSafePosition)
        {
            position = _lastSafePosition;
            rotation = _lastSafeRotation;

            // si vuelve a caer, se utiliza el punto de recuperación
            _hasSafePosition = false;
        }
        // y si no, ya se utiliza su posición inicial
        else
        {
            position = _initialPosition;
            rotation = _initialRotation;
        }

        // se detiene el movimiento del objeto
        _body.linearVelocity = Vector3.zero;
        _body.angularVelocity = Vector3.zero;
        // y se coloca en la posición dada
        _body.position = position;
        _body.rotation = rotation;

        _body.WakeUp();

        Debug.LogWarning("[ItemFallRecovery] Objeto recuperado: " + gameObject.name, this);
    }

    // Intenta encontrar una posición válida sobre el suelo modificando solo la coordenada Y
    // del objeto
    private bool TryVerticalRecovery(out Vector3 position)
    {
        position = _body.position;

        // se obtiene el radio y el centro del objeto
        ItemDropSettings dropSettings = GetComponent<ItemDropSettings>();

        if (dropSettings == null || dropSettings.Radius <= 0f)
            return false;

        float radius = dropSettings.Radius;
        // se calcula el desplazamiento del centro respecto al pivote
        Vector3 centerOffset = dropSettings.Center - transform.position;
        // para obtener el centro real del objeto
        Vector3 center = _body.position + centerOffset;

        // se establece el origen del raycast para luego lanzarlo al suelo
        Vector3 origin = new Vector3(center.x, _recoveryRayHeight, center.z);

        float distance = _recoveryRayHeight - _minimumY;

        if (distance <= 0f)
            return false;

        // se comprueba si hay suelo
        if (!Physics.Raycast(
            origin,
            Vector3.down,
            out RaycastHit hit,
            distance,
            _floorMask,
            QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        // se calcula el nuevo centro del objeto sobre el suelo
        Vector3 targetCenter = hit.point + Vector3.up * (radius + _recoveryMargin);

        // se comprueba que el objeto no vaya a colocarse dentro de un obstáculo
        if (Physics.CheckSphere(
            targetCenter,
            radius,
            _obstacleMask,
            QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        // se obtiene la posición del pivote a partir del centro
        Vector3 targetPosition = targetCenter - centerOffset;

        if (targetPosition.y <= _minimumY)
            return false;

        position = targetPosition;

        return true;
    }
    #endregion
}
