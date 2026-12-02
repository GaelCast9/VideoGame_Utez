using UnityEngine;

/// <summary>
/// Interfaz con identidad (2026-11-22, recta final paso 4): una sola piel para todo el IMGUI del
/// juego (menús, pausa, HUD, avisos, victoria y derrota). Antes todo era la piel gris de Unity.
///
/// Cómo se usa: la primera línea de cada OnGUI es <c>TemaUI.Usar();</c>. A partir de ahí los
/// GUI.Box / Label / Button / HorizontalSlider de siempre salen con el tema, sin reescribir cada
/// pantalla; los estilos que se crean con <c>new GUIStyle(GUI.skin.label)</c> heredan la fuente.
///
/// Identidad: la de la propia UTEZ y la del juego.
///   · vino UTEZ (los pilares y franjas del edificio) para lo que se selecciona,
///   · hueso (el beige de los muros, gastado) para el texto,
///   · amarillo de tubo fluorescente para lo que avisa (la nariz de las escaleras, la luz que falla),
///   · paneles casi negros con grano, como el pasillo de noche.
/// Fuentes (en Resources/Fuentes, con su licencia al lado):
///   · Special Elite (Apache 2.0): máquina de escribir, la bitácora del turno de noche, títulos,
///   · Barlow Condensed (OFL): condensada y legible para todo lo demás.
/// Las texturas se generan aquí (nada que importar ni que se pierda en un build).
/// </summary>
public static class TemaUI
{
    // ------------------------------------------------------------------ paleta
    public static readonly Color Vino = new(0.47f, 0.07f, 0.09f);
    public static readonly Color VinoClaro = new(0.66f, 0.13f, 0.15f);
    public static readonly Color Hueso = new(0.86f, 0.82f, 0.73f);
    public static readonly Color HuesoTenue = new(0.62f, 0.59f, 0.53f);
    public static readonly Color Fluorescente = new(0.93f, 0.86f, 0.42f);
    public static readonly Color Peligro = new(0.86f, 0.16f, 0.14f);
    public static readonly Color Fondo = new(0.035f, 0.038f, 0.045f, 0.94f);

    static GUISkin _piel;
    static Font _titulo, _cuerpo, _cuerpoFuerte;
    static GUIStyle _estiloTitulo, _estiloSubtitulo, _estiloEncabezado, _estiloNota, _estiloTecla;

    public static Font FuenteTitulo { get { Cargar(); return _titulo; } }
    public static Font FuenteCuerpo { get { Cargar(); return _cuerpo; } }
    public static Font FuenteFuerte { get { Cargar(); return _cuerpoFuerte; } }

    /// <summary>Pone la piel del juego. Llamarlo al inicio de cada OnGUI.</summary>
    public static void Usar()
    {
        if (_piel == null) Construir();
        GUI.skin = _piel;
    }

    public static GUISkin Piel { get { if (_piel == null) Construir(); return _piel; } }

    /// <summary>Títulos de pantalla (máquina de escribir, hueso).</summary>
    public static GUIStyle Titulo { get { Usar(); return _estiloTitulo; } }
    /// <summary>Subtítulo / bajada (cursiva condensada, hueso tenue).</summary>
    public static GUIStyle Subtitulo { get { Usar(); return _estiloSubtitulo; } }
    /// <summary>Encabezado de sección dentro de un panel (amarillo, mayúsculas).</summary>
    public static GUIStyle Encabezado { get { Usar(); return _estiloEncabezado; } }
    /// <summary>Texto chico de ayuda.</summary>
    public static GUIStyle Nota { get { Usar(); return _estiloNota; } }
    /// <summary>Etiqueta de tecla ("E", "R") para los avisos.</summary>
    public static GUIStyle Tecla { get { Usar(); return _estiloTecla; } }

    static void Cargar()
    {
        if (_titulo != null) return;
        _titulo = Resources.Load<Font>("Fuentes/SpecialElite-Regular");
        _cuerpo = Resources.Load<Font>("Fuentes/BarlowCondensed-Regular");
        _cuerpoFuerte = Resources.Load<Font>("Fuentes/BarlowCondensed-SemiBold");
    }

    static void Construir()
    {
        Cargar();
        // se parte de la piel de Unity (cursor de texto, márgenes, reglas de los controles)
        _piel = Object.Instantiate(GUI.skin);
        _piel.name = "TemaUTEZ";
        _piel.font = _cuerpo;

        Texture2D panel = Panel(64, Fondo, new Color(0.11f, 0.10f, 0.10f, 0.95f));
        Texture2D botonN = Boton(new Color(0.07f, 0.07f, 0.08f, 0.92f), new Color(0.30f, 0.07f, 0.08f, 1f));
        Texture2D botonH = Boton(new Color(0.24f, 0.05f, 0.07f, 0.96f), VinoClaro);
        Texture2D botonA = Boton(new Color(0.36f, 0.07f, 0.09f, 1f), Fluorescente);

        GUIStyle box = _piel.box;
        box.normal.background = panel;
        box.normal.textColor = Fluorescente;
        box.font = _cuerpoFuerte;
        box.fontSize = 15;
        box.alignment = TextAnchor.UpperCenter;
        box.border = new RectOffset(6, 6, 6, 6);
        box.padding = new RectOffset(10, 10, 8, 8);

        GUIStyle label = _piel.label;
        label.font = _cuerpo;
        label.fontSize = 16;
        label.normal.textColor = Hueso;
        label.richText = true;

        GUIStyle boton = _piel.button;
        boton.font = _cuerpoFuerte;
        boton.fontSize = 18;
        boton.alignment = TextAnchor.MiddleLeft;
        boton.padding = new RectOffset(20, 12, 4, 4);
        boton.border = new RectOffset(6, 2, 2, 2);
        boton.normal.background = botonN; boton.normal.textColor = Hueso;
        boton.hover.background = botonH; boton.hover.textColor = Color.white;
        boton.focused.background = botonH; boton.focused.textColor = Color.white;
        boton.active.background = botonA; boton.active.textColor = Fluorescente;
        boton.onNormal.background = botonH; boton.onNormal.textColor = Color.white;
        boton.onHover.background = botonH; boton.onActive.background = botonA;
        // GUI.enabled = false pinta con "normal" a media luz: se nota que no se puede

        GUIStyle toggle = _piel.toggle;
        toggle.font = _cuerpo;
        toggle.fontSize = 16;
        toggle.normal.textColor = Hueso;
        toggle.onNormal.textColor = Fluorescente;
        toggle.hover.textColor = Color.white;
        toggle.onHover.textColor = Fluorescente;

        // deslizadores: un riel fino y una perilla vino
        GUIStyle riel = _piel.horizontalSlider;
        riel.normal.background = Liso(new Color(0.20f, 0.19f, 0.19f, 1f));
        riel.fixedHeight = 4f;
        riel.border = new RectOffset(1, 1, 1, 1);
        riel.margin = new RectOffset(4, 4, 10, 10);
        GUIStyle perilla = _piel.horizontalSliderThumb;
        perilla.normal.background = Perilla(VinoClaro);
        perilla.hover.background = Perilla(Fluorescente);
        perilla.active.background = Perilla(Fluorescente);
        perilla.fixedWidth = 14f;
        perilla.fixedHeight = 14f;
        perilla.margin = new RectOffset(0, 0, -5, 0);

        GUIStyle ventana = _piel.window;
        ventana.normal.background = panel;
        ventana.onNormal.background = panel;
        ventana.normal.textColor = Fluorescente;
        ventana.font = _cuerpoFuerte;

        GUIStyle texto = _piel.textField;
        texto.font = _cuerpo;
        texto.fontSize = 16;
        texto.normal.textColor = Hueso;

        // estilos propios
        _estiloTitulo = new GUIStyle(label)
        {
            font = _titulo, fontSize = 44, alignment = TextAnchor.MiddleLeft, wordWrap = false,
            normal = { textColor = Hueso },
        };
        _estiloSubtitulo = new GUIStyle(label)
        {
            font = _cuerpo, fontSize = 19, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleLeft,
            normal = { textColor = HuesoTenue },
        };
        _estiloEncabezado = new GUIStyle(label)
        {
            font = _cuerpoFuerte, fontSize = 15, alignment = TextAnchor.MiddleLeft,
            normal = { textColor = Fluorescente },
        };
        _estiloNota = new GUIStyle(label)
        {
            font = _cuerpo, fontSize = 14, wordWrap = true, normal = { textColor = HuesoTenue },
        };
        _estiloTecla = new GUIStyle(label)
        {
            font = _cuerpoFuerte, fontSize = 15, alignment = TextAnchor.MiddleCenter,
            normal = { background = Panel(16, new Color(0.86f, 0.82f, 0.73f, 0.95f), new Color(0.55f, 0.52f, 0.46f, 1f)), textColor = new Color(0.06f, 0.06f, 0.07f) },
            border = new RectOffset(3, 3, 3, 3),
        };
    }

    /// <summary>Nombre de cada nivel para mostrar (continuar, tarjeta de capítulo).</summary>
    public static string NombreNivel(string escena)
    {
        switch (escena)
        {
            case "Level_01": return "Nivel 1 — Docencia 4";
            case "Level_02": return "Nivel 2 — Apagón";
            case "Level_03": return "Nivel 3 — El estacionamiento";
            case "Level_Cedim_Prototipo": return "CEDIM — La última transmisión";
            case "Level_Docencia3": return "Docencia 3 — El Vigilante";
            case "Level_Poolrooms": return "Poolrooms — El complejo";
            case "Level_Auditorio": return "Auditorio UTEZ";
            case "Level_Biblioteca": return "Biblioteca — El Velador";
            default: return escena;
        }
    }

    /// <summary>
    /// Escala para las pantallas que se diseñan sobre 1080 px de alto (menú, fin de nivel):
    /// pone GUI.matrix y devuelve el ancho virtual. Restaurar con <see cref="SinEscala"/>.
    /// </summary>
    public static float Escalar(out float alto)
    {
        float s = Mathf.Clamp(Screen.height / 1080f, 0.55f, 3f);
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
        alto = Screen.height / s;
        return Screen.width / s;
    }

    public static void SinEscala() => GUI.matrix = Matrix4x4.identity;

    static Texture2D _degradado;
    /// <summary>Sombra de izquierda a derecha para leer texto sobre una escena 3D.</summary>
    public static void SombraLateral(float ancho, float alto, float alfa = 0.9f)
    {
        if (_degradado == null)
        {
            _degradado = Nueva(256, 1);
            var px = new Color[256];
            for (int i = 0; i < 256; i++)
            {
                float t = i / 255f;
                px[i] = new Color(0.01f, 0.01f, 0.015f, Mathf.Pow(1f - t, 1.6f));
            }
            _degradado.SetPixels(px);
            _degradado.Apply();
        }
        Color antes = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alfa * antes.a);
        GUI.DrawTexture(new Rect(0f, 0f, ancho, alto), _degradado, ScaleMode.StretchToFill);
        GUI.color = antes;
    }

    /// <summary>Casilla de objetivo: vacía o llena (sin depender de que la fuente tenga ✓).</summary>
    public static void Casilla(Rect r, bool hecha)
    {
        Color antes = GUI.color;
        GUI.color = new Color(HuesoTenue.r, HuesoTenue.g, HuesoTenue.b, antes.a);
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x, r.yMax - 1f, r.width, 1f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x, r.y, 1f, r.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.xMax - 1f, r.y, 1f, r.height), Texture2D.whiteTexture);
        if (hecha)
        {
            GUI.color = new Color(Fluorescente.r, Fluorescente.g, Fluorescente.b, antes.a);
            GUI.DrawTexture(new Rect(r.x + 3f, r.y + 3f, r.width - 6f, r.height - 6f), Texture2D.whiteTexture);
        }
        GUI.color = antes;
    }

    // ------------------------------------------------------------------ dibujo

    /// <summary>Texto con sombra (se lee sobre el pasillo o el estacionamiento sin caja).</summary>
    public static void ConSombra(Rect r, string texto, GUIStyle estilo, float alfa = 1f)
    {
        Color antes = GUI.color;
        Color c = estilo.normal.textColor;
        GUI.color = new Color(0f, 0f, 0f, 0.85f * alfa * antes.a);
        Rect s = r; s.x += 2f; s.y += 2f;
        GUI.Label(s, texto, estilo);
        GUI.color = new Color(1f, 1f, 1f, alfa * antes.a);
        GUI.Label(r, texto, estilo);
        GUI.color = antes;
    }

    /// <summary>Velo de pantalla completa (fin de nivel, derrota, victoria).</summary>
    public static void Velo(Color c)
    {
        Color antes = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = antes;
    }

    /// <summary>Raya de acento bajo un título (vino con un brillo amarillo al inicio).</summary>
    public static void Raya(float x, float y, float ancho, float alfa = 1f)
    {
        Color antes = GUI.color;
        GUI.color = new Color(Vino.r, Vino.g, Vino.b, alfa * antes.a);
        GUI.DrawTexture(new Rect(x, y, ancho, 2f), Texture2D.whiteTexture);
        GUI.color = new Color(Fluorescente.r, Fluorescente.g, Fluorescente.b, alfa * antes.a);
        GUI.DrawTexture(new Rect(x, y, Mathf.Min(48f, ancho), 2f), Texture2D.whiteTexture);
        GUI.color = antes;
    }

    /// <summary>Un aviso "E  texto" con la tecla dibujada como tecla.</summary>
    public static void Aviso(Rect r, string tecla, string texto)
    {
        Usar();
        GUIStyle cuerpo = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontSize = 18, font = _cuerpoFuerte };
        Vector2 t = cuerpo.CalcSize(new GUIContent(texto));
        float ancho = (string.IsNullOrEmpty(tecla) ? 0f : 34f) + t.x;
        float x = r.x + (r.width - ancho) * 0.5f;
        if (!string.IsNullOrEmpty(tecla))
        {
            GUI.Label(new Rect(x, r.y + (r.height - 26f) * 0.5f, 26f, 26f), tecla, _estiloTecla);
            x += 34f;
        }
        ConSombra(new Rect(x, r.y, t.x + 4f, r.height), texto, cuerpo);
    }

    /// <summary>
    /// Separa "E — Esconderse" en ("E", "Esconderse"): así el aviso de interacción dibuja la tecla.
    /// Si el texto no empieza con una tecla, la tecla sale vacía.
    /// </summary>
    public static void PartirAviso(string prompt, out string tecla, out string texto)
    {
        tecla = string.Empty;
        texto = prompt ?? string.Empty;
        if (string.IsNullOrEmpty(prompt)) return;
        int guion = prompt.IndexOf('—');
        if (guion > 0 && guion <= 4)
        {
            tecla = prompt.Substring(0, guion).Trim();
            texto = prompt.Substring(guion + 1).Trim();
        }
    }

    // ------------------------------------------------------------------ texturas

    static Texture2D Nueva(int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
        return t;
    }

    static Texture2D Liso(Color c)
    {
        var t = Nueva(4, 4);
        var px = new Color[16];
        for (int i = 0; i < px.Length; i++) px[i] = c;
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    /// <summary>Panel oscuro con grano y un borde de 1 px apenas más claro.</summary>
    static Texture2D Panel(int n, Color fondo, Color borde)
    {
        var t = Nueva(n, n);
        var px = new Color[n * n];
        var rnd = new System.Random(5);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                bool orilla = x == 0 || y == 0 || x == n - 1 || y == n - 1;
                float g = (float)rnd.NextDouble() * 0.025f;
                Color c = orilla ? borde : new Color(fondo.r + g, fondo.g + g, fondo.b + g, fondo.a);
                px[y * n + x] = c;
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    /// <summary>Botón: cuerpo oscuro con una barra de color a la izquierda (como las franjas vino).</summary>
    static Texture2D Boton(Color cuerpo, Color barra)
    {
        const int w = 32, h = 16;
        var t = Nueva(w, h);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = x < 4 ? barra : cuerpo;
                if (x >= 4 && (y == 0 || y == h - 1)) c = Color.Lerp(cuerpo, barra, 0.35f);
                px[y * w + x] = c;
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    static Texture2D Perilla(Color c)
    {
        const int n = 16;
        var t = Nueva(n, n);
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f));
                float a = Mathf.Clamp01(n * 0.5f - d);
                px[y * n + x] = new Color(c.r, c.g, c.b, a);
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }
}
