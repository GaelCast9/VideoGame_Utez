using UnityEngine;

/// <summary>
/// Enlaza la cámara del jugador con PlayerMotor / PlayerLook al iniciar.
/// Evita tener que asignar referencias a mano en el Inspector la primera vez.
/// </summary>
[DefaultExecutionOrder(-100)]
public class PlayerSetup : MonoBehaviour
{
    [SerializeField] Transform cameraTransform;
    [SerializeField] PlayerMotor motor;
    [SerializeField] PlayerLook look;

    void Awake()
    {
        if (motor == null)
            motor = GetComponent<PlayerMotor>();
        if (look == null)
            look = GetComponent<PlayerLook>();

        if (cameraTransform == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null)
                cameraTransform = cam.transform;
        }

        if (motor != null && cameraTransform != null)
            motor.SetCameraTransform(cameraTransform);

        if (look != null && cameraTransform != null)
            look.SetCameraTransform(cameraTransform);
    }
}
