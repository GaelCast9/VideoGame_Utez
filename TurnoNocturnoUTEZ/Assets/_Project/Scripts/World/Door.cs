using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Puerta interactuable (E). Puede estar libre o requerir un ítem del inventario.
/// Abre/cierra rotando en Y. NavMeshObstacle evita que la IA atraviese si está cerrada.
/// </summary>
public class Door : MonoBehaviour, IInteractable
{
    [Header("State")]
    [SerializeField] bool startsLocked;
    [SerializeField] bool startsOpen;
    [SerializeField] bool isOpen;

    [Header("Key / Access")]
    [SerializeField] ItemDefinition requiredItem;
    [SerializeField] string requiredItemId;
    [SerializeField] bool consumeItemOnUnlock;
    [SerializeField] bool remainUnlockedAfterOpen = true;

    [Header("Motion")]
    [SerializeField] float openAngle = 90f;
    [SerializeField] float openSpeed = 270f;
    [SerializeField] Vector3 hingeAxis = Vector3.up;

    [Header("AI / NavMesh")]
    [SerializeField] NavMeshObstacle obstacle;
    [SerializeField] bool enemyCanOpenIfUnlocked = true;

    [Header("Prompts")]
    [SerializeField] string promptOpen = "E — Abrir puerta";
    [SerializeField] string promptClose = "E — Cerrar puerta";
    [SerializeField] string promptLocked = "E — Puerta bloqueada (necesitas llave)";

    bool _locked;
    float _currentAngle;
    float _targetAngle;
    bool _busy;

    public bool IsOpen => isOpen;
    public bool IsLocked => _locked;
    public bool IsBusy => _busy;
    public bool IsFullyOpen => isOpen && !_busy && Mathf.Abs(_currentAngle - openAngle) < 0.5f;
    public bool IsFullyClosed => !isOpen && !_busy && Mathf.Abs(_currentAngle) < 0.5f;

    /// <summary>Se abrió con la llave: SonidosJuego pone la cerradura. Llega justo antes del
    /// "door_open" de la misma puerta.</summary>
    public static event System.Action<Door> Desbloqueada;

    void Awake()
    {
        _locked = startsLocked;
        isOpen = startsOpen;
        _currentAngle = isOpen ? openAngle : 0f;
        _targetAngle = _currentAngle;
        ApplyAngle(_currentAngle);

        if (obstacle == null)
            obstacle = GetComponent<NavMeshObstacle>();
        if (obstacle == null)
            obstacle = GetComponentInChildren<NavMeshObstacle>();

        EnsureObstacle();
        SyncObstacle();
    }

    void EnsureObstacle()
    {
        if (obstacle != null)
            return;

        obstacle = gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = new Vector3(0f, 1.1f, 0f);
        obstacle.size = new Vector3(1.1f, 2.2f, 0.35f);
        obstacle.carving = true;
        obstacle.carveOnlyStationary = false;
    }

    void Update()
    {
        if (Mathf.Approximately(_currentAngle, _targetAngle))
        {
            if (_busy)
            {
                _busy = false;
                SyncObstacle();
            }
            return;
        }

        _busy = true;
        _currentAngle = Mathf.MoveTowards(_currentAngle, _targetAngle, openSpeed * Time.deltaTime);
        ApplyAngle(_currentAngle);
    }

    void ApplyAngle(float angle)
    {
        transform.localRotation = Quaternion.AngleAxis(angle, hingeAxis);
    }

    void SyncObstacle()
    {
        if (obstacle == null)
            return;

        // Cerrada (o abriéndose/cerrándose): bloquea NavMesh. Abierta del todo: no bloquea.
        bool block = !IsFullyOpen;
        obstacle.carving = block;
        obstacle.enabled = block;
    }

    public string GetPrompt()
    {
        if (_locked)
            return promptLocked;
        return isOpen ? promptClose : promptOpen;
    }

    public bool CanInteract(GameObject interactor)
    {
        return !_busy;
    }

    public void Interact(GameObject interactor)
    {
        if (_busy)
            return;

        if (_locked)
        {
            if (!TryUnlock(interactor))
            {
                Debug.Log($"[Door] '{name}' sigue bloqueada.", this);
                NoiseBus.Emit(transform.position, 3f, "door_locked_rattle", gameObject);
                return;
            }

            Debug.Log($"[Door] '{name}' desbloqueada.", this);
            Desbloqueada?.Invoke(this);
        }

        SetOpen(!isOpen);
    }

    bool TryUnlock(GameObject interactor)
    {
        Inventory inventory = interactor.GetComponent<Inventory>();
        if (inventory == null)
            return false;

        bool hasKey = false;
        if (requiredItem != null && inventory.HasItem(requiredItem, 1))
        {
            hasKey = true;
            if (consumeItemOnUnlock)
                inventory.ConsumeItem(requiredItem, 1);
        }
        else if (!string.IsNullOrEmpty(requiredItemId) && inventory.HasItemId(requiredItemId, 1))
        {
            hasKey = true;
        }

        if (!hasKey)
            return false;

        _locked = false;
        return true;
    }

    public void SetOpen(bool open)
    {
        isOpen = open;
        _targetAngle = open ? openAngle : 0f;
        _busy = true;
        NoiseBus.Emit(transform.position, open ? 5f : 4f, open ? "door_open" : "door_close", gameObject);
        Debug.Log($"[Door] '{name}' {(open ? "abierta" : "cerrada")}.", this);

        if (open && remainUnlockedAfterOpen)
            _locked = false;

        SyncObstacle();
    }

    /// <summary>
    /// La IA pide abrir. Solo si no está bloqueada. Espera con IsFullyOpen / IsBusy.
    /// </summary>
    public bool TryOpenForEnemy()
    {
        if (_locked || !enemyCanOpenIfUnlocked)
            return false;

        if (isOpen && !_busy)
            return true;

        if (!isOpen)
            SetOpen(true);

        return true;
    }
}
