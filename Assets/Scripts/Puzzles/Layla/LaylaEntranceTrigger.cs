using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider))]

// Clase que controla cuando el jugador ha entrado en uno de los triggers de las entradas a la sala 1.
public class LaylaEntranceTrigger : MonoBehaviour
{
    [SerializeField] private LadderPuzzle _ladderPuzzle;

    private void OnTriggerEnter(Collider other)
    {
        if (_ladderPuzzle == null)
            return;

        // se comprueba si ha entrado el jugador
        CharacterController controller = other as CharacterController;

        if (controller == null)
            return;

        FirstPersonCameraController cameraController = controller.GetComponent<FirstPersonCameraController>();

        if (cameraController != null)
        {
            _ladderPuzzle.TryIntroduceLayla(cameraController);
        }
    }
}
