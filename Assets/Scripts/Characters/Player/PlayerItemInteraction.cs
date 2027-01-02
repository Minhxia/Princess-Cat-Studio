using UnityEngine;
using TMPro;
using System;

// Clase que gestiona la interacción del jugador con objetos recogibles
// o interactuables (de puzzles)
[RequireComponent(typeof(PlayerHands))]
public class PlayerItemInteraction : MonoBehaviour
{
    #region Variables
    [Header("Interaction settings")]
    [SerializeField] private Transform _firstPersonCamera;
    [SerializeField, Min(0.1f)] private float _pickupRadius = 2.5f;
    [SerializeField, Min(0f)] private float _pickupCenterHeight = 1f;
    [SerializeField, Range(0.01f, 0.9f)] private float _aimTolerance = 0.25f;
    // para poder recoger un objeto que esté justo debajo del jugador
    [SerializeField] private Transform _feetPickupPoint;
    [SerializeField, Min(0.1f)] private float _feetPickupRadius = 0.4f;
    [SerializeField, Range(-1f, 0f)] private float _feetTolerance = -0.5f;

    [Header("Interaction layers")]
    [SerializeField] private LayerMask _pickupLayerMask;
    [SerializeField] private LayerMask _interactLayerMask;

    [Header("Interaction UI")]
    [SerializeField] private GameObject _pickupPromptPanel;
    [SerializeField] private TMP_Text _pickupPromptText;
    [SerializeField] private CluePanelUI _cluePanel;

    private PlayerHands _hands;

    private PickupOutline _highlightedOutline;
    #endregion

    #region Unity
    private void Awake()
    {
        _hands = GetComponent<PlayerHands>();

        // hay que ocultar el mensaje de recogida al iniciar
        UpdateInteractionPromptText(false, null);
    }

    private void LateUpdate()
    {
        // mientras se está leyendo la placa, se ocultan su contorno y su aviso (examinar)
        if (_cluePanel != null && _cluePanel.IsOpen)
        {
            ClearFeedback();
            return;
        }

        PickupOutline nextOutline = null;
        GameObject pickupable = null;
        InteractableItem interactable = null;

        bool hasTarget = false;     // indica si hay que mostrar el panel
        // se muestra el contorno, siempre y cuando el juego no esté pausado
        if (Time.timeScale > 0f && _hands != null
            && TryFindInteractionItem(out pickupable, out interactable))
        {
            hasTarget = true; // hay un objeto

            // si es un elemento de un puzzle, se utiliza su contorno asignado
            if (interactable != null)
            {
                nextOutline = interactable.InteractionOutline;
            }
            // si es recogible, utiliza el contorno del propio objeto
            else if (pickupable != null)
            {
                nextOutline = pickupable.GetComponent<PickupOutline>();
            }

            if (nextOutline != null && !nextOutline.isActiveAndEnabled)
            {
                nextOutline = null;
            }
        }

        SetHighlightedOutline(nextOutline);
        UpdateInteractionPromptText(hasTarget, interactable, pickupable);
    }

    // Apaga el contorno al desactivarse el componente
    private void OnDisable()
    {
        ClearFeedback();
    }
    #endregion

    #region Hightlighted
    // Muestra u oculta el contorno del objeto
    private void SetHighlightedOutline(PickupOutline nextOutline)
    {
        // si es el mismo objeto que ya se estaba mirando, no hace falta cambiar nada
        if (_highlightedOutline == nextOutline)
            return;

        // primero, se apaga el contorno del objeto anterior!
        if (_highlightedOutline != null)
            _highlightedOutline.SetHighlighted(false);

        // luego, se le da la referencia del nuevo objeto que se está mirando
        // para mostrar su contorno
        _highlightedOutline = nextOutline;

        if (_highlightedOutline != null)
        {
            _highlightedOutline.SetHighlighted(true);
        }
    }

    // Muestra u oculta el aviso de recogida o interacción
    private void UpdateInteractionPromptText(bool visible, InteractableItem interactable,
        GameObject pickupable = null)
    {
        if (_pickupPromptPanel == null || _pickupPromptText == null) return;

        visible = visible && _hands != null;

        // si ya se está mostrando, se oculta
        if (visible)
        {
            // en función de si es un objeto recogible o interactuable, se cambia el mensaje
            string message;
            // INTERACTUABLE
            if (interactable != null)
            {
                // se muestra el mensaje correspondiente al jugador, del niño o del objeto
                ChildCompanion child = interactable.GetComponent<ChildCompanion>();
                if (child != null && _hands.IsHoldingTwoHandedItem)
                    message = "Put the item down first";
                else
                    message = child != null ? child.HandPrompt : interactable.InteractionPrompt;
            }
            // YA TRANSPORTA UN OBJETO CON AMBAS MANOS
            else if (_hands.IsHoldingTwoHandedItem)
            {
                message = "Put the item down first";
            }
            // OBJETO QUE REQUIERE AMBAS MANOS
            else if (PlayerHands.RequiresBothHands(pickupable))
            {
                message = _hands.BothHandsFree ? "[F] Pick up\n<size=75%>Requires both hands</size>"
                    : "Free both hands first";
            }
            // RECOGIBLE
            // no se puede recoger un objeto si el jugador lleva un niño en cada mano
            // (NO se sueltan automáticamente)
            else if (_hands.BothHandsHaveChildren)
            {
                message = "Free a hand first";
            }
            else if (_hands.HasFreeHand)
            {
                message = "[F] Pick up";
            }
            // en caso de llevar de la mano SOLO a un niño, se tira automáticamente el objeto
            // recogible de la otra mano
            else
            {
                string hand = _hands.PickupUsesLeftHand ? "left" : "right";
                message = $"[F] Pick up\n<size=75%>Drops {hand}-hand item</size>";
            }

            // hay que asegurarse que el mensaje que se va a mostrar coincide
            if (_pickupPromptText.text != message)
            {
                _pickupPromptText.text = message;
            }
        }

        // finalmente, se muestra u oculta el texto
        if (_pickupPromptPanel.activeSelf != visible)
            _pickupPromptPanel.SetActive(visible);

    }

    // Oculta el contorno y el aviso de recogida/interacción
    private void ClearFeedback()
    {
        SetHighlightedOutline(null);
        UpdateInteractionPromptText(false, null);
    }
    #endregion

    #region Interaction
    // Intenta interactuar con un objeto al alcance del jugador
    public void TryInteract()
    {
        if (!isActiveAndEnabled || Time.timeScale <= 0f) return;

        // si el jugador está en una zona de rescate
        ChildRescueZone rescueZone = ChildRescueZone.ActiveZone;
        if (rescueZone != null && rescueZone.CanRescue)
        {
            rescueZone.TryRescueChildren();
            return;
        }

        // si se está leyendo una pista, F no abre otro panel
        if (_cluePanel != null && _cluePanel.IsOpen)
            return;

        if (_hands == null)
        {
            Debug.LogWarning("[PlayerItemInteraction] Falta PlayerHands en este objeto.", this);
            return;
        }

        // AHORA dejamos recoger objetos siempre, y se suelta siempre el de la mano derecha
        if (!TryFindInteractionItem(out GameObject item, out InteractableItem interactable))
        {
            Debug.Log("[PlayerItemInteraction] No se ha encontrado ningún objeto para recoger o interactuar.");
            return;
        }

        // si es un objeto interactuable, de puzzle, se solicita su interacción
        if (interactable != null)
        {
            if (interactable.TryInteract())
            {
                // se apaga el contorno del objeto y se oculta el texto
                ClearFeedback();
            }

            return;
        }

        // si es un objeto recogible, se coge con la mano
        if (item != null && _hands.TryHold(item))
        {
            // se apaga el contorno del objeto y se oculta el texto
            ClearFeedback();

            Debug.Log("[PlayerItemInteraction] Objeto recogido: " + item.name);
        }
    }

    // Intenta encontrar un objeto recogible o interactuable (éste tiene que estar 
    // dentro del área de recogida y el jugador tiene que estar mirando hacia él)
    private bool TryFindInteractionItem(out GameObject item, out InteractableItem interactable)
    {
        item = null;
        interactable = null;

        if (_firstPersonCamera == null)
        {
            Debug.LogWarning("[PlayerItemInteraction] No se ha asignado la cámara en primera persona!");
            return false;
        }

        // se buscan los objetos dentro del área de recogida del jugador
        Vector3 center = transform.position + Vector3.up * _pickupCenterHeight;
        // se buscan los objetos en las 2 capas
        int interactionLayers = _pickupLayerMask | _interactLayerMask;
        Collider[] nearby = Physics.OverlapSphere(
            center,
            _pickupRadius,
            interactionLayers,
            QueryTriggerInteraction.Ignore
        );

        if (nearby.Length == 0)
        {
            //Debug.Log("[PlayerItemInteraction] No hay objetos cercanos. Nearby Length = " + nearby.Length);
            return false;
        }

        // se realiza un raycast desde la cámara para determinar qué objeto está mirando
        float maxRayDistance = _pickupRadius + Vector3.Distance(_firstPersonCamera.position, center);
        // primero el que está justo en el centro de la mirada
        if (Physics.Raycast(
            _firstPersonCamera.position,
            _firstPersonCamera.forward,
            out RaycastHit rayHit,
            maxRayDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore)
            && TryGetNearbyItem(rayHit.collider, nearby, out item, out interactable))
        {
            //Debug.Log("[PlayerItemInteraction] Hay un objeto al alcance del jugador con RayCast.");
            return true;
        }

        // en caso de que el raycast (un rayo finao) no haya seleccionado nada, se realiza
        // un spherecast (un rayo más grueso) por si acaso el objeto no está justo en el centro
        // de la mirada
        // AHORA se buscan todos los objetos dentro de ese margen (para detectar mejor los objetos pequeños)
        RaycastHit[] sphereHits = Physics.SphereCastAll(
            _firstPersonCamera.position,
            _aimTolerance,                  // radio de la esfera
            _firstPersonCamera.forward,
            maxRayDistance,
            interactionLayers, // se detectan los recogibles o interactuables, y se ignora el resto (como el suelo)
            QueryTriggerInteraction.Ignore
        );
        // se ordenan los impactos por distancia (del más cercano al más lejano)
        Array.Sort(sphereHits, CompareHitDistances);
        foreach (RaycastHit sphereHit in sphereHits)
        {
            // se comprueba si el impacto corresponde a un objeto válido, si no pasa al siguiente
            if (!TryGetNearbyItem(
                sphereHit.collider, nearby,
                out GameObject candidateItem,
                out InteractableItem candidateInteractable))
            {
                continue;
            }

            // se calcula la dirección hacia el objeto
            Vector3 targetPoint = sphereHit.distance > 0f
                ? sphereHit.point                   // punto de impacto con el collider del objeto
                : sphereHit.collider.bounds.center; // collider del objeto dentro de la esfera
            Vector3 direction = targetPoint - _firstPersonCamera.position;
            // y se ignora si está detrás de la cámara (del jugador)
            if (Vector3.Dot(_firstPersonCamera.forward, direction) < 0f)
                continue;

            // se comprueba que no haya nada delante del objeto
            if (Physics.Raycast(
                    _firstPersonCamera.position,
                    direction.normalized,
                    out RaycastHit obstacle,
                    direction.magnitude,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore)
                // si el rayo impacta contra un obstáculo (como una pared)
                && obstacle.collider != sphereHit.collider)
            {
                // se permite el impacto con otro collider del mismo objeto
                if (!TryGetNearbyItem(
                    obstacle.collider, nearby,
                    out GameObject visibleItem,
                    out InteractableItem visibleInteractable)
                    || visibleItem != candidateItem
                    || visibleInteractable != candidateInteractable)
                {
                    continue;
                }
            }

            // se guardan las referencias del objeto y se indica que se ha encontrado un
            // objeto que se puede coger/interactuar
            item = candidateItem;
            interactable = candidateInteractable;
            return true;
        }

        // si no se ha encontrado ningún objeto, se comprueba si hay alguno en los pies
        return TryFindPickupAtFeet(nearby, out item);
    }

    // Compara la distancia de dos impactos
    private int CompareHitDistances(RaycastHit a, RaycastHit b)
    {
        return a.distance.CompareTo(b.distance);
    }

    // Intenta encontrar un objeto al alcance del jugador que esté siendo mirado
    // (para evitar recoger uno que tenga detrás por ejemplo), y determina si es
    // recogible o interactuable (puzzle)
    private bool TryGetNearbyItem(Collider hitCollider, Collider[] nearby,
                    out GameObject item, out InteractableItem interactable)
    {
        item = null;
        interactable = null;

        // se ignoran los objetos que el jugador ya lleva consigo
        if (hitCollider == null || hitCollider.transform.IsChildOf(transform))
        {
            return false;
        }

        // se comprueba si el objeto al que mira el jugador está dentro del área de recogida
        foreach (Collider collider in nearby)
        {
            // si no se mira, se ignora el objeto
            if (collider != hitCollider)
            {
                continue;
            }

            // se obtiene la capa del GameObject que contiene el collider
            int layerBit = 1 << collider.gameObject.layer;
            // primero se comprueba si pertenece a las capas de objetos interactuables
            if ((_interactLayerMask.value & layerBit) != 0)
            {
                InteractableItem candidate = collider.GetComponentInParent<InteractableItem>();
                if (candidate != null)
                {
                    // si es la tarjeta de seguridad
                    if (candidate.TryGetComponent(out SecurityCard card))
                    {
                        if (card.IsInUse)
                            return false;

                        // si el guardia ya no la lleva, es un objeto recogible
                        if (!card.IsCarriedByGuard)
                        {
                            item = card.gameObject;
                            return true;
                        }
                    }

                    interactable = candidate;
                    return true;
                }
            }

            // después, se comprueba si pertenece a las capas de objetos recogibles
            if ((_pickupLayerMask.value & layerBit) != 0)
            {
                Rigidbody body = collider.attachedRigidbody;
                if (body != null)
                {
                    // si ya lleva el objeto consigo, sale
                    if (body.transform.IsChildOf(transform))
                    {
                        return false;
                    }

                    item = body.gameObject;
                    return true;
                }
            }

            return false;
        }

        return false;
    }
    #endregion

    #region Feet
    // Intenta encontrar un objeto al alcance del jugador que esté situado debajo de él,
    // cerca de los pies de sus pies 
    private bool TryFindPickupAtFeet(Collider[] nearby, out GameObject item)
    {
        item = null;

        // solo se permite si el jugador mira hacia abajo, para evitar coger un objeto
        // mirando al frente por ejemplo
        if (_feetPickupPoint == null || _firstPersonCamera.forward.y > _feetTolerance)
            return false;

        Vector3 center = _feetPickupPoint.position;
        float closestDistance = _feetPickupRadius * _feetPickupRadius;

        foreach (Collider collider in nearby)
        {
            // se comprueba que sea un objeto recogible
            if (!TryGetNearbyItem(
                collider, nearby,
                out GameObject candidateItem,
                out InteractableItem candidateInteractable)
                || candidateItem == null)
            {
                continue;
            }

            // se obtiene el punto del collider más cercano a los pies
            Vector3 targetPoint = collider.ClosestPoint(center);
            // y se calcula su distancia
            float distance = (targetPoint - center).sqrMagnitude;
            // para comprobar si se puede coger, si no sale
            if (distance > closestDistance)
                continue;

            // se obtiene el punto del objeto más cercano a la cámara,
            // para comprobar si se puede alcanzar el objeto desde dicha cámara
            Vector3 visiblePoint =
                collider.ClosestPoint(_firstPersonCamera.position);

            // se comprueba que no haya obstáculos
            if (!CanReachPickupAtFeet(collider, visiblePoint))
                continue;

            // se guarda el objeto
            closestDistance = distance;
            item = candidateItem;
        }

        return item != null;
    }

    // Comprueba si se puede alcanzar el objeto situado bajo el jugador, es decir,
    // si algún obstáculo delante de él
    private bool CanReachPickupAtFeet(Collider targetCollider, Vector3 targetPoint)
    {
        Vector3 direction = targetPoint - _firstPersonCamera.position;

        if (direction.sqrMagnitude < 0.000001f)
            return true;

        // como el objeto está debajo del jugador, el rayo puede colisionar con el
        // propio jugador
        RaycastHit[] hits = Physics.RaycastAll(
            _firstPersonCamera.position,
            direction.normalized,
            direction.magnitude,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (RaycastHit hit in hits)
        {
            // se ignoran los colliders del jugador
            if (hit.collider.transform.IsChildOf(transform))
                continue;

            // se ignoran los colliders del objeto que queremos recoger
            if (hit.collider.attachedRigidbody == targetCollider.attachedRigidbody)
                continue;

            // hay un obstáculo entre ambos
            return false;
        }

        return true;
    }

    #endregion

    #region Drop
    // Intenta soltar un objeto
    private void TryDrop(bool useLeftHand)
    {
        if (_hands == null)
            return;

        bool dropped = useLeftHand ? _hands.TryDropLeft() : _hands.TryDropRight();

        // si no lo ha podido soltar y es un objeto grande, se muestra un mensaje para evitar
        // que parezca un bug
        if (!dropped && _hands.IsHoldingTwoHandedItem)
        {
            if (_cluePanel != null)
            {
                _cluePanel.ShowTemporaryClue("Can't drop it here. Try another position.",
                                                1.5f);
            }
        }
    }
    // Intenta soltar el objeto de la mano izquierda
    public void TryDropLeft()
    {
        TryDrop(true);
    }

    // Intenta soltar el objeto de la mano derecha
    public void TryDropRight()
    {
        TryDrop(false);
    }
    #endregion

    #region Debug
#if UNITY_EDITOR
    // Debug visual de la zona de recogida + mirada del jugador
    private void OnDrawGizmosSelected()
    {
        Vector3 center = transform.position + Vector3.up * _pickupCenterHeight;

        // área de recogida de objetos
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(center, _pickupRadius);

        if (_firstPersonCamera == null) return;

        // línea del raycast
        Vector3 origin = _firstPersonCamera.position;
        float maxRayDistance = _pickupRadius
            + Vector3.Distance(origin, center);
        Vector3 end = origin + _firstPersonCamera.forward * maxRayDistance;
        Gizmos.color = Color.red;
        Gizmos.DrawLine(origin, end);

        // volumen aproximado del spherecast
        Vector3 right = _firstPersonCamera.right * _aimTolerance;
        Vector3 up = _firstPersonCamera.up * _aimTolerance;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(origin, _aimTolerance);
        Gizmos.DrawWireSphere(end, _aimTolerance);
        Gizmos.DrawLine(origin + right, end + right);
        Gizmos.DrawLine(origin - right, end - right);
        Gizmos.DrawLine(origin + up, end + up);
        Gizmos.DrawLine(origin - up, end - up);

        // zona de recogida junto a los pies
        if (_feetPickupPoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(
                _feetPickupPoint.position,
                _feetPickupRadius);
        }
    }
#endif
    #endregion
}
