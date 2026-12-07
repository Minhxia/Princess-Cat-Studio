using UnityEngine;
using TMPro;
using System.Collections;

// Clase que gestiona el panel de lectura de la pista
public class CluePanelUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_Text _clueText;

    private Coroutine _hideRoutine; // corrutina de la cuenta atrás para volver a ocultar el panel

    // indica si el panel de la pista está activo y mostrándose
    public bool IsOpen => _panel != null && _panel.activeInHierarchy;

    #region Unity
    private void Awake()
    {
        if (_panel != null)
            _panel.SetActive(false);
    }
    
    private void OnDisable()
    {
        if (_hideRoutine != null)
        {
            StopCoroutine(_hideRoutine);
            _hideRoutine = null;
        }

        if (_panel != null)
            _panel.SetActive(false);
    }
    #endregion

    #region Clue
    // Muestra el panel con el texto de la pista
    /*public bool ShowClue(string clue)
    {
        if (!isActiveAndEnabled || _panel == null || _clueText == null
                || string.IsNullOrWhiteSpace(clue))
        {
            Debug.LogWarning("[CluePanelUI] Asigna todo lo necesario en el Inspector.", this);
            return false;
        }

        _clueText.text = clue;
        _panel.SetActive(true);
        return _panel.activeInHierarchy;
    }*/

    // Muestra el panel con el texto de la pista durante unos segundos
    public bool ShowTemporaryClue(string clue, float seconds)
    {
        if (!isActiveAndEnabled || _panel == null || _clueText == null
                || string.IsNullOrWhiteSpace(clue))
        {
            Debug.LogWarning("[CluePanelUI] Asigna todo lo necesario en el Inspector.", this);
            return false;
        }

        // en caso de que hubiera otra pista visible, se reinicia el tiempo
        if (_hideRoutine != null)
        {
            StopCoroutine(_hideRoutine);
            _hideRoutine = null;
        }

        // se asigna el texto de la pista y se muestra
        _clueText.text = clue;
        _panel.SetActive(true);

        if (!_panel.activeInHierarchy)
            return false;

        _hideRoutine = StartCoroutine(HideAfterSeconds(Mathf.Max(0.1f, seconds)));
        return true;
    }

    // Cierra el panel de la pista
    /*public void Close()
    {
        if (_panel != null)
            _panel.SetActive(false);
    }*/

    // Corrutina para cerrar el panel tras unos segundos (así evitamos que el jugador se quede
    // con el panel de la pista abierto si no pulsa F para cerrarlo)
    private IEnumerator HideAfterSeconds(float seconds)
    {
        yield return new WaitForSeconds(seconds);

        _hideRoutine = null;
        _panel.SetActive(false);
    }
    #endregion
}
