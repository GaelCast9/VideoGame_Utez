using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pickup en el mundo. Al pulsar E:
/// - Si es Battery → recarga linterna (AddBattery). Si la linterna está llena, se guarda.
/// - Otros tipos → entran al Inventory del jugador (más los extras, si lleva varios).
/// Luego avisa (Recogido: la mano de primera persona va por él) y el objeto del mundo se
/// quita un instante después. Si no cabe nada, se queda donde está.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ItemPickup : MonoBehaviour, IInteractable
{
    /// <summary>Se recogió algo (dónde estaba): la mano de primera persona va por él.</summary>
    public static event System.Action<Vector3> Recogido;

    /// <summary>Segundos que el objeto sigue en el piso después de recogerlo: lo que tarda la
    /// mano en llegar (ManosPrimeraPersona).</summary>
    const float EsperaMano = 0.2f;

    [SerializeField] ItemDefinition item;
    [SerializeField] int amount = 1;
    [SerializeField] string promptOverride;
    [SerializeField] bool consumeBatteryOnPickup = true;
    [Tooltip("Otros ítems que vienen en el mismo montón (p. ej. libro + grapadora + taza).")]
    [SerializeField] List<Inventory.Entry> extraItems = new List<Inventory.Entry>();

    public ItemDefinition Item => item;

    /// <summary>
    /// (2026-11-28) Identifica este objeto en la explanada aunque la escena se recargue: escena +
    /// ruta en la jerarquía con el índice de cada hijo (los nombres se repiten).
    /// </summary>
    public string ClaveCampana
    {
        get
        {
            var sb = new System.Text.StringBuilder(gameObject.scene.name);
            for (Transform t = transform; t != null; t = t.parent)
                sb.Insert(gameObject.scene.name.Length, "/" + t.name + "#" + t.GetSiblingIndex());
            return sb.ToString();
        }
    }

    // (2026-11-22) todo lo que se puede recoger brilla un poco (BrilloObjeto)
    void Start()
    {
        // en la explanada, lo que ya recogiste en otra visita no vuelve a aparecer
        if (Campana.EnExplanada && Campana.RecogidoEnExplanada(ClaveCampana))
        {
            Destroy(gameObject);
            return;
        }
        if (GetComponent<BrilloObjeto>() == null)
            gameObject.AddComponent<BrilloObjeto>();
    }

    public string GetPrompt()
    {
        if (!string.IsNullOrWhiteSpace(promptOverride))
            return promptOverride;

        string name = item != null ? item.DisplayName : "objeto";
        return $"E — Recoger {name}";
    }

    public bool CanInteract(GameObject interactor)
    {
        return item != null && amount > 0;
    }

    public void Interact(GameObject interactor)
    {
        if (item == null)
            return;

        Inventory inventory = interactor.GetComponent<Inventory>();
        bool tomado = false;

        if (item.ItemType == ItemType.Battery && consumeBatteryOnPickup && RechargeFlashlight(interactor))
        {
            tomado = true;
        }
        else if (inventory == null)
        {
            Debug.LogWarning("[ItemPickup] Player sin Inventory.", this);
            return;
        }
        else if (inventory.AddItem(item, amount))
        {
            tomado = true;
            Debug.Log($"[ItemPickup] Añadido al inventario: {item.DisplayName} x{amount}", this);
        }

        if (inventory != null)
        {
            foreach (Inventory.Entry extra in extraItems)
            {
                if (extra.item != null && extra.count > 0 && inventory.AddItem(extra.item, extra.count))
                    tomado = true;
            }
        }

        if (!tomado)
        {
            GameplayHud hud = FindAnyObjectByType<GameplayHud>();
            if (hud != null)
                hud.ShowFeedback("No cabe en el inventario.", 1.8f);
            SonidosJuego.Error();
            return;
        }

        // ya es del jugador: no se puede volver a tomar, pero se queda un instante en el piso
        // para que la mano llegue por él
        amount = 0;
        if (Campana.EnExplanada)
            Campana.AnotarRecogido(ClaveCampana);
        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.enabled = false;
        Recogido?.Invoke(transform.position);
        Destroy(gameObject, EsperaMano);
    }

    /// <summary>Recarga al momento, salvo que la linterna ya esté (casi) llena: esa se guarda.</summary>
    bool RechargeFlashlight(GameObject interactor)
    {
        FlashlightController flashlight = interactor.GetComponent<FlashlightController>();
        if (flashlight == null)
        {
            Debug.LogWarning("[ItemPickup] Player sin FlashlightController; no se recargó batería.", this);
            return false;
        }

        float restore = item.BatteryRestore > 0f ? item.BatteryRestore * amount : 25f * amount;
        if (flashlight.CurrentBattery + restore * 0.5f > flashlight.MaxBattery)
            return false;

        flashlight.AddBattery(restore);
        Debug.Log($"[ItemPickup] Batería +{restore} → linterna {flashlight.CurrentBattery:0}/{flashlight.MaxBattery:0}", this);
        GameplayHud hud = FindAnyObjectByType<GameplayHud>();
        if (hud != null)
            hud.ShowFeedback("Linterna recargada.", 1.6f);
        return true;
    }
}
