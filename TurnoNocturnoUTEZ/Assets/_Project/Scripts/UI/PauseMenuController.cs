using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Pausa ESC. Clics con Input System (PlayerLook ya no roba el click).
/// Atajos: 1 Continuar · 2 Guardar · 3 Reiniciar · 4 Opciones · 5 Menú
/// En Opciones: 1 Volver · 2 HUD · 3 Gráficos (la ventana de gráficos va solo con clic).
/// </summary>
public class PauseMenuController : MonoBehaviour
{
    enum Panel
    {
        Root,
        Options,
        Graficos
    }

    [SerializeField] bool allowPause = true;
    [SerializeField] bool verboseLogs = true;

    Panel _panel = Panel.Root;
    float _masterVolume = 1f;
    string _saveStatus;
    float _saveStatusUntil;

    bool _clickPending;
    Vector2 _clickGui;

    // Rects del frame anterior para hit-test en Update
    Rect _rContinue;
    Rect _rSave;
    Rect _rRestart;
    Rect _rOptions;
    Rect _rHud;
    float _hudCambiado = -10f;

    /// <summary>El clic llega por dos caminos (GUI.Button y el clic propio del menú): sin esta
    /// pausa, un cambio doble dejaría todo igual.</summary>
    void CambiarHud()
    {
        if (Time.unscaledTime - _hudCambiado < 0.3f)
            return;
        _hudCambiado = Time.unscaledTime;
        HudMinimo.Activo = !HudMinimo.Activo;
    }
    Rect _rMenu;
    Rect _rBack;
    bool _rectsReady;

    void Awake()
    {
        GameManager.Ensure();
        _masterVolume = PlayerPrefs.GetFloat("tn_master_volume", 1f);
    }

    void Update()
    {
        if (!allowPause)
            return;

        if (SceneManager.GetActiveScene().name == GameManager.MainMenuSceneName)
            return;

        if (IsEndScreenActive())
            return;

        // con el inventario abierto, ESC lo cierra a el (no abre la pausa)
        if (InventarioUI.BlocksPause)
            return;

        Keyboard kb = Keyboard.current;
        GameManager gm = GameManager.Ensure();

        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (gm.IsPaused)
            {
                Log("ESC → Resume");
                Resume();
            }
            else
            {
                Log("ESC → Pause");
                Pause();
            }

            return;
        }

        if (!gm.IsPaused)
            return;

        // Clic con New Input System (coordenadas GUI: Y arriba)
        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            Vector2 p = mouse.position.ReadValue();
            _clickGui = new Vector2(p.x, Screen.height - p.y);
            _clickPending = true;
            Log($"Click GUI ({_clickGui.x:0},{_clickGui.y:0}) lock={Cursor.lockState}");
            ProcessClickActions();
        }

        // Atajos numéricos
        if (kb != null)
        {
            if (_panel == Panel.Root)
            {
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame)
                    DoContinue();
                else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame)
                    SaveProgress();
                else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame)
                    DoRestart();
                else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame)
                {
                    _panel = Panel.Options;
                    Log("Atajo 4 → Opciones");
                }
                else if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame)
                    DoMainMenu();
            }
            else if (_panel == Panel.Options)
            {
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
                {
                    _panel = Panel.Root;
                }
                else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame)
                {
                    CambiarHud();
                    SonidosJuego.Clic();
                }
                else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame)
                {
                    AbrirGraficos();
                    SonidosJuego.Clic();
                }
            }
        }
    }

    void AbrirGraficos()
    {
        PanelGraficos.AlAbrir();
        _panel = Panel.Graficos;
        Log("→ Gráficos");
    }

    void ProcessClickActions()
    {
        if (!_clickPending || !_rectsReady)
            return;

        // La ventana de gráficos funciona solo con GUI.Button (al soltar el clic). Si este clic
        // propio (al apretar) también actuara, podría cambiar de panel a media pulsación y el
        // botón que quede debajo recibiría el clic al soltar.
        if (_panel == Panel.Graficos)
        {
            _clickPending = false;
            return;
        }

        if (_panel == Panel.Root)
        {
            if (_rContinue.Contains(_clickGui)) { _clickPending = false; DoContinue(); return; }
            if (_rSave.Contains(_clickGui)) { _clickPending = false; SaveProgress(); return; }
            if (_rRestart.Contains(_clickGui)) { _clickPending = false; DoRestart(); return; }
            if (_rOptions.Contains(_clickGui)) { _clickPending = false; _panel = Panel.Options; Log("Click → Opciones"); return; }
            if (_rMenu.Contains(_clickGui)) { _clickPending = false; DoMainMenu(); return; }
        }
        else if (_rBack.Contains(_clickGui))
        {
            _clickPending = false;
            _panel = Panel.Root;
            Log("Click → Volver");
            return;
        }
        else if (_rHud.Contains(_clickGui))
        {
            _clickPending = false;
            CambiarHud();
            Log("Click → HUD");
            return;
        }

        Log("Click fuera de botones");
        _clickPending = false;
    }

    static bool IsEndScreenActive()
    {
        VictoryDirector victory = FindAnyObjectByType<VictoryDirector>();
        if (victory != null && victory.IsShowing)
            return true;

        GameOverDirector gameOver = FindAnyObjectByType<GameOverDirector>();
        if (gameOver != null && gameOver.IsGameOver)
            return true;

        LevelCompleteTrigger complete = FindAnyObjectByType<LevelCompleteTrigger>();
        if (complete != null && complete.IsCompleted)
            return true;

        return false;
    }

    public void Pause()
    {
        _panel = Panel.Root;
        _saveStatus = string.Empty;
        _clickPending = false;
        GameManager.Ensure().SetPaused(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Resume()
    {
        GameManager.Ensure().SetPaused(false);
    }

    void DoContinue()
    {
        Log("Acción Continuar");
        Resume();
    }

    void DoRestart()
    {
        Log("Acción Reiniciar nivel");
        Resume();
        GameManager.Ensure().RestartCurrentScene();
    }

    void DoMainMenu()
    {
        Log("Acción Menú principal (guardando…)");
        SaveSystem.TrySaveCurrentProgress();
        Resume();
        GameManager.Ensure().LoadMainMenu();
    }

    void SaveProgress()
    {
        if (SaveSystem.TrySaveCurrentProgress())
        {
            string scene = SaveSystem.GetCheckpointSceneName();
            _saveStatus = $"Progreso guardado ({scene})";
            _saveStatusUntil = Time.unscaledTime + 2.5f;
            Log(_saveStatus);
        }
        else
        {
            _saveStatus = "No se pudo guardar";
            _saveStatusUntil = Time.unscaledTime + 2.5f;
            Log(_saveStatus);
        }
    }

    void OnGUI()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.IsPaused)
            return;

        if (_panel == Panel.Graficos)
        {
            if (PanelGraficos.Dibujar())
                _panel = Panel.Options;
            return;
        }

        DrawSidePanels();

        float w = 300f;
        float x = (Screen.width - w) * 0.5f;
        float y = Screen.height * 0.26f;
        GUI.Box(new Rect(x - 12f, y - 12f, w + 24f, 330f), "PAUSA");

        if (_panel == Panel.Root)
        {
            _rContinue = new Rect(x, y + 28f, w, 34f);
            _rSave = new Rect(x, y + 68f, w, 34f);
            _rRestart = new Rect(x, y + 108f, w, 34f);
            _rOptions = new Rect(x, y + 148f, w, 34f);
            _rMenu = new Rect(x, y + 188f, w, 34f);
            _rectsReady = true;

            // GUI.Button por si el Input Manager también entrega el evento
            if (SonidosJuego.Boton(_rContinue, "Continuar  (1)"))
                DoContinue();
            if (SonidosJuego.Boton(_rSave, "Guardar progreso  (2)"))
                SaveProgress();
            if (SonidosJuego.Boton(_rRestart, "Reiniciar nivel  (3)"))
                DoRestart();
            if (SonidosJuego.Boton(_rOptions, "Opciones  (4)"))
                _panel = Panel.Options;
            if (SonidosJuego.Boton(_rMenu, "Menú principal  (5)"))
                DoMainMenu();

            if (!string.IsNullOrEmpty(_saveStatus) && Time.unscaledTime < _saveStatusUntil)
                GUI.Label(new Rect(x, y + 232f, w, 40f), _saveStatus);

            GUI.Label(new Rect(x, y + 270f, w, 40f), "Clic o teclas 1-5");
        }
        else
        {
            GUI.Label(new Rect(x, y + 28f, w, 24f), $"Volumen: {_masterVolume:0.00}");
            float v = GUI.HorizontalSlider(new Rect(x, y + 56f, w, 24f), _masterVolume, 0f, 1f);
            if (!Mathf.Approximately(v, _masterVolume))
            {
                _masterVolume = v;
                AudioListener.volume = _masterVolume;
                PlayerPrefs.SetFloat("tn_master_volume", _masterVolume);
                PlayerPrefs.Save();
            }

            // HUD mínimo: lo de la pantalla aparece solo cuando hace falta (HudMinimo)
            // Nada clicable entre y+142 y y+186: ahí está "Opciones" en el panel de arriba, que
            // cambia de panel al APRETAR; al SOLTAR, el GUI.Button que quedara debajo recibiría el
            // clic (antes "Volver" estaba ahí y el panel se cerraba solo).
            _rHud = new Rect(x, y + 100f, w, 34f);
            _rBack = new Rect(x, y + 230f, w, 34f);
            _rectsReady = true;
            if (SonidosJuego.Boton(_rHud, HudMinimo.Activo ? "HUD: solo cuando hace falta  (2)" : "HUD: siempre visible  (2)"))
                CambiarHud();
            GUI.Label(new Rect(x, y + 150f, w, 30f), "Teclas: 1 Volver · 2 HUD · 3 Gráficos");
            // solo GUI.Button (al soltar): ver ProcessClickActions
            if (SonidosJuego.Boton(new Rect(x, y + 188f, w, 34f), "Gráficos  (3)"))
                AbrirGraficos();
            if (SonidosJuego.Boton(_rBack, "Volver  (1)"))
                _panel = Panel.Root;
        }
    }

    void DrawSidePanels()
    {
        LevelObjectiveHud levelHud = FindAnyObjectByType<LevelObjectiveHud>();
        ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();

        float panelW = 300f;
        float leftX = 24f;
        float rightX = Screen.width - panelW - 24f;
        float top = 80f;

        string title = levelHud != null ? levelHud.LevelTitle : SceneManager.GetActiveScene().name;
        string[] levelLines = levelHud != null ? levelHud.Lines : null;
        float leftH = 48f + (levelLines != null ? levelLines.Length * 22f : 22f);
        GUI.Box(new Rect(leftX, top, panelW, leftH), "NIVEL");
        GUI.Label(new Rect(leftX + 12f, top + 28f, panelW - 24f, 22f), title);
        if (levelLines != null)
        {
            float ly = top + 52f;
            for (int i = 0; i < levelLines.Length; i++)
            {
                GUI.Label(new Rect(leftX + 12f, ly, panelW - 24f, 20f), levelLines[i]);
                ly += 22f;
            }
        }

        float rightH = tracker != null ? 48f + 4 * 24f : leftH;
        GUI.Box(new Rect(rightX, top, panelW, rightH), "OBJETIVOS");
        float ry = top + 28f;
        if (tracker != null)
        {
            DrawObj(ref ry, rightX, panelW, tracker.HasKey, "1. Conseguir llave (laboratorio de arriba)");
            DrawObj(ref ry, rightX, panelW, tracker.HasFuse, "2. Conseguir fusible");
            DrawObj(ref ry, rightX, panelW, tracker.PowerRestored, "3. Restaurar energía");
            DrawObj(ref ry, rightX, panelW, tracker.Escaped, "4. Escapar por el portón");
        }
        else if (levelLines != null)
        {
            for (int i = 0; i < levelLines.Length; i++)
            {
                GUI.Label(new Rect(rightX + 12f, ry, panelW - 24f, 20f), levelLines[i]);
                ry += 22f;
            }
        }
    }

    static void DrawObj(ref float y, float x, float w, bool done, string text)
    {
        string mark = done ? "[x]" : "[ ]";
        GUI.Label(new Rect(x + 12f, y, w - 24f, 22f), $"{mark} {text}");
        y += 24f;
    }

    void Log(string msg)
    {
        if (verboseLogs)
            Debug.Log($"[PauseMenu] {msg}", this);
    }
}
