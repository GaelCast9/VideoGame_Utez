using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Estado de escondite del jugador. HideSpot llama Enter/Exit.
/// Mientras está oculto: no se mueve, no mira, no hace ruido de pasos.
/// E vuelve a sacar del escondite (con cooldown para no salir el mismo frame que entras).
/// </summary>
public class PlayerHideController : MonoBehaviour
{
    [SerializeField] PlayerMotor motor;
    [SerializeField] PlayerLook look;
    [SerializeField] PlayerNoiseEmitter noiseEmitter;
    [SerializeField] DistractorThrower thrower;
    [SerializeField] Interactor interactor;
    [SerializeField] CharacterController characterController;
    [SerializeField] Transform cameraTransform;
    [SerializeField] float exitInputCooldown = 0.35f;

    public bool IsHidden { get; private set; }
    public HideSpot CurrentSpot { get; private set; }

    /// <summary>Entró (true) o salió (false) de un casillero: la puerta de lámina suena
    /// (SonidosJuego). No es ruido para la IA: eso no cambió.</summary>
    public static event System.Action<HideSpot, bool> Escondite;

    Vector3 _savedPosition;
    Quaternion _savedRotation;
    Quaternion _savedCameraLocalRotation;
    Vector3 _savedCameraLocalPosition;
    float _ignoreExitUntil;

    void Awake()
    {
        if (motor == null) motor = GetComponent<PlayerMotor>();
        if (look == null) look = GetComponent<PlayerLook>();
        if (noiseEmitter == null) noiseEmitter = GetComponent<PlayerNoiseEmitter>();
        if (thrower == null) thrower = GetComponent<DistractorThrower>();
        if (interactor == null) interactor = GetComponent<Interactor>();
        if (characterController == null) characterController = GetComponent<CharacterController>();
        if (cameraTransform == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraTransform = cam.transform;
        }
    }

    void Update()
    {
        if (!IsHidden)
            return;

        if (Time.unscaledTime < _ignoreExitUntil)
            return;

        Keyboard keyboard = Keyboard.current;
        if ((keyboard != null && keyboard.eKey.wasPressedThisFrame) || Mando.Interactuar)
            ExitHide();
    }

    public void EnterHide(HideSpot spot)
    {
        if (IsHidden || spot == null)
            return;

        _savedPosition = transform.position;
        _savedRotation = transform.rotation;
        if (cameraTransform != null)
        {
            _savedCameraLocalRotation = cameraTransform.localRotation;
            _savedCameraLocalPosition = cameraTransform.localPosition;
        }

        IsHidden = true;
        CurrentSpot = spot;
        _ignoreExitUntil = Time.unscaledTime + exitInputCooldown;

        SetGameplayEnabled(false);

        if (characterController != null)
            characterController.enabled = false;

        Transform hidePoint = spot.HidePoint != null ? spot.HidePoint : spot.transform;
        transform.position = hidePoint.position;
        transform.rotation = hidePoint.rotation;
        if (cameraTransform != null)
        {
            cameraTransform.localPosition = Vector3.zero;
            cameraTransform.localRotation = Quaternion.identity;
        }

        SetLockerInteriorVisible(spot, true);
        Debug.Log($"[PlayerHideController] Entró a '{spot.name}'.", this);
        Escondite?.Invoke(spot, true);
    }

    public void ExitHide()
    {
        if (!IsHidden)
            return;

        HideSpot spot = CurrentSpot;
        IsHidden = false;
        CurrentSpot = null;

        Vector3 exitPos = spot != null && spot.ExitPoint != null
            ? spot.ExitPoint.position
            : _savedPosition;
        Quaternion exitRot = spot != null && spot.ExitPoint != null
            ? spot.ExitPoint.rotation
            : _savedRotation;

        transform.position = exitPos;
        transform.rotation = exitRot;
        if (cameraTransform != null)
        {
            cameraTransform.localPosition = _savedCameraLocalPosition;
            cameraTransform.localRotation = _savedCameraLocalRotation;
        }

        if (characterController != null)
            characterController.enabled = true;

        SetLockerInteriorVisible(spot, false);
        SetGameplayEnabled(true);
        Debug.Log("[PlayerHideController] Salió del escondite.", this);
        Escondite?.Invoke(spot, false);
    }

    static void SetLockerInteriorVisible(HideSpot spot, bool inside)
    {
        if (spot == null)
            return;

        Transform back = spot.transform.Find("Shell/Back");
        if (back == null)
            back = spot.transform.Find("Back");
        if (back != null)
        {
            Renderer r = back.GetComponent<Renderer>();
            if (r != null)
                r.enabled = !inside;
        }
    }

    void SetGameplayEnabled(bool enabled)
    {
        if (motor != null) motor.enabled = enabled;
        if (look != null) look.enabled = enabled;
        if (noiseEmitter != null) noiseEmitter.enabled = enabled;
        if (thrower != null) thrower.enabled = enabled;
        if (interactor != null) interactor.enabled = enabled;
    }
}
