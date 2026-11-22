using UnityEngine;

/// <summary>
/// Datos del nivel para pausa / alertas. Ya no se dibuja en gameplay.
/// </summary>
public class LevelObjectiveHud : MonoBehaviour
{
    // (2026-11-21) la llave está en el laboratorio de la planta alta
    [SerializeField] string levelTitle = "Nivel 1 — Docencia 4";
    [SerializeField] string[] lines =
    {
        "1. Sube a la planta alta",
        "2. Consigue la llave en el laboratorio de arriba",
        "3. Baja y sal por el EXIT del pasillo"
    };

    public string LevelTitle => levelTitle;
    public string[] Lines => lines;

    public void SetLines(string title, string[] newLines)
    {
        levelTitle = title;
        lines = newLines;
    }
}
