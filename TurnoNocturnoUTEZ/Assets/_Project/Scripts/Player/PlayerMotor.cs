using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Movimiento en 1ª persona con CharacterController.
/// WASD caminar, Shift sprint (gasta estamina), Ctrl/C agacharse.
/// Usa New Input System (Keyboard.current) y Time.deltaTime.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float walkSpeed = 3.5f;
    [SerializeField] float sprintSpeed = 6f;
    [SerializeField] float crouchSpeed = 1.75f;
    [SerializeField] float gravity = -18f;

    [Header("Crouch")]
    [SerializeField] float standingHeight = 1.8f;
    [SerializeField] float crouchingHeight = 1f;
    [SerializeField] float heightLerpSpeed = 12f;

    [Header("Stamina")]
    [SerializeField] float maxStamina = 100f;
    [SerializeField] float staminaDrainPerSecond = 22f;
    [SerializeField] float staminaRegenPerSecond = 14f;
    [SerializeField] float minStaminaToSprint = 5f;

    public float CurrentStamina { get; private set; }
    public float MaxStamina => maxStamina;
    public bool IsCrouching { get; private set; }
    public bool IsSprinting { get; private set; }
    public bool IsMoving { get; private set; }

    public void SetStamina(float value)
    {
        CurrentStamina = Mathf.Clamp(value, 0f, maxStamina);
    }

    /// <summary>
    /// (2026-12-03) El modo presentación (<see cref="Presentacion"/>) camina por el jugador: si hay
    /// guion, la velocidad (en el mundo, m/s) sale de aquí y no del teclado. Los pasos, las manos y
    /// el ruido que oye el monstruo funcionan igual que al jugar.
    /// </summary>
    public Vector3? Guion { get; set; }
    public bool GuionCorriendo { get; set; }
    public bool GuionAgachado { get; set; }

    CharacterController _controller;
    Vector3 _verticalVelocity;
    float _cameraStandLocalY = 1.6f;
    float _cameraCrouchLocalY = 0.9f;
    Transform _cameraTransform;

    public void SetCameraTransform(Transform cameraTransform)
    {
        _cameraTransform = cameraTransform;
        if (_cameraTransform != null)
            _cameraStandLocalY = _cameraTransform.localPosition.y;
    }

    void Awake()
    {
        _controller = GetComponent<CharacterController>();
        CurrentStamina = maxStamina;
        ApplyHeight(standingHeight, instant: true);
    }

    void Update()
    {
        HandleCrouchInput();
        ApplyCrouchHeight();
        HandleMoveAndStamina();
        ApplyGravityAndMove();
    }

    void HandleCrouchInput()
    {
        Keyboard keyboard = Keyboard.current;
        IsCrouching = (keyboard != null && (keyboard.leftCtrlKey.isPressed || keyboard.cKey.isPressed))
                      || (!InventarioUI.IsOpen && Mando.Agachar)
                      || (Guion.HasValue && GuionAgachado);
    }

    void ApplyCrouchHeight()
    {
        float target = IsCrouching ? crouchingHeight : standingHeight;
        float newHeight = Mathf.Lerp(_controller.height, target, heightLerpSpeed * Time.deltaTime);
        ApplyHeight(newHeight, instant: false);

        if (_cameraTransform != null)
        {
            float targetCamY = IsCrouching ? _cameraCrouchLocalY : _cameraStandLocalY;
            Vector3 local = _cameraTransform.localPosition;
            local.y = Mathf.Lerp(local.y, targetCamY, heightLerpSpeed * Time.deltaTime);
            _cameraTransform.localPosition = local;
        }
    }

    void ApplyHeight(float height, bool instant)
    {
        float h = instant ? height : height;
        _controller.height = h;
        _controller.center = new Vector3(0f, h * 0.5f, 0f);
    }

    void HandleMoveAndStamina()
    {
        if (Guion.HasValue)
        {
            MoverPorGuion(Guion.Value);
            return;
        }

        // con el inventario abierto el jugador se queda quieto (el tiempo sigue corriendo)
        Keyboard keyboard = InventarioUI.IsOpen ? null : Keyboard.current;
        Vector2 input = Vector2.zero;

        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed) input.y += 1f;
            if (keyboard.sKey.isPressed) input.y -= 1f;
            if (keyboard.aKey.isPressed) input.x -= 1f;
            if (keyboard.dKey.isPressed) input.x += 1f;
        }
        if (!InventarioUI.IsOpen)
            input += Mando.Mover;        // el stick da intermedios: caminar despacio

        if (input.sqrMagnitude > 1f)
            input.Normalize();

        bool correr = (keyboard != null && keyboard.leftShiftKey.isPressed) || (!InventarioUI.IsOpen && Mando.Correr);
        bool wantsSprint = correr && !IsCrouching && input.sqrMagnitude > 0.01f;
        bool canSprint = CurrentStamina > minStaminaToSprint;
        IsSprinting = wantsSprint && canSprint;

        if (IsSprinting)
            CurrentStamina = Mathf.Max(0f, CurrentStamina - staminaDrainPerSecond * Time.deltaTime);
        else
            CurrentStamina = Mathf.Min(maxStamina, CurrentStamina + staminaRegenPerSecond * Time.deltaTime);

        IsMoving = input.sqrMagnitude > 0.01f;
        float speed = IsCrouching ? crouchSpeed : (IsSprinting ? sprintSpeed : walkSpeed);
        Vector3 move = (transform.right * input.x + transform.forward * input.y) * speed;
        _controller.Move(move * Time.deltaTime);
    }

    void MoverPorGuion(Vector3 velocidad)
    {
        velocidad.y = 0f;
        IsMoving = velocidad.sqrMagnitude > 0.01f;
        IsSprinting = IsMoving && GuionCorriendo && !IsCrouching;
        if (IsSprinting)
            CurrentStamina = Mathf.Max(0f, CurrentStamina - staminaDrainPerSecond * Time.deltaTime);
        else
            CurrentStamina = Mathf.Min(maxStamina, CurrentStamina + staminaRegenPerSecond * Time.deltaTime);
        _controller.Move(velocidad * Time.deltaTime);
    }

    void ApplyGravityAndMove()
    {
        if (_controller.isGrounded && _verticalVelocity.y < 0f)
            _verticalVelocity.y = -2f;

        _verticalVelocity.y += gravity * Time.deltaTime;
        _controller.Move(_verticalVelocity * Time.deltaTime);
    }
}
