using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lanza un raycast desde la cámara. Si golpea un IInteractable y pulsas E, lo activa.
/// Muestra un prompt simple en pantalla (OnGUI) hasta que exista UI formal (Fase 6).
/// </summary>
public class Interactor : MonoBehaviour
{
    [Header("Raycast")]
    [SerializeField] Transform rayOrigin;
    [SerializeField] float interactDistance = 2.5f;
    [SerializeField] LayerMask interactMask = ~0;

    [Header("Debug prompt")]
    [SerializeField] bool showPrompt = true;

    IInteractable _current;
    string _prompt = string.Empty;

    public IInteractable Current => _current;
    public string CurrentPrompt => _prompt;

    public void SetShowPrompt(bool enabled) => showPrompt = enabled;

    public void SetRayOrigin(Transform origin)
    {
        rayOrigin = origin;
    }

    void Awake()
    {
        if (rayOrigin == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null)
                rayOrigin = cam.transform;
        }
    }

    void Update()
    {
        UpdateFocus();
        HandleInteractInput();
    }

    void UpdateFocus()
    {
        _current = null;
        _prompt = string.Empty;

        if (rayOrigin == null)
            return;

        Ray ray = new Ray(rayOrigin.position, rayOrigin.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactMask, QueryTriggerInteraction.Collide))
            return;

        IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
        if (interactable == null || !interactable.CanInteract(gameObject))
            return;

        _current = interactable;
        _prompt = interactable.GetPrompt();
    }

    void HandleInteractInput()
    {
        if (_current == null || InventarioUI.IsOpen)
            return;
        // (2026-11-22) con la pausa abierta, E (o A) interactuaba con lo que hubiera detrás
        GameManager gm = GameManager.Instance;
        if ((gm != null && (gm.IsPaused || gm.BlockGameplayInput)) || Time.timeScale <= 0.01f)
            return;

        Keyboard keyboard = Keyboard.current;
        if (!(keyboard != null && keyboard.eKey.wasPressedThisFrame) && !Mando.Interactuar)
            return;

        if (_current.CanInteract(gameObject))
        {
            _current.Interact(gameObject);
            Interactuo?.Invoke();
        }
    }

    /// <summary>El jugador usó algo (las manos de primera persona estiran la derecha).</summary>
    public static event System.Action Interactuo;

    void OnGUI()
    {
        if (!showPrompt || string.IsNullOrEmpty(_prompt))
            return;

        TemaUI.PartirAviso(_prompt, out string tecla, out string texto);
        TemaUI.Aviso(new Rect(0f, Screen.height * 0.72f, Screen.width, 36f), tecla, texto);
    }

    void OnDrawGizmosSelected()
    {
        if (rayOrigin == null)
            return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(rayOrigin.position, rayOrigin.forward * interactDistance);
    }
}
