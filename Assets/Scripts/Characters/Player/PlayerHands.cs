using UnityEngine;

[DisallowMultipleComponent]

// Clase que gestiona los objetos en las manos del jugador (dos como máximo, uno en cada mano).
// También gestiona la acción de darle la mano a los niños.
public class PlayerHands : MonoBehaviour
{
    #region Variables
    [Header("Hand grips")]
    [SerializeField] private Transform _leftHandGrip;
    [SerializeField] private Transform _rightHandGrip;
    [SerializeField] private Transform _twoHandGrip;

    // para poder comenzar con un objeto equipado desde el inicio (en principio, el mechero)
    [Header("Starting item")]
    [SerializeField] private GameObject _startingItem;

    [Header("Drop settings")]
    [SerializeField] private Transform _firstPersonCamera;  // desde dónde se suelta el objeto
    [SerializeField] private LayerMask _dropObstacleMask;   // capas de las paredes, suelo, muebles, etc.
    [SerializeField] private LayerMask _dropPlayerMask;

    [Header("Animation")]
    [SerializeField] private PlayerArmsAnimator _armsAnimator;

    private GameObject _leftItem;
    private GameObject _rightItem;
    private GameObject _leftUsedItem;
    private GameObject _rightUsedItem;

    private float _dropCheckRadius = 0.15f; // radio de seguridad para soltar el objeto (por defecto)

    private ChildCompanion _leftChild;
    private ChildCompanion _rightChild;
    #endregion

    #region Getters
    // OBJETOS
    public GameObject LeftItem => _leftItem;
    public GameObject RightItem => _rightItem;

    // OBJETOS QUE REQUIEREN AMBAS MANOS
    public static bool RequiresBothHands(GameObject item)
    {
        return item != null && item.GetComponent<TwoHandedItem>() != null;
    }
    public bool IsHoldingTwoHandedItem => RequiresBothHands(_leftItem);
    public GameObject HeldTwoHandedItem => IsHoldingTwoHandedItem ? _leftItem : null;

    // NIÑOS
    public bool LeftHandHasChild => _leftChild != null;
    public bool RightHandHasChild => _rightChild != null;
    public bool IsHoldingChild => LeftHandHasChild || RightHandHasChild;
    // VELOCIDAD DEL JUGADOR
    // Layla ralentiza al jugador
    public float CompanionWalkSpeedMultiplier
    {
        get
        {
            float leftMultiplier = LeftHandHasChild ? _leftChild.WalkSpeedMultiplier : 1f;
            float rightMultiplier = RightHandHasChild ? _rightChild.WalkSpeedMultiplier : 1f;

            return Mathf.Min(leftMultiplier, rightMultiplier);
        }
    }
    // Layla no permite al jugador correr
    public bool CompanionBlocksRunning =>
        (LeftHandHasChild && _leftChild.BlocksRunning) ||
        (RightHandHasChild && _rightChild.BlocksRunning);

    // MANOS LIBRES
    private bool IsLeftHandFree => _leftItem == null && !LeftHandHasChild;
    // AHORA se considera que la mano derecha no está libre si el jugador lleva un objeto que
    // tiene que llevar con las dos manos
    private bool IsRightHandFree => _rightItem == null && !RightHandHasChild && !IsHoldingTwoHandedItem;
    public bool HasFreeHand => IsLeftHandFree || IsRightHandFree;
    public bool BothHandsFree => IsLeftHandFree && IsRightHandFree;
    public bool BothHandsHaveChildren => LeftHandHasChild && RightHandHasChild;
    public bool PickupUsesLeftHand => IsLeftHandFree || RightHandHasChild;
    #endregion

    #region Unity
    private void Start()
    {
        // si no se equipa nada desde el incio, sale
        if (_startingItem == null) return;

        if (!TryHold(_startingItem))
        {
            Debug.LogWarning("[PlayerHands] No se ha podido equipar el objeto inicial: "
                + _startingItem.name, this);
        }
    }

    private void OnDisable()
    {
        if (_leftChild != null)
            _leftChild.ReleaseHand();

        if (_rightChild != null)
            _rightChild.ReleaseHand();

        EndUseLeft();
        EndUseRight();
    }
    #endregion

    #region Hold
    // Intenta sostener en una mano un objeto o la mano de un niño al alcance del jugador,
    // o llevar un objeto en las dos manos
    public bool TryHold(GameObject item)
    {
        // si no se recibe ningún objeto o ese objeto ya está en una de las manos, sale
        if (item == null || item == _leftItem || item == _rightItem)
            return false;

        // ya tiene las dos manos ocupadas por dos niños (los niños NO se sueltan automáticamente)
        // o por un objeto, sale
        if (BothHandsHaveChildren || IsHoldingTwoHandedItem)
            return false;

        // se comprueba si el objeto requiere ambas manos
        bool requiresBothHands = RequiresBothHands(item);
        // si es así las dos deben estar libres, si no sale
        if (requiresBothHands && !BothHandsFree)
            return false;

        // la mano izquierda tiene prioridad, siempre que esté libre, se usará
        // (aunque la derecha también esté libre)
        bool useLeftHand = requiresBothHands || PickupUsesLeftHand;

        // en caso de que ambas manos estén ocupadas
        //if (!useLeftHand && _rightItem != null) return false;
        // AHORA se permite coger otro objeto aunque estén las dos manos ocupadas!

        // se elige el punto de agarre
        Transform grip;
        // dos manos
        if (requiresBothHands)
            grip = _twoHandGrip;
        // una sola mano, izda o dcha
        else
            grip = useLeftHand ? _leftHandGrip : _rightHandGrip;

        if (grip == null)
        {
            Debug.LogWarning("[PlayerHands] Falta asignar un punto de agarre.", this);
            return false;
        }

        Rigidbody body = item.GetComponent<Rigidbody>();
        if (body == null)
        {
            Debug.LogWarning("[PlayerHands] El objeto necesita un Rigidbody: " + item.name, item);
            return false;
        }

        Collider[] colliders = item.GetComponentsInChildren<Collider>();
        if (colliders.Length == 0)
        {
            Debug.LogWarning("[PlayerHands] El objeto necesita un Collider: " + item.name, item);
            return false;
        }

        // si las dos manos están ocupadas, NORMALMENTE se suelta el objeto de la derecha,
        // a no ser que esta mano lleve a un niño
        if (!HasFreeHand)
        {
            bool droppedItem = useLeftHand ? TryDrop(ref _leftItem) : TryDrop(ref _rightItem);

            if (!droppedItem)
                return false;
        }

        // se desactiva la física del objeto ya que se va a mover con la mano
        body.isKinematic = true;
        body.useGravity = false;
        // también se desactivan los colliders, para evitar choques con el jugador y
        // tapar el raycast de la mirada
        foreach (Collider collider in colliders)
        {
            collider.enabled = false;
        }

        // finalmente, el objeto se coloca en una mano
        item.transform.SetParent(grip, true);

        // cada objeto puede indicar cómo se coloca respecto a la mano (para evitar que
        // por ejemplo, la linterna gire al cogerla y apunte hacia arriba)
        // AHORA también, se puede indicar una posición/rotación distintas para cada mano
        ItemHoldPose3D holdPose = item.GetComponent<ItemHoldPose3D>();
        Pose localPose = holdPose != null ? holdPose.GetLocalPose(useLeftHand) : Pose.identity;
        item.transform.SetLocalPositionAndRotation(localPose.position, localPose.rotation);

        // se coloca en la mano izquierda
        if (useLeftHand)
        {
            _leftItem = item;
        }
        // o en la derecha
        else
        {
            _rightItem = item;
        }

        // animación de los brazos/manos
        if (_armsAnimator != null)
        {
            if (requiresBothHands)
                _armsAnimator.PlayPickupBoth();
            else
                _armsAnimator.PlayPickup(useLeftHand);
        }

        return true;
    }
    #endregion

    #region Drop
    // Intenta soltar un objeto o un niño
    private bool TryDrop(ref GameObject heldItem)
    {
        if (heldItem == null)
        {
            Debug.Log("[PlayerHands] No hay ningún objeto para soltar.");
            return false;
        }

        // se comprueba si puede soltar el objeto sin que atraviese paredes, suelo, etc.
        if (!CanDropItem(heldItem))
            return false;

        // al soltar el objeto, solo se conserva la posición del padre
        heldItem.transform.SetParent(null, true);

        // el resto de la configuración de las físicas se restablece
        Rigidbody body = heldItem.GetComponent<Rigidbody>();
        if (body != null)
        {
            body.isKinematic = false;
            body.useGravity = true;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        foreach (Collider collider in heldItem.GetComponentsInChildren<Collider>(true))
        {
            collider.enabled = true;
        }
        if (body != null)
        {
            body.WakeUp();
        }

        Debug.Log("[PlayerHands] Ha soltado el objeto: " + heldItem.name);
        heldItem = null;

        //AudioManager.Instance?.reproducirSoltarObjeto();

        return true;
    }

    // Intenta soltar el objeto o un niño de la mano izquierda
    public bool TryDropLeft()
    {
        // si lleva un objeto que ocupa las dos manos
        if (IsHoldingTwoHandedItem)
            return TryDropTwoHandedItem();

        bool dropped;

        // niño de la mano izda
        if (_leftChild != null)
        {
            _leftChild.ReleaseHand();
            dropped = true;
        }
        else
        {
            dropped = TryDrop(ref _leftItem);
        }

        if (dropped && _armsAnimator != null)
            _armsAnimator.PlayDrop(true);

        return dropped;
    }

    // Intenta soltar el objeto o un niño de la mano derecha
    public bool TryDropRight()
    {
        // si lleva un objeto que ocupa las dos manos
        if (IsHoldingTwoHandedItem)
            return TryDropTwoHandedItem();

        bool dropped;

        // niño de la mano dcha
        if (_rightChild != null)
        {
            _rightChild.ReleaseHand();
            dropped = true;
        }
        else
        {
            dropped = TryDrop(ref _rightItem);
        }

        if (dropped && _armsAnimator != null)
            _armsAnimator.PlayDrop(false);

        return dropped;
    }

    // Intenta soltar un objeto que lleva con ambas manos
    private bool TryDropTwoHandedItem()
    {
        if (!IsHoldingTwoHandedItem)
            return false;

        if (!TryDrop(ref _leftItem))
            return false;

        // animación de ambas manos
        if (_armsAnimator != null)
        {
            _armsAnimator.PlayDropBoth();
        }

        return true;
    }

    // Comprueba si hay espacio suficiente para soltar el objeto
    private bool CanDropItem(GameObject heldItem)
    {
        // si no hay ningún objeto, sale
        if (heldItem == null)
            return false;

        // si es un objeto grande, se realiza otra comprobación
        if (RequiresBothHands(heldItem) && !CanDropLargeItem(heldItem))
            return false;

        Vector3 origin = _firstPersonCamera.position;   // posición de la cámara
        // se obtiene el radio de seguridad y el centro del objeto
        GetDropCheckRadius(heldItem, out Vector3 target, out float radius);

        Vector3 direction = target - origin;
        float distance = direction.magnitude;   // distancia entre la cámara y el objeto

        // primero se comprueba si el objeto ya está dentro de un obstáculo (pared, mueble)
        if (Physics.CheckSphere(target, radius, _dropObstacleMask, QueryTriggerInteraction.Ignore))
        {
            //Debug.Log("[PlayerHands] Puede soltar el objeto? " + false);
            return false;
        }

        // se comprueba si la cámara y el objeto están prácticamente en el mismo punto
        if (distance < 0.001f)
            return true;

        direction.Normalize();

        // después, se comprueba si el objeto ha traspasado directamente el collider de la pared
        // por ejemplo, y esa pared queda entre la cámara y el objeto
        bool blocked = Physics.SphereCast(
            origin,
            radius,     // radio de la esfera para hacer la comprobación
            direction,
            out _,      // no interesa esta información
            distance,
            _dropObstacleMask,
            QueryTriggerInteraction.Ignore
        );

        // se devuelve el resultado contrario, porque si sí está dentro o ha atravesado un obstáculo
        // NO se puede soltar
        //Debug.Log("[PlayerHands] Puede soltar el objeto? " + !blocked);
        return !blocked;
    }

    // Comprueba si hay espacio suficiente para soltar un objeto grande
    private bool CanDropLargeItem(GameObject heldItem)
    {
        // se combinan las dos capas en una sola
        int obstacleMask = _dropObstacleMask | _dropPlayerMask;

        return CanFitLargeItemAt(heldItem, heldItem.transform.position, heldItem.transform.rotation,
                                    obstacleMask);
    }

    // Obtiene el radio de seguridad y el centro del objeto que se usa para comprobar si se
    // puede soltar
    private void GetDropCheckRadius(GameObject item, out Vector3 center, out float radius)
    {
        ItemDropSettings settings = item.GetComponent<ItemDropSettings>();

        if (settings != null)
        {
            center = settings.Center;
            radius = settings.Radius;
        }
        else
        {
            center = item.transform.position;
            radius = _dropCheckRadius;
        }
    }
    #endregion

    #region Transfer
    // Transfiere un objeto de una de las manos del jugador a otro punto del escenario 
    // (por ejemplo, a la mano de la estatua al ofrecerle una ofrenda)
    public bool TryTransferTo(GameObject item, Transform destination)
    {
        if (!isActiveAndEnabled || item == null || destination == null)
            return false;

        // si el punto de destino está "dentro" del propio jugador,
        // o del propio objeto 
        if (destination.IsChildOf(transform) || destination.IsChildOf(item.transform))
            return false;

        bool isLeftItem = item == _leftItem;
        bool isRightItem = item == _rightItem;
        bool isTwoHanded = isLeftItem && IsHoldingTwoHandedItem;

        // si no es ninguno de los objetos sostenidos
        if (!isLeftItem && !isRightItem)
            return false;

        Rigidbody body = item.GetComponent<Rigidbody>();
        if (body == null)
            return false;

        // se finaliza el uso y se libera la mano que sostenía el objeto
        // mano izquierda
        if (isLeftItem)
        {
            EndUseLeft();
            _leftItem = null;
        }
        // mano derecha
        else
        {
            EndUseRight();
            _rightItem = null;
        }

        // se transfiere el objeto a su nuevo destino
        body.isKinematic = true;
        body.useGravity = false;
        foreach (Collider collider in item.GetComponentsInChildren<Collider>(true))
        {
            collider.enabled = false;
        }
        item.GetComponent<PickupOutline>().SetHighlighted(false);
        item.transform.SetParent(destination, true);
        item.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

        // animación de soltar con una mano o con ambas
        if (_armsAnimator != null)
        {
            if (isTwoHanded)
                _armsAnimator.PlayDropBoth();
            else
                _armsAnimator.PlayDrop(isLeftItem);
        }

        return true;
    }

    // Intenta obtener el volumen local de un collider (se tienen en cuenta sólo boxcollider
    // y meshcollider porque son los que hay en el escenario)
    private bool TryGetColliderLocalBounds(Collider collider, out Bounds bounds)
    {
        // en caso de ser un boxcollider se puede obtener directamente su centro y su tamaño
        if (collider is BoxCollider box)
        {
            bounds = new Bounds(box.center, box.size);
            return true;
        }
        // en cambio, si es un meshcollider se obtiene una caja que lo engloba
        if (collider is MeshCollider mesh && mesh.sharedMesh != null)
        {
            bounds = mesh.sharedMesh.bounds;    // caja
            return true;
        }

        bounds = default;
        return false;
    }

    // Comprueba si hay espacio suficiente donde se quiere colocar un objeto grande
    private bool CanFitLargeItemAt(GameObject heldItem, Vector3 targetPosition, Quaternion targetRotation,
                                        int obstacleMask, float safetyMargin = 0f)
    {
        Collider[] colliders = heldItem.GetComponentsInChildren<Collider>();

        // se calcula la diferencia entre la rotación actual y la final
        Quaternion deltaRotation = targetRotation * Quaternion.Inverse(heldItem.transform.rotation);

        bool hasSolidCollider = false; // indica si se encuentra al menos un collider válido
        // se recorren los colliders
        foreach (Collider collider in colliders)
        {
            if (collider.isTrigger)
                continue;

            // se obtienen las dimensiones del collider
            if (!TryGetColliderLocalBounds(collider, out Bounds bounds))
                return false;

            hasSolidCollider = true;

            // primero se calcula el centro actual del collider en coordenadas globales
            Vector3 currentCenter = collider.transform.TransformPoint(bounds.center);
            // y dónde estará ese centro después de colocar el objeto
            Vector3 center = targetPosition + deltaRotation * (currentCenter - heldItem.transform.position);

            // luego se calcula la rotación que tendrá el collider
            Quaternion rotation = deltaRotation * collider.transform.rotation;

            // y las dimensiones del collider
            Vector3 scale = collider.transform.lossyScale;  // escala global
            scale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
            // se dividen esas dimensiones por la mitad
            Vector3 halfExtents = Vector3.Scale(bounds.size * 0.5f, scale);
            halfExtents += Vector3.one * safetyMargin;

            // se comprueba el espacio que ocuparía el collider y si hay solapamientos
            if (Physics.CheckBox(
                center,
                halfExtents,
                rotation,
                obstacleMask,
                QueryTriggerInteraction.Ignore))
            {
                return false;
            }
        }
        
        return hasSolidCollider;
    }

    // Comprueba si el jugador ocupa el espacio donde se va a colocar el objeto (para evitar que
    // salga volando)
    public bool CanPlaceLargeItemAt(GameObject heldItem, Transform destination)
    {
        if (heldItem == null || destination == null)
            return false;

        return CanFitLargeItemAt(heldItem, destination.position, destination.rotation, _dropPlayerMask, 0.3f);
    }
    #endregion

    #region Use 
    // Inicia el uso del objeto
    private void BeginUse(GameObject heldItem, GameObject otherHandItem, ref GameObject usedItem)
    {
        // si ya se está usando un objeto o si la mano está vacía, sale
        if (usedItem != null || heldItem == null) return;

        // objeto que se usa sobre otro objeto
        IHandConsumableWithOtherHand consumable = heldItem.GetComponent<IHandConsumableWithOtherHand>();
        if (consumable != null)
        {
            if (!consumable.TryUse(otherHandItem)) return;

            // se libera la mano al usar el objeto
            if (_leftItem == heldItem)
            {
                _leftItem = null;
            }
            else if (_rightItem == heldItem)
            {
                _rightItem = null;
            }
            // y se destruye
            Debug.Log("[PlayerHands] Has usado: " + heldItem.name + " en: " + otherHandItem.name);
            heldItem.SetActive(false);
            Destroy(heldItem);

            return;
        }

        IHandUsable usable = heldItem.GetComponent<IHandUsable>();
        if (usable == null) return;

        // se inicia el uso del objeto
        usedItem = heldItem;
        usable.OnUsePressed();
    }

    // Termina el uso del objeto
    private void EndUse(ref GameObject usedItem)
    {
        GameObject item = usedItem;
        usedItem = null;
        if (item != null)
        {
            item.GetComponent<IHandUsable>()?.OnUseReleased();
        }
    }

    // Inicia el uso del objeto de la mano izquierda
    public void BeginUseLeft()
    {
        BeginUse(_leftItem, _rightItem, ref _leftUsedItem);
    }

    // Termina el uso del objeto de la mano izquierda
    public void EndUseLeft()
    {
        EndUse(ref _leftUsedItem);
    }

    // Inicia el uso del objeto de la mano derecha
    public void BeginUseRight()
    {
        BeginUse(_rightItem, _leftItem, ref _rightUsedItem);
    }

    // Termina el uso del objeto de la mano derecha
    public void EndUseRight()
    {
        EndUse(ref _rightUsedItem);
    }
    #endregion

    #region Children
    // Indica si ya lleva de la mano a uno de los niños
    public bool IsAccompanying(ChildCompanion child)
    {
        return child != null && (_leftChild == child || _rightChild == child);
    }

    // Comprueba si lleva al niño de la mano izquierda (ya que ésta siempre tiene preferencia)
    public bool IsChildInLeftHand(ChildCompanion child)
    {
        return child != null && _leftChild == child;
    }

    // Comprueba si hay una mano libre para coger de la mano al niño, si está sujetando un objeto
    // en una mano y a un niño en la otra, da la opción de tirar el objeto para coger la mano del
    // nuevo niño
    public bool TryReserveChildHand(ChildCompanion child)
    {
        // se comprueba si ya lleva al niño dado de la mano o lleva a un niño de cada mano (dos a la vez)
        if (!isActiveAndEnabled || child == null || IsAccompanying(child)
                || BothHandsHaveChildren || IsHoldingTwoHandedItem)
            return false;

        // se comprueban las manos
        bool useLeftHand = PickupUsesLeftHand;

        // si no tiene una mano libre, comprueba si en alguna lleva un objeto recogible que
        // pueda soltar
        if (!HasFreeHand)
        {
            bool droppedItem = useLeftHand ? TryDrop(ref _leftItem) : TryDrop(ref _rightItem);

            if (!droppedItem)
                return false;
        }

        if (useLeftHand)
        {
            _leftChild = child;
            EndUseLeft();
        }
        else
        {
            _rightChild = child;
            EndUseRight();
        }

        if (_armsAnimator != null)
            _armsAnimator.PlayPickup(useLeftHand);

        return true;
    }

    // Limpia la referencia del niño
    public void ClearChildReservation(ChildCompanion child)
    {
        if (_leftChild == child)
            _leftChild = null;
        else if (_rightChild == child)
            _rightChild = null;
    }
    #endregion

    #region Debug
#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        DrawDropGizmos(_leftItem);
        DrawDropGizmos(_rightItem);
    }

    // Dibuja el radio de seguridad de un objeto
    private void DrawDropGizmos(GameObject heldItem)
    {
        if (heldItem == null || _firstPersonCamera == null)
            return;

        GetDropCheckRadius(heldItem, out Vector3 center, out float radius);

        // se comprueba si se puede soltar el objeto
        bool canDrop = CanDropItem(heldItem);

        // para pintar el radio de verde o rojo
        if (canDrop)
            Gizmos.color = Color.green;
        else
            Gizmos.color = Color.red;

        // esfera
        Gizmos.DrawWireSphere(center, radius);
        // vector de la cámara a la esfera
        Gizmos.DrawLine(_firstPersonCamera.position, center);
    }
#endif
    #endregion
}
