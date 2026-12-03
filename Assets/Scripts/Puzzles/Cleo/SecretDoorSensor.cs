using UnityEngine;

[RequireComponent(typeof(BoxCollider))]

// Clase que gestiona la zona que detecta al jugador delante de la puerta secreta cuando el
// código ya se ha introducido correctamente (así se abre/cierra automáticamente).
public class SecretDoorSensor : MonoBehaviour
{
    [SerializeField] private GameManager _gameManager;
    [SerializeField] private PlayerHands _playerHands;
    [SerializeField] private SecurityDoor _door;

    private bool _unlocked;

    // Apertura de la puerta, mientras el jugador se encuentre enfrente de la puerta
    private void OnTriggerStay(Collider other)
    {
        TryOpenForPlayer(other);
    }

    // Comprueba si hay que abrir la puerta (si el jugador está cerca y ya ha introducido el
    // código correctamente)
    private void TryOpenForPlayer(Collider other)
    {
        if (!_unlocked || _gameManager == null || !_gameManager.IsPlaying
            || _playerHands == null || !_playerHands.isActiveAndEnabled
            || _door == null || !_door.isActiveAndEnabled || Time.timeScale <= 0f)
            return;

        // se comprueba que quien entra en la zona es el jugador
        PlayerHands enteringPlayer = other.GetComponentInParent<PlayerHands>();
        if (enteringPlayer == _playerHands)
            _door.Open();
    }

    // Indica que se ha desbloqueado la puerta
    public void Unlock()
    {
        _unlocked = true;
    }
}
