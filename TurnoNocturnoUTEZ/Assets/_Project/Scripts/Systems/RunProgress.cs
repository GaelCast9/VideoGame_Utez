using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Persiste ítems entre Level_01 → 02 → 03 (DontDestroyOnLoad) y el estado de la campaña: qué
/// edificios se evacuaron, frente a qué puerta aparecer al volver a la explanada y qué objetos de
/// la explanada ya se recogieron (<see cref="Campana"/>).
/// </summary>
public class RunProgress : MonoBehaviour
{
    public static RunProgress Instance { get; private set; }

    // (2026-11-28) los edificios evacuados son la fuente de verdad; los dos indicadores de Lalo
    // (Docencia 3 y la orden del CEDIM) leen y escriben en el mismo conjunto
    public HashSet<string> Terminados { get; } = new HashSet<string>();
    public string UltimoTerminado { get; set; } = string.Empty;
    /// <summary>Escena de la que se vuelve a la explanada (la puerta frente a la que se aparece).</summary>
    public string LlegadaDesde { get; set; } = string.Empty;
    public HashSet<string> RecogidosExplanada { get; } = new HashSet<string>();
    public HashSet<string> RecogidosPendientes { get; } = new HashSet<string>();

    public bool Docencia3Evacuada
    {
        get => Terminados.Contains("docencia3");
        set { if (value) Terminados.Add("docencia3"); else Terminados.Remove("docencia3"); }
    }
    public bool OrdenCedim
    {
        get => Terminados.Contains("cedim");
        set { if (value) Terminados.Add("cedim"); else Terminados.Remove("cedim"); }
    }
    public bool CorrientePorton { get; set; }
    public bool RegresoDesdeCedim
    {
        get => LlegadaDesde == "Level_Cedim_Prototipo";
        set { if (value) LlegadaDesde = "Level_Cedim_Prototipo"; else if (RegresoDesdeCedim) LlegadaDesde = string.Empty; }
    }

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
        Terminados.Clear();
        RecogidosExplanada.Clear();
        RecogidosPendientes.Clear();
        UltimoTerminado = LlegadaDesde = string.Empty;
        CorrientePorton = false;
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
