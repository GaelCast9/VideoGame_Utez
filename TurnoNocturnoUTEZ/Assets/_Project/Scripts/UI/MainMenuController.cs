using UnityEngine;

/// <summary>
/// Fase 6.1 — Menú principal (OnGUI). Rediseñado el 2026-11-22 (recta final, paso 4): ya no es
/// una caja gris al centro. El fondo es el pasillo de Docencia 4 con el tema de terror (lo arma
/// <c>Tools → TurnoNocturno → Menú → 1</c> y lo mueve <see cref="CamaraMenu"/>), y encima va una
/// columna a la izquierda con el título en máquina de escribir, los botones con la franja vino y
/// un pie con la nota del proyecto. Todo con <see cref="TemaUI"/>, sobre un lienzo de 1080 px de
/// alto que se escala a la pantalla.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    enum Panel
    {
        Root,
        Options,
        Graficos,
        ComoJugar
    }

    // (2026-11-22) campo nuevo: el viejo "gameTitle" guardado en la escena decía "TURNO NOCTURNO: UTEZ"
    // y ahora UTEZ va en su propia línea
    [SerializeField] string titulo = "TURNO NOCTURNO";
    [SerializeField] string subtitle = "Una noche en el campus";
    [SerializeField] string encabezado = "UTEZ  ·  DOCENCIA 4  ·  TURNO DE NOCHE";
    [SerializeField] string pie = "Proyecto escolar · Universidad Tecnológica Emiliano Zapata · 2026";
    [SerializeField] string consejo = "Mejor con audífonos y la luz apagada.";

    Panel _panel = Panel.Root;
    float _masterVolume = 1f;
    float _inicio;
    float _borradoHasta;

    void Awake()
    {
        GameManager.Ensure();
        _masterVolume = PlayerPrefs.GetFloat("tn_master_volume", 1f);
        AudioListener.volume = _masterVolume;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        _inicio = Time.unscaledTime;
    }

    // control (2026-11-22): los botones son con mouse (IMGUI no navega con control); A empieza:
    // continúa si hay partida guardada, si no una nueva
    void Update()
    {
        if (_panel == Panel.ComoJugar && (Mando.Volver || Mando.Aceptar || (UnityEngine.InputSystem.Keyboard.current != null && (UnityEngine.InputSystem.Keyboard.current.digit1Key.wasPressedThisFrame || UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame))))
        {
            Mando.Consumir();
            _panel = Panel.Root;
            return;
        }
        if (_panel != Panel.Root || Time.unscaledTime - _inicio < 1f || !Mando.Aceptar) return;
        SonidosJuego.Clic();
        if (SaveSystem.HasCheckpoint()) GameManager.Ensure().ContinueFromCheckpoint();
        else GameManager.Ensure().NewGame();
    }

    void OnGUI()
    {
        TemaUI.Usar();

        // Opciones → Gráficos: ventana propia, más grande que la del menú (en píxeles de pantalla)
        if (_panel == Panel.Graficos)
        {
            TemaUI.SombraLateral(Screen.width, Screen.height, 0.75f);
            if (PanelGraficos.Dibujar())
                _panel = Panel.Options;
            return;
        }

        if (_panel == Panel.ComoJugar)
        {
            if (ComoJugar.Panel(null))
                _panel = Panel.Root;
            return;
        }

        float ancho = TemaUI.Escalar(out float alto);
        // aparece despacio, como si se prendiera la pantalla
        float aparecer = Mathf.Clamp01((Time.unscaledTime - _inicio) / 1.6f);
        Color antes = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, aparecer);

        TemaUI.SombraLateral(Mathf.Min(ancho * 0.62f, 1100f), alto, 0.92f);

        const float x = 140f;
        float y = alto * 0.20f;
        TemaUI.ConSombra(new Rect(x, y, 900f, 26f), encabezado, TemaUI.Encabezado);

        // el título titila de vez en cuando, como un tubo que falla
        float t = Time.unscaledTime;
        float falla = Mathf.PerlinNoise(t * 1.7f, 3.1f) > 0.78f ? 0.45f + 0.4f * Mathf.PerlinNoise(t * 40f, 0f) : 1f;
        var titulo = new GUIStyle(TemaUI.Titulo) { fontSize = 92 };
        TemaUI.ConSombra(new Rect(x - 4f, y + 26f, 1200f, 110f), this.titulo, titulo, falla);
        var utez = new GUIStyle(TemaUI.Titulo) { fontSize = 40, normal = { textColor = TemaUI.VinoClaro } };
        TemaUI.ConSombra(new Rect(x, y + 128f, 600f, 50f), "U T E Z", utez);
        TemaUI.ConSombra(new Rect(x, y + 182f, 900f, 30f), subtitle, TemaUI.Subtitulo);
        TemaUI.Raya(x, y + 222f, 420f);

        float by = y + 262f;
        if (_panel == Panel.Root)
            DrawRoot(x, by, 440f);
        else
            DrawOptions(x, by, 440f);

        // pie
        TemaUI.ConSombra(new Rect(x, alto - 64f, 1000f, 24f), pie, TemaUI.Nota);
        var der = new GUIStyle(TemaUI.Nota) { alignment = TextAnchor.MiddleRight, wordWrap = false };
        string nota = Mando.Conectado
            ? "Control conectado: A para " + (SaveSystem.HasCheckpoint() ? "continuar" : "empezar")
            : consejo;
        TemaUI.ConSombra(new Rect(ancho - 640f, alto - 64f, 560f, 24f), nota, der);

        GUI.color = antes;
        TemaUI.SinEscala();
    }

    void DrawRoot(float x, float y, float w)
    {
        const float h = 56f, paso = 66f;
        var grande = new GUIStyle(GUI.skin.button) { fontSize = 24 };

        if (SonidosJuego.Boton(new Rect(x, y, w, h), "Nueva partida", grande))
            GameManager.Ensure().NewGame();

        bool hay = SaveSystem.HasCheckpoint();
        GUI.enabled = hay;
        string cont = "Continuar";
        if (hay)
        {
            string escena = SaveSystem.GetCheckpointSceneName();
            if (!string.IsNullOrEmpty(escena)) cont = "Continuar  ·  " + TemaUI.NombreNivel(escena);
        }
        if (SonidosJuego.Boton(new Rect(x, y + paso, w, h), cont, grande))
            GameManager.Ensure().ContinueFromCheckpoint();
        GUI.enabled = true;

        if (SonidosJuego.Boton(new Rect(x, y + paso * 2f, w, h), "Cómo jugar", grande))
            _panel = Panel.ComoJugar;
        if (SonidosJuego.Boton(new Rect(x, y + paso * 3f, w, h), "Opciones", grande))
            _panel = Panel.Options;
        if (SonidosJuego.Boton(new Rect(x, y + paso * 4f, w, h), "Salir", grande))
            GameManager.Ensure().QuitGame();
    }

    void DrawOptions(float x, float y, float w)
    {
        TemaUI.ConSombra(new Rect(x, y, w, 26f), "OPCIONES", TemaUI.Encabezado);

        var etiqueta = new GUIStyle(GUI.skin.label) { fontSize = 20 };
        TemaUI.ConSombra(new Rect(x, y + 36f, w, 28f), $"Volumen general   {Mathf.RoundToInt(_masterVolume * 100f)} %", etiqueta);
        float v = GUI.HorizontalSlider(new Rect(x, y + 72f, w, 20f), _masterVolume, 0f, 1f);
        if (!Mathf.Approximately(v, _masterVolume))
        {
            _masterVolume = v;
            AudioListener.volume = _masterVolume;
            PlayerPrefs.SetFloat("tn_master_volume", _masterVolume);
            PlayerPrefs.Save();
        }

        float alturaMouse = OpcionesMouse.Dibujar(x, y + 104f, w, 20);

        const float h = 52f, paso = 62f;
        var grande = new GUIStyle(GUI.skin.button) { fontSize = 22 };
        float by = y + 112f + alturaMouse;
        if (SonidosJuego.Boton(new Rect(x, by, w, h), "Gráficos", grande))
        {
            PanelGraficos.AlAbrir();
            _panel = Panel.Graficos;
        }
        GUI.enabled = SaveSystem.HasCheckpoint();
        if (SonidosJuego.Boton(new Rect(x, by + paso, w, h), "Borrar la partida guardada", grande))
        {
            SaveSystem.ClearCheckpoint();
            _borradoHasta = Time.unscaledTime + 2.5f;
        }
        GUI.enabled = true;
        if (SonidosJuego.Boton(new Rect(x, by + paso * 2f, w, h), "Volver", grande))
            _panel = Panel.Root;

        if (Time.unscaledTime < _borradoHasta)
            TemaUI.ConSombra(new Rect(x, by + paso * 3f + 4f, w, 26f), "Partida guardada borrada.", TemaUI.Nota);
    }
}
