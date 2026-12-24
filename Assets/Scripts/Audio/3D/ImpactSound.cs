using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]

// Clase que detecta cuándo un objeto golpea una superficie con suficiente velocidad para reproducir
// un sonido de impacto.
public class ImpactSound : MonoBehaviour
{
    [SerializeField] private SoundEmitter3D _impactEmitter;         // emisor
    [SerializeField, Min(0f)] private float _minImpactSpeed = 1.5f; // velocidad mínima
    [SerializeField, Min(0f)] private float _cooldown = 0.25f;  // tiempo mínimo entre los impactos

    private Rigidbody _body;
    private float _lastImpactTime = -100f;  // momento en el que se ha producido el último impacto

    private void Awake()
    {
        _body = GetComponent<Rigidbody>();
        
        if (_impactEmitter == null)
            _impactEmitter = GetComponent<SoundEmitter3D>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!isActiveAndEnabled || _body.isKinematic || _impactEmitter == null || AudioListener.pause)
            return;

        // si no se supera la velocidad mínima o no ha temrinado el cooldown, sale
        if (collision.relativeVelocity.magnitude < _minImpactSpeed || Time.time - _lastImpactTime < _cooldown)
            return;

        // se registra el impacto
        _lastImpactTime = Time.time;
        _impactEmitter.Play();
    }
}
