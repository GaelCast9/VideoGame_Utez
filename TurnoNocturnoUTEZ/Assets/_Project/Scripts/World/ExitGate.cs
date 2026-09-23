using UnityEngine;

/// <summary>
/// Portón de salida. Se abre con energía; cruzar el trigger = victoria.
/// </summary>
public class ExitGate : MonoBehaviour, IInteractable
{
    [SerializeField] bool isUnlocked;
    [SerializeField] bool hasEscaped;
    [SerializeField] string promptLocked = "E — Portón sin energía";
    [SerializeField] string promptOpen = "E — Escapar / Cruzar salida";
    [SerializeField] string promptDone = "Escapaste";
    [SerializeField] Vector3 openOffset = new Vector3(0f, 0f, 2.5f);
    [SerializeField] float openSpeed = 2f;
    [SerializeField] Collider winTrigger;

    Vector3 _closedPosition;
    Vector3 _openPosition;
    bool _opening;

    public bool HasEscaped => hasEscaped;
    public bool IsUnlocked => isUnlocked;

    void Awake()
    {
        _closedPosition = transform.position;
        _openPosition = _closedPosition + openOffset;

        if (winTrigger == null)
        {
            Transform t = transform.Find("WinTrigger");
            if (t != null)
                winTrigger = t.GetComponent<Collider>();
        }
    }

    void OnEnable()
    {
        ElectricalPanel.OnPowerRestored += HandlePowerRestored;
    }

    void OnDisable()
    {
        ElectricalPanel.OnPowerRestored -= HandlePowerRestored;
    }

    void Update()
    {
        if (!_opening)
            return;

        transform.position = Vector3.MoveTowards(transform.position, _openPosition, openSpeed * Time.deltaTime);
        if (Vector3.Distance(transform.position, _openPosition) < 0.01f)
            _opening = false;
    }

    void HandlePowerRestored()
    {
        isUnlocked = true;
        _opening = true;
        Debug.Log("[ExitGate] Energía OK. Portón desbloqueado. Cruza para ganar.", this);
        NoiseBus.Emit(transform.position, 10f, "gate_unlock", gameObject);
    }

    public string GetPrompt()
    {
        if (hasEscaped)
            return promptDone;
        return isUnlocked ? promptOpen : promptLocked;
    }

    public bool CanInteract(GameObject interactor)
    {
        return !hasEscaped;
    }

    public void Interact(GameObject interactor)
    {
        if (hasEscaped)
            return;

        if (!isUnlocked)
        {
            Debug.Log("[ExitGate] Sin energía. Usa el panel de la subestación.", this);
            NoiseBus.Emit(transform.position, 3f, "gate_locked", gameObject);
            return;
        }

        CompleteEscape(interactor);
    }

    public void NotifyPlayerCrossed(GameObject player)
    {
        if (hasEscaped || !isUnlocked || player == null)
            return;

        if (!player.CompareTag("Player") && player.GetComponent<PlayerMotor>() == null)
            return;

        CompleteEscape(player);
    }

    void CompleteEscape(GameObject interactor)
    {
        if (hasEscaped)
            return;

        hasEscaped = true;
        Debug.Log("[ExitGate] ¡VICTORIA! El jugador escapó del campus.", this);

        PlayerMotor motor = interactor.GetComponent<PlayerMotor>();
        if (motor != null) motor.enabled = false;
        PlayerLook look = interactor.GetComponent<PlayerLook>();
        if (look != null) look.enabled = false;

        ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
        if (tracker != null)
            tracker.NotifyEscaped();

        VictoryDirector victory = FindAnyObjectByType<VictoryDirector>();
        if (victory != null)
            victory.Show();
    }
}
