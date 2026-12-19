using System.Collections;
using UnityEngine;

// IMPORTANTE: este script tiene que estar en la cámara que RENDERIZA la escena
// (si usas Render Texture pixelada, la cámara que tiene el Target Texture).
[RequireComponent(typeof(Camera))]
public class RetroGlitchController : MonoBehaviour
{
    [SerializeField] private Material glitchMaterial;

    [Header("Aspecto del glitch")]
    [SerializeField, Range(0f, 1f)] private float scanlines = 0.8f;
    [SerializeField, Range(0f, 0.05f)] private float rgbSplit = 0.025f;
    [SerializeField, Range(0f, 1f)] private float noise = 0.7f;
    [SerializeField, Range(0f, 0.3f)] private float blockShift = 0.12f;

    private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
    private static readonly int ScanlinesId = Shader.PropertyToID("_Scanlines");
    private static readonly int RgbSplitId = Shader.PropertyToID("_RGBSplit");
    private static readonly int NoiseId = Shader.PropertyToID("_Noise");
    private static readonly int BlockShiftId = Shader.PropertyToID("_BlockShift");
    private static readonly int FadeId = Shader.PropertyToID("_Fade");

    private Material _mat;   // instancia propia: no modifica el asset del proyecto
    private bool _active;

    private void Awake()
    {
        if (glitchMaterial == null)
        {
            Debug.LogError("[RetroGlitch] No se ha asignado MAT_RetroGlitch.", this);
            return;
        }

        _mat = new Material(glitchMaterial);
        ResetGlitch();
    }

    private void OnDestroy()
    {
        if (_mat != null)
            Destroy(_mat);
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (_mat != null && _active)
            Graphics.Blit(source, destination, _mat);
        else
            Graphics.Blit(source, destination);
    }

    // keepOnAtEnd = true: al acabar deja la pantalla en estática (ideal antes de cargar Game Over)
    public IEnumerator PlayGlitch(float duration, bool keepOnAtEnd = true)
    {
        if (_mat == null)
            yield break;

        _active = true;

        _mat.SetFloat(ScanlinesId, scanlines);
        _mat.SetFloat(RgbSplitId, rgbSplit);
        _mat.SetFloat(NoiseId, noise);
        _mat.SetFloat(BlockShiftId, blockShift);
        _mat.SetFloat(FadeId, 0f);

        float time = 0f;

        while (time < duration)
        {
            float p = time / duration;

            // Sube rápido durante el primer 25 % y se mantiene alto
            float ramp = Mathf.Clamp01(p / 0.25f);
            float intensity = Mathf.Lerp(0.4f, 1f, ramp) * Random.Range(0.75f, 1f);

            // Picos de máxima intensidad al azar
            if (Random.value < 0.12f)
                intensity = 1f;

            _mat.SetFloat(IntensityId, intensity);

            // El último 30 % se va fundiendo a estática
            _mat.SetFloat(FadeId, Mathf.InverseLerp(0.7f, 1f, p));

            time += Time.unscaledDeltaTime;
            yield return null;
        }

        if (keepOnAtEnd)
        {
            _mat.SetFloat(IntensityId, 1f);
            _mat.SetFloat(FadeId, 1f);
        }
        else
        {
            ResetGlitch();
        }
    }

    public void ResetGlitch()
    {
        _active = false;

        if (_mat == null)
            return;

        _mat.SetFloat(IntensityId, 0f);
        _mat.SetFloat(FadeId, 0f);
    }
}