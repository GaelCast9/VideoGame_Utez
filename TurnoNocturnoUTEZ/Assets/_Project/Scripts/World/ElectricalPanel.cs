using System;
using UnityEngine;

/// <summary>
/// Panel de subestación: consume un fusible del inventario y restaura energía.
/// </summary>
public class ElectricalPanel : MonoBehaviour, IInteractable
{
    public static event Action OnPowerRestored;

    [SerializeField] ItemDefinition requiredFuse;
    [SerializeField] string requiredItemId = "fuse_industrial";
    [SerializeField] bool isPowered;
    [SerializeField] string promptNeedFuse = "E — Insertar fusible";
    [SerializeField] string promptPowered = "Energía restaurada";
    [Tooltip("Aviso en pantalla al intentarlo sin fusible (antes solo iba a la consola).")]
    [SerializeField] string mensajeSinFusible = "Necesitas el fusible.";
    [SerializeField] string mensajeEncendido = "";

    [SerializeField] bool requiereOrdenCedim;
    public bool IsPowered => isPowered;
    public bool RequiereOrdenCedim => requiereOrdenCedim;

    public void ConfigurarOrdenCedim() => requiereOrdenCedim = true;

    public void RestaurarCorrienteDeCampana()
    {
        if (!requiereOrdenCedim || isPowered || RunProgress.Instance?.CorrientePorton != true)
            return;

        isPowered = true;
        OnPowerRestored?.Invoke();
    }

    public string GetPrompt()
    {
        if (isPowered) return promptPowered;
        return requiereOrdenCedim && RunProgress.Instance?.OrdenCedim != true
            ? "E — Falta la orden del CEDIM"
            : promptNeedFuse;
    }

    public bool CanInteract(GameObject interactor)
    {
        return !isPowered;
    }

    public void Interact(GameObject interactor)
    {
        if (isPowered)
            return;

        if (requiereOrdenCedim && RunProgress.Instance?.OrdenCedim != true)
        {
            Avisar("Envía la orden desde el laboratorio del CEDIM antes de insertar el fusible.");
            return;
        }

        Inventory inventory = interactor.GetComponent<Inventory>();
        if (inventory == null)
            return;

        bool hasFuse = false;
        if (requiredFuse != null && inventory.HasItem(requiredFuse, 1))
        {
            hasFuse = inventory.ConsumeItem(requiredFuse, 1);
        }
        else if (!string.IsNullOrEmpty(requiredItemId) && inventory.HasItemId(requiredItemId, 1))
        {
            // Consume by scanning entries with matching id
            hasFuse = ConsumeById(inventory, requiredItemId);
        }

        if (!hasFuse)
        {
            Debug.Log("[ElectricalPanel] Necesitas el fusible industrial.", this);
            Avisar(mensajeSinFusible);
            NoiseBus.Emit(transform.position, 3f, "panel_denied", gameObject);
            return;
        }

        isPowered = true;
        if (requiereOrdenCedim) RunProgress.Ensure().CorrientePorton = true;
        Debug.Log("[ElectricalPanel] Fusible insertado. Energía restaurada.", this);
        NoiseBus.Emit(transform.position, 8f, "power_restored", gameObject);
        Avisar(mensajeEncendido);
        OnPowerRestored?.Invoke();
    }

    static void Avisar(string mensaje)
    {
        if (string.IsNullOrEmpty(mensaje)) return;
        GameplayHud hud = FindAnyObjectByType<GameplayHud>();
        if (hud != null) hud.ShowFeedback(mensaje, 3f);
    }

    static bool ConsumeById(Inventory inventory, string id)
    {
        foreach (Inventory.Entry entry in inventory.Entries)
        {
            if (entry.item != null && entry.item.Id == id && entry.count > 0)
                return inventory.ConsumeItem(entry.item, 1);
        }

        return false;
    }
}
