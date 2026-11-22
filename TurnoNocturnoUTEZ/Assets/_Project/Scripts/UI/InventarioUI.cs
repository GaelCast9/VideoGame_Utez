using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Inventario (Tab o I) y barra de acceso rápido. OnGUI, como el resto de la UI del proyecto.
///
/// Ronda 5 (la referencia del usuario): todo sencillo. La barra va abajo a la DERECHA, cuatro
/// cuadros oscuros con borde fino (el elegido, en blanco) e iconos de línea blanca para la mano
/// y la linterna; el inventario es un panel oscuro con la misma cuadrícula, el nombre y la
/// descripción de lo que se señala, y una línea de ayuda.
///
/// Con el inventario abierto el tiempo sigue corriendo, pero el jugador no se mueve.
/// - Arrastrar un objeto a los lugares 2-4 de la barra, o apretar 2/3/4 con el mouse encima.
/// - Clic derecho sobre un objeto: usarlo (baterías) o mandarlo a la barra.
/// - Clic derecho sobre un lugar de la barra: vaciarlo.
/// - Tab, I o ESC cierran.
/// </summary>
[RequireComponent(typeof(Inventory))]
[RequireComponent(typeof(QuickBar))]
public class InventarioUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    static int _closedFrame = -10;

    /// <summary>La pausa no debe abrirse con el mismo ESC que cerró el inventario.</summary>
    public static bool BlocksPause => IsOpen || Time.frameCount - _closedFrame <= 1;

    [Header("Barra rápida (medidas a 1080p, abajo a la derecha)")]
    [SerializeField] bool showQuickBar = true;
    [SerializeField] float ladoBarra = 74f;
    [SerializeField] float huecoBarra = 12f;
    [SerializeField] float margenAbajo = 34f;
    [SerializeField] float margenDerecha = 34f;
    [Tooltip("Segundos que se ve el nombre del objeto al cambiar.")]
    [SerializeField] float nameSeconds = 1.6f;

    [Header("Inventario (medidas a 1080p)")]
    [SerializeField] int columnas = 6;
    [SerializeField] int filas = 3;
    [SerializeField] float ladoCelda = 92f;
    [SerializeField] float huecoCelda = 12f;

    static readonly Color Texto = new Color(0.92f, 0.92f, 0.90f);
    static readonly Color Tenue = new Color(0.62f, 0.62f, 0.60f);
    static readonly Color Relleno = new Color(0f, 0f, 0f, 0.42f);
    static readonly Color Borde = new Color(0.78f, 0.78f, 0.76f, 0.50f);
    static readonly Color BordeElegido = new Color(1f, 1f, 1f, 0.95f);

    Inventory _inventory;
    QuickBar _quickBar;

    readonly Rect[] _barRects = new Rect[QuickBar.ItemSlots + 1];
    Rect[] _gridRects = new Rect[0];
    bool _layoutReady;

    int _hover = -1;
    int _hoverBar = -1;
    int _selectedCell = -1;
    int _dragCell = -1;
    bool _dragging;
    Vector2 _pressPos;
    Vector2 _mouseGui;

    struct Aviso
    {
        public ItemDefinition item;
        public int count;
        public float until;
    }

    readonly List<Aviso> _avisos = new List<Aviso>();

    // HUD mínimo (HudMinimo): la barra aparece al cambiar de objeto o recoger algo, y se va
    float _barraDesde = -100f;
    float _alfaBarra = 1f;

    GUIStyle _titulo, _chico, _nombre, _cuerpo, _cantidad, _aviso, _derecha;
    float _escalaEstilos = -1f;
    Texture2D _blanco, _iconoMano, _iconoLinterna;

    void Awake()
    {
        _inventory = GetComponent<Inventory>();
        _quickBar = GetComponent<QuickBar>();
        _gridRects = new Rect[Mathf.Max(1, columnas * filas)];
        // iconos de línea blanca, como en la referencia
        _iconoMano = InventarioTexturas.Mano(128);
        _iconoLinterna = InventarioTexturas.Linterna(128);
        _blanco = Texture2D.whiteTexture;
    }

    void OnEnable()
    {
        Inventory.OnItemAdded += OnItemAdded;
    }

    void OnDisable()
    {
        Inventory.OnItemAdded -= OnItemAdded;
        if (IsOpen)
            Close();
    }

    void OnItemAdded(ItemDefinition item, int amount)
    {
        if (item == null)
            return;
        _barraDesde = Time.unscaledTime;
        // se juntan los avisos seguidos del mismo objeto
        for (int i = 0; i < _avisos.Count; i++)
        {
            if (_avisos[i].item == item)
            {
                Aviso a = _avisos[i];
                a.count += amount;
                a.until = Time.unscaledTime + 2.6f;
                _avisos[i] = a;
                return;
            }
        }
        _avisos.Add(new Aviso { item = item, count = amount, until = Time.unscaledTime + 2.6f });
        if (_avisos.Count > 4)
            _avisos.RemoveAt(0);
    }

    // ------------------------------------------------------------------ input

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null)
            return;

        // control: Select abre y cierra; B también cierra (2026-11-22)
        bool alternar = kb.tabKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame || Mando.Inventario;
        if (IsOpen)
        {
            if (alternar || kb.escapeKey.wasPressedThisFrame || Mando.Volver || !PuedeAbrir(true))
            {
                Close();
                return;
            }
            Raton();
            TeclasBarra(kb);
        }
        else if (alternar && PuedeAbrir(false))
        {
            Open();
        }
    }

    static bool PuedeAbrir(bool yaAbierto)
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && (gm.IsPaused || (!yaAbierto && gm.BlockGameplayInput)))
            return false;
        return Time.timeScale > 0.01f;
    }

    void Open()
    {
        IsOpen = true;
        _selectedCell = _inventory.Entries.Count > 0 ? 0 : -1;
        _dragging = false;
        _dragCell = -1;
        GameManager.Ensure().SetBlockGameplayInput(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Close()
    {
        IsOpen = false;
        _closedFrame = Time.frameCount;
        _dragging = false;
        _dragCell = -1;
        // si se cerro por un game over o una pausa, el bloqueo y el cursor son de ellos
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.IsPaused || Time.timeScale <= 0.01f)
            return;
        gm.SetBlockGameplayInput(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Raton()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !_layoutReady)
            return;

        Vector2 p = mouse.position.ReadValue();
        _mouseGui = new Vector2(p.x, Screen.height - p.y);
        IReadOnlyList<Inventory.Entry> entries = _inventory.Entries;
        _hover = -1;
        for (int i = 0; i < _gridRects.Length; i++)
        {
            if (i < entries.Count && _gridRects[i].Contains(_mouseGui))
                _hover = i;
        }
        _hoverBar = -1;
        for (int i = 0; i < _barRects.Length; i++)
        {
            if (_barRects[i].Contains(_mouseGui))
                _hoverBar = i;
        }

        if (mouse.leftButton.wasPressedThisFrame && _hover >= 0)
        {
            if (_hover != _selectedCell)
                SonidosJuego.Tick();
            _dragCell = _hover;
            _selectedCell = _hover;
            _pressPos = _mouseGui;
        }

        if (_dragCell >= 0 && mouse.leftButton.isPressed && (_mouseGui - _pressPos).sqrMagnitude > 64f)
            _dragging = true;

        if (mouse.leftButton.wasReleasedThisFrame)
        {
            if (_dragging && _dragCell >= 0 && _dragCell < entries.Count && _hoverBar >= 1)
            {
                _quickBar.Assign(_hoverBar - 1, entries[_dragCell].item);
                SonidosJuego.Cambiar();
            }
            _dragging = false;
            _dragCell = -1;
        }

        if (mouse.rightButton.wasPressedThisFrame)
        {
            if (_hoverBar >= 1)
            {
                if (_quickBar.GetSlot(_hoverBar - 1) != null)
                    SonidosJuego.Soltar();
                _quickBar.Clear(_hoverBar - 1);
            }
            else if (_hover >= 0)
                AccionRapida(entries[_hover].item);
        }
    }

    void AccionRapida(ItemDefinition item)
    {
        if (item == null)
            return;
        if (item.ItemType == ItemType.Battery)
        {
            _quickBar.UseBattery(item);
            return;
        }
        for (int i = 0; i < QuickBar.ItemSlots; i++)
        {
            if (_quickBar.GetSlot(i) == item)
                return;
        }
        SonidosJuego.Cambiar();
        for (int i = 0; i < QuickBar.ItemSlots; i++)
        {
            if (_quickBar.GetSlot(i) == null)
            {
                _quickBar.Assign(i, item);
                return;
            }
        }
        _quickBar.Assign(0, item);
    }

    void TeclasBarra(Keyboard kb)
    {
        IReadOnlyList<Inventory.Entry> entries = _inventory.Entries;
        int celda = _hover >= 0 ? _hover : _selectedCell;
        if (celda < 0 || celda >= entries.Count)
            return;
        ItemDefinition item = entries[celda].item;
        if (kb.digit2Key.wasPressedThisFrame) _quickBar.Assign(0, item);
        else if (kb.digit3Key.wasPressedThisFrame) _quickBar.Assign(1, item);
        else if (kb.digit4Key.wasPressedThisFrame) _quickBar.Assign(2, item);
    }

    // ------------------------------------------------------------------ dibujo

    void OnGUI()
    {
        TemaUI.Usar();
        if (_inventory == null)
            return;
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.IsPaused)
            return;
        if (!IsOpen && Time.timeScale <= 0.01f)
            return;

        float s = Screen.height / 1080f;
        Estilos(s);

        if (IsOpen)
            DibujarInventario(s);
        // HUD mínimo: la barra solo un rato después de cambiar de objeto o recoger algo
        _alfaBarra = 1f;
        if (!IsOpen && HudMinimo.Activo && _quickBar != null)
            _alfaBarra = Mathf.Max(HudMinimo.Alfa(_quickBar.LastChangeTime, 2.5f), HudMinimo.Alfa(_barraDesde, 2.5f));
        if ((showQuickBar || IsOpen) && _alfaBarra > 0.001f)
            DibujarBarra(s);
        _alfaBarra = 1f;
        if (!IsOpen)
            DibujarAvisos(s);
        if (IsOpen && _dragging)
            DibujarArrastre(s);
        _layoutReady = true;
    }

    /// <summary>La barra: cuatro cuadros en fila, abajo a la derecha.</summary>
    void DibujarBarra(float s)
    {
        float lado = ladoBarra * s;
        float hueco = huecoBarra * s;
        float total = _barRects.Length * lado + (_barRects.Length - 1) * hueco;
        float x0 = Screen.width - margenDerecha * s - total;
        float y = Screen.height - margenAbajo * s - lado;
        int elegido = _quickBar != null ? _quickBar.Selected : 0;
        Color colorAntes = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, _alfaBarra);

        for (int i = 0; i < _barRects.Length; i++)
        {
            Rect r = new Rect(x0 + i * (lado + hueco), y, lado, lado);
            _barRects[i] = r;
            bool destino = IsOpen && _dragging && i >= 1 && _hoverBar == i;
            Cuadro(r, i == elegido || destino, s);

            ItemDefinition item = i == 0 ? null : _quickBar.GetSlot(i - 1);
            Texture2D icono = Icono(i, item);
            if (icono != null)
                GUI.DrawTexture(Adentro(r, lado * (i == 0 || item.ItemType == ItemType.Flashlight ? 0.20f : 0.13f)),
                                icono, ScaleMode.ScaleToFit, true);
            else if (item != null)
                GUI.Label(Adentro(r, 4f * s), item.DisplayName, _chico);

            // cuántos lleva, chiquito, solo si son varios
            if (item != null)
            {
                int n = _inventory.CountOf(item);
                if (n > 1)
                    GUI.Label(new Rect(r.x, r.yMax - 20f * s, r.width - 6f * s, 18f * s), n.ToString(), _cantidad);
            }
        }
        GUI.color = colorAntes;

        if (_quickBar == null || IsOpen)
            return;

        // el nombre de lo que se sacó, un momento, arriba de la barra
        float t = Time.unscaledTime - _quickBar.LastChangeTime;
        if (t >= nameSeconds)
            return;
        ItemDefinition held = _quickBar.Held;
        Color previo = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((nameSeconds - t) / 0.4f));
        GUI.Label(new Rect(x0 - 200f * s, y - 30f * s, total + 200f * s, 24f * s),
                  held != null ? held.DisplayName : "Manos libres", _derecha);
        GUI.color = previo;
    }

    Texture2D Icono(int lugar, ItemDefinition item)
    {
        if (lugar == 0) return _iconoMano;
        if (item == null) return null;
        return item.ItemType == ItemType.Flashlight ? _iconoLinterna : item.Icon;
    }

    /// <summary>Lo que se acaba de recoger, arriba de la barra: icono chico y nombre.</summary>
    void DibujarAvisos(float s)
    {
        float lado = 30f * s;
        float derecha = Screen.width - margenDerecha * s;
        float y = Screen.height - margenAbajo * s - ladoBarra * s - 64f * s;
        Color previo = GUI.color;
        for (int i = _avisos.Count - 1; i >= 0; i--)
        {
            Aviso a = _avisos[i];
            float resta = a.until - Time.unscaledTime;
            if (resta <= 0f)
            {
                _avisos.RemoveAt(i);
                continue;
            }
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(resta / 0.5f));
            string texto = a.count > 1 ? $"{a.item.DisplayName}  +{a.count}" : a.item.DisplayName;
            GUI.Label(new Rect(derecha - 340f * s - lado - 8f * s, y, 340f * s, lado), texto, _aviso);
            Texture2D icono = a.item.ItemType == ItemType.Flashlight ? _iconoLinterna : a.item.Icon;
            if (icono != null)
                GUI.DrawTexture(new Rect(derecha - lado, y, lado, lado), icono, ScaleMode.ScaleToFit, true);
            y -= lado + 6f * s;
        }
        GUI.color = previo;
    }

    /// <summary>El inventario: un panel oscuro con la cuadrícula, el detalle y la ayuda.</summary>
    void DibujarInventario(float s)
    {
        Color previo = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _blanco);
        GUI.color = previo;

        float celda = ladoCelda * s;
        float hueco = huecoCelda * s;
        float gw = columnas * celda + (columnas - 1) * hueco;
        float gh = filas * celda + (filas - 1) * hueco;
        float margen = 28f * s;
        float alto = 56f * s + gh + 150f * s;
        Rect panel = new Rect((Screen.width - gw) * 0.5f - margen, (Screen.height - alto) * 0.5f - margen,
                              gw + 2f * margen, alto + 2f * margen);
        // el panel, oscuro para que el texto se lea aunque atrás haya luz
        GUI.color = new Color(0.02f, 0.02f, 0.025f, 0.78f);
        GUI.DrawTexture(panel, _blanco);
        GUI.color = previo;
        Cuadro(panel, false, s);
        float gx = panel.x + margen;
        float gy = panel.y + margen + 56f * s;
        GUI.Label(new Rect(gx, panel.y + margen, gw, 34f * s), "INVENTARIO", _titulo);

        IReadOnlyList<Inventory.Entry> entries = _inventory.Entries;
        for (int i = 0; i < _gridRects.Length; i++)
        {
            int c = i % columnas;
            int f = i / columnas;
            Rect r = new Rect(gx + c * (celda + hueco), gy + f * (celda + hueco), celda, celda);
            _gridRects[i] = r;
            bool lleno = i < entries.Count && entries[i].item != null;
            Cuadro(r, lleno && (i == _hover || i == _selectedCell), s, lleno ? 1f : 0.45f);
            if (!lleno)
                continue;

            ItemDefinition item = entries[i].item;
            if (_dragging && i == _dragCell)
                GUI.color = new Color(1f, 1f, 1f, 0.3f);
            Texture2D icono = item.ItemType == ItemType.Flashlight ? _iconoLinterna : item.Icon;
            if (icono != null)
                GUI.DrawTexture(Adentro(r, celda * (item.ItemType == ItemType.Flashlight ? 0.20f : 0.12f)), icono,
                                ScaleMode.ScaleToFit, true);
            else
                GUI.Label(Adentro(r, 6f * s), item.DisplayName, _chico);
            GUI.color = previo;
            if (entries[i].count > 1)
                GUI.Label(new Rect(r.x, r.yMax - 22f * s, r.width - 7f * s, 20f * s), entries[i].count.ToString(), _cantidad);
        }

        // lo que se señala: nombre y para qué sirve
        int detalle = _hover >= 0 ? _hover : _selectedCell;
        float dy = gy + gh + 20f * s;
        if (detalle >= 0 && detalle < entries.Count && entries[detalle].item != null)
        {
            ItemDefinition it = entries[detalle].item;
            GUI.Label(new Rect(gx, dy, gw, 30f * s), it.DisplayName, _nombre);
            GUI.Label(new Rect(gx, dy + 32f * s, gw, 50f * s), it.Description, _cuerpo);
        }
        else if (entries.Count == 0)
        {
            GUI.Label(new Rect(gx, dy, gw, 30f * s), "No llevas nada.", _nombre);
        }

        GUI.Label(new Rect(gx, panel.yMax - margen - 22f * s, gw, 22f * s),
                  "Arrastra a la barra   ·   Clic derecho: usar   ·   Tab: cerrar", _chico);
    }

    void DibujarArrastre(float s)
    {
        IReadOnlyList<Inventory.Entry> entries = _inventory.Entries;
        if (_dragCell < 0 || _dragCell >= entries.Count || entries[_dragCell].item == null)
            return;
        ItemDefinition it = entries[_dragCell].item;
        Texture2D icono = it.ItemType == ItemType.Flashlight ? _iconoLinterna : it.Icon;
        if (icono == null)
            return;
        float lado = ladoCelda * s * 0.8f;
        GUI.DrawTexture(new Rect(_mouseGui.x - lado * 0.5f, _mouseGui.y - lado * 0.5f, lado, lado), icono,
                        ScaleMode.ScaleToFit, true);
    }

    /// <summary>Un cuadro: relleno oscuro y borde fino (blanco si es el elegido).</summary>
    void Cuadro(Rect r, bool elegido, float s, float alfa = 1f)
    {
        alfa *= _alfaBarra;
        Color previo = GUI.color;
        GUI.color = new Color(Relleno.r, Relleno.g, Relleno.b, Relleno.a * (elegido ? 1.3f : 1f) * alfa);
        GUI.DrawTexture(r, _blanco);
        float g = Mathf.Max(1f, Mathf.Round((elegido ? 2.5f : 1.5f) * s));
        Color borde = elegido ? BordeElegido : Borde;
        GUI.color = new Color(borde.r, borde.g, borde.b, borde.a * alfa);
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, g), _blanco);
        GUI.DrawTexture(new Rect(r.x, r.yMax - g, r.width, g), _blanco);
        GUI.DrawTexture(new Rect(r.x, r.y + g, g, r.height - 2f * g), _blanco);
        GUI.DrawTexture(new Rect(r.xMax - g, r.y + g, g, r.height - 2f * g), _blanco);
        GUI.color = previo;
    }

    static Rect Adentro(Rect r, float margen)
    {
        return new Rect(r.x + margen, r.y + margen, r.width - 2f * margen, r.height - 2f * margen);
    }

    void Estilos(float s)
    {
        if (Mathf.Approximately(s, _escalaEstilos) && _titulo != null)
            return;
        _escalaEstilos = s;

        GUIStyle Base(int tam, FontStyle fs, TextAnchor ancla, Color color, bool ajuste = false)
        {
            var st = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Max(8, Mathf.RoundToInt(tam * s)),
                fontStyle = fs,
                alignment = ancla,
                wordWrap = ajuste,
                clipping = TextClipping.Overflow,
            };
            st.normal.textColor = color;
            return st;
        }

        _titulo = Base(22, FontStyle.Bold, TextAnchor.MiddleLeft, Texto);
        _chico = Base(14, FontStyle.Normal, TextAnchor.MiddleLeft, Tenue);
        _nombre = Base(20, FontStyle.Bold, TextAnchor.MiddleLeft, Texto);
        _cuerpo = Base(16, FontStyle.Normal, TextAnchor.UpperLeft, Tenue, true);
        _cantidad = Base(14, FontStyle.Bold, TextAnchor.LowerRight, Texto);
        _aviso = Base(16, FontStyle.Normal, TextAnchor.MiddleRight, Texto);
        _derecha = Base(18, FontStyle.Normal, TextAnchor.MiddleRight, Texto);
    }
}
