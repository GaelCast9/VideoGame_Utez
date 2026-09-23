using UnityEngine;

/// <summary>
/// Datos del nivel para pausa / alertas. Ya no se dibuja en gameplay.
/// </summary>
public class LevelObjectiveHud : MonoBehaviour
{
    [SerializeField] string levelTitle = "Nivel 1 — Laboratorio";
    [SerializeField] string[] lines =
    {
        "1. Explora el laboratorio",
        "2. Consigue la llave",
        "3. Llega al final del pasillo"
    };

    public string LevelTitle => levelTitle;
    public string[] Lines => lines;

    public void SetLines(string title, string[] newLines)
    {
        levelTitle = title;
        lines = newLines;
    }
}
