using UnityEngine;

/// <summary>
/// Trigger más allá del portón: al cruzarlo con energía, victoria.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ExitWinTrigger : MonoBehaviour
{
    [SerializeField] ExitGate gate;

    void Awake()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;

        if (gate == null)
            gate = GetComponentInParent<ExitGate>();
        if (gate == null)
            gate = FindFirstObjectByType<ExitGate>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (gate == null)
            return;

        GameObject root = other.attachedRigidbody != null
            ? other.attachedRigidbody.gameObject
            : other.gameObject;

        PlayerMotor motor = root.GetComponent<PlayerMotor>();
        if (motor == null)
            motor = root.GetComponentInParent<PlayerMotor>();
        if (motor == null)
            return;

        gate.NotifyPlayerCrossed(motor.gameObject);
    }
}
