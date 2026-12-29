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
        // Bloquear el movimiento del jugador
        foreach (MonoBehaviour script in scriptsMovimiento)
        {
            if (script != null)
                script.enabled = false;
        }

        // Ejecutar sacudida de camara
        if (cameraShake != null)
        {
            StartCoroutine(
                cameraShake.Shake(duracionEfectos, intensidadSacudida)
            );
        }

        // Ejecutar el glitch y esperar a que termine
        if (glitchController != null)
        {
            yield return StartCoroutine(
                glitchController.PlayGlitch(duracionEfectos)
            );
        }

        // Cargar la escena de Game Over
        // Finalizar la derrota cuando terminan los efectos
        GameManager.Instance.CompleteLose();
    }
}
