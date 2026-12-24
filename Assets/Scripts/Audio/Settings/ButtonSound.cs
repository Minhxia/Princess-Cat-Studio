using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]

// Clase que gestiona los efectos de sonido 2D de un botón.
public class ButtonSound : MonoBehaviour
{
    [SerializeField] private SfxId _sound = SfxId.ButtonClick;  // efecto de sonido que se reproduce

    private Button _button;

    private void Awake()
    {
        _button = GetComponent<Button>();
    }

    // Suscripción al evento
    private void OnEnable()
    {
        if (_button != null)
            _button.onClick.AddListener(PlaySound);
    }

    // Desuscripción al evento
    private void OnDisable()
    {
        if (_button != null)
            _button.onClick.RemoveListener(PlaySound);
    }

    // Reproduce el efecto correspondiente
    private void PlaySound()
    {
        AudioManager.Sfx(_sound);
    }
}
