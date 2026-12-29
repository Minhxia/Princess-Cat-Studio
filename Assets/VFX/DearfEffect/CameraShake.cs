using System.Collections;
using UnityEngine;

public class CameraShake : MonoBehaviour
{
    public IEnumerator Shake(float duracion, float intensidad)
    {
        // La pose se guarda AQUÍ (al empezar), no en Awake: si la cámara ya ha
        // girado con el ratón, al terminar no vuelve a la rotación inicial de la escena.
        Vector3 posicionInicial = transform.localPosition;
        Quaternion rotacionInicial = transform.localRotation;

        float tiempo = 0f;

        while (tiempo < duracion)
        {
            float x = Random.Range(-1f, 1f) * intensidad;
            float y = Random.Range(-1f, 1f) * intensidad;
            float z = Random.Range(-1f, 1f) * intensidad;

            transform.localPosition = posicionInicial + new Vector3(x, y, z);
            transform.localRotation = rotacionInicial * Quaternion.Euler(x * 8f, y * 8f, z * 8f);

            tiempo += Time.unscaledDeltaTime;
            yield return null;
        }

        transform.localPosition = posicionInicial;
        transform.localRotation = rotacionInicial;
    }

    [ContextMenu("Test Camera Shake")]
    private void TestShake()
    {
        if (Application.isPlaying)
            StartCoroutine(Shake(2f, 0.3f));
    }
}