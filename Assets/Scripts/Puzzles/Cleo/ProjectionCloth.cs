using UnityEngine;
using System;

[DisallowMultipleComponent]

// Clase que gestiona la lona para que se vea medio caída o cubriendo el cuadro por completo.
public class ProjectionCloth : MonoBehaviour
{
    [Header("Cloth states")]
    [SerializeField] private GameObject _halfCloth;     // lona medio caída
    [SerializeField] private GameObject _fullCloth;     // lona completa
    [SerializeField] private bool _startsFullyCovered;  // indica si el cuadro comienza tapado

    private bool _isFullyCovered;   // indica si el cuadro está tapado

    public bool IsFullyCovered => _isFullyCovered;
    public event Action<bool> CoverChanged;

    private void Awake()
    {
        if (_halfCloth == null || _fullCloth == null)
        {
            Debug.LogError("[ProjectionCloth] Asigna las dos lonas.", this);
            enabled = false;
            return;
        }

        _isFullyCovered = _startsFullyCovered;
        UpdateVisuals();
    }

    // Actualiza qué lona debe verse
    private void UpdateVisuals()
    {
        _halfCloth.SetActive(!_isFullyCovered);
        _fullCloth.SetActive(_isFullyCovered);
    }

    // Tapa o destapa el cuadro
    public void ToggleCloth()
    {
        if (!isActiveAndEnabled)
            return;

        _isFullyCovered = !_isFullyCovered;
        UpdateVisuals();

        // se manda un aviso al proyector de que ha cambiado la lona
        CoverChanged?.Invoke(_isFullyCovered);
    }
}
