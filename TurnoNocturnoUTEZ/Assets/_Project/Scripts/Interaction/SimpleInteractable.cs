using UnityEngine;

/// <summary>
/// Interactable de prueba: al pulsar E cambia de color y escribe en Console.
/// Útil para validar el Interactor antes de puertas/inventario reales.
/// </summary>
public class SimpleInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] string prompt = "E — Interactuar";
    [SerializeField] bool canInteract = true;
    [SerializeField] bool destroyAfterUse;
    [SerializeField] Color usedColor = new Color(0.2f, 0.85f, 0.35f);

    Renderer _renderer;
    bool _used;

    void Awake()
    {
        _renderer = GetComponentInChildren<Renderer>();
    }

    public string GetPrompt()
    {
        return prompt;
    }

    public bool CanInteract(GameObject interactor)
    {
        return canInteract && !_used;
    }

    public void Interact(GameObject interactor)
    {
        _used = true;
        Debug.Log($"[SimpleInteractable] '{name}' usado por '{interactor.name}'", this);

        if (_renderer != null)
            _renderer.material.color = usedColor;

        if (destroyAfterUse)
            Destroy(gameObject);
    }
}
