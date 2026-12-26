using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]

// Clase que gestiona los sonidos en 3D. Cualquier elemento del museo (una puerta, un cajón,
// un personaje, etc.) puede reproducir sus propios sonidos y generar ruido que se puede detectar.
public class SoundEmitter3D : MonoBehaviour
{
    [Header("Sound")]
    [SerializeField] private AudioClip[] _clips;
    [SerializeField, Range(0f, 0.3f)] private float _pitchVariation = 0f;

    [Header("Noise")]
    [SerializeField] private bool _emitNoise = false;   // indica si el sonido puede ser detectado
    [SerializeField, Min(0f)] private float _noiseRadius = 8f;  // alcance del ruido
    [SerializeField, Range(0f, 1f)] private float _noiseLoudness = 1f;  // intensidad del ruido
    [SerializeField] private GameObject _noiseSource;   // objeto que ha hecho el ruido

    private AudioSource _audioSource;
    private SoundOcclusion _occlusion;  // atenuación del sonido cuando hay obstáculos

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        _occlusion = GetComponent<SoundOcclusion>();

        _audioSource.spatialBlend = 1f; // = sonido 3D
        _audioSource.playOnAwake = false;
        _audioSource.ignoreListenerPause = false;
    }

    // Reproduce un clip de sonido
    public void Play()
    {
        if (!CanEmit())
            return;

        AudioClip clip = GetRandomClip();

        if (clip != null)
        {
            PrepareAudio();
            _audioSource.PlayOneShot(clip);
        }

        EmitNoise();
    }

    // Comprueba si puede emitir un sonido y, por tanto, hacer ruido
    private bool CanEmit()
    {
        return isActiveAndEnabled && !AudioListener.pause && _audioSource != null;
    }

    // Emite el ruido como tal, dando la señal
    public void EmitNoise()
    {
        // si el alcance o intensidad del ruido son cero, sale
        if (!CanEmit() || !_emitNoise || _noiseRadius <= 0f || _noiseLoudness <= 0f)
            return;

        // se identifica qué objeto ha generado el ruido (si el padre del objeto o él mismo)
        GameObject source = _noiseSource != null ? _noiseSource : gameObject;

        NoiseEvent.NoiseSystem.EmitNoise(
            transform.position, // posición
            _noiseRadius,       // alcance
            _noiseLoudness,     // intensidad
            source              // objeto que ha hecho el ruido
        );
    }

    // Elige un clip aletorio (si solo hay uno, devuelve ese mismo)
    private AudioClip GetRandomClip()
    {
        if (_clips == null || _clips.Length == 0)
        {
            Debug.Log("[SoundEmitter3D] No hay clips de sonido asignados en el Inspector.");
            return null;
        }

        return _clips[Random.Range(0, _clips.Length)];
    }


    // Reproduce un clip de sonido en bucle
    public void StartLoop()
    {
        if (!CanEmit() || _audioSource.isPlaying)
            return;

        AudioClip clip = GetRandomClip();
        if (clip == null)
            return;

        PrepareAudio();
        _audioSource.clip = clip;
        _audioSource.loop = true;
        _audioSource.Play();
        EmitNoise();
    }

    // Detiene la reproducción en bucle de un clip
    public void StopLoop()
    {
        if (_audioSource == null)
            return;

        _audioSource.Stop();
        _audioSource.loop = false;
    }


    // Prepara el sonido antes de que se reproduzca, aplicándole oclusión y/o variación del tono
    // cuando sea necesario
    private void PrepareAudio()
    {
        // se comprueba si hay algún obstáculo alrededor del objeto
        if (_occlusion != null && _occlusion.isActiveAndEnabled && !_audioSource.isPlaying)
            _occlusion.RefreshImmediately();

        _audioSource.pitch = 1f + Random.Range(-_pitchVariation, _pitchVariation);
    }


}
