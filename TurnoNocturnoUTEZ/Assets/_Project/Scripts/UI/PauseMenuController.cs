using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Pausa ESC. Clics con Input System (PlayerLook ya no roba el click).
/// Atajos: 1 Continuar · 2 Guardar · 3 Reiniciar · 4 Opciones · 5 Cómo jugar · 6 Menú
/// En Opciones: 1 Volver · 2 HUD · 3 Gráficos (la ventana de gráficos va solo con clic).
/// En Cómo jugar (2026-11-22): 1, A o B vuelven.
/// </summary>
public class PauseMenuController : MonoBehaviour
{
    enum Panel
    {
        Root,
        Options,
        Graficos,
        ComoJugar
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
    Rect _rComoJugar;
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

        // control: Start abre y cierra la pausa; dentro, A o B continúan (2026-11-22)
        // en Cómo jugar, A o B regresan a la pausa
        if (gm.IsPaused && _panel == Panel.ComoJugar && (Mando.Aceptar || Mando.Volver))
        {
            Mando.Consumir();
            _panel = Panel.Root;
            return;
        }
        bool continuarMando = gm.IsPaused && _panel == Panel.Root && (Mando.Aceptar || Mando.Volver);
        if (continuarMando) Mando.Consumir();
        if ((kb != null && kb.escapeKey.wasPressedThisFrame) || Mando.Pausa || continuarMando)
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
                {
                    _panel = Panel.ComoJugar;
                    Log("Atajo 5 → Cómo jugar");
                }
                else if (kb.digit6Key.wasPressedThisFrame || kb.numpad6Key.wasPressedThisFrame)
                    DoMainMenu();
            }
            else if (_panel == Panel.ComoJugar)
            {
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame)
                    _panel = Panel.Root;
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
        if (_panel == Panel.Graficos || _panel == Panel.ComoJugar)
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
            if (_rComoJugar.Contains(_clickGui)) { _clickPending = false; _panel = Panel.ComoJugar; Log("Click → Cómo jugar"); return; }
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
        // (2026-11-22) el segundo de la atrapada ya es el final: sin pausa encima
        if (AtrapadaJugador.Activa)
            return true;

        // ni encima de la introducción del nivel (Esc la salta)
        if (Prologo.Abierto)
            return true;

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

        TemaUI.Usar();
        TemaUI.Velo(new Color(0.01f, 0.01f, 0.015f, 0.62f));       // el juego queda atrás, oscuro

        if (_panel == Panel.Graficos)
        {
            if (PanelGraficos.Dibujar())
                _panel = Panel.Options;
            return;
        }

        if (_panel == Panel.ComoJugar)
        {
            string objetivo = GuiaNivel.Instancia != null ? GuiaNivel.Instancia.Objetivo : null;
            if (ComoJugar.Panel(objetivo))
                _panel = Panel.Root;
            return;
        }

        DrawSidePanels();

        float w = 300f;
        float x = (Screen.width - w) * 0.5f;
        float y = Screen.height * 0.26f;
        // (2026-11-22) las opciones crecen: sensibilidad del mouse e invertir Y debajo de "Volver"
        GUI.Box(new Rect(x - 12f, y - 12f, w + 24f, _panel == Panel.Root ? 362f : 380f), "PAUSA");

        if (_panel == Panel.Root)
        {
            _rContinue = new Rect(x, y + 28f, w, 34f);
            _rSave = new Rect(x, y + 68f, w, 34f);
            _rRestart = new Rect(x, y + 108f, w, 34f);
            _rOptions = new Rect(x, y + 148f, w, 34f);
            _rComoJugar = new Rect(x, y + 188f, w, 34f);
            // (2026-11-22) "Menú principal" queda abajo de y+264: ahí termina el "Volver" de
            // Opciones, que cambia de panel al apretar; el botón que quedara debajo recibiría el
            // clic al soltar
            _rMenu = new Rect(x, y + 276f, w, 34f);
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
            if (SonidosJuego.Boton(_rComoJugar, "Cómo jugar  (5)"))
                _panel = Panel.ComoJugar;
            if (SonidosJuego.Boton(_rMenu, "Menú principal  (6)"))
                DoMainMenu();

            if (!string.IsNullOrEmpty(_saveStatus) && Time.unscaledTime < _saveStatusUntil)
                GUI.Label(new Rect(x, y + 230f, w, 40f), _saveStatus);

            GUI.Label(new Rect(x, y + 316f, w, 30f), "Clic o teclas 1-6");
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
            // debajo de "Volver": fuera de la zona del botón "Opciones" del panel de arriba
            OpcionesMouse.Dibujar(x, y + 274f, w, 16);
        }
    }

    void DrawSidePanels()
    {
        LevelObjectiveHud levelHud = FindAnyObjectByType<LevelObjectiveHud>();
        ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();

        float panelW = 320f;
        float leftX = 24f;
        float rightX = Screen.width - panelW - 24f;
        float top = 80f;

        // (2026-11-22) las líneas se ajustan al ancho: antes las largas se cortaban
        var texto = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 16 };
        var tituloNivel = new GUIStyle(GUI.skin.label) { fontSize = 19, font = TemaUI.FuenteFuerte, wordWrap = true };
        float interior = panelW - 28f;

        string title = levelHud != null ? levelHud.LevelTitle : SceneManager.GetActiveScene().name;
        string[] levelLines = levelHud != null ? levelHud.Lines : null;
        float alturaTitulo = tituloNivel.CalcHeight(new GUIContent(title), interior);
        float leftH = 40f + alturaTitulo + 8f;
        if (levelLines != null)
            foreach (string l in levelLines) leftH += texto.CalcHeight(new GUIContent(l), interior) + 6f;
        GUI.Box(new Rect(leftX, top, panelW, leftH + 6f), "NIVEL");
        GUI.Label(new Rect(leftX + 14f, top + 32f, interior, alturaTitulo), title, tituloNivel);
        if (levelLines != null)
        {
            float ly = top + 40f + alturaTitulo + 8f;
            foreach (string l in levelLines)
            {
                float h = texto.CalcHeight(new GUIContent(l), interior);
                GUI.Label(new Rect(leftX + 14f, ly, interior, h), l, texto);
                ly += h + 6f;
            }
        }

        // objetivos del nivel en el que estás (antes salía siempre la llave del nivel 1)
        var objetivos = new System.Collections.Generic.List<(bool, string)>();
        var cedim = levelHud != null ? levelHud.GetComponent<CedimPrototipo>() : null;
        if (cedim != null)
        {
            objetivos.Add((cedim.AvisoLeido, CedimPrototipo.Instruccion(CedimEstacion.Tipo.Aviso)));
            objetivos.Add((cedim.LineaRestablecida, CedimPrototipo.Instruccion(CedimEstacion.Tipo.Alimentacion)));
            objetivos.Add((cedim.OrdenEnviada, CedimPrototipo.Instruccion(CedimEstacion.Tipo.Consola)));
            objetivos.Add((false, CedimPrototipo.Instruccion(CedimEstacion.Tipo.Salida)));
        }
        else if (tracker != null)
        {
            switch (SceneManager.GetActiveScene().name)
            {
                case "Level_01":
                    objetivos.Add((tracker.HasKey, "Conseguir la llave (laboratorio de arriba)"));
                    objetivos.Add((false, "Salir por la puerta lateral (EXIT)"));
                    break;
                case "Level_02":
                    objetivos.Add((tracker.HasFuse, "Conseguir el fusible (bodega del ala de Soporte)"));
                    objetivos.Add((false, "Salir por el acceso principal"));
                    break;
                case "Level_03":
                    // (2026-11-28) la explanada: los cuatro edificios, después el gabinete y el portón
                    foreach (Campana.Edificio e in Campana.Edificios)
                    {
                        string nota = Campana.Terminado(e.id) ? "" : Campana.Abierto(e) ? " — puerta abierta" : " — " + e.requisito.ToLowerInvariant();
                        objetivos.Add((Campana.Terminado(e.id), "Evacuar " + e.nombre + nota));
                    }
                    objetivos.Add((tracker.HasFuse || tracker.PowerRestored, "Traer el fusible"));
                    objetivos.Add((tracker.PowerRestored, "Darle corriente al portón (gabinete, esquina noreste)"));
                    objetivos.Add((tracker.Escaped, "Cruzar el portón"));
                    break;
                case "Level_Docencia3":
                    var vigilante = FindAnyObjectByType<VigilanteMirada>();
                    objetivos.Add((vigilante != null && vigilante.RegistroActivo, "Registrar la brigada en el aula 101"));
                    objetivos.Add((vigilante != null && vigilante.PlacaActivada, "Activar la placa del laboratorio superior"));
                    objetivos.Add((false, "Regresar al estacionamiento"));
                    break;
                case "Level_Auditorio":
                    objetivos.Add((MisionAuditorio.Completa, $"Recoge las 3 piezas del auditorio ({MisionAuditorio.Recogidos}/{Mathf.Max(3, MisionAuditorio.Total)})"));
                    objetivos.Add((false, "Sal por el ventanal del corredor"));
                    break;
                default:
                    objetivos.Add((tracker.HasKey, "Conseguir llave"));
                    objetivos.Add((tracker.HasFuse, "Conseguir fusible"));
                    objetivos.Add((tracker.PowerRestored, "Restaurar energía"));
                    objetivos.Add((tracker.Escaped, "Escapar"));
                    break;
            }
        }
        float rightH = 40f;
        foreach (var (_, t) in objetivos) rightH += texto.CalcHeight(new GUIContent(t), interior - 24f) + 8f;
        GUI.Box(new Rect(rightX, top, panelW, Mathf.Max(rightH, 64f)), "OBJETIVOS");
        float ry = top + 34f;
        foreach (var (hecho, t) in objetivos)
            DrawObj(ref ry, rightX, panelW, hecho, t, texto);
    }

    static void DrawObj(ref float y, float x, float w, bool done, string text, GUIStyle estilo)
    {
        float interior = w - 28f - 24f;
        float h = estilo.CalcHeight(new GUIContent(text), interior);
        TemaUI.Casilla(new Rect(x + 14f, y + 4f, 14f, 14f), done);
        Color antes = GUI.color;
        if (done) GUI.color = new Color(antes.r, antes.g, antes.b, 0.6f);      // lo hecho queda atrás
        GUI.Label(new Rect(x + 14f + 24f, y, interior, h), text, estilo);
        GUI.color = antes;
        y += h + 8f;
    }

    void Log(string msg)
    {
        if (verboseLogs)
            Debug.Log($"[PauseMenu] {msg}", this);
    }
}
