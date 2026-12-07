using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]

// Clase que crea un haz de luz entre la lente del proyector y la lona (para que sea más realista).
public class ProjectorLightBeam : MonoBehaviour
{
    [Header("Light beam configuration")]
    [SerializeField] private Transform _lensPoint;    // punto origen delante de la lente del proyector
    [SerializeField] private Transform _clothPoint;   // punto final de la lona
    [SerializeField] private Collider clothCollider;  // collider de la lonta
    [SerializeField] private Light _projectorSpot;    // gameobject de la luz como tal (spot light)
    [SerializeField] private float _distanceFromCloth = 0.05f;  // distancia a la lona (para que se quede un poco por delante)
    [SerializeField, Range(8, 64)] private int _segments = 24;  // número de lados del círculo

    private Mesh _beamMesh;     // mesh del haz de luz
    private Vector3[] _vertices; // array de vértices

    private void Awake()
    {
        // se crea la nueva malla para el haz de luz
        _beamMesh = new Mesh { name = "Projector light beam" };
        _beamMesh.MarkDynamic();

        // se reserva el espacio para los vértices
        _vertices = new Vector3[_segments + 1]; // 24 + 1 porque ese extra es para la punta
        int[] triangles = new int[_segments * 3];

        // se crean los triángulos, cada triángulo une la punta con dos vértices del círculo
        for (int i = 0; i < _segments; i++)
        {
            int next = (i + 1) % _segments;

            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = next + 1;
        }

        _beamMesh.vertices = _vertices;
        _beamMesh.triangles = triangles;
        // finalmente, se asigna la malla al mesh filter
        GetComponent<MeshFilter>().sharedMesh = _beamMesh;
    }

    private void LateUpdate()
    {
        if (_lensPoint == null || _clothPoint == null || _projectorSpot == null)
            return;

        // dirección y distancia 
        Vector3 start = _lensPoint.position;
        Vector3 toCloth = _clothPoint.position - start; // vector que va de la lente a la lona
        float maxDistance = toCloth.magnitude;
        // si no hay separación entre ellas, sale
        if (maxDistance <= 0f)
            return;

        Vector3 direction = toCloth / maxDistance;
        float beamDistance = maxDistance;

        // si el rayo toca la lona, el cono termina en ese punto para que no se vea por detrás de ella
        if (clothCollider != null && clothCollider.enabled && clothCollider.gameObject.activeInHierarchy
                && clothCollider.Raycast(new Ray(start, direction),out RaycastHit hit,maxDistance))
        {
            beamDistance = hit.distance;
        }

        // longitud
        float length = beamDistance - _distanceFromCloth;
        // si no hay separación entre ellas, sale
        if (length <= 0f)
            return;

        Vector3 end = start + direction * length;

        // ancho del extremo (el círculo)
        float radius = Mathf.Tan(_projectorSpot.spotAngle * Mathf.Deg2Rad * 0.5f) * length;
        // orientación del círculo (perpendicular al haz)
        // dirección right
        Vector3 right = Vector3.Cross(direction, Vector3.up);
        if (right.sqrMagnitude < 0.001f)
            right = Vector3.Cross(direction, Vector3.right);
        right.Normalize();
        // dirección up
        Vector3 up = Vector3.Cross(right, direction).normalized;

        // posición de los vértices
        // (cuidado! los vértices de la malla se guardan en coordenadas locales del objeto,
        // no del mundo)
        // el primero corresponde a la punta
        _vertices[0] = transform.InverseTransformPoint(start);
        // el resto son los vértices del círculo en la lona
        for (int i = 0; i < _segments; i++)
        {
            float angle = i * Mathf.PI * 2f / _segments;
            Vector3 point = end + radius * (Mathf.Cos(angle) * right + Mathf.Sin(angle) * up);

            _vertices[i + 1] = transform.InverseTransformPoint(point);
        }

        _beamMesh.vertices = _vertices;
        _beamMesh.RecalculateBounds();
    }

    private void OnDestroy()
    {
        // se libera la malla
        if (_beamMesh != null)
            Destroy(_beamMesh);
    }
}
