using UnityEngine;
using System.Collections.Generic;

// Clase que marca un objeto como fuente de luz válida para el LightSeeker.
[RequireComponent(typeof(Light))]
public class LightSourceMarker : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private bool _isActive = true;
    [SerializeField, Min(0f)] private float _intensityMultiplier = 1f;
    [SerializeField] private Transform _approachPoint; // punto aprox. al que se dirige el monstruo
    [SerializeField] private bool _canInterruptChase = false; // atrae al monstruo más que el jugador

    private Light _light;

    // registro de fuentes luminosas
    private static readonly HashSet<LightSourceMarker> _sources = new HashSet<LightSourceMarker>();

    #region Getters
    public bool IsActive => _isActive && isActiveAndEnabled && Light != null && Light.enabled;
    public void SetActive(bool active) => _isActive = active;

    public Light Light => _light != null ? _light : (_light = GetComponent<Light>());
    // posición desde la que emite la luz
    public Vector3 EmissionPosition => transform.position;
    // solo Point y Spot se consideran fuentes de atracción individuales
    public bool IsValidType => Light != null && (Light.type == LightType.Point || Light.type == LightType.Spot);

    // intensidad efectiva = intensidad de la luz * multiplicador
    public float EffectiveIntensity => Light != null ? Light.intensity * _intensityMultiplier : 0f;

    public static IEnumerable<LightSourceMarker> Sources => _sources;
    public Vector3 ApproachPosition => _approachPoint != null ? _approachPoint.position : EmissionPosition;
    
    public bool CanInterruptChase => _canInterruptChase;
    #endregion

    #region Unity
    // de esta manera, cualquier luz que tenga el componente, está disponible para
    // el sistema de detección
    private void OnEnable()
    {
        _sources.Add(this);
    }

    private void OnDisable()
    {
        _sources.Remove(this);
    }
    #endregion
}