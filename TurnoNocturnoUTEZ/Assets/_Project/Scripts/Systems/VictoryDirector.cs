using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Fase 5.5 / 6.3 — Victoria al escapar.
/// </summary>
public class VictoryDirector : MonoBehaviour
{
    [SerializeField] string title = "¡VICTORIA!";

    bool _show;

    public bool IsShowing => _show;

    void Update()
    {
        ExitGate gate = FindAnyObjectByType<ExitGate>();
        if (gate != null && gate.HasEscaped && !_show)
            Show();

        if (!_show)
            return;

        Keyboard kb = Keyboard.current;
        bool repetir = kb != null && kb.rKey.wasPressedThisFrame;
        // control: A o B van al menú (lo natural tras ganar)
        bool menu = (kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.mKey.wasPressedThisFrame))
                    || Mando.Aceptar || Mando.Volver;

        if (repetir)
        {
            Time.timeScale = 1f;
            GameManager.Ensure().RestartCurrentScene();
        }
        else if (menu)
        {
            if (RunProgress.Instance != null)
                RunProgress.Instance.Clear();
            GameManager.Ensure().LoadMainMenu();
        }
    }

    public void Show()
    {
        if (_show)
            return;
        _show = true;
        _desde = -1f;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (GameManager.Instance != null)
            GameManager.Instance.SetBlockGameplayInput(true);
        Debug.Log("[VictoryDirector] ¡VICTORIA!", this);
    }

    // (2026-11-22) pantalla con el tema: la noche se aclara poco a poco (el amanecer que no
    // llegaste a ver adentro), el título grande y dos botones además de las teclas
    float _desde = -1f;

    void OnGUI()
    {
        if (!_show)
            return;
        if (_desde < 0f) _desde = Time.unscaledTime;
        float t = Time.unscaledTime - _desde;

        TemaUI.Usar();
        float alba = Mathf.Clamp01(t / 6f);
        TemaUI.Velo(new Color(0.02f + 0.05f * alba, 0.025f + 0.045f * alba, 0.04f + 0.06f * alba, Mathf.Clamp01(t / 1.2f) * 0.9f));

        float ancho = TemaUI.Escalar(out float alto);
        float a = Mathf.Clamp01((t - 0.6f) / 1.2f);
        Color antes = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, a);

        var grande = new GUIStyle(TemaUI.Titulo) { fontSize = 100, alignment = TextAnchor.MiddleCenter };
        string titulo = title == "¡VICTORIA!" ? "ESCAPASTE" : title;
        TemaUI.ConSombra(new Rect(0f, alto * 0.28f, ancho, 130f), titulo, grande);
        var sub = new GUIStyle(TemaUI.Subtitulo) { alignment = TextAnchor.MiddleCenter, fontSize = 23 };
        TemaUI.ConSombra(new Rect(0f, alto * 0.28f + 130f, ancho, 34f), "Cruzaste el portón. Atrás quedó Docencia 4, todavía a oscuras.", sub);
        TemaUI.Raya(ancho * 0.5f - 210f, alto * 0.28f + 178f, 420f, a);

        const float w = 300f, h = 54f;
        float y = alto * 0.28f + 212f;
        var boton = new GUIStyle(GUI.skin.button) { fontSize = 22 };
        GUI.enabled = a > 0.9f;
        if (SonidosJuego.Boton(new Rect(ancho * 0.5f - w - 10f, y, w, h), "Menú principal  (M)", boton))
        {
            if (RunProgress.Instance != null)
                RunProgress.Instance.Clear();
            GameManager.Ensure().LoadMainMenu();
        }
        if (SonidosJuego.Boton(new Rect(ancho * 0.5f + 10f, y, w, h), "Repetir el nivel  (R)", boton))
        {
            Time.timeScale = 1f;
            GameManager.Ensure().RestartCurrentScene();
        }
        GUI.enabled = true;

        var creditos = new GUIStyle(TemaUI.Nota) { alignment = TextAnchor.MiddleCenter };
        TemaUI.ConSombra(new Rect(0f, alto - 80f, ancho, 24f), "Turno Nocturno: UTEZ · proyecto escolar · gracias por jugar", creditos);

        GUI.color = antes;
        TemaUI.SinEscala();
    }
}
