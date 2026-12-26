using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

#region Enum
// Efectos de sonido 2D
public enum SfxId
{
    ButtonClick,
    ButtonCancel,
    SliderChange,
    AchievementUnlocked,
    Notification
}

// Música
public enum MusicId
{
    MainMenu,
    Museum,
    Victory,
    GameOver
}

// Canales de volumen
public enum VolumeChannel { Master, Music, Sfx }

// Configuración de un efecto de sonido
[System.Serializable]
public class SfxEntry
{
    public SfxId id;
    public AudioClip[] clips;
    [Range(0f, 1f)] public float volume = 1f;
    // variación aleatoria del tono (por ejemplo, para que los pasos no suenen siempre igual)
    [Range(0f, 0.3f)] public float pitchVariation = 0f;
}

// Configuración de la música
[System.Serializable]
public class MusicEntry
{
    public MusicId id;
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
}
#endregion

[DefaultExecutionOrder(-5)]
[DisallowMultipleComponent]

// Clase que gestiona la música, los efectos de sonido 2D y los ajustes generales del volumen.
public class AudioManager : MonoBehaviour
{
    #region Variables
    // AudioMixer
    private const string MasterParameter = "MasterVolume";
    private const string MusicParameter = "MusicVolume";
    private const string SfxParameter = "SfxVolume";

    private const string MasterKey = "web.audio.master";
    private const string MusicKey = "web.audio.music";
    private const string SfxKey = "web.audio.sfx";

    public static AudioManager Instance { get; private set; }   // instancia única del AudioManager

    [Header("AudioMixer")]
    [SerializeField] private AudioMixer _mixer;
    [SerializeField] private AudioMixerGroup _uiOutput;
    [SerializeField] private AudioMixerGroup _musicOutput;

    [Header("2D Sound library")]
    [SerializeField] private SfxEntry[] _sfxLibrary;
    [SerializeField] private MusicEntry[] _musicLibrary;

    [Header("Settings")]
    [SerializeField, Range(1, 16)] private int _sfxVoices = 6;
    [SerializeField, Min(0f)] private float _musicFadeSeconds = 0.75f;

    // diccionarios para almacenar los efectos y la música, respectivamente, por su id
    private readonly Dictionary<SfxId, SfxEntry> _sfxById = new Dictionary<SfxId, SfxEntry>();
    private readonly Dictionary<MusicId, MusicEntry> _musicById = new Dictionary<MusicId, MusicEntry>();
    private readonly HashSet<SfxId> _warnedSounds = new HashSet<SfxId>(); // ids de los efectos/música no encontrados

    // fuentes
    private AudioSource[] _sfxSources;
    private AudioSource _musicSource;
    private int _nextSourceIndex;   // id de la siguiente fuente que se va a reutilizar
    private Coroutine _musicRoutine;
    private MusicEntry _requestedMusic;
    private MusicEntry _playingMusic;

    // fundido de los efectos/música, para que no haya un corte brusco
    private float _musicFade = 1f;
    private float _pauseMusicGain = 1f;

    // volumen
    private float _masterVolume = 1f;
    private float _musicVolume = 1f;
    private float _sfxVolume = 1f;
    private bool _mixerInitialized;
    #endregion

    #region Unity
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (Instance != null)
            return;

        GameObject prefab = Resources.Load<GameObject>("AudioManager");

        if (prefab == null)
        {
            Debug.LogError("No se encuentra el prefab AudioManager.");
            return;
        }

        Instantiate(prefab);
    }
    private void Awake()
    {
        // se comprueba que solo exista una instancia del AudioManager
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // se crean los diccionarios de efectos/música
        BuildLibrary();
        // se crean las fuentes de audio
        CreateSources();
        // y se recuperan los volúmenes guardados anteriomente
        LoadVolumes();
    }

    private void Start()
    {
        if (_mixer == null || _uiOutput == null || _musicOutput == null)
            Debug.LogError("[AudioManager] Asigna el Audio Mixer, y los grupos UI y Music.", this);

        _mixerInitialized = true;
        // se aplican los volúmenes cargados
        ApplyVolumes();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            AudioListener.pause = false;
            Instance = null;
        }
    }
    #endregion

    #region 2D Sfx
    // Reproduce un efecto de sonido
    public void PlaySfx(SfxId id)
    {
        SfxEntry entry;
        AudioClip clip = null;

        // se busca el efecto y se selecciona un clip
        if (_sfxById.TryGetValue(id, out entry))
            clip = GetRandomClip(entry.clips);

        if (clip == null)
        {
            // se añade el id si no se ha encontrado un clip, para evitar que salgan un
            // montón de avisos en la consola
            if (_warnedSounds.Add(id))
                Debug.LogWarning("[AudioManager] No hay clip asignado para " + id, this);
            return;
        }

        // se le asigna una fuente
        AudioSource source = GetFreeSfxSource();
        // y se para si estaba sonando algo antes
        source.Stop();

        source.clip = clip;
        source.volume = entry.volume;
        source.pitch = 1f + Random.Range(-entry.pitchVariation, entry.pitchVariation);

        // finalmente, se reproduce como tal
        source.Play();
    }

    // Busca y devuelve una fuente de audio que esté libre, es decir, que no esté reproduciendo
    // ningún sonido en ese momento
    private AudioSource GetFreeSfxSource()
    {
        foreach (AudioSource source in _sfxSources)
        {
            if (!source.isPlaying)
                return source;
        }

        // se van reutilizando todas, siempre intentando que sea la siguiente a la última
        // utilizada
        AudioSource reused = _sfxSources[_nextSourceIndex];
        _nextSourceIndex = (_nextSourceIndex + 1) % _sfxSources.Length;
        return reused;
    }

    // Elige un clip aletorio (si solo hay uno, devuelve ese mismo)
    private AudioClip GetRandomClip(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0)
        {
            Debug.Log("[AudioManager] No hay clips de sonido asignados en el Inspector.");
            return null;
        }

        return clips[Random.Range(0, clips.Length)];
    }
    #endregion

    #region Music
    // Reproduce una pista de música
    public void PlayMusic(MusicId id)
    {
        MusicEntry entry;

        // se busca la pista
        if (!_musicById.TryGetValue(id, out entry) || entry.clip == null)
        {
            Debug.LogWarning("[AudioManager] No hay música asignada para " + id, this);
            return;
        }

        // se comprueba si esa pista ya se está reproduciendo (para no empezarla desde el principio
        // otra vez) o está en proceso de transición de una a otra (fundido)
        if (_requestedMusic == entry && (_musicRoutine != null || _musicSource.isPlaying))
            return;

        // finalmente, se guarda
        _requestedMusic = entry;
        // y se inicia el cambio de música
        RestartMusicRoutine(entry);
    }

    // Para la música de manera progresiva (fundido, pero en este caso a silencio)
    public void StopMusic()
    {
        // si no está sonando nada o hay un transición en marcha, sale
        if (_requestedMusic == null && _musicRoutine == null && !_musicSource.isPlaying)
            return;

        _requestedMusic = null;
        // se le pasa null para indicar que se va a detener la pista actual SIN reproducir
        // otra después
        RestartMusicRoutine(null);
    }

    // Gestiona las corrutinas para parar y/o cambiar de música
    private void RestartMusicRoutine(MusicEntry next)
    {
        if (_musicRoutine != null)
            StopCoroutine(_musicRoutine);

        _musicRoutine = StartCoroutine(SwitchMusic(next));
    }

    // Realiza el cambio de una pista de música a otra
    private IEnumerator SwitchMusic(MusicEntry next)
    {
        // se reduce progresivamente el volumen de la música
        if (_musicSource.isPlaying)
            yield return Fade(0f);

        _musicSource.Stop();
        _playingMusic = null;

        // se le asigna a la fuente la nueva pista
        if (next != null)
        {
            _playingMusic = next;
            _musicSource.clip = next.clip;
            _musicFade = 0f;
            ApplyMusicGain();
            _musicSource.Play();
            // se aumenta progresivamente el volumen de la música
            yield return Fade(1f);
        }

        // Permite que StartCoroutine devuelva su referencia antes de limpiarla.
        yield return null;
        _musicRoutine = null;
    }

    // Gestiona el aumento o la disminución del volumen de la música de manera progresiva
    private IEnumerator Fade(float target)
    {
        float start = _musicFade;
        float duration = _musicFadeSeconds; // duración del fundido

        // para que también funcione con el juego pausado, se usa "unscaled"
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            _musicFade = Mathf.Lerp(start, target, t / duration); // cambio progresivo
            ApplyMusicGain();
            yield return null;
        }

        _musicFade = target;
        ApplyMusicGain();
    }

    // Calcula y aplica el volumen local de la fuente
    private void ApplyMusicGain()
    {
        if (_musicSource == null)
            return;

        float entryVolume = _playingMusic != null ? _playingMusic.volume : 1f;
        // se tienen en cuenta el volumen individual de la pista, el fundido y la reducción
        // de volumen durante la pausa
        _musicSource.volume = entryVolume * _musicFade * _pauseMusicGain;
    }
    #endregion

    #region Volume
    // Devuelve el volumen de un canal
    public float GetVolume(VolumeChannel channel)
    {
        switch (channel)
        {
            case VolumeChannel.Music:
                return _musicVolume;

            case VolumeChannel.Sfx:
                return _sfxVolume;

            default:
                return _masterVolume;
        }
    }

    // Asigna el volumen a un canal cuando se modifican los sliders del volumen
    public void SetVolume(VolumeChannel channel, float value)
    {
        value = Mathf.Clamp01(value);

        // se actualiza el volumen correspondiente y se guarda
        switch (channel)
        {
            case VolumeChannel.Master:
                _masterVolume = value;
                PlayerPrefs.SetFloat(MasterKey, value);
                break;

            case VolumeChannel.Music:
                _musicVolume = value;
                PlayerPrefs.SetFloat(MusicKey, value);
                break;

            case VolumeChannel.Sfx:
                _sfxVolume = value;
                PlayerPrefs.SetFloat(SfxKey, value);
                break;
        }

        // se aplica el volumen al mixer si ya está inicializado
        if (_mixerInitialized)
            ApplyVolumes();
    }

    // Aplica los tres volúmenes en el AudioMixer
    private void ApplyVolumes()
    {
        if (_mixer == null)
            return;

        SetMixerVolume(MasterParameter, _masterVolume);
        SetMixerVolume(MusicParameter, _musicVolume);
        SetMixerVolume(SfxParameter, _sfxVolume);
    }

    // Calcula en decibelios el valor entre 0 y 1 de los sliders
    private void SetMixerVolume(string parameter, float value)
    {
        // se calcula su atenuación, de ahí los valores negativos
        float decibels = value <= 0f ? -80f : Mathf.Max(-80f, 20f * Mathf.Log10(value));
        if (!_mixer.SetFloat(parameter, decibels))
            Debug.LogWarning("[AudioManager] No se encuentra el parámetro " + parameter, this);
    }

    // Recupera los ajustes de volumen guardados en sesiones anteriores
    private void LoadVolumes()
    {
        _masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterKey, 1f));
        _musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1f));
        _sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 1f));
    }

    // Guarda los ajustes de volumen de manera persistente para poder recuperarlos en
    // sesiones posteriores
    public void SaveVolumes()
    {
        PlayerPrefs.Save();
    }
    #endregion

    #region Setup
    // Alamacena los clips de los efectos y la música en sus respectivos diccionarios
    private void BuildLibrary()
    {
        // efectos
        if (_sfxLibrary != null)
        {
            foreach (SfxEntry entry in _sfxLibrary)
            {
                if (entry != null)
                    _sfxById[entry.id] = entry;
            }
        }

        // música
        if (_musicLibrary != null)
        {
            foreach (MusicEntry entry in _musicLibrary)
            {
                if (entry != null)
                    _musicById[entry.id] = entry;
            }
        }
    }

    // Crea las fuentes de audio para los efectos y la música
    private void CreateSources()
    {
        // para los efectos hay varias, porque se puede reproducir varios a la vez
        // durante el juego
        _sfxSources = new AudioSource[Mathf.Max(1, _sfxVoices)];
        for (int i = 0; i < _sfxSources.Length; i++)
            _sfxSources[i] = CreateSource("UI " + i, _uiOutput);

        // para la música solo hace falta una, que se reproduce en bucle
        _musicSource = CreateSource("Music", _musicOutput);
        _musicSource.loop = true;
    }

    // Crea una fuente de audio como tal
    private AudioSource CreateSource(string sourceName, AudioMixerGroup outputGroup)
    {
        GameObject child = new GameObject(sourceName);
        child.transform.SetParent(transform, false);

        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;   // para reproducir audio 2D
        source.ignoreListenerPause = true;  // se va a poder oír durante la pausa (los botones, por ejemplo)
        source.outputAudioMixerGroup = outputGroup;

        return source;
    }
    #endregion

    #region Auxiliar
    // Reproduce un efecto de sonido dado su id
    public static void Sfx(SfxId id)
    {
        if (Instance != null)
            Instance.PlaySfx(id);
    }

    // Reproduce la música dado su id
    public static void Music(MusicId id)
    {
        if (Instance != null)
            Instance.PlayMusic(id);
    }

    // Reduce la música de manera temporal cuando se abre el menú de pausa
    public static void SetMusicAttenuated(bool paused)
    {
        if (Instance == null)
            return;

        Instance._pauseMusicGain = paused ? 0.3f : 1f;
        Instance.ApplyMusicGain();
    }

    // Pausa o reanuda el audio general de la escena, excepto las fuentes que lo ignoren
    // (en este caso, se tienen que seguir oyendo los efectos de los botones del menú de pausa)
    public void SetWorldAudioPaused(bool paused)
    {
        AudioListener.pause = paused;
    }
    #endregion
}
