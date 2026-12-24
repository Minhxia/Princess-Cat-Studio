using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Slider))]

// Clase que gestiona los sliders de volumen del menú de Ajustes-Audio.
public class VolumeSlider : MonoBehaviour, IPointerUpHandler
{
    [SerializeField] private VolumeChannel _channel = VolumeChannel.Master; // canal de volumen de un slider
    [SerializeField] private bool _playFeedback = true; // indica si se reproduce un sonido al cambiar el volumen

    private Slider _slider;

    private void Awake()
    {
        _slider = GetComponent<Slider>();

        // rango de valores min-máx
        _slider.minValue = 0f;
        _slider.maxValue = 1f;
        // se permiten valores decimales
        _slider.wholeNumbers = false;
    }

    // Suscripción al evento de cambio de valor del slider
    private void OnEnable()
    {
        RefreshValue();
        _slider.onValueChanged.AddListener(OnValueChanged);
    }

    // Desuscripción al evento de cambio de valor del slider
    private void OnDisable()
    {
        _slider.onValueChanged.RemoveListener(OnValueChanged);

        // en este caso, se guardan los valores de los sliders de manera persistente
        if (AudioManager.Instance != null)
            AudioManager.Instance.SaveVolumes();
    }

    // Actualiza la posición del slider para que coincida con el volumen
    private void RefreshValue()
    {
        if (AudioManager.Instance != null)
            // solo se actualiza visualmente, no se debe reproducir ningún sonido!
            _slider.SetValueWithoutNotify(AudioManager.Instance.GetVolume(_channel));
    }

    // Gestiona el cambio de valor del slider
    private void OnValueChanged(float value)
    {
        if (AudioManager.Instance == null)
            return;

        AudioManager.Instance.SetVolume(_channel, value);
    }

    // Reproduce una sola vez el efecto de sonido al soltar el slider
    public void OnPointerUp(PointerEventData eventData)
    {
        if (!_playFeedback || !_slider.IsInteractable()
                || eventData.button != PointerEventData.InputButton.Left)
            return;

        AudioManager.Sfx(SfxId.SliderChange);
    }
}
