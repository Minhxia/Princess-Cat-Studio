using UnityEngine;
using System.Collections;

public class GlitchEffect : MonoBehaviour
{
    [SerializeField] private CanvasGroup glitchOverlay;

    public IEnumerator PlayGlitch(float duracion)
    {
        float tiempo = 0f;

        glitchOverlay.alpha = 0f;

        while (tiempo < duracion)
        {
            // Interferencias y parpadeos
            glitchOverlay.alpha = Random.Range(0.2f, 1f);

            tiempo += Time.deltaTime;

            yield return new WaitForSeconds(0.04f);
        }

        glitchOverlay.alpha = 0f;
    }
}
