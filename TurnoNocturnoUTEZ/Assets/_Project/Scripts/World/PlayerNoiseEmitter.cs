using UnityEngine;

/// <summary>
/// Emite ruido periódico según el movimiento del jugador (GDD: pasos / sprint).
/// Crouch = casi silencio; walk = medio; sprint = alto.
/// </summary>
[RequireComponent(typeof(PlayerMotor))]
public class PlayerNoiseEmitter : MonoBehaviour
{
    [Header("Ranges")]
    [SerializeField] float crouchRange = 1.5f;
    [SerializeField] float walkRange = 6f;
    [SerializeField] float sprintRange = 12f;

    [Header("Timing")]
    [SerializeField] float crouchInterval = 0.7f;
    [SerializeField] float walkInterval = 0.45f;
    [SerializeField] float sprintInterval = 0.28f;

    PlayerMotor _motor;
    float _timer;

    void Awake()
    {
        _motor = GetComponent<PlayerMotor>();
    }

    void Update()
    {
        if (_motor == null || !_motor.IsMoving)
        {
            _timer = 0f;
            return;
        }

        float interval = crouchInterval;
        float range = crouchRange;
        string tag = "footstep_crouch";

        if (_motor.IsSprinting)
        {
            interval = sprintInterval;
            range = sprintRange;
            tag = "footstep_sprint";
        }
        else if (!_motor.IsCrouching)
        {
            interval = walkInterval;
            range = walkRange;
            tag = "footstep_walk";
        }

        _timer += Time.deltaTime;
        if (_timer < interval)
            return;

        _timer = 0f;
        NoiseBus.Emit(transform.position, range, tag, gameObject);
    }
}
