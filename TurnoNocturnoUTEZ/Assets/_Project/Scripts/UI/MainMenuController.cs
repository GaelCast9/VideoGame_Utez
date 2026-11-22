using UnityEngine;

/// <summary>
/// Fase 6.1 — Menú principal (OnGUI).
/// </summary>
public class MainMenuController : MonoBehaviour
{
    enum Panel
    {
        Root,
        Options,
        Graficos
    }

    [SerializeField] string gameTitle = "TURNO NOCTURNO: UTEZ";
    [SerializeField] string subtitle = "Una noche en el campus";

    Panel _panel = Panel.Root;
    float _masterVolume = 1f;

    void Awake()
    {
        GameManager.Ensure();
        _masterVolume = PlayerPrefs.GetFloat("tn_master_volume", 1f);
        AudioListener.volume = _masterVolume;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void OnGUI()
    {
        // Opciones → Gráficos: ventana propia, más grande que la del menú
        if (_panel == Panel.Graficos)
        {
            if (PanelGraficos.Dibujar())
                _panel = Panel.Options;
            return;
        }

        float w = 360f;
        float x = (Screen.width - w) * 0.5f;
        float y = Screen.height * 0.22f;

        GUI.Box(new Rect(x - 20f, y - 20f, w + 40f, 340f), string.Empty);
        GUI.Label(new Rect(x, y, w, 28f), gameTitle);
        GUI.Label(new Rect(x, y + 28f, w, 22f), subtitle);

        if (_panel == Panel.Root)
            DrawRoot(x, y + 70f, w);
        else
            DrawOptions(x, y + 70f, w);
    }

    void DrawRoot(float x, float y, float w)
    {
        if (SonidosJuego.Boton(new Rect(x, y, w, 40f), "Nueva partida"))
            GameManager.Ensure().NewGame();

        GUI.enabled = SaveSystem.HasCheckpoint();
        string contLabel = "Continuar";
        if (SaveSystem.HasCheckpoint())
        {
            string scene = SaveSystem.GetCheckpointSceneName();
            contLabel = string.IsNullOrEmpty(scene) ? "Continuar" : $"Continuar ({scene})";
        }

        if (SonidosJuego.Boton(new Rect(x, y + 50f, w, 40f), contLabel))
            GameManager.Ensure().ContinueFromCheckpoint();
        GUI.enabled = true;

        if (SonidosJuego.Boton(new Rect(x, y + 100f, w, 40f), "Opciones"))
            _panel = Panel.Options;

        if (SonidosJuego.Boton(new Rect(x, y + 150f, w, 40f), "Salir"))
            GameManager.Ensure().QuitGame();
    }

    void DrawOptions(float x, float y, float w)
    {
        GUI.Label(new Rect(x, y, w, 24f), $"Volumen master: {_masterVolume:0.00}");
        float v = GUI.HorizontalSlider(new Rect(x, y + 30f, w, 24f), _masterVolume, 0f, 1f);
        if (!Mathf.Approximately(v, _masterVolume))
        {
            _masterVolume = v;
            AudioListener.volume = _masterVolume;
            PlayerPrefs.SetFloat("tn_master_volume", _masterVolume);
            PlayerPrefs.Save();
        }

        if (SonidosJuego.Boton(new Rect(x, y + 70f, w, 40f), "Gráficos"))
        {
            PanelGraficos.AlAbrir();
            _panel = Panel.Graficos;
        }

        if (SonidosJuego.Boton(new Rect(x, y + 120f, w, 40f), "Borrar checkpoint"))
            SaveSystem.ClearCheckpoint();

        if (SonidosJuego.Boton(new Rect(x, y + 170f, w, 40f), "Volver"))
            _panel = Panel.Root;
    }
}
