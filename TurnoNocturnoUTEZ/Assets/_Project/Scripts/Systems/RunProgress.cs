using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Persiste ítems entre Level_01 → 02 → 03 (DontDestroyOnLoad).
/// </summary>
public class RunProgress : MonoBehaviour
{
    public static RunProgress Instance { get; private set; }

    public bool Docencia3Evacuada { get; set; }
    public bool OrdenCedim { get; set; }
    public bool CorrientePorton { get; set; }
    public bool RegresoDesdeCedim { get; set; }

    readonly Dictionary<string, int> _counts = new Dictionary<string, int>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public static RunProgress Ensure()
    {
        if (Instance != null)
            return Instance;
        GameObject go = new GameObject("RunProgress");
        return go.AddComponent<RunProgress>();
    }

    public void Clear()
    {
        _counts.Clear();
        Docencia3Evacuada = OrdenCedim = CorrientePorton = RegresoDesdeCedim = false;
    }

    /// <summary>Guarda lo que trae el jugador (con cantidades) para el siguiente nivel.</summary>
    public void RememberFromInventory(Inventory inventory)
    {
        if (inventory == null)
            return;

        _counts.Clear();
        foreach (Inventory.Entry entry in inventory.Entries)
        {
            if (entry.item == null || string.IsNullOrEmpty(entry.item.Id))
                continue;
            _counts[entry.item.Id] = entry.count;
        }
    }

    public void ApplyToInventory(Inventory inventory, ItemDefinition[] catalog)
    {
        // sin nada recordado (primer nivel de la partida) se queda lo que trae el jugador
        if (inventory == null || catalog == null || _counts.Count == 0)
            return;

        SaveSystem.ApplyCounts(inventory, catalog, _counts);
    }
}
