using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// La introducción de cada nivel (2026-11-22, pedido del usuario: "que haya instrucciones de lo
/// que debe hacer el personaje y darle el contexto al usuario; nunca dejarlo solo").
///
/// Unas páginas sobre negro, con el juego congelado:
///   · Nivel 1 (al empezar una partida nueva): quién es Elías y qué pasó, que no está solo, cuál es
///     el objetivo y los controles (<see cref="ComoJugar"/>);
///   · Niveles 2 y 3 (al llegar desde el anterior): qué cambió y qué hay que hacer ahora.
/// Al continuar una partida guardada o al reiniciar el nivel no sale: el objetivo sigue en
/// pantalla (<see cref="GuiaNivel"/>) y "Cómo jugar" está en la pausa.
///
/// La pide <see cref="GameManager.NewGame"/> o <see cref="LevelCompleteTrigger"/> antes de cargar
/// la escena (<see cref="Pedir"/>), y la abre el objeto que agrega <see cref="LevelBootstrap"/>.
/// E, Espacio, Enter, clic o A pasan de página; Esc o B la saltan.
/// </summary>
public class Prologo : MonoBehaviour
{
    class Pagina
    {
        public string encabezado;
        public string titulo;
        public string cuerpo;
        public string nota;
        public bool controles;
    }

    static string s_pendiente;

    /// <summary>Hay una introducción en pantalla (el resto del juego espera).</summary>
    public static bool Abierto { get; private set; }

    /// <summary>Que la próxima vez que cargue esta escena salga su introducción.</summary>
    public static void Pedir(string escena) => s_pendiente = escena;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        s_pendiente = null;
        Abierto = false;
    }

    List<Pagina> _paginas;
    int _i;
    float _desde;
    float _inicio;
    bool _cerrando;

    void Awake()
    {
        string escena = SceneManager.GetActiveScene().name;
        if (s_pendiente != escena)
        {
            enabled = false;
            return;
        }
        s_pendiente = null;
        _paginas = Paginas(escena);
        if (_paginas.Count == 0)
        {
            enabled = false;
            return;
        }

        Abierto = true;
        _inicio = _desde = Time.unscaledTime;
        Congelar();
        Debug.Log($"[Prologo] {escena}: {_paginas.Count} páginas.");
    }

    void OnDestroy()
    {
        if (Abierto && enabled) Abierto = false;
    }

    static void Congelar()
    {
        Time.timeScale = 0f;
        GameManager.Ensure().SetBlockGameplayInput(true);
    }

    void Update()
    {
        if (!Abierto)
            return;

        // se cierra un cuadro después de la tecla: así esa misma E no recoge nada ni ese Esc
        // abre la pausa
        if (_cerrando)
        {
            Cerrar();
            return;
        }

        // cargar una sala (escena aditiva) devuelve el tiempo a 1 (GameManager.OnSceneLoaded)
        Congelar();

        if (Time.unscaledTime - _desde < 0.35f)
            return;

        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool saltar = (kb != null && kb.escapeKey.wasPressedThisFrame) || Mando.Volver || Mando.Pausa;
        bool seguir = (kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame
                                      || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                      || (mouse != null && mouse.leftButton.wasPressedThisFrame)
                      || Mando.Aceptar;

        if (saltar)
        {
            Mando.Consumir();
            SonidosJuego.Clic();
            _cerrando = true;
        }
        else if (seguir)
        {
            Mando.Consumir();
            SonidosJuego.Clic();
            _i++;
            _desde = Time.unscaledTime;
            if (_i >= _paginas.Count)
                _cerrando = true;
        }
    }

    void Cerrar()
    {
        Abierto = false;
        _cerrando = false;
        Time.timeScale = 1f;
        GameManager gm = GameManager.Instance;
        if (gm != null) gm.SetBlockGameplayInput(false);
        Mando.Consumir();
        enabled = false;
        Debug.Log("[Prologo] Cerrado: empieza el nivel.");
    }

    // ------------------------------------------------------------------ texto de cada nivel

    static List<Pagina> Paginas(string escena)
    {
        var p = new List<Pagina>();
        switch (escena)
        {
            case "Level_01":
                p.Add(new Pagina
                {
                    encabezado = "VIERNES  ·  FIN DE CUATRIMESTRE  ·  23:47",
                    titulo = "Docencia 4",
                    cuerpo = "Elías se quedó dormido estudiando en Docencia 4. Cuando despierta, el edificio está a oscuras, no queda nadie y las salidas están cerradas con llave.",
                });
                p.Add(new Pagina
                {
                    encabezado = "NO ESTÁS SOLO",
                    titulo = "Algo ronda los pasillos",
                    cuerpo = "Te oye caminar, correr y abrir puertas, y te ve si estás frente a él. No puedes pelear: escóndete en un casillero, lánzale algo lejos para distraerlo y muévete agachado.",
                    nota = "Si te atrapa, vuelves al principio del nivel.",
                });
                p.Add(new Pagina
                {
                    encabezado = "TU OBJETIVO",
                    titulo = "Encuentra la llave",
                    cuerpo = "La llave está en el laboratorio de la planta alta: con ella se abre la puerta lateral del pasillo (EXIT). Sube por la escalera, tómala y sal por ahí.",
                    nota = "Tu objetivo queda siempre arriba a la izquierda. Si te pierdes, M abre el plano del edificio. Los objetos que brillan se pueden recoger.",
                });
                p.Add(new Pagina { encabezado = "ANTES DE EMPEZAR", titulo = "Cómo jugar", controles = true });
                break;

            case "Level_02":
                p.Add(new Pagina
                {
                    encabezado = "NIVEL 2",
                    titulo = "Apagón",
                    cuerpo = "Saliste del aula, pero se fue la luz en todo el edificio. Solo quedan las luces rojas de emergencia. El portón del campus no abre sin corriente: necesitas un fusible.",
                });
                p.Add(new Pagina
                {
                    encabezado = "TU OBJETIVO",
                    titulo = "Busca el fusible",
                    cuerpo = "Hay uno en la bodega del ala de Soporte. Tómalo y sal por el acceso principal del vestíbulo.",
                    nota = "La entidad está más alerta: ya corre más rápido de lo que caminas. Cuida la batería; sin linterna casi no se ve nada.",
                });
                break;

            case "Level_03":
                PaginasExplanada(p);
                break;
            case "Level_Cedim_Prototipo":
                p.Add(new Pagina
                {
                    encabezado = "CEDIM  ·  UTEZ",
                    titulo = "La última transmisión",
                    cuerpo = "El centro de cómputo quedó en reserva. El Operador solo se mueve por los tramos con corriente: si cortas un circuito, se detiene donde se apaga la luz.",
                    nota = "Los pilotos de cada tramo avisan: verde con corriente, rojo sin corriente y ámbar cuando está por cambiar.",
                });
                p.Add(new Pagina
                {
                    encabezado = "TU OBJETIVO",
                    titulo = "Transmite la orden",
                    cuerpo = "Lee el parte en vigilancia, rearma la línea en Corte 01 y transmite la orden de evacuación desde Cómputo 05. Después sal por la galería oeste.",
                    nota = "Al salir vuelves a la explanada, frente a la puerta del CEDIM.",
                });
                break;
            case "Level_Auditorio":
                p.Add(new Pagina
                {
                    encabezado = "AUDITORIO  ·  UTEZ",
                    titulo = "La cancha a oscuras",
                    cuerpo = "La cancha, las gradas y el mini auditorio se quedaron sin luz. El Espectro patrulla el salón y oye cada paso sobre la duela.",
                });
                p.Add(new Pagina
                {
                    encabezado = "TU OBJETIVO",
                    titulo = "Recoge las 3 piezas",
                    cuerpo = "Hay tres piezas repartidas por el auditorio (brillan). Con las tres se abre el ventanal del corredor, al oeste: sal por ahí.",
                    nota = "Hay casilleros en el salón, el corredor y los cuartos del auditorio. Al salir vuelves a la explanada.",
                });
                break;

            case "Level_Docencia3":
                p.Add(new Pagina
                {
                    encabezado = "DOCENCIA 3  ·  UTEZ",
                    titulo = "El Vigilante",
                    cuerpo = "Al darle la espalda, oirás sus pasos. Vuélvete y míralo para que se quede quieto. Si te alcanza, termina la partida.",
                    nota = "Registra tu paso en el aula 101 y activa el control del laboratorio superior para habilitar las salidas. Vigílalo mientras retrocedes hacia la salida. Escondido no te encuentra; al salir vuelves a la explanada.",
                });
                break;

            case "Level_Poolrooms":
                p.Add(new Pagina
                {
                    encabezado = "SUBSUELO INUNDADO  ·  UTEZ",
                    titulo = "Las Poolrooms",
                    cuerpo = "Caíste al complejo subterráneo de cisternas y albercas bajo el campus. Una Araña Gigante habita en la oscuridad: camina por las pasarelas secas, trepa las paredes y deambula por el techo, pero jamás entra al agua.",
                });
                p.Add(new Pagina
                {
                    encabezado = "TU OBJETIVO",
                    titulo = "Abre las 3 válvulas",
                    cuerpo = "Explora las alas Oeste, Este y el Santuario Norte para girar las 3 válvulas hidráulicas en lo seco. Al activarlas todas se abrirá la esclusa láser de la Cámara Norte: ahí está la salida (y un fusible de repuesto).",
                    nota = "El agua es tu refugio: si la araña te persigue en lo seco, salta al agua para obligarla a subir al techo y marcharse a otra ala.",
                });
                break;

            // (2026-12-02) la Biblioteca: el Velador y la linterna (38-nivel-biblioteca.md). Estas
            // dos páginas no son adorno: sin ellas el jugador no sabe que la luz lo delata y el
            // nivel es injusto.
            case "Level_Biblioteca":
                p.Add(new Pagina
                {
                    encabezado = "BIBLIOTECA  ·  UTEZ",
                    titulo = "El Velador",
                    cuerpo = "Entre las estanterías hay algo que no ve ni oye: sigue la luz. Con la linterna apagada le puedes pasar al lado y no se entera. En cuanto la enciendes y te tiene a la vista, va directo por ti.",
                    nota = "F apaga la linterna. Apagarla mientras te persigue no basta: sigue unos segundos hacia donde vio la luz.",
                });
                p.Add(new Pagina
                {
                    encabezado = "TU OBJETIVO",
                    titulo = "Ilumina el archivo",
                    cuerpo = "Enciende las lámparas de emergencia del archivo. Cada una se queda prendida, y el Velador ronda las salas con luz: el camino de vuelta no va a ser el mismo que el de ida.",
                    nota = "Las filas de estanterías cortan la línea de vista, y los casilleros te tapan la luz. Al salir por la puerta de servicio vuelves a la explanada.",
                });
                break;
        }
        return p;
    }

    /// <summary>
    /// (2026-11-28) La explanada es el lobby: la primera vez explica la campaña; al volver de un
    /// edificio, una tarjeta con lo evacuado y lo que se abrió.
    /// </summary>
    static void PaginasExplanada(List<Pagina> p)
    {
        int n = Campana.Cuantos, total = Campana.Total;
        if (n == 0)
        {
            p.Add(new Pagina
            {
                encabezado = "NIVEL 3",
                titulo = "La explanada",
                cuerpo = "Por fin afuera. Pero el portón del campus no abre: necesita corriente y el reporte de evacuación de cada edificio. La entidad salió detrás de ti.",
            });
            // (2026-12-02) la lista sale de Campana.Edificios: al agregar un edificio este texto
            // se actualiza solo (antes decía "Docencia 3, el Auditorio, el CEDIM y las Poolrooms")
            var nombres = new List<string>();
            foreach (Campana.Edificio e in Campana.Edificios) nombres.Add(e.nombre);
            string lista = nombres.Count > 1
                ? string.Join(", ", nombres.GetRange(0, nombres.Count - 1)) + " y " + nombres[nombres.Count - 1]
                : string.Join(", ", nombres);
            p.Add(new Pagina
            {
                encabezado = "TU OBJETIVO",
                titulo = "Evacúa los edificios",
                cuerpo = $"En el andador y en la malla del este están las puertas de {lista}. Termina cada uno y vuelves aquí, frente a su puerta. Con los {total} evacuados, mete el fusible en el gabinete de la esquina noreste y cruza el portón.",
                nota = "La luz sobre cada puerta dice si está abierta (verde), cerrada (roja) o ya evacuada (blanca). El tablero del andador y el mapa (M) marcan el avance.",
            });
            return;
        }

        Campana.Edificio ultimo = Campana.PorId(RunProgress.Ensure().UltimoTerminado);
        string titulo = ultimo != null ? ultimo.evacuado : "De vuelta en la explanada";
        if (Campana.Todos)
        {
            p.Add(new Pagina
            {
                encabezado = $"{total} DE {total} EDIFICIOS EVACUADOS",
                titulo = titulo,
                cuerpo = "El tablero ya reporta todos los edificios. Mete el fusible en el gabinete eléctrico de la esquina noreste y cruza el portón cuando abra.",
                nota = "El motor del portón hace ruido: escóndete en un contenedor o entre los coches mientras abre.",
            });
            return;
        }

        var abiertos = new List<string>();
        foreach (Campana.Edificio e in Campana.Edificios)
            if (!Campana.Terminado(e.id) && Campana.Abierto(e)) abiertos.Add(e.nombre);
        var cerrados = new List<string>();
        foreach (Campana.Edificio e in Campana.Edificios)
            if (!Campana.Terminado(e.id) && !Campana.Abierto(e)) cerrados.Add(e.nombre + " (" + e.requisito.ToLowerInvariant() + ")");

        p.Add(new Pagina
        {
            encabezado = $"{n} DE {total} EDIFICIOS EVACUADOS",
            titulo = titulo,
            cuerpo = abiertos.Count > 0
                ? "Puertas abiertas: " + string.Join(", ", abiertos) + "."
                : "Faltan: " + Campana.Faltantes() + ".",
            nota = cerrados.Count > 0 ? "Siguen cerradas: " + string.Join("; ", cerrados) + "." : "Las puertas con luz verde están abiertas.",
        });
    }

    // ------------------------------------------------------------------ dibujo

    void OnGUI()
    {
        if (!Abierto || _paginas == null)
            return;

        GUI.depth = -50;      // encima del HUD
        TemaUI.Usar();
        float alfaVelo = Mathf.Lerp(1f, 0.94f, Mathf.Clamp01((Time.unscaledTime - _inicio) / 2f));
        TemaUI.Velo(new Color(0.004f, 0.004f, 0.007f, alfaVelo));

        float ancho = TemaUI.Escalar(out float alto);
        Pagina p = _paginas[Mathf.Min(_i, _paginas.Count - 1)];
        float a = Mathf.Clamp01((Time.unscaledTime - _desde) / 0.45f);
        Color antes = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, a);

        if (p.controles)
            PaginaControles(p, ancho);
        else
            PaginaTexto(p, ancho, alto);

        GUI.color = antes;
        Pie(ancho, alto);
        TemaUI.SinEscala();
    }

    static void PaginaTexto(Pagina p, float ancho, float alto)
    {
        float w = Mathf.Min(1080f, ancho - 120f);
        float x = (ancho - w) * 0.5f;
        float y = alto * 0.25f;

        var encabezado = new GUIStyle(TemaUI.Encabezado) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
        TemaUI.ConSombra(new Rect(x, y, w, 28f), p.encabezado, encabezado);
        var titulo = new GUIStyle(TemaUI.Titulo) { fontSize = 76, alignment = TextAnchor.MiddleCenter };
        TemaUI.ConSombra(new Rect(x, y + 32f, w, 100f), p.titulo, titulo);
        TemaUI.Raya(ancho * 0.5f - 200f, y + 138f, 400f);

        float cy = y + 172f;
        if (!string.IsNullOrEmpty(p.cuerpo))
        {
            var cuerpo = new GUIStyle(TemaUI.Subtitulo) { fontSize = 28, wordWrap = true, alignment = TextAnchor.UpperCenter };
            float h = cuerpo.CalcHeight(new GUIContent(p.cuerpo), w);
            TemaUI.ConSombra(new Rect(x, cy, w, h), p.cuerpo, cuerpo);
            cy += h + 30f;
        }
        if (!string.IsNullOrEmpty(p.nota))
        {
            var nota = new GUIStyle(TemaUI.Nota) { fontSize = 20, wordWrap = true, alignment = TextAnchor.UpperCenter };
            float h = nota.CalcHeight(new GUIContent(p.nota), w * 0.86f);
            TemaUI.ConSombra(new Rect(x + w * 0.07f, cy, w * 0.86f, h), p.nota, nota);
        }
    }

    static void PaginaControles(Pagina p, float ancho)
    {
        float w = Mathf.Min(1240f, ancho - 80f);
        float x = (ancho - w) * 0.5f;
        const float y = 70f;
        TemaUI.ConSombra(new Rect(x, y, w, 26f), p.encabezado, TemaUI.Encabezado);
        var titulo = new GUIStyle(TemaUI.Titulo) { fontSize = 54 };
        TemaUI.ConSombra(new Rect(x - 3f, y + 26f, w, 70f), p.titulo, titulo);
        TemaUI.Raya(x, y + 98f, 420f);
        string objetivo = GuiaNivel.Instancia != null ? GuiaNivel.Instancia.Objetivo : null;
        ComoJugar.Contenido(x, y + 124f, w, objetivo);
    }

    void Pie(float ancho, float alto)
    {
        // una marca por página
        int n = _paginas.Count;
        float paso = 22f, x0 = ancho * 0.5f - (n - 1) * paso * 0.5f;
        for (int i = 0; i < n; i++)
        {
            Color c = i == _i ? TemaUI.Fluorescente : TemaUI.HuesoTenue;
            Color antes = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, i == _i ? 1f : 0.5f);
            float s = i == _i ? 9f : 7f;
            GUI.DrawTexture(new Rect(x0 + i * paso - s * 0.5f, alto - 104f - s * 0.5f, s, s), Texture2D.whiteTexture);
            GUI.color = antes;
        }

        bool ultima = _i >= n - 1;
        string seguir = ultima ? "empezar" : "seguir";
        string texto = Mando.Conectado
            ? $"A: {seguir}   ·   B: saltar la introducción"
            : $"E / Espacio / clic: {seguir}   ·   Esc: saltar la introducción";
        var nota = new GUIStyle(TemaUI.Nota) { alignment = TextAnchor.MiddleCenter, fontSize = 18 };
        float parpadeo = ultima ? 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 3f) : 1f;
        TemaUI.ConSombra(new Rect(0f, alto - 84f, ancho, 26f), texto, nota, parpadeo);
    }
}
