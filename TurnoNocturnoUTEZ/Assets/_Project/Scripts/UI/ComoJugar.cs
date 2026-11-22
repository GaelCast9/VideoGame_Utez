using UnityEngine;

/// <summary>
/// La tarjeta "Cómo jugar" (2026-11-22): los controles de teclado y de control, y los consejos
/// que más importan. La usan la introducción de cada nivel (<see cref="Prologo"/>), la pausa y el
/// menú principal, así que dice lo mismo en los tres lados. Se dibuja sobre el lienzo de 1080 px
/// de alto (<see cref="TemaUI.Escalar"/>).
/// </summary>
public static class ComoJugar
{
    // acción, teclado y mouse, control
    static readonly string[,] Filas =
    {
        { "Moverte", "W A S D", "Stick izquierdo" },
        { "Mirar", "Mouse", "Stick derecho" },
        { "Correr (te cansas y haces ruido)", "Shift (mantener)", "L3 o LT" },
        { "Agacharte (casi sin ruido)", "Ctrl o C (mantener)", "B (mantener)" },
        { "Recoger, abrir, esconderte", "E", "A" },
        { "Linterna (gasta batería)", "F", "Y" },
        { "Lanzar lo que llevas (distrae)", "Clic derecho", "RT" },
        { "Cambiar lo que llevas en la mano", "1 a 4 o la rueda", "LB / RB" },
        { "Inventario", "Tab o I", "Select" },
        { "Mapa del edificio", "M", "Cruceta arriba" },
        { "Pausa", "Esc", "Start" },
        { "Mostrar u ocultar los FPS", "F3", "—" },
    };

    static readonly string[] Consejos =
    {
        "No puedes pelear con la entidad. Te oye caminar, correr y abrir puertas, y te ve si estás frente a ella.",
        "Escondido no te ve. Pero si te vio meterte, va directo a ese escondite: rompe la línea de vista antes.",
        "Lanza algo lejos de ti y va a investigar el ruido.",
        "Los objetos que brillan se pueden recoger. Las baterías recargan la linterna.",
        "Tu objetivo está siempre arriba a la izquierda, y en el mapa.",
    };

    /// <summary>La tabla de controles. Devuelve lo que ocupó de alto.</summary>
    public static float Controles(Rect r)
    {
        var cabeza = new GUIStyle(TemaUI.Encabezado) { fontSize = 14 };
        var accion = new GUIStyle(GUI.skin.label) { fontSize = 19, wordWrap = false };
        accion.normal.textColor = TemaUI.Hueso;
        var tecla = new GUIStyle(GUI.skin.label) { fontSize = 18, font = TemaUI.FuenteFuerte, wordWrap = false };
        tecla.normal.textColor = TemaUI.Fluorescente;
        var teclaTenue = new GUIStyle(tecla);
        bool mando = Mando.Conectado;
        if (!mando) teclaTenue.normal.textColor = TemaUI.HuesoTenue;

        float c1 = r.width * 0.47f, c2 = r.width * 0.27f;
        float y = r.y;
        TemaUI.ConSombra(new Rect(r.x, y, c1, 22f), "ACCIÓN", cabeza);
        TemaUI.ConSombra(new Rect(r.x + c1, y, c2, 22f), "TECLADO Y MOUSE", cabeza);
        TemaUI.ConSombra(new Rect(r.x + c1 + c2, y, r.width - c1 - c2, 22f), mando ? "CONTROL (CONECTADO)" : "CONTROL", cabeza);
        y += 26f;
        TemaUI.Raya(r.x, y, r.width, 0.7f);
        y += 8f;

        for (int i = 0; i < Filas.GetLength(0); i++)
        {
            TemaUI.ConSombra(new Rect(r.x, y, c1 - 10f, 28f), Filas[i, 0], accion);
            TemaUI.ConSombra(new Rect(r.x + c1, y, c2 - 10f, 28f), Filas[i, 1], tecla);
            TemaUI.ConSombra(new Rect(r.x + c1 + c2, y, r.width - c1 - c2, 28f), Filas[i, 2], teclaTenue);
            y += 31f;
        }
        return y - r.y;
    }

    /// <summary>Los consejos (y el objetivo, si se pasa). Devuelve lo que ocupó de alto.</summary>
    public static float ConsejosY(Rect r, string objetivo)
    {
        var cabeza = new GUIStyle(TemaUI.Encabezado) { fontSize = 14 };
        var texto = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
        texto.normal.textColor = TemaUI.Hueso;
        float y = r.y;

        if (!string.IsNullOrEmpty(objetivo))
        {
            TemaUI.ConSombra(new Rect(r.x, y, r.width, 22f), "TU OBJETIVO AHORA", cabeza);
            y += 28f;
            var fuerte = new GUIStyle(texto) { font = TemaUI.FuenteFuerte, fontSize = 21 };
            fuerte.normal.textColor = TemaUI.Fluorescente;
            float h = fuerte.CalcHeight(new GUIContent(objetivo), r.width);
            TemaUI.ConSombra(new Rect(r.x, y, r.width, h), objetivo, fuerte);
            y += h + 26f;
        }

        TemaUI.ConSombra(new Rect(r.x, y, r.width, 22f), "CONSEJOS", cabeza);
        y += 28f;
        foreach (string c in Consejos)
        {
            float h = texto.CalcHeight(new GUIContent(c), r.width - 18f);
            Color antes = GUI.color;
            GUI.color = new Color(TemaUI.Vino.r, TemaUI.Vino.g, TemaUI.Vino.b, antes.a);
            GUI.DrawTexture(new Rect(r.x, y + 9f, 7f, 7f), Texture2D.whiteTexture);
            GUI.color = antes;
            TemaUI.ConSombra(new Rect(r.x + 18f, y, r.width - 18f, h), c, texto);
            y += h + 10f;
        }
        return y - r.y;
    }

    /// <summary>Controles a la izquierda, objetivo y consejos a la derecha. Devuelve el alto.</summary>
    public static float Contenido(float x, float y, float w, string objetivo)
    {
        float izquierda = w * 0.6f;
        float a = Controles(new Rect(x, y, izquierda - 36f, 600f));
        float b = ConsejosY(new Rect(x + izquierda, y, w - izquierda, 600f), objetivo);
        return Mathf.Max(a, b);
    }

    /// <summary>
    /// La pantalla completa, con su botón Volver (pausa y menú principal). Devuelve true cuando
    /// se pidió volver con el botón; la tecla 1 y el botón B del control los revisa quien llama.
    /// </summary>
    public static bool Panel(string objetivo)
    {
        TemaUI.Usar();
        TemaUI.Velo(new Color(0.01f, 0.012f, 0.016f, 0.9f));
        float ancho = TemaUI.Escalar(out float alto);
        float w = Mathf.Min(1240f, ancho - 80f);
        float x = (ancho - w) * 0.5f;
        float y = Mathf.Max(36f, alto * 0.07f);

        TemaUI.ConSombra(new Rect(x, y, w, 26f), "CÓMO JUGAR", TemaUI.Encabezado);
        var titulo = new GUIStyle(TemaUI.Titulo) { fontSize = 54 };
        TemaUI.ConSombra(new Rect(x - 3f, y + 26f, w, 70f), "Sal vivo de Docencia 4", titulo);
        TemaUI.Raya(x, y + 98f, 420f);

        float h = Contenido(x, y + 124f, w, objetivo);
        float by = Mathf.Min(alto - 96f, y + 124f + h + 30f);
        var boton = new GUIStyle(GUI.skin.button) { fontSize = 22 };
        bool volver = SonidosJuego.Boton(new Rect(ancho * 0.5f - 160f, by, 320f, 52f), "Volver  (1)", boton);

        TemaUI.SinEscala();
        return volver;
    }
}
