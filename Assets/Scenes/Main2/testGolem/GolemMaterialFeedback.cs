using UnityEngine;

/// <summary>
/// Cambia el color del material del Golem según su estado actual.
/// Sustituye temporalmente a las animaciones hasta que estén disponibles.
/// </summary>
[DisallowMultipleComponent]
public class GolemMaterialFeedback : MonoBehaviour
{
    public enum GolemVisualState
    {
        Reposo,          // gris piedra
        Ensamblando,     // amarillo
        Escuchando,      // azul claro
        Investigando,    // naranja
        Persiguiendo,    // rojo
        Distraido,       // magenta (caja de música)
        Atacando,        // rojo intenso
        Volviendo        // verde
    }

    [Header("Renderer")]
    [SerializeField] private Renderer _renderer;

    [Header("Colors")]
    [SerializeField] private Color _reposoColor = new Color(0.5f, 0.5f, 0.5f);
    [SerializeField] private Color _ensamblandoColor = new Color(1f, 0.9f, 0.2f);
    [SerializeField] private Color _escuchandoColor = new Color(0.4f, 0.8f, 1f);
    [SerializeField] private Color _investigandoColor = new Color(1f, 0.55f, 0.1f);
    [SerializeField] private Color _persiguiendoColor = new Color(1f, 0.15f, 0.15f);
    [SerializeField] private Color _distraidoColor = new Color(0.9f, 0.2f, 0.9f);
    [SerializeField] private Color _atacandoColor = new Color(1f, 0f, 0f);
    [SerializeField] private Color _volviendoColor = new Color(0.2f, 0.9f, 0.3f);

    [Header("Transition")]
    [SerializeField, Min(0.05f)] private float _colorLerpSpeed = 6f;

    private Material _material;
    private Color _targetColor;
    private Color _currentColor;

    private void Awake()
    {
        if (_renderer == null)
            _renderer = GetComponentInChildren<Renderer>();

        if (_renderer != null)
        {
            // Instanciamos el material para no modificar el asset compartido
            _material = _renderer.material;
            _currentColor = _reposoColor;
            _targetColor = _reposoColor;
            ApplyColor(_currentColor);
        }
    }

    private void Update()
    {
        if (_material == null) return;

        _currentColor = Color.Lerp(_currentColor, _targetColor,
                                   Time.deltaTime * _colorLerpSpeed);
        ApplyColor(_currentColor);
    }
    private void OnDestroy()
    {
        if (_material != null) Destroy(_material);
    }

    public void SetState(GolemVisualState state)
    {
        _targetColor = state switch
        {
            GolemVisualState.Reposo => _reposoColor,
            GolemVisualState.Ensamblando => _ensamblandoColor,
            GolemVisualState.Escuchando => _escuchandoColor,
            GolemVisualState.Investigando => _investigandoColor,
            GolemVisualState.Persiguiendo => _persiguiendoColor,
            GolemVisualState.Distraido => _distraidoColor,
            GolemVisualState.Atacando => _atacandoColor,
            GolemVisualState.Volviendo => _volviendoColor,
            _ => _reposoColor
        };
    }

    private void ApplyColor(Color color)
    {
        if (_material.HasProperty("_BaseColor"))
            _material.SetColor("_BaseColor", color);
        else if (_material.HasProperty("_Color"))
            _material.SetColor("_Color", color);
    }
}