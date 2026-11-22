using UnityEngine;

/// <summary>
/// Prompt + barras + alertas temporales (objetivo / nivel).
/// </summary>
public class GameplayHud : MonoBehaviour
{
    [SerializeField] bool showResourceBars = true;
    [SerializeField] bool takeOverInteractorPrompt = true;

    Interactor _interactor;
    PlayerMotor _motor;
    FlashlightController _flashlight;

    string _feedback;
    float _feedbackUntil;
    bool _feedbackIsLevelBanner;
    // (2026-11-22) el letrero del nivel cuenta su tiempo desde que el juego corre fluido: los
    // primeros cuadros de un nivel tardan segundos (compilan sombreadores) y se lo comían entero
    float _bannerSegundos;
    int _cuadrosFluidos;

    // HUD mínimo (HudMinimo): las barras solo cuando dicen algo
    float _alfaEstamina = 1f, _alfaBateria = 1f;
    float _verEstaminaHasta, _verBateriaHasta;
    float _bateriaAntes = -1f;
    bool _prendidaAntes;

    void Start()
    {
        ResolveRefs();
        if (takeOverInteractorPrompt && _interactor != null)
            _interactor.SetShowPrompt(false);
    }

    void Update()
    {
        ResolveRefs();
        float t = Time.unscaledTime;
        float dt = Time.unscaledDeltaTime;
        bool minimo = HudMinimo.Activo;

        if (_bannerSegundos > 0f && !Prologo.Abierto)
        {
            _cuadrosFluidos = dt < 0.1f ? _cuadrosFluidos + 1 : 0;
            if (_cuadrosFluidos >= 5)
            {
                _feedbackUntil = t + _bannerSegundos;
                _bannerSegundos = 0f;
            }
        }

        // estamina: mientras se gasta o se recupera, y un poco después
        float estamina = _motor != null ? _motor.CurrentStamina / Mathf.Max(0.01f, _motor.MaxStamina) : 1f;
        if (estamina < 0.995f) _verEstaminaHasta = t + 1.2f;

        // batería: al prender, apagar o recargar la linterna; siempre si queda poca
        float bateria = _flashlight != null ? _flashlight.CurrentBattery / Mathf.Max(0.01f, _flashlight.MaxBattery) : 1f;
        bool prendida = _flashlight != null && _flashlight.IsOn;
        if (prendida != _prendidaAntes || bateria > _bateriaAntes + 0.005f) _verBateriaHasta = t + 2.5f;
        if (bateria < 0.2f) _verBateriaHasta = t + 0.5f;
        _prendidaAntes = prendida;
        _bateriaAntes = bateria;

        bool verE = !minimo || t < _verEstaminaHasta;
        bool verB = !minimo || t < _verBateriaHasta;
        _alfaEstamina = Mathf.MoveTowards(_alfaEstamina, verE ? 1f : 0f, dt * (verE ? 6f : 1.5f));
        _alfaBateria = Mathf.MoveTowards(_alfaBateria, verB ? 1f : 0f, dt * (verB ? 6f : 1.5f));
    }

    void ResolveRefs()
    {
        if (_interactor == null) _interactor = FindAnyObjectByType<Interactor>();
        if (_motor == null) _motor = FindAnyObjectByType<PlayerMotor>();
        if (_flashlight == null) _flashlight = FindAnyObjectByType<FlashlightController>();
    }

    public void ShowFeedback(string message, float seconds = 2.4f)
    {
        _feedback = message;
        _feedbackUntil = Time.unscaledTime + seconds;
        _bannerSegundos = 0f;
        _feedbackIsLevelBanner = false;
    }

    public void ShowLevelBanner(string levelName, float seconds = 2.8f)
    {
        _feedback = string.IsNullOrEmpty(levelName) ? "Nivel" : levelName;
        _feedbackUntil = float.MaxValue;          // hasta que el juego corra fluido (ver Update)
        _bannerSegundos = seconds;
        _cuadrosFluidos = 0;
        _feedbackIsLevelBanner = true;
    }

    void OnGUI()
    {
        if (Prologo.Abierto)
            return;
        TemaUI.Usar();
        GameManager gm = GameManager.Instance;
        bool paused = gm != null && gm.IsPaused;

        // Alertas también con timeScale 0 (nivel completo / etc.), pero no en pausa ESC
        bool showAlert = !paused && !string.IsNullOrEmpty(_feedback) && Time.unscaledTime < _feedbackUntil;
        if (showAlert)
            DrawAlert();

        if (paused || Time.timeScale == 0f)
            return;

        ResolveRefs();

        string prompt = _interactor != null && !InventarioUI.IsOpen && !MapaNivel.Abierto ? _interactor.CurrentPrompt : string.Empty;
        if (!string.IsNullOrEmpty(prompt))
        {
            // (2026-11-22) sin caja: la tecla dibujada como tecla y el texto con sombra
            TemaUI.PartirAviso(prompt, out string tecla, out string texto);
            TemaUI.Aviso(new Rect(0f, Screen.height * 0.72f, Screen.width, 36f), tecla, texto);
        }

        if (!showResourceBars)
            return;

        DrawBar(20f, Screen.height - 54f, 180f, 16f,
            _motor != null ? _motor.CurrentStamina / Mathf.Max(0.01f, _motor.MaxStamina) : 0f,
            "Estamina", new Color(0.35f, 0.75f, 0.4f), _alfaEstamina);

        float bateria = _flashlight != null ? _flashlight.CurrentBattery / Mathf.Max(0.01f, _flashlight.MaxBattery) : 0f;
        // con poca batería la barra late (y la linterna titubea: ver Avistamiento)
        float late = bateria < 0.2f ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3.2f)) : 1f;
        DrawBar(20f, Screen.height - 30f, 180f, 16f, bateria, "Batería", new Color(0.85f, 0.75f, 0.25f), _alfaBateria * late);
    }

    void DrawAlert()
    {
        // (2026-11-22) el letrero del nivel va en máquina de escribir, sin caja; los avisos, en una
        // franja oscura con la marca vino a la izquierda y de alto según el texto
        if (_feedbackIsLevelBanner)
        {
            var titulo = new GUIStyle(TemaUI.Titulo) { fontSize = 36, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            Rect r = new Rect(20f, Screen.height * 0.13f, Screen.width - 40f, 60f);
            TemaUI.ConSombra(r, _feedback, titulo);
            TemaUI.Raya(Screen.width * 0.5f - 170f, r.yMax + 2f, 340f);
            return;
        }
        var estilo = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter, fontSize = 19, font = TemaUI.FuenteFuerte, wordWrap = true,
        };
        float width = Mathf.Min(640f, Screen.width - 40f);
        float height = estilo.CalcHeight(new GUIContent(_feedback), width - 44f) + 20f;
        Rect box = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.16f, width, height);
        GUI.Box(box, GUIContent.none);
        Color antes = GUI.color;
        GUI.color = TemaUI.Vino;
        GUI.DrawTexture(new Rect(box.x, box.y, 4f, box.height), Texture2D.whiteTexture);
        GUI.color = antes;
        GUI.Label(new Rect(box.x + 22f, box.y + 10f, box.width - 44f, height - 20f), _feedback, estilo);
    }

    static void DrawBar(float x, float y, float w, float h, float fill01, string label, Color color, float alfa = 1f)
    {
        if (alfa <= 0.001f)
            return;
        fill01 = Mathf.Clamp01(fill01);
        Color prev = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alfa);
        GUI.Box(new Rect(x, y, w, h), string.Empty);
        GUI.color = new Color(color.r, color.g, color.b, color.a * alfa);
        GUI.DrawTexture(new Rect(x + 2f, y + 2f, (w - 4f) * fill01, h - 4f), Texture2D.whiteTexture);
        GUI.color = new Color(1f, 1f, 1f, alfa);
        TemaUI.ConSombra(new Rect(x + w + 8f, y - 3f, 120f, 22f), label, TemaUI.Nota, alfa);
        GUI.color = prev;
    }
}
