using UnityEngine;

/// <summary>
/// Puntero / crosshair simple en el centro (OnGUI hasta UI formal Fase 6).
/// </summary>
public class CrosshairHUD : MonoBehaviour
{
    [SerializeField] bool show = true;
    [SerializeField] float armLength = 10f;
    [SerializeField] float thickness = 2f;
    [SerializeField] float gap = 3f;
    [SerializeField] Color color = new Color(1f, 1f, 1f, 0.9f);

    Texture2D _pixel;

    void Awake()
    {
        _pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        _pixel.SetPixel(0, 0, Color.white);
        _pixel.Apply();
    }

    Interactor _interactor;
    QuickBar _barra;

    void OnGUI()
    {
        // con el inventario abierto la mira quedaba encima del panel
        if (!show || _pixel == null || InventarioUI.IsOpen)
            return;

        if (HudMinimo.Activo)
        {
            // HUD mínimo: un punto casi invisible, solo si hay algo con qué interactuar o algo
            // en la mano para lanzar (sin mira, la pantalla es la mano y el pasillo)
            if (_interactor == null) _interactor = FindAnyObjectByType<Interactor>();
            if (_barra == null) _barra = FindAnyObjectByType<QuickBar>();
            bool algo = _interactor != null && !string.IsNullOrEmpty(_interactor.CurrentPrompt);
            ItemDefinition enMano = _barra != null ? _barra.Held : null;
            bool lanzable = enMano != null && enMano.IsThrowable;
            if (!algo && !lanzable)
                return;
            Color antes = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, algo ? 0.7f : 0.35f);
            DrawRect(Screen.width * 0.5f - 1.5f, Screen.height * 0.5f - 1.5f, 3f, 3f);
            GUI.color = antes;
            return;
        }

        Color prev = GUI.color;
        GUI.color = color;

        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;

        // Horizontal
        DrawRect(cx - gap - armLength, cy - thickness * 0.5f, armLength, thickness);
        DrawRect(cx + gap, cy - thickness * 0.5f, armLength, thickness);
        // Vertical
        DrawRect(cx - thickness * 0.5f, cy - gap - armLength, thickness, armLength);
        DrawRect(cx - thickness * 0.5f, cy + gap, thickness, armLength);
        // Centro
        DrawRect(cx - 1.5f, cy - 1.5f, 3f, 3f);

        GUI.color = prev;
    }

    void DrawRect(float x, float y, float w, float h)
    {
        GUI.DrawTexture(new Rect(x, y, w, h), _pixel);
    }
}
