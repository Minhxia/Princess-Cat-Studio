using UnityEngine;

public class Collision : MonoBehaviour
{
    public Taser Taser;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Monstruo"))
        {
            Debug.Log("Collided with an Enemy!");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Monstruo"))
        {
            Taser.Usar();
        }
    }

    
}
