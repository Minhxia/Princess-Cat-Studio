using UnityEngine;

[DisallowMultipleComponent]

// Clase que configura el radio de seguridad de cada objeto, ya que cada uno tiene un tamaño
// distinto (quizás más adelante tenga alguna funcionalidad más).
public class ItemDropSettings : MonoBehaviour
{
    [SerializeField, Min(0.001f)] private float _radius = 0.1f;
    [SerializeField] private Vector3 _center = Vector3.zero;

    // Getters
    public float Radius => _radius;
    public Vector3 Center => transform.TransformPoint(_center);

    #if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(Center, Radius);
    }
    #endif
}
