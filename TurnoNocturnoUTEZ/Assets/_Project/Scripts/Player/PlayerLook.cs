using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Mira en 1ª persona. No re-bloquea el cursor si hay pausa / menú / game over.
/// </summary>
public class PlayerLook : MonoBehaviour
{
    [SerializeField] Transform cameraTransform;
    [SerializeField] float sensitivity = 0.12f;
    [SerializeField] float minPitch = -80f;
    [SerializeField] float maxPitch = 80f;
    [SerializeField] bool lockCursorOnStart = true;

    float _pitch;

    public void SetCameraTransform(Transform camera)
    {
        cameraTransform = camera;
    }

    void Start()
    {
        if (lockCursorOnStart && !IsUiBlocking())
            SetCursorLocked(true);
    }

    void Update()
    {
        if (IsUiBlocking())
            return;

        HandleCursorToggle();

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        Mouse mouse = Mouse.current;
        if (mouse == null || cameraTransform == null)
            return;

        Vector2 delta = mouse.delta.ReadValue() * sensitivity;
        transform.Rotate(0f, delta.x, 0f);

        _pitch = Mathf.Clamp(_pitch - delta.y, minPitch, maxPitch);
        cameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
    }

    static bool IsUiBlocking()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && (gm.IsPaused || gm.BlockGameplayInput))
            return true;

        if (Time.timeScale <= 0.01f)
            return true;

        return false;
    }

    void HandleCursorToggle()
    {
        // ESC lo maneja PauseMenuController; aquí solo clic para re-bloquear en gameplay
        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            SetCursorLocked(true);
    }

    static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
