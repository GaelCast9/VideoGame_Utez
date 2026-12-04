using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Game Over (Fase 6.3). R reintenta, M / E menú principal.
/// </summary>
public class GameOverDirector : MonoBehaviour
{
    static GameOverDirector _instance;

    [SerializeField] bool isGameOver;
    [SerializeField] string message = "GAME OVER";

    public bool IsGameOver => isGameOver;

    public static void TriggerGameOver(string reason)
    {
        // (2026-12-03) en el modo presentación nadie pierde: el video sigue su guion
        if (Presentacion.Activa)
            return;

        if (_instance == null)
        {
            GameObject go = new GameObject("GameOverDirector");
            _instance = go.AddComponent<GameOverDirector>();
        }

        _instance.Show(reason);
    }

    void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
    }

    public void Show(string reason)
    {
        isGameOver = true;
        _desde = -1f;
        message = string.IsNullOrEmpty(reason) ? "GAME OVER" : reason;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (GameManager.Instance != null)
            GameManager.Instance.SetBlockGameplayInput(true);

        PlayerMotor motor = FindAnyObjectByType<PlayerMotor>();
        if (motor != null) motor.enabled = false;
        PlayerLook look = FindAnyObjectByType<PlayerLook>();
        if (look != null) look.enabled = false;
    }

    void Update()
    {
        if (!isGameOver)
            return;

        Keyboard keyboard = Keyboard.current;
        bool reintentar = (keyboard != null && keyboard.rKey.wasPressedThisFrame) || Mando.Aceptar;      // control: A
        bool menu = (keyboard != null && (keyboard.mKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame
                                          || keyboard.spaceKey.wasPressedThisFrame)) || Mando.Volver;   // control: B
        if (reintentar)
        {
            Time.timeScale = 1f;
            GameManager.Ensure().RestartCurrentScene();
        }
        else if (menu)
        {
            GameManager.Ensure().LoadMainMenu();
        }
    }

    // (2026-11-22) pantalla con el tema: velo que entra con un golpe rojo, el título grande que
    // tiembla poco y dos botones (además de las teclas de siempre)
    float _desde = -1f;

    void OnGUI()
    {
        if (!isGameOver)
            return;
        if (_desde < 0f) _desde = Time.unscaledTime;
        float t = Time.unscaledTime - _desde;

        TemaUI.Usar();
        float rojo = Mathf.Clamp01(1f - t / 0.9f);
        TemaUI.Velo(new Color(0.02f + 0.30f * rojo, 0.005f, 0.008f, Mathf.Clamp01(t / 0.5f) * 0.88f));

        float ancho = TemaUI.Escalar(out float alto);
        float a = Mathf.Clamp01((t - 0.35f) / 0.8f);
        Color antes = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, a);

        var titulo = new GUIStyle(TemaUI.Titulo) { fontSize = 96, alignment = TextAnchor.MiddleCenter, normal = { textColor = TemaUI.Peligro } };
        float temblor = Mathf.Max(0f, 1.2f - t) * 4f;
        Rect rt = new Rect(0f, alto * 0.30f, ancho, 120f);
        rt.x += (Mathf.PerlinNoise(t * 30f, 0f) - 0.5f) * temblor;
        rt.y += (Mathf.PerlinNoise(0f, t * 30f) - 0.5f) * temblor;
        TemaUI.ConSombra(rt, "TE ENCONTRÓ", titulo);

        string razon = message == "GAME OVER" ? "El turno de noche terminó antes de tiempo." : message;
        var sub = new GUIStyle(TemaUI.Subtitulo) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };
        TemaUI.ConSombra(new Rect(0f, alto * 0.30f + 120f, ancho, 34f), razon, sub);
        TemaUI.Raya(ancho * 0.5f - 210f, alto * 0.30f + 166f, 420f, a);

        const float w = 300f, h = 54f;
        float y = alto * 0.30f + 200f;
        var boton = new GUIStyle(GUI.skin.button) { fontSize = 22 };
        GUI.enabled = a > 0.9f;
        if (SonidosJuego.Boton(new Rect(ancho * 0.5f - w - 10f, y, w, h), "Reintentar  (R)", boton))
        {
            Time.timeScale = 1f;
            GameManager.Ensure().RestartCurrentScene();
        }
        if (SonidosJuego.Boton(new Rect(ancho * 0.5f + 10f, y, w, h), "Menú principal  (M)", boton))
            GameManager.Ensure().LoadMainMenu();
        GUI.enabled = true;

        GUI.color = antes;
        TemaUI.SinEscala();
    }
}
