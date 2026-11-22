using System.Collections;
using UnityEngine;

/// <summary>
/// (2026-11-21) Este objeto solo se queda si el jugador NO trae ya `itemId` de otro nivel.
/// En el nivel 3 el fusible viene del nivel 2 (RunProgress); si se arranca el nivel 3 suelto
/// (desde el editor o con <c>-nivel Level_03</c>), este fusible de repuesto deja terminarlo.
/// Espera dos cuadros: LevelBootstrap devuelve el inventario en su Start.
/// </summary>
public class SoloSiFalta : MonoBehaviour
{
    public string itemId = "fuse_industrial";

    IEnumerator Start()
    {
        yield return null;
        yield return null;
        Inventory inv = FindAnyObjectByType<Inventory>();
        if (inv != null && inv.HasItemId(itemId))
            gameObject.SetActive(false);
    }
}
