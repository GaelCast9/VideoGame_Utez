using UnityEngine;

/// <summary>
/// (2026-11-22, recta final paso 8) Sensibilidad del mouse e invertir el eje Y, en las opciones
/// del menú principal y de la pausa. Lo guarda <see cref="PlayerLook"/> en PlayerPrefs.
/// </summary>
public static class OpcionesMouse
{
    /// <summary>Dibuja la etiqueta, el deslizador y la casilla; devuelve el alto que ocupó.</summary>
    public static float Dibujar(float x, float y, float w, int tamTexto = 18)
    {
        var etiqueta = new GUIStyle(GUI.skin.label) { fontSize = tamTexto };
        float s = PlayerLook.Sensibilidad;
        TemaUI.ConSombra(new Rect(x, y, w, 26f), $"Sensibilidad del mouse   {s:0.0}×", etiqueta);
        float nueva = GUI.HorizontalSlider(new Rect(x, y + 32f, w, 20f), s, PlayerLook.SensibilidadMin, PlayerLook.SensibilidadMax);
        nueva = Mathf.Round(nueva * 10f) / 10f;          // de décima en décima
        if (!Mathf.Approximately(nueva, s))
            PlayerLook.Sensibilidad = nueva;

        var casilla = new GUIStyle(GUI.skin.toggle) { fontSize = tamTexto - 2 };
        bool inv = PlayerLook.InvertirY;
        bool nuevoInv = GUI.Toggle(new Rect(x, y + 56f, w, 26f), inv, "  Invertir el eje vertical", casilla);
        if (nuevoInv != inv)
        {
            PlayerLook.InvertirY = nuevoInv;
            SonidosJuego.Clic();
        }
        return 86f;
    }
}
