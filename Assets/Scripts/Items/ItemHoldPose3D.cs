using UnityEngine;

// Clase que da la posición y orientación del objeto cuando se sujeta en una mano,
// diferenciando entre izquierda y derecha.
public class ItemHoldPose3D : MonoBehaviour
{
    // pose por defecto
    [Header("Left hand pose")]
    [SerializeField] private Vector3 _localPosition;
    [SerializeField] private Vector3 _localEulerAngles;

    [Header("Right hand pose")]
    [SerializeField] private bool _useRightHandPose;
    [SerializeField] private Vector3 _rightLocalPosition;
    [SerializeField] private Vector3 _rightLocalEulerAngles;

    public Vector3 LocalPosition => _localPosition;
    public Quaternion LocalRotation => Quaternion.Euler(_localEulerAngles);

    // Devuelve la posición y la rotación para sostener el objeto, en función de en
    // qué mano se sujeta y si esa mano tiene una pose asociada
    public Pose GetLocalPose(bool useLeftHand)
    {
        //_useRightHandPose = !useLeftHand;

        // pose derecha
        if (!useLeftHand && _useRightHandPose)
            return new Pose(_rightLocalPosition, Quaternion.Euler(_rightLocalEulerAngles));

        // pose izquierda, por defecto
        return new Pose(LocalPosition, LocalRotation);
    }
}
