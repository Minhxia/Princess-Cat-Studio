using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerDeathSeequence : MonoBehaviour
{
    [Header("Efectos")]
    [SerializeField] private CameraShake cameraShake;
    [SerializeField] private RetroGlitchController glitchController;

    [Header("Configuracion")]
    [SerializeField] private float duracionEfectos = 2f;
    [SerializeField] private float intensidadSacudida = 0.12f;
    [SerializeField, Min(0f)] private float retrasoGlitch = 0.5f;

    [Header("Movimiento")]
    [SerializeField] private MonoBehaviour[] scriptsMovimiento;

    //[Header("Escena Game Over")]
    //[SerializeField] private string escenaGameOver = "GameOver";

    private bool estaMuerto = false;

    public void SerAtrapado()
    {
        if (estaMuerto) return;

        estaMuerto = true;

        StartCoroutine(SecuenciaMuerte());
    }

    private IEnumerator SecuenciaMuerte()
    {
        // se bloquean los controles del jugador
        foreach (MonoBehaviour script in scriptsMovimiento)
        {
            if (script != null)
                script.enabled = false;
        }

        // se inicia la sacudida de la cámara
        if (cameraShake != null)
        {
            StartCoroutine(
                cameraShake.Shake(duracionEfectos, intensidadSacudida)
            );
        }

        // se espera un momento para que se aprecie la sacudida
        float retraso = Mathf.Clamp(retrasoGlitch, 0f, duracionEfectos);

        if (retraso > 0f)
            yield return new WaitForSecondsRealtime(retraso);

        // se calcula el tiempo restante de la secuencia
        float duracionGlitch = duracionEfectos - retraso;

        // se ejecuta el glitch mientras continúa la sacudida
        if (glitchController != null && duracionGlitch > 0f)
        {
            yield return StartCoroutine(
                glitchController.PlayGlitch(duracionGlitch)
            );
        }
        else if (duracionGlitch > 0f)
        {
            yield return new WaitForSecondsRealtime(duracionGlitch);
        }

        // se finaliza la derrota
        GameManager.Instance.CompleteLose();
    }
}
