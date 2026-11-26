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
    [Tooltip("Control: grados por segundo con el stick derecho hasta el tope (×la sensibilidad de Opciones).")]
    [SerializeField] float gradosPorSegundoMando = 160f;

    float _pitch;

    // (2026-11-22) lo que ajusta el jugador en Opciones: un multiplicador sobre `sensitivity`
    // y si se invierte el eje vertical. Se guardan en PlayerPrefs y valen para todos los niveles.
    const string ClaveSensibilidad = "tn_sensibilidad";
    const string ClaveInvertir = "tn_invertir_y";
    public const float SensibilidadMin = 0.3f, SensibilidadMax = 3f;

    public static float Sensibilidad
    {
        get => Mathf.Clamp(PlayerPrefs.GetFloat(ClaveSensibilidad, 1f), SensibilidadMin, SensibilidadMax);
        set { PlayerPrefs.SetFloat(ClaveSensibilidad, Mathf.Clamp(value, SensibilidadMin, SensibilidadMax)); PlayerPrefs.Save(); }
    }

    public static bool InvertirY
    {
        get => PlayerPrefs.GetInt(ClaveInvertir, 0) == 1;
        set { PlayerPrefs.SetInt(ClaveInvertir, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public void SetCameraTransform(Transform camera)
    {
        cameraTransform = camera;
    }

    public void RestaurarMirada(Vector3 direccion)
    {
        var angulos = Quaternion.LookRotation(direccion).eulerAngles;
        transform.rotation = Quaternion.Euler(0, angulos.y, 0);
        _pitch = Mathf.Clamp(Mathf.DeltaAngle(0, angulos.x), minPitch, maxPitch);
        cameraTransform.localRotation = Quaternion.Euler(_pitch, 0, 0);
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
        if (cameraTransform == null)
            return;

        // el delta del mouse ya es "lo que se movió este cuadro": no se multiplica por deltaTime
        Vector2 delta = mouse != null ? mouse.delta.ReadValue() * (sensitivity * Sensibilidad) : Vector2.zero;
        // el stick es una velocidad (grados por segundo): ese sí va por deltaTime
        delta += Mando.Mirar * (gradosPorSegundoMando * Sensibilidad * Time.deltaTime);
        if (InvertirY) delta.y = -delta.y;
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
