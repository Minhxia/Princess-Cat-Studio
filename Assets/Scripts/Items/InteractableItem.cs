using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]

// Clase que representa un objeto con una interacción distinta de la de recogida (por ejemplo,
// un puzzle)
public class InteractableItem : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private bool _interactionEnabled = true;
    [SerializeField] private UnityEvent _onInteract = new UnityEvent();

    [Header("Visual feedback")]
    [SerializeField] private PickupOutline _interactionOutline;
    [SerializeField] private string _interactionPrompt = "[F] Interact";

    public bool CanInteract => isActiveAndEnabled && _interactionEnabled;
    public PickupOutline InteractionOutline => _interactionOutline;

    public string InteractionPrompt => string.IsNullOrWhiteSpace(_interactionPrompt)
        ? "[F] Interact" : _interactionPrompt;

    // Solicita la acción configurada (la del puzzle)
    public bool TryInteract()
    {
        if (!CanInteract)
            return false;

        _onInteract?.Invoke();
        return true;
    }

    #region Setters
    // Permite activar o desactivar la interacción del gameobject
    public void SetInteractionEnabled(bool interaction)
    {
        _interactionEnabled = interaction;
        //enabled = interaction;
    }

    // Permite activar o desactivar el contorno del gameobject
    public void SetHighlightedEnabled(bool highlighted)
    {
        _interactionOutline.SetHighlighted(highlighted);
        //_interactionOutline.enabled = highlighted;
    }

    // Permite cambiar a otro contorno dado
    public void SetInteractionOutline(PickupOutline outline)
    {
        // si es sí mismo, sale
        if (_interactionOutline == outline)
            return;

        // se "apaga" el actual
        if (_interactionOutline != null)
            _interactionOutline.SetHighlighted(false);
        // y se "enciende" el que se ha dado
        _interactionOutline = outline;
    }

    // Permite cambiar el mensaje de interacción que muestra el gameobject
    public void SetInteractionPrompt(string interactionPrompt)
    {
        _interactionPrompt = interactionPrompt;
    }
    #endregion
}
