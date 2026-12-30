using UnityEngine;

// Componente auxiliar que marca un objeto como fuente de luz válida para el LightSeeker.
// Se coloca en el mismo GameObject que el componente Light.
[RequireComponent(typeof(Light))]
public class LightSourceMarker : MonoBehaviour
{
    [Header("Configuración")]
    [Tooltip("Si está desactivado, la luz se ignora aunque tenga intensidad.")]
    [SerializeField] private bool _isActive = true;

    [Tooltip("Multiplicador extra para ajustar la intensidad efectiva de esta fuente.")]
    [SerializeField, Min(0f)] private float _intensityMultiplier = 1f;

    private Light _light;

    public Light Light => _light != null ? _light : (_light = GetComponent<Light>());
    public bool IsActive => _isActive && isActiveAndEnabled && Light != null && Light.enabled;
    public float IntensityMultiplier => _intensityMultiplier;

    // Intensidad efectiva: intensidad de la luz * multiplicador
    public float EffectiveIntensity => Light != null ? Light.intensity * _intensityMultiplier : 0f;

    // Alcance de la luz (para Point/Spot)
    public float Range => Light != null ? Light.range : 0f;

    // Posición desde la que emite la luz
    public Vector3 EmissionPosition => transform.position;

    // Solo Point y Spot se consideran fuentes de atracción individuales
    public bool IsValidType => Light != null &&
        (Light.type == LightType.Point || Light.type == LightType.Spot);

    public void SetActive(bool active) => _isActive = active;

    private void OnDrawGizmosSelected()
    {
        if (Light == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, Light.range);
    }
}