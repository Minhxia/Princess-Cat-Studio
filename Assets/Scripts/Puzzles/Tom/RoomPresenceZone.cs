using UnityEngine;

[DisallowMultipleComponent]

// Clase que detecta si un personaje, ya sea el guardia o el jugador, se encuentran dentro de una sala
// (en este caso, de la sala 10).
public class RoomPresenceZone : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform _player;
    [SerializeField] private Transform _guard;

    [Header("Room volumes")]
    [SerializeField] private BoxCollider[] _volumes;    // array con los colliders de la sala

    public Transform Player => _player;
    public bool IsPlayerInside => Contains(_player);
    public bool IsGuardInside => Contains(_guard);

    // Comprueba la posición del personaje con respecto a las coordenadas de cada collider de la sala
    private bool Contains(Transform character)
    {
        if (character == null || !character.gameObject.activeInHierarchy || _volumes == null)
            return false;

        // se van comprobando todos los colliders
        foreach (BoxCollider volume in _volumes)
        {
            if (volume == null || !volume.enabled || !volume.gameObject.activeInHierarchy)
                continue;

            // se transforma la posición del personaje a coordenadas locales
            Vector3 point = volume.transform.InverseTransformPoint(character.position) - volume.center;
            
            // se divide el volumen por la mitad, esto se hace para poder comparar la distancia del
            // personaje con respecto al centro del volumen
            Vector3 halfSize = volume.size * 0.5f;
            // finalmente, se comprueba si el personaje está dentro
            if (Mathf.Abs(point.x) <= halfSize.x && Mathf.Abs(point.y) <= halfSize.y && Mathf.Abs(point.z) <= halfSize.z)
                return true;
        }

        return false;
    }
}
