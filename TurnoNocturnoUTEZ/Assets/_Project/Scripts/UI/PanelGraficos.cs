using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Opciones de gráficos (2026-11-21): la ventana del menú (OnGUI, como el resto de los menús).
/// La usan el menú principal y la pausa: Opciones → Gráficos.
///
/// Cada fila es "&lt;  valor  &gt;": la flecha izquierda abarata, la derecha mejora. Todo se aplica en
/// el momento y se guarda solo (ConfigGraficos). Arriba dice qué tarjeta tiene la PC, qué nivel
/// le sugiere y a cuántos FPS va, para que el equipo pueda ajustar mirando el número.
/// </summary>
public static class PanelGraficos
{
    const float AltoFila = 30f;
    const float AltoSeccion = 30f;

    static Vector2 _scroll;
    static List<Vector2Int> _resoluciones;
    static GUIStyle _seccion, _valor, _nota, _etiqueta;

    /// <summary>Dibuja la ventana centrada. Devuelve true cuando se pulsa "Volver".</summary>
    public static bool Dibujar()
    {
        ConfigGraficos.Asegurar();
        Estilos();
        ConfigGraficos.Datos d = ConfigGraficos.D;

        float w = Mathf.Min(640f, Screen.width - 32f);
        float h = Mathf.Min(680f, Screen.height - 32f);
        var ventana = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        // la caja de Unity es casi transparente: tres capas para que se lea encima del juego
        GUI.Box(ventana, GUIContent.none);
        GUI.Box(ventana, GUIContent.none);
        GUI.Box(ventana, "GRÁFICOS");

        float x = ventana.x + 16f;
        float ancho = w - 32f;
        float y = ventana.y + 28f;

        // --- lo que tiene esta PC
        string sugerido = ConfigGraficos.NivelDetectado >= 0
            ? NivelesGraficos.Nombres[ConfigGraficos.NivelDetectado]
            : "?";
        GUI.Label(new Rect(x, y, ancho, 20f), $"Tarjeta: {SystemInfo.graphicsDeviceName}  ({SystemInfo.graphicsMemorySize} MB)", _nota);
        y += 18f;
        string fps = AplicadorGraficos.Fps > 0f ? $"{AplicadorGraficos.Fps:0} FPS" : "—";
        GUI.Label(new Rect(x, y, ancho, 20f), $"Sugerido para esta PC: {sugerido}   ·   Ahora: {fps}", _nota);
        y += 24f;

        // --- filas, con scroll si la ventana no alcanza
        const float altoPie = 86f;
        var area = new Rect(x, y, ancho, ventana.yMax - altoPie - y);
        float altoContenido = 3 * AltoSeccion + 15 * AltoFila + 8f;
        var contenido = new Rect(0f, 0f, ancho - 18f, altoContenido);
        _scroll = GUI.BeginScrollView(area, _scroll, contenido);

        float fy = 0f;
        float fw = contenido.width;

        Seccion(ref fy, fw, "CALIDAD");
        string nombreNivel = NivelesGraficos.Nombres[d.nivel];
        string textoNivel = d.personalizado ? $"Personalizado (de {nombreNivel})" : nombreNivel;
        int paso = Fila(ref fy, fw, "Calidad general", textoNivel);
        if (paso != 0)
        {
            // desde "Personalizado", la primera flecha vuelve al nivel base sin moverse
            int nuevo = d.personalizado ? d.nivel : d.nivel + paso;
            ConfigGraficos.PonerNivel(Mathf.Clamp(nuevo, 0, NivelesGraficos.Cuantos - 1));
        }

        Seccion(ref fy, fw, "DETALLE  (cambiar uno deja la calidad en \"Personalizado\")");

        string filtro = ConfigGraficos.Filtro(d.escala) switch
        {
            UnityEngine.Rendering.Universal.UpscalingFilterSelection.FSR => "  (FSR)",
            UnityEngine.Rendering.Universal.UpscalingFilterSelection.Linear => "  (bilineal)",
            _ => string.Empty,
        };
        paso = Fila(ref fy, fw, "Resolución interna", $"{Mathf.RoundToInt(d.escala * 100f)} %{filtro}");
        if (paso != 0)
        {
            float e = Mathf.Round((d.escala + paso * NivelesGraficos.EscalaPaso) * 20f) / 20f;
            d.escala = Mathf.Clamp(e, NivelesGraficos.EscalaMin, NivelesGraficos.EscalaMax);
            ConfigGraficos.OpcionCambiada();
        }

        if (Opcion(ref fy, fw, "Niebla volumétrica", ref d.niebla, NivelesGraficos.NombresNiebla))
            ConfigGraficos.OpcionCambiada();
        if (Opcion(ref fy, fw, "Sombras", ref d.sombras, NivelesGraficos.NombresSombras))
            ConfigGraficos.OpcionCambiada();
        if (SiNo(ref fy, fw, "Oclusión ambiental (SSAO)", ref d.ssao, ConfigGraficos.IndiceRendererLigero > 0))
            ConfigGraficos.OpcionCambiada();
        if (Opcion(ref fy, fw, "Texturas", ref d.texturas, NivelesGraficos.NombresTexturas))
            ConfigGraficos.OpcionCambiada();
        if (Opcion(ref fy, fw, "Antialiasing", ref d.antialiasing, NivelesGraficos.NombresAntialiasing))
            ConfigGraficos.OpcionCambiada();
        if (Opcion(ref fy, fw, "Efectos de cámara (bloom, grano)", ref d.efectos, NivelesGraficos.NombresEfectos))
            ConfigGraficos.OpcionCambiada();
        if (Opcion(ref fy, fw, "Distancia de las lámparas", ref d.luces, NivelesGraficos.NombresLuces))
            ConfigGraficos.OpcionCambiada();
        if (Opcion(ref fy, fw, "Reflejo del espejo", ref d.espejo, NivelesGraficos.NombresEspejo))
            ConfigGraficos.OpcionCambiada();

        Seccion(ref fy, fw, "PANTALLA");
        FilaResolucion(ref fy, fw, d);

        int modo = d.modo < 0 ? ModoActual() : d.modo;
        if (Opcion(ref fy, fw, "Modo", ref modo, NivelesGraficos.NombresModo))
        {
            d.modo = modo;
            ConfigGraficos.PantallaCambiada();
        }

        if (SiNo(ref fy, fw, "VSync (sincronía vertical)", ref d.vsync, true))
            ConfigGraficos.PantallaCambiada();

        FilaFps(ref fy, fw, d);

        if (SiNo(ref fy, fw, "Mostrar FPS en pantalla (F3)", ref d.verFps, true))
            ConfigGraficos.Guardar();

        GUI.EndScrollView();

        // --- pie
        float py = ventana.yMax - altoPie + 6f;
        string nota = ConfigGraficos.NivelesListos
            ? "¿Va lento? Baja primero la niebla, las sombras y la resolución interna."
            : "Faltan los niveles de calidad: Tools → TurnoNocturno → Gráficos → 1 (en el editor).";
        GUI.Label(new Rect(x, py, ancho, 20f), nota, _nota);
        py += 26f;

        bool volver = false;
        float bw = (ancho - 12f) * 0.5f;
        if (SonidosJuego.Boton(new Rect(x, py, bw, 36f), $"Usar el sugerido ({sugerido})") && ConfigGraficos.NivelDetectado >= 0)
            ConfigGraficos.PonerNivel(ConfigGraficos.NivelDetectado);
        if (SonidosJuego.Boton(new Rect(x + bw + 12f, py, bw, 36f), "Volver"))
            volver = true;

        return volver;
    }

    /// <summary>Al abrir el panel: que empiece arriba y con la lista de resoluciones fresca.</summary>
    public static void AlAbrir()
    {
        _scroll = Vector2.zero;
        _resoluciones = null;
    }

    // ------------------------------------------------------------------ filas

    static void Seccion(ref float y, float w, string texto)
    {
        GUI.Label(new Rect(0f, y + 6f, w, AltoSeccion - 6f), texto, _seccion);
        y += AltoSeccion;
    }

    /// <summary>"Etiqueta   &lt;  valor  &gt;". Devuelve -1, 0 o +1 según la flecha pulsada.</summary>
    static int Fila(ref float y, float w, string etiqueta, string valor, bool activa = true)
    {
        const float flecha = 34f;
        float xValor = w * 0.46f;
        float anchoValor = w - xValor - 2f * flecha - 8f;

        GUI.Label(new Rect(0f, y, xValor - 8f, AltoFila - 4f), etiqueta, _etiqueta);

        bool antes = GUI.enabled;
        GUI.enabled = antes && activa;
        int paso = 0;
        if (SonidosJuego.Boton(new Rect(xValor, y, flecha, AltoFila - 4f), "<"))
            paso = -1;
        GUI.Box(new Rect(xValor + flecha + 4f, y, anchoValor, AltoFila - 4f), valor, _valor);
        if (SonidosJuego.Boton(new Rect(xValor + flecha + 8f + anchoValor, y, flecha, AltoFila - 4f), ">"))
            paso = 1;
        GUI.enabled = antes;

        y += AltoFila;
        return paso;
    }

    static bool Opcion(ref float y, float w, string etiqueta, ref int valor, string[] nombres)
    {
        int i = Mathf.Clamp(valor, 0, nombres.Length - 1);
        int paso = Fila(ref y, w, etiqueta, nombres[i]);
        if (paso == 0)
            return false;
        int nuevo = Mathf.Clamp(i + paso, 0, nombres.Length - 1);
        if (nuevo == valor)
            return false;
        valor = nuevo;
        return true;
    }

    static bool SiNo(ref float y, float w, string etiqueta, ref bool valor, bool activa)
    {
        int paso = Fila(ref y, w, etiqueta, activa ? (valor ? "Sí" : "No") : "— (falta el renderer ligero)", activa);
        if (paso == 0)
            return false;
        valor = !valor;
        return true;
    }

    static void FilaResolucion(ref float y, float w, ConfigGraficos.Datos d)
    {
        _resoluciones ??= Resoluciones();
        int actual = BuscarResolucion(d);

        string texto = Application.isEditor
            ? $"{Screen.width} × {Screen.height}  (en el editor manda la ventana Game)"
            : $"{_resoluciones[actual].x} × {_resoluciones[actual].y}";
        int paso = Fila(ref y, w, "Resolución", texto, !Application.isEditor);
        if (paso == 0)
            return;

        int nuevo = Mathf.Clamp(actual + paso, 0, _resoluciones.Count - 1);
        d.ancho = _resoluciones[nuevo].x;
        d.alto = _resoluciones[nuevo].y;
        if (d.modo < 0)
            d.modo = ModoActual();
        ConfigGraficos.PantallaCambiada();
    }

    static void FilaFps(ref float y, float w, ConfigGraficos.Datos d)
    {
        int[] opciones = NivelesGraficos.OpcionesFps;
        int i = System.Array.IndexOf(opciones, d.fpsMax);
        if (i < 0) i = opciones.Length - 1;

        string texto = d.vsync ? "— (lo pone el VSync)" : opciones[i] > 0 ? $"{opciones[i]}" : "Sin límite";
        int paso = Fila(ref y, w, "Límite de FPS", texto, !d.vsync);
        if (paso == 0)
            return;
        d.fpsMax = opciones[Mathf.Clamp(i + paso, 0, opciones.Length - 1)];
        ConfigGraficos.PantallaCambiada();
    }

    static List<Vector2Int> Resoluciones()
    {
        var lista = new List<Vector2Int>();
        foreach (Resolution r in Screen.resolutions)
        {
            var v = new Vector2Int(r.width, r.height);
            if (!lista.Contains(v))
                lista.Add(v);
        }
        if (lista.Count == 0)
            lista.Add(new Vector2Int(Screen.width, Screen.height));
        lista.Sort((a, b) => (a.x * a.y).CompareTo(b.x * b.y));
        return lista;
    }

    static int BuscarResolucion(ConfigGraficos.Datos d)
    {
        int w = d.ancho > 0 ? d.ancho : Screen.width;
        int h = d.alto > 0 ? d.alto : Screen.height;
        int mejor = _resoluciones.Count - 1;
        long dif = long.MaxValue;
        for (int i = 0; i < _resoluciones.Count; i++)
        {
            long e = System.Math.Abs((long)_resoluciones[i].x * _resoluciones[i].y - (long)w * h);
            if (e < dif) { dif = e; mejor = i; }
        }
        return mejor;
    }

    static int ModoActual() => Screen.fullScreenMode switch
    {
        FullScreenMode.ExclusiveFullScreen => 1,
        FullScreenMode.Windowed => 2,
        FullScreenMode.MaximizedWindow => 2,
        _ => 0,
    };

    static void Estilos()
    {
        if (_valor != null)
            return;
        _seccion = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 13 };
        _seccion.normal.textColor = new Color(0.85f, 0.75f, 0.55f);
        _etiqueta = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft };
        _valor = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter };
        _valor.normal.textColor = Color.white;
        _nota = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = false };
        _nota.normal.textColor = new Color(0.75f, 0.75f, 0.75f);
    }
}
