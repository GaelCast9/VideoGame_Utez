using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// (2026-12-03) Modo presentación: el juego se presenta solo, para el video y la exposición.
/// Pasa por todos los niveles con una tarjeta (de qué va, qué hay que hacer y quién lo hizo) y
/// después camina por el jugador con los sistemas del juego: pasos, linterna, casilleros,
/// objetos que se recogen, el mapa y los monstruos de cada edificio. Los rótulos de abajo a la
/// izquierda explican lo que se está viendo.
///
/// Mientras dura, nadie pierde (GameOverDirector, EnemyBrain) y no se guarda la partida
/// (SaveSystem). Al terminar vuelve al menú.
///   · En el editor: <c>Tools → TurnoNocturno → Presentación</c> (Dev_GrabarPresentacion graba el MP4).
///   · En el .exe: <c>TurnoNocturnoUTEZ.exe -presentacion</c> (y <c>-presentacion-desde explanada</c>
///     para empezar en un tramo).
/// Las posiciones salen de los niveles del 2026-12-03: si alguien mueve un objetivo, se ajusta su
/// tramo en <see cref="Tramos"/>.
/// </summary>
public class Presentacion : MonoBehaviour
{
    public static bool Activa { get; private set; }
    public static bool Terminada { get; private set; }

    /// <summary>Empezar en este tramo (ver <see cref="Tramos"/>); vacío = desde el principio.</summary>
    public static string Desde = "";

    /// <summary>Terminar después de este tramo (para probar uno solo); vacío = hasta el final.</summary>
    public static string Hasta = "";

    static Presentacion s_instancia;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        Activa = false;
        Terminada = false;
        s_instancia = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void DesdeLineaDeComandos()
    {
        string[] args = Environment.GetCommandLineArgs();
        bool pedida = false;
        for (int i = 0; i < args.Length; i++)
        {
            if (string.Equals(args[i], "-presentacion", StringComparison.OrdinalIgnoreCase))
                pedida = true;
            else if (string.Equals(args[i], "-presentacion-desde", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                pedida = true;
                Desde = args[i + 1];
            }
        }
        if (pedida)
            Iniciar();
    }

    public static void Iniciar()
    {
        if (s_instancia != null)
            return;
        var go = new GameObject("Presentacion");
        DontDestroyOnLoad(go);
        s_instancia = go.AddComponent<Presentacion>();
    }

    // ------------------------------------------------------------------ el equipo

    // por apellido, como en la lista del grupo
    static readonly string[] Equipo =
    {
        "Victor Javier Brito Vega",
        "José Eduardo Casarrubias Alemán",
        "Gael Castañeda Beltrán",
        "Sergio Garduño Cruz",
        "Diego Adir Mesino Escobar",
        "Josue Manuel Rosales García",
    };

    const string Gael = "Gael Castañeda Beltrán";
    const string Lalo = "José Eduardo Casarrubias Alemán";
    const string Josue = "Josue Manuel Rosales García";
    const string Victor = "Victor Javier Brito Vega";
    const string Diego = "Diego Adir Mesino Escobar";

    const string Pagina = "gaelcast9.github.io/VideoGame_Utez";

    // ------------------------------------------------------------------ el guion

    struct Tramo
    {
        public string id;
        public Func<IEnumerator> correr;
        public Tramo(string id, Func<IEnumerator> correr) { this.id = id; this.correr = correr; }
    }

    Tramo[] Tramos() => new[]
    {
        new Tramo("intro", Intro),
        new Tramo("nivel1", Nivel1),
        new Tramo("nivel2", Nivel2),
        new Tramo("explanada", Explanada),
        new Tramo("docencia3", Docencia3),
        new Tramo("auditorio", Auditorio),
        new Tramo("cedim", Cedim),
        new Tramo("biblioteca", Biblioteca),
        new Tramo("poolrooms", Poolrooms),
        new Tramo("final", Final),
        new Tramo("creditos", Creditos),
    };

    bool _fpsAntes;

    IEnumerator Start()
    {
        Activa = true;
        Terminada = false;
        ConfigGraficos.Asegurar();
        if (ConfigGraficos.D != null)
        {
            _fpsAntes = ConfigGraficos.D.verFps;
            ConfigGraficos.D.verFps = false;
        }
        RunProgress.Ensure().Clear();
        // la mezcla del juego ronda -28 LUFS (para audífonos): +10 dB la deja cerca de -18 LUFS
        VolumenPresentacion.Ganancia = 10f;
        Debug.Log("[Presentacion] Empieza" + (string.IsNullOrEmpty(Desde) ? "." : " desde '" + Desde + "'."));

        bool corriendo = string.IsNullOrEmpty(Desde);
        foreach (Tramo t in Tramos())
        {
            if (!corriendo && string.Equals(t.id, Desde, StringComparison.OrdinalIgnoreCase))
                corriendo = true;
            if (!corriendo)
                continue;
            float desde = _reloj;
            yield return t.correr();
            Debug.Log($"[Presentacion] {t.id}: {_reloj - desde:F1} s (van {_reloj:F1} s).");
            if (string.Equals(t.id, Hasta, StringComparison.OrdinalIgnoreCase))
                break;
        }

        Terminada = true;
        Debug.Log($"[Presentacion] Terminó: {_reloj:F1} s.");
        yield return Esperar(1f);
        Salir();
    }

    void Salir()
    {
        Soltar();
        if (ConfigGraficos.D != null)
            ConfigGraficos.D.verFps = _fpsAntes;
        RunProgress.Ensure().Clear();
        AudioListener.volume = PlayerPrefs.GetFloat("tn_master_volume", 1f);
        VolumenPresentacion.Ganancia = 0f;
        Activa = false;
        Time.timeScale = 1f;
        s_instancia = null;
        SceneManager.LoadScene("MainMenu");
        Destroy(gameObject);
    }

    // --------------------------------------------------------- intro (sobre el nivel 1)

    IEnumerator Intro()
    {
        yield return Cargar("Level_01");
        Ubicar(new Vector3(0f, 0.1f, 14.3f), 180f, 4f);
        Monstruo(new Vector3(0f, 0f, -14f));

        StartCoroutine(Caminar(new Vector3(0f, 0f, 11.4f), 0.55f));
        StartCoroutine(Fundir(0f, 3f));
        yield return Esperar(0.8f);
        yield return Mostrar(new Tarjeta { sobre = "VIERNES  ·  FIN DE CUATRIMESTRE  ·  23:47", velo = 0f, soloSobre = true }, 3.6f);

        StartCoroutine(Barrido(new[] { 168f, 192f, 176f }, 7f));
        yield return Mostrar(new Tarjeta { tipo = TipoTarjeta.Titulo, velo = 0.55f,
            subtitulo = "Un juego de terror en primera persona" }, 5.2f);

        yield return Mostrar(new Tarjeta { tipo = TipoTarjeta.Equipo, velo = 0.86f, sobre = "UN JUEGO DE",
            nombres = Equipo, pie = "Proyecto de la UTEZ  ·  Hecho en Unity 6  ·  2026" }, 6.5f);

        yield return Mostrar(new Tarjeta { velo = 0.86f, sobre = "DE QUÉ VA", titulo = "Turno nocturno",
            cuerpo = "Elías se quedó dormido estudiando en Docencia 4. Cuando despierta, el campus está a oscuras, las salidas están cerradas y algo ronda los pasillos.\n\nPara escapar tiene que salir del edificio, sobrevivir al apagón, evacuar cinco edificios desde la explanada y abrir el portón del campus." }, 9f);

        yield return Mostrar(new Tarjeta { tipo = TipoTarjeta.Controles, velo = 0.88f, sobre = "CÓMO SE JUEGA",
            titulo = "No puedes pelear",
            cuerpo = "Te escondes, distraes y huyes. Cada nivel te dice qué hacer, y tu objetivo siempre está arriba a la izquierda.",
            pie = "También se juega con control." }, 8.5f);
    }

    // ------------------------------------------------------------------ nivel 1

    IEnumerator Nivel1()
    {
        // si se empieza aquí (sin la intro), el nivel todavía no está cargado
        if (SceneManager.GetActiveScene().name != "Level_01" || _motor == null)
        {
            yield return Cargar("Level_01");
            Ubicar(new Vector3(0f, 0.1f, 11.4f), 180f, 4f);
            StartCoroutine(Fundir(0f, 0.8f));
        }
        yield return Mostrar(new Tarjeta { sobre = "NIVEL 1", titulo = "Docencia 4",
            cuerpo = "Encuentra la llave del laboratorio de la planta alta y sal por la puerta lateral del pasillo.",
            pie = "Nivel de " + Gael }, 5.5f);

        // el Espectro viene por el pasillo: lo atrae un ruido cerca de Elías
        Monstruo(new Vector3(0f, 0f, -4f));
        Apuntar(new Vector3(0f, 1.5f, -2f));
        Ficha("El Espectro", "Ronda los pasillos. Te oye caminar, correr y abrir puertas, y te ve si estás frente a él. Si te ve, te persigue.", 7.5f);
        yield return Esperar(0.6f);
        NoiseBus.Emit(new Vector3(0f, 0f, 6f), 30f, "footstep_sprint", _motor.gameObject);
        EnemyBrain espectro = FindAnyObjectByType<EnemyBrain>();
        yield return EsperarHasta(() => espectro == null || Distancia(espectro.transform) < 10f, 6f);
        Seguir(espectro != null ? espectro.transform : null, 1.4f);
        yield return Esperar(1.6f);

        Rotulo("No puedes pelear: escóndete", "Métete a un casillero (E). Si no te vio entrar, se va a buscar a otro lado.", 8f);
        Seguir(null);
        HideSpot casillero = Cerca<HideSpot>(new Vector3(1.4f, 0f, 9.8f));
        yield return Caminar(new Vector3(0.5f, 0f, 9.9f), 2.6f);
        if (casillero != null)
            yield return Esconderse(casillero, 5.5f);

        yield return Fundir(1f, 0.45f);
        Monstruo(new Vector3(0f, 0f, -14f));
        Ubicar(new Vector3(-1.0f, 0.1f, 17.6f), 330f, 6f);
        yield return Esperar(0.3f);
        StartCoroutine(Fundir(0f, 0.5f));
        Rotulo("La llave está arriba", "El objetivo te dice adónde ir: el laboratorio de la planta alta.", 7f);
        ItemPickup llave = Cerca<ItemPickup>(new Vector3(7.2f, 3.7f, 8.6f));
        yield return Caminar(new Vector3(7.1f, 3.6f, 10.0f), 2.8f);
        if (llave != null)
        {
            Apuntar(llave.transform.position);
            Rotulo("Lo que brilla se recoge", "Llaves, fusibles, baterías y cosas para lanzar.", 5f);
            yield return Esperar(1.3f);
            llave.Interact(_motor.gameObject);
            yield return Esperar(2.2f);
        }

        Rotulo("M: el plano del edificio", "Dónde estás, las salas, los escondites y tu objetivo.", 5f);
        Mapa(true);
        yield return Esperar(4.2f);
        Mapa(false);
        yield return Esperar(0.4f);
    }

    // ------------------------------------------------------------------ nivel 2

    IEnumerator Nivel2()
    {
        RunProgress.Ensure().Clear();
        yield return Cargar("Level_02");
        Ubicar(new Vector3(0f, 0.1f, -14.5f), 0f, 4f);
        Monstruo(new Vector3(-2f, 0f, 30f));
        yield return Mostrar(new Tarjeta { sobre = "NIVEL 2", titulo = "Apagón", velo = 0.86f,
            cuerpo = "Se fue la luz en todo el edificio y el portón del campus no abre sin corriente. Busca el fusible en la bodega del ala de Soporte.",
            pie = "Nivel de " + Gael }, 5.5f, true);

        Rotulo("Solo quedan las luces de emergencia", "La linterna gasta batería: hay pilas tiradas por el edificio.", 7f);
        ItemPickup lata = Cerca<ItemPickup>(new Vector3(-1.0f, 0f, 1.2f));
        yield return Caminar(new Vector3(-0.3f, 0f, -0.2f), 2.6f);
        if (lata != null)
        {
            Apuntar(lata.transform.position);
            yield return Esperar(0.9f);
            lata.Interact(_motor.gameObject);
            yield return Esperar(0.9f);
        }

        // el Espectro espera al fondo del pasillo: el ruido de la lata lo trae
        Monstruo(new Vector3(0f, 0f, 19f));
        Rotulo("Lanza algo para distraerlo", "Clic derecho: el ruido lo lleva lejos de ti.", 7f);
        Apuntar(new Vector3(0.3f, 3.0f, 14f));
        yield return Esperar(1.3f);
        DistractorThrower lanzador = _motor.GetComponent<DistractorThrower>();
        if (lanzador != null)
            lanzador.Lanzar();
        yield return null;
        DistractorProjectile lata2 = FindAnyObjectByType<DistractorProjectile>();
        Seguir(lata2 != null ? lata2.transform : null, 0f, 7f);
        yield return Esperar(1.6f);
        EnemyBrain espectro2 = FindAnyObjectByType<EnemyBrain>();
        Seguir(espectro2 != null ? espectro2.transform : null, 1.3f, 3f);
        yield return Esperar(3.4f);
        Seguir(null);

        yield return Fundir(1f, 0.45f);
        Monstruo(new Vector3(0f, 0f, -12f));
        // (z 14: más adelante el piso es de una sala que todavía no se carga)
        Ubicar(new Vector3(0f, 0.1f, 14f), 0f, 4f);
        yield return Esperar(0.3f);
        StartCoroutine(Fundir(0f, 0.5f));
        Rotulo("Shift para correr", "Llegas antes, pero haces ruido y te cansas.", 6f);
        ItemPickup fusible = Cerca<ItemPickup>(new Vector3(-1.8f, 0f, 38.5f));
        Vector3 hacia = fusible != null ? fusible.transform.position : new Vector3(-1.8f, 0f, 38.5f);
        yield return Caminar(hacia, 5.2f, correr: true, parar: 1.1f);
        if (fusible != null)
        {
            Apuntar(fusible.transform.position, 6f);
            Rotulo("El fusible", "Sin él, el portón del campus no tiene corriente.", 4.5f);
            yield return Esperar(1.1f);
            fusible.Interact(_motor.gameObject);
            yield return Esperar(2.6f);
        }
    }

    // ------------------------------------------------------------------ la explanada

    IEnumerator Explanada()
    {
        RunProgress progreso = RunProgress.Ensure();
        progreso.Clear();
        progreso.Terminados.Add("auditorio");       // Biblioteca verde, Auditorio blanca, Poolrooms roja
        yield return Cargar("Level_03");
        Ubicar(new Vector3(14.6f, 0.1f, 21.6f), 15f, 3f);
        yield return Mostrar(new Tarjeta { sobre = "NIVEL 3", titulo = "La explanada", velo = 0.86f,
            cuerpo = "El lobby de la campaña: desde aquí entras a cinco edificios. Al terminar uno vuelves frente a su puerta. Aquí no hay monstruo.",
            pie = "Nivel de " + Gael }, 5.5f, true);

        TableroEvacuacion tablero = FindAnyObjectByType<TableroEvacuacion>();
        Vector3 pTablero = tablero != null ? tablero.transform.position : new Vector3(15f, 0.1f, 25.2f);
        yield return Caminar(pTablero + new Vector3(-0.1f, 0f, -2.1f), 2.2f);
        Apuntar(pTablero + Vector3.up * 1.55f);
        Rotulo("El tablero de evacuación", "Qué edificios ya evacuaste, cuáles están abiertos y qué falta.", 5.5f);
        yield return Esperar(1.4f);
        if (tablero != null)
            tablero.Interact(_motor.gameObject);
        yield return Esperar(3.6f);

        // del tablero al estacionamiento (el tablero no está en la NavMesh: se corta en vez de
        // rodearlo). Desde ahí se ven las puertas del este en fila, cada una con su color.
        yield return Fundir(1f, 0.4f);
        BuildingPortalDoor poolrooms = PuertaDe("poolrooms");
        BuildingPortalDoor auditorio = PuertaDe("auditorio");
        BuildingPortalDoor biblioteca = PuertaDe("biblioteca");
        Ubicar(new Vector3(12.5f, -0.7f, 47f), 70f, 0f);
        if (poolrooms != null)
        {
            Apuntar(poolrooms.transform.position + Vector3.up * 1.0f, 30f);
            _yawAct = _yaw;
            _pitchAct = _pitch;
        }
        yield return Esperar(0.25f);
        StartCoroutine(Fundir(0f, 0.45f));
        Rotulo("Una puerta por edificio", "Roja: cerrada.  Blanca: ya evacuado.  Verde: abierta.", 9.5f);
        yield return Esperar(2.4f);
        if (auditorio != null)
            Apuntar(auditorio.transform.position + Vector3.up * 1.0f, 1.6f);
        yield return Esperar(2.6f);
        if (biblioteca != null)
            Apuntar(biblioteca.transform.position + Vector3.up * 1.0f, 1.6f);
        yield return Esperar(2.8f);

        Rotulo("El mapa marca el avance", "Cada puerta con su estado, el tablero y el gabinete eléctrico.", 5f);
        Mapa(true);
        yield return Esperar(4.2f);
        Mapa(false);
        yield return Esperar(0.4f);
    }

    // ------------------------------------------------------------------ Docencia 3

    IEnumerator Docencia3()
    {
        RunProgress.Ensure().Clear();
        yield return Cargar("Level_Docencia3");
        Ubicar(new Vector3(0f, 0.1f, 14.3f), 180f, 3f);
        yield return Mostrar(new Tarjeta { sobre = "EDIFICIO 1  ·  DOCENCIA 3", titulo = "El Vigilante", velo = 0.86f,
            cuerpo = "Solo avanza cuando no lo miras. Registra tu paso en el aula 101, activa el control del laboratorio de arriba y sal sin perderlo de vista.",
            pie = "Nivel de " + Lalo }, 6f, true);

        VigilanteMirada vigilante = FindAnyObjectByType<VigilanteMirada>();
        Transform figura = vigilante != null ? vigilante.transform : null;
        Seguir(figura, 1.5f);
        Ficha("El Vigilante", "Solo avanza cuando no lo miras. Mientras está frente a ti, no da un paso.", 6f);
        yield return Caminar(new Vector3(0f, 0f, 11.5f), 1.2f, mirarCamino: false);
        yield return Esperar(1.4f);

        Rotulo("Dale la espalda y avanza", "Oirás sus pasos.", 4.5f);
        Seguir(null);
        Fijar(0f, 4f, 7f);
        yield return Esperar(1.7f);
        Seguir(figura, 1.5f, 9f);
        yield return Esperar(2.1f);

        Rotulo("Vigílalo mientras retrocedes", "Si te alcanza, se acaba la partida.", 5f);
        Seguir(null);
        Fijar(0f, 4f, 7f);
        yield return Esperar(1.1f);
        Seguir(figura, 1.5f, 9f);
        yield return Esperar(1.0f);
        yield return Caminar(new Vector3(0f, 0f, 14.2f), 1.1f, mirarCamino: false);
        yield return Esperar(0.8f);
        Seguir(null);
    }

    // ------------------------------------------------------------------ Auditorio

    IEnumerator Auditorio()
    {
        RunProgress.Ensure().Clear();
        yield return Cargar("Level_Auditorio");
        Ubicar(new Vector3(0f, 0.1f, -12f), 20f, 4f);
        yield return Mostrar(new Tarjeta { sobre = "EDIFICIO 2  ·  AUDITORIO", titulo = "La cancha a oscuras", velo = 0.86f,
            cuerpo = "El Espectro patrulla la cancha y oye cada paso sobre la duela. Recoge las 3 piezas para abrir el ventanal del corredor.",
            pie = "Nivel de " + Josue }, 6f, true);

        Rotulo("Agáchate para no hacer ruido", "Ctrl: más lento, pero casi no se te oye.", 6f);
        MisionAuditorio pieza = Cerca<MisionAuditorio>(new Vector3(5.2f, 0.2f, -9f));
        _motor.GuionAgachado = true;
        if (pieza != null)
        {
            yield return Caminar(pieza.transform.position, 1.6f, parar: 1.0f);
            Apuntar(pieza.transform.position);
            yield return Esperar(1.0f);
            pieza.Interact(_motor.gameObject);
            Rotulo("Recoge las 3 piezas", "Brillan. Con las tres se abre la salida.", 5.5f);
            yield return Esperar(2.4f);
        }
        _motor.GuionAgachado = false;

        EnemyBrain espectro = FindAnyObjectByType<EnemyBrain>();
        Seguir(espectro != null ? espectro.transform : null, 1.3f);
        Rotulo("Escondites en todo el auditorio", "En el salón, el corredor y los cuartos.", 5f);
        yield return Esperar(3.2f);
        Seguir(null);

        MisionAuditorio otra = Cerca<MisionAuditorio>(new Vector3(15.6f, 0.7f, -8.5f));
        if (otra != null)
        {
            Monstruo(new Vector3(-18f, 0f, 10f));
            _motor.GuionAgachado = true;
            yield return Caminar(otra.transform.position, 1.7f, parar: 1.0f);
            _motor.GuionAgachado = false;
            Apuntar(otra.transform.position);
            yield return Esperar(0.9f);
            otra.Interact(_motor.gameObject);
            yield return Esperar(2.2f);
        }
    }

    // ------------------------------------------------------------------ CEDIM

    IEnumerator Cedim()
    {
        RunProgress.Ensure().Clear();
        yield return Cargar("Level_Cedim_Prototipo");
        Ubicar(new Vector3(19f, 0f, -17.4f), 25f, 4f);
        yield return Mostrar(new Tarjeta { sobre = "EDIFICIO 3  ·  CEDIM", titulo = "El Operador", velo = 0.86f,
            cuerpo = "El centro de cómputo quedó en reserva. Lee el parte, rearma la línea y transmite la orden de evacuación.",
            pie = "Nivel de " + Lalo }, 6f, true);

        CedimEstacion parte = EstacionLlamada("Parte de vigilancia");
        if (parte != null)
        {
            yield return Caminar(parte.transform.position, 2.2f, parar: 1.2f);
            Apuntar(parte.transform.position);
            Rotulo("Lee el parte de vigilancia", "Te dice qué hacer y dónde.", 5f);
            yield return Esperar(1.0f);
            parte.Interact(_motor.gameObject);
            yield return Esperar(2.8f);
        }

        // el parte corta la galería: desde vigilancia se ve al Operador detenerse
        CedimOperador operador = FindAnyObjectByType<CedimOperador>();
        Seguir(operador != null ? operador.transform : null, 1.4f, 3f);
        Ficha("El Operador", "Solo se mueve por los tramos con corriente. Si cortas el circuito, se queda donde se apagó la luz.", 6.5f);
        yield return Esperar(6.0f);
        Rotulo("Los pilotos avisan", "Verde: con corriente.  Rojo: sin corriente.  Ámbar: está por cambiar.", 5f);
        yield return Esperar(4.6f);
        Seguir(null);
    }

    // ------------------------------------------------------------------ Biblioteca

    IEnumerator Biblioteca()
    {
        RunProgress.Ensure().Clear();
        yield return Cargar("Level_Biblioteca");
        Ubicar(new Vector3(8f, 0.5f, -20f), 340f, 3f);
        yield return Mostrar(new Tarjeta { sobre = "EDIFICIO 4  ·  BIBLIOTECA", titulo = "Los Veladores", velo = 0.86f,
            cuerpo = "No ven ni oyen: siguen la luz. Con la linterna apagada les pasas al lado. Enciende las 3 lámparas de emergencia del archivo.",
            pie = "Nivel de " + Victor }, 6f, true);

        Velador velador = Cerca<Velador>(new Vector3(0f, 0f, -8f));
        Linterna(false);
        Ficha("El Velador", "No ve ni oye: sigue la luz. Con la linterna apagada le puedes pasar al lado.", 7.5f);
        yield return Caminar(new Vector3(2.9f, 0f, -14.6f), 1.5f);
        Seguir(velador != null ? velador.transform : null, 1.2f, 3f);
        yield return Esperar(3.0f);

        Rotulo("Pero sigue la luz", "Enciende la linterna y, si te tiene a la vista, va directo por ti.", 5f);
        Linterna(true);
        yield return Esperar(1.0f);
        yield return Fundir(1f, 0.35f);
        Linterna(false);
        Seguir(null);

        yield return Fundir(1f, 0.45f);
        LamparaEmergencia lampara = Cerca<LamparaEmergencia>(new Vector3(-27f, 0f, -1f));
        Vector3 pl = lampara != null ? lampara.transform.position : new Vector3(-27f, 0f, -1f);
        Ubicar(Accesible(pl + new Vector3(3.2f, 0f, 0f)), 270f, 6f);
        Linterna(true);
        yield return Esperar(0.3f);
        StartCoroutine(Fundir(0f, 0.5f));
        if (lampara != null)
        {
            yield return Caminar(pl, 1.6f, parar: 1.7f, limite: 6f);
            Apuntar(pl + Vector3.up * 1.2f);
            Rotulo("Enciende las lámparas", "Se quedan prendidas... y el Velador ronda las salas con luz.", 6f);
            yield return Esperar(1.1f);
            lampara.Interact(_motor.gameObject);
            yield return Esperar(3.4f);
        }
    }

    // ------------------------------------------------------------------ Poolrooms

    IEnumerator Poolrooms()
    {
        RunProgress.Ensure().Clear();
        yield return Cargar("Level_Poolrooms");
        Ubicar(new Vector3(0f, 0.5f, -34f), 0f, 3f);
        yield return Mostrar(new Tarjeta { sobre = "EDIFICIO 5  ·  POOLROOMS", titulo = "La Araña", velo = 0.86f,
            cuerpo = "Bajo el campus hay un complejo de albercas. La Araña camina por lo seco, las paredes y el techo, pero jamás entra al agua. Gira las 3 válvulas para abrir la esclusa.",
            pie = "Nivel de " + Diego }, 6.5f, true);

        Rotulo("Las Poolrooms", "Cisternas y albercas bajo el campus.", 5f);
        PoolSpiderBoss arana = FindAnyObjectByType<PoolSpiderBoss>();
        if (arana != null)
            arana.transform.position = new Vector3(-28f, 4.08f, -30f);    // lejos mientras camina
        yield return Caminar(new Vector3(0f, 0.5f, -24.5f), 2.2f);
        Fijar(0f, -8f, 3f);
        yield return Esperar(0.6f);
        // aparece en el techo, frente a Elías, y baja a lo seco por él
        if (arana != null)
            arana.transform.position = new Vector3(0f, 4.08f, -13.5f);
        Seguir(arana != null ? arana.transform : null, 0f, 3.5f);
        Ficha("La Araña", "Camina por el techo y las paredes, y baja a lo seco por ti. Al agua no te sigue.", 5.5f);
        Coroutine atras = StartCoroutine(Caminar(new Vector3(0f, 0.5f, -29f), 0.9f, mirarCamino: false));
        yield return Esperar(2.6f);

        yield return Fundir(1f, 0.35f);
        if (atras != null) StopCoroutine(atras);
        _motor.Guion = Vector3.zero;
        if (arana != null)
            arana.transform.position = new Vector3(-28f, 4.08f, -30f);
        Seguir(null);
        PoolValve valvula = Cerca<PoolValve>(new Vector3(28f, 0.5f, 16f));
        Vector3 pv = valvula != null ? valvula.transform.position : new Vector3(28f, 0.5f, 16f);
        Ubicar(Accesible(pv + new Vector3(-3.5f, 0f, 0f)), 90f, 4f);
        yield return Esperar(0.3f);
        StartCoroutine(Fundir(0f, 0.5f));
        if (valvula != null)
        {
            yield return Caminar(pv, 1.8f, parar: 1.2f);
            Apuntar(pv + Vector3.up * 0.8f);
            Rotulo("Gira las 3 válvulas", "Abren la esclusa de la salida... y la Araña las oye desde lejos.", 6f);
            yield return Esperar(1.0f);
            valvula.Interact(_motor.gameObject);
            yield return Esperar(3.6f);
        }
    }

    // ------------------------------------------------------------------ el final

    IEnumerator Final()
    {
        RunProgress progreso = RunProgress.Ensure();
        progreso.Clear();
        foreach (Campana.Edificio e in Campana.Edificios)
            progreso.Terminados.Add(e.id);
        yield return Cargar("Level_03");
        Ubicar(new Vector3(14.6f, 0.1f, 21.6f), 230f, 8f);
        yield return Mostrar(new Tarjeta { sobre = "EL FINAL", titulo = "El portón", velo = 0.86f,
            cuerpo = $"Con los {Campana.Total} edificios evacuados, mete el fusible en el gabinete eléctrico y cruza el portón del campus.",
            pie = "La explanada, al final de la campaña" }, 5f, true);

        ItemPickup fusible = null;
        foreach (ItemPickup p in FindObjectsByType<ItemPickup>())
            if (p.Item != null && p.Item.name.Contains("Fuse") && (fusible == null || Distancia(p.transform) < Distancia(fusible.transform)))
                fusible = p;
        if (fusible != null)
        {
            Apuntar(fusible.transform.position);
            yield return Caminar(fusible.transform.position, 1.6f, parar: 1.0f);
            Apuntar(fusible.transform.position, 6f);
            Rotulo($"{Campana.Total} de {Campana.Total} edificios evacuados", "Falta la corriente: el fusible va en el gabinete.", 5f);
            yield return Esperar(0.9f);
            fusible.Interact(_motor.gameObject);
            yield return Esperar(1.6f);
        }

        ElectricalPanel gabinete = FindAnyObjectByType<ElectricalPanel>();
        if (gabinete != null)
        {
            yield return Fundir(1f, 0.45f);
            Vector3 pg = gabinete.transform.position;
            Ubicar(Accesible(pg + new Vector3(0f, 0f, -2.4f)), 0f, 6f);
            yield return Esperar(0.3f);
            StartCoroutine(Fundir(0f, 0.5f));
            Apuntar(pg + Vector3.up * 0.6f);
            yield return Esperar(1.2f);
            gabinete.Interact(_motor.gameObject);
            Rotulo("El portón tiene corriente", "Su motor hace ruido mientras abre.", 4.5f);
            yield return Esperar(3.2f);
        }

        ExitGate porton = FindAnyObjectByType<ExitGate>();
        ExitWinTrigger meta = FindAnyObjectByType<ExitWinTrigger>();
        if (porton != null && meta != null)
        {
            yield return Fundir(1f, 0.45f);
            Vector3 pm = meta.transform.position;
            Vector3 pp = porton.transform.position;
            Vector3 afuera = pm - pp;
            afuera.y = 0f;
            if (afuera.sqrMagnitude < 0.01f) afuera = Vector3.left;
            afuera.Normalize();
            Vector3 inicio = Accesible(new Vector3(pp.x, pp.y, pp.z) - afuera * 6f);
            Ubicar(inicio, Quaternion.LookRotation(afuera).eulerAngles.y, 2f);
            yield return Esperar(0.3f);
            StartCoroutine(Fundir(0f, 0.5f));
            Rotulo("Escapa", "Cruza el portón en cuanto abra.", 5f);
            yield return EsperarHasta(() => !porton.IsOpening, 9f);
            // el portón no está en la NavMesh (el camino lo rodea): se cruza en línea recta
            yield return CaminarRecto(new Vector3(pp.x, inicio.y, pm.z) + afuera * 2.5f, 4.4f, true, 6f);
            yield return Esperar(5f);
        }
    }

    IEnumerator Creditos()
    {
        yield return Mostrar(new Tarjeta { tipo = TipoTarjeta.Creditos, velo = 1f, sobre = "TURNO NOCTURNO: UTEZ",
            nombres = Equipo, pie = "Descárgalo gratis para Windows:  " + Pagina }, 10f);
        yield return Fundir(1f, 1f);
    }

    // ================================================================== el jugador

    PlayerMotor _motor;
    PlayerLook _look;
    Transform _cam;
    CharacterController _cc;
    PlayerHideController _escondite;
    FlashlightController _linterna;
    Interactor _interactor;

    float _yaw, _pitch, _yawAct, _pitchAct;
    float _suavidad = 4f;
    Transform _seguir;
    float _seguirAlto;
    bool _mirandoFijo;

    void TomarJugador()
    {
        _motor = FindAnyObjectByType<PlayerMotor>();
        if (_motor == null)
            return;
        _look = _motor.GetComponent<PlayerLook>();
        _cc = _motor.GetComponent<CharacterController>();
        _escondite = _motor.GetComponent<PlayerHideController>();
        _linterna = _motor.GetComponentInChildren<FlashlightController>(true);
        _interactor = _motor.GetComponentInChildren<Interactor>(true);
        Camera cam = _motor.GetComponentInChildren<Camera>();
        _cam = cam != null ? cam.transform : null;
        if (_look != null)
            _look.enabled = false;
        _motor.Guion = Vector3.zero;
        _motor.GuionCorriendo = false;
        _motor.GuionAgachado = false;
        _yaw = _yawAct = _motor.transform.eulerAngles.y;
        _pitch = _pitchAct = 4f;
        _seguir = null;
        _mirandoFijo = false;

        // los consejos del tutorial taparían los rótulos
        TutorialInicial tutorial = FindAnyObjectByType<TutorialInicial>();
        if (tutorial != null)
            tutorial.enabled = false;
        QuitarLetrero();
        Linterna(true);

        // el audio del juego tiene que oírse en una bocina de salón (VolumenPresentacion)
        foreach (AudioListener oido in FindObjectsByType<AudioListener>())
            if (oido.GetComponent<VolumenPresentacion>() == null)
                oido.gameObject.AddComponent<VolumenPresentacion>();
    }

    /// <summary>El letrero "Nivel 1 — Docencia 4" del HUD: la tarjeta ya lo dice.</summary>
    static void QuitarLetrero()
    {
        GameplayHud hud = FindAnyObjectByType<GameplayHud>();
        if (hud != null)
            hud.ShowFeedback("", 0f);
    }

    void Soltar()
    {
        if (_motor != null)
        {
            _motor.Guion = null;
            _motor.GuionAgachado = false;
            _motor.GuionCorriendo = false;
        }
        if (_look != null)
            _look.enabled = true;
    }

    void Linterna(bool encendida)
    {
        if (_linterna == null)
            return;
        if (!_linterna.Equipped)
            _linterna.SetEquipped(true);
        _linterna.SetBattery(_linterna.MaxBattery);
        if (_linterna.IsOn != encendida)
            _linterna.Toggle();
    }

    /// <summary>Pone al jugador en un punto (de pie, mirando a yaw).</summary>
    void Ubicar(Vector3 p, float yaw, float pitch = 4f)
    {
        if (_motor == null)
            return;
        if (NavMesh.SamplePosition(p, out NavMeshHit h, 3f, NavMesh.AllAreas))
            p = h.position;
        if (_cc != null) _cc.enabled = false;
        _motor.transform.SetPositionAndRotation(p + Vector3.up * 0.05f, Quaternion.Euler(0f, yaw, 0f));
        if (_cc != null) _cc.enabled = true;
        Physics.SyncTransforms();
        _yaw = _yawAct = yaw;
        _pitch = _pitchAct = pitch;
        _seguir = null;
        _mirandoFijo = false;
    }

    static Vector3 Accesible(Vector3 p)
    {
        return NavMesh.SamplePosition(p, out NavMeshHit h, 4f, NavMesh.AllAreas) ? h.position : p;
    }

    void Apuntar(Vector3 punto, float suavidad = 4f)
    {
        if (_cam == null)
            return;
        _seguir = null;
        Vector3 d = punto - _cam.position;
        Vector3 plano = new Vector3(d.x, 0f, d.z);
        if (plano.sqrMagnitude > 1e-4f)
            _yaw = Quaternion.LookRotation(plano).eulerAngles.y;
        _pitch = Mathf.Clamp(-Mathf.Atan2(d.y, plano.magnitude) * Mathf.Rad2Deg, -55f, 60f);
        _suavidad = suavidad;
        _mirandoFijo = true;
    }

    /// <summary>Mira (y sigue) a algo que se mueve; null = vuelve a mirar el camino.</summary>
    void Seguir(Transform t, float alto = 1.4f, float suavidad = 4f)
    {
        _seguir = t;
        _seguirAlto = alto;
        _suavidad = suavidad;
        _mirandoFijo = t != null;
    }

    /// <summary>Mira hacia un rumbo fijo (yaw), sin seguir el camino.</summary>
    void Fijar(float yaw, float pitch, float suavidad = 4f)
    {
        _seguir = null;
        _yaw = yaw;
        _pitch = pitch;
        _suavidad = suavidad;
        _mirandoFijo = true;
    }

    void LateUpdate()
    {
        if (_motor == null || _cam == null)
            return;
        if (_escondite != null && _escondite.IsHidden)
            return;
        if (_look != null && _look.enabled)
            _look.enabled = false;

        if (_seguir != null)
        {
            Vector3 d = _seguir.position + Vector3.up * _seguirAlto - _cam.position;
            Vector3 plano = new Vector3(d.x, 0f, d.z);
            if (plano.sqrMagnitude > 1e-4f)
                _yaw = Quaternion.LookRotation(plano).eulerAngles.y;
            _pitch = Mathf.Clamp(-Mathf.Atan2(d.y, plano.magnitude) * Mathf.Rad2Deg, -55f, 60f);
        }

        float k = 1f - Mathf.Exp(-Dt * _suavidad);
        _yawAct = Mathf.LerpAngle(_yawAct, _yaw, k);
        _pitchAct = Mathf.Lerp(_pitchAct, _pitch, k);
        _motor.transform.rotation = Quaternion.Euler(0f, _yawAct, 0f);
        _cam.localRotation = Quaternion.Euler(_pitchAct, 0f, 0f);
    }

    /// <summary>
    /// Camina hasta un punto por la NavMesh (escaleras y puertas incluidas) con el PlayerMotor:
    /// suenan los pasos, se mueven las manos y el monstruo lo oye como siempre.
    /// </summary>
    IEnumerator Caminar(Vector3 destino, float velocidad, bool correr = false, float parar = 0.25f,
                        bool mirarCamino = true, float limite = 14f)
    {
        if (_motor == null)
            yield break;
        if (!NavMesh.SamplePosition(_motor.transform.position, out NavMeshHit a, 3f, NavMesh.AllAreas)
            || !NavMesh.SamplePosition(destino, out NavMeshHit b, 3f, NavMesh.AllAreas))
        {
            Debug.LogWarning($"[Presentacion] Sin NavMesh para caminar de {_motor.transform.position} a {destino}.");
            yield break;
        }
        var camino = new NavMeshPath();
        if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, camino) || camino.corners.Length < 2)
        {
            Debug.LogWarning($"[Presentacion] Sin camino a {destino} ({camino.status}).");
            yield break;
        }

        Vector3[] c = camino.corners;
        if (mirarCamino)
        {
            _mirandoFijo = false;
            _seguir = null;
            _suavidad = 3.5f;
        }
        _motor.GuionCorriendo = correr;
        int i = 1;
        float fin = _reloj + limite;
        float mejor = float.MaxValue;
        int esquina = -1;
        float quieto = _reloj;

        while (i < c.Length && _reloj < fin)
        {
            Vector3 p = _motor.transform.position;
            Vector3 d = c[i] - p;
            d.y = 0f;
            bool ultimo = i == c.Length - 1;
            float umbral = ultimo ? Mathf.Max(parar, 0.12f) : 0.4f;
            if (d.magnitude < umbral)
            {
                i++;
                continue;
            }

            float v = velocidad;
            if (ultimo)
                v = Mathf.Min(velocidad, Mathf.Max(0.7f, (d.magnitude - parar) * 2.2f));
            _motor.Guion = d.normalized * v;

            if (!_mirandoFijo)
            {
                Vector3 adelante = PuntoAdelante(c, i, p, 2.6f) - p;
                Vector3 plano = new Vector3(adelante.x, 0f, adelante.z);
                if (plano.sqrMagnitude > 0.05f)
                    _yaw = Quaternion.LookRotation(plano).eulerAngles.y;
                float subida = -Mathf.Atan2(adelante.y, Mathf.Max(0.5f, plano.magnitude)) * Mathf.Rad2Deg;
                _pitch = Mathf.Clamp(4f + subida * 0.6f, -20f, 25f);
            }
            AbrirPuertas(d.normalized);

            // avanza si se acerca a la esquina (deslizarse junto a una mesa no cuenta)
            if (esquina != i)
            {
                esquina = i;
                mejor = float.MaxValue;
                quieto = _reloj;
            }
            if (d.magnitude < mejor - 0.08f)
            {
                mejor = d.magnitude;
                quieto = _reloj;
            }
            else if (_reloj - quieto > 1.6f)
            {
                // atorado (un mueble que no está en la NavMesh). En el último tramo ya está
                // cerca: se queda ahí. Antes, se brinca a la esquina, pero solo si está a la misma
                // altura (no subirse a una mesa ni caer de un piso a otro).
                if (ultimo || Mathf.Abs(c[i].y - p.y) > 0.4f)
                {
                    Debug.LogWarning($"[Presentacion] Atorado cerca de {p}: se queda ahí.");
                    break;
                }
                Debug.LogWarning($"[Presentacion] Atorado cerca de {p}: paso a {c[i]}.");
                Mover(c[i]);
                i++;
                quieto = _reloj;
            }
            else if (_reloj - quieto > 0.5f)
            {
                if (ultimo)
                    break;       // ya llegó hasta donde se puede (una mesa enfrente)
                // de lado, para despegarse de la orilla
                Vector3 lado = Vector3.Cross(Vector3.up, d.normalized) * ((int)(_reloj * 2f) % 2 == 0 ? 1f : -1f);
                _motor.Guion = (d.normalized * 0.4f + lado) * velocidad;
            }
            yield return null;
        }

        _motor.Guion = Vector3.zero;
        _motor.GuionCorriendo = false;
    }

    /// <summary>Camina derecho a un punto, sin NavMesh (para cruzar el portón).</summary>
    IEnumerator CaminarRecto(Vector3 destino, float velocidad, bool correr, float limite)
    {
        if (_motor == null)
            yield break;
        _motor.GuionCorriendo = correr;
        float fin = _reloj + limite;
        while (_reloj < fin)
        {
            Vector3 d = destino - _motor.transform.position;
            d.y = 0f;
            if (d.magnitude < 0.3f)
                break;
            _motor.Guion = d.normalized * velocidad;
            yield return null;
        }
        _motor.Guion = Vector3.zero;
        _motor.GuionCorriendo = false;
    }

    void Mover(Vector3 p)
    {
        if (_cc != null) _cc.enabled = false;
        _motor.transform.position = p + Vector3.up * 0.05f;
        if (_cc != null) _cc.enabled = true;
        Physics.SyncTransforms();
    }

    static Vector3 PuntoAdelante(Vector3[] c, int i, Vector3 desde, float distancia)
    {
        Vector3 a = desde;
        for (int k = i; k < c.Length; k++)
        {
            float tramo = Vector3.Distance(a, c[k]);
            if (tramo >= distancia)
                return a + (c[k] - a).normalized * distancia;
            distancia -= tramo;
            a = c[k];
        }
        return c[c.Length - 1];
    }

    float _siguientePuerta;

    void AbrirPuertas(Vector3 rumbo)
    {
        if (_reloj < _siguientePuerta)
            return;
        _siguientePuerta = _reloj + 0.15f;
        Vector3 p = _motor.transform.position;
        foreach (PuertaSala puerta in FindObjectsByType<PuertaSala>())
        {
            if (puerta.Abierta || !puerta.CanInteract(_motor.gameObject))
                continue;
            Vector3 d = puerta.transform.position - p;
            if (Mathf.Abs(d.y) > 1.6f)
                continue;
            d.y = 0f;
            if (d.magnitude < 2.3f && Vector3.Dot(d.normalized, rumbo) > 0.1f)
                puerta.Interact(_motor.gameObject);
        }
    }

    IEnumerator Esconderse(HideSpot casillero, float segundos)
    {
        if (_escondite == null)
            yield break;
        _motor.Guion = Vector3.zero;
        Apuntar(casillero.transform.position + Vector3.up * 1.2f);
        yield return Esperar(0.6f);
        _escondite.EnterHide(casillero);
        if (_interactor != null) _interactor.SetShowPrompt(false);
        yield return Esperar(segundos);
        _escondite.ExitHide();
        if (_interactor != null) _interactor.SetShowPrompt(true);
        yield return null;
        _yaw = _yawAct = _motor.transform.eulerAngles.y;
        _pitch = _pitchAct = 4f;
        _mirandoFijo = false;
    }

    void Mapa(bool abierto)
    {
        MapaNivel mapa = FindAnyObjectByType<MapaNivel>();
        if (mapa != null && MapaNivel.Abierto != abierto)
            mapa.Alternar();
    }

    // ------------------------------------------------------------------ el mundo

    float Distancia(Transform t) => _motor != null && t != null ? Vector3.Distance(_motor.transform.position, t.position) : 999f;

    static T Cerca<T>(Vector3 p) where T : Component
    {
        T mejor = null;
        float dmin = float.MaxValue;
        foreach (T x in FindObjectsByType<T>())
        {
            float d = (x.transform.position - p).sqrMagnitude;
            if (d < dmin)
            {
                dmin = d;
                mejor = x;
            }
        }
        return mejor;
    }

    static CedimEstacion EstacionLlamada(string nombre)
    {
        foreach (CedimEstacion e in FindObjectsByType<CedimEstacion>())
            if (e.name == nombre)
                return e;
        return null;
    }

    static BuildingPortalDoor PuertaDe(string id)
    {
        foreach (BuildingPortalDoor p in FindObjectsByType<BuildingPortalDoor>())
            if (p.Edificio != null && p.Edificio.id == id)
                return p;
        return null;
    }

    /// <summary>Lleva al Espectro (EnemyBrain) a un punto de su NavMesh.</summary>
    static void Monstruo(Vector3 p)
    {
        EnemyBrain e = FindAnyObjectByType<EnemyBrain>();
        if (e == null)
            return;
        NavMeshAgent agente = e.GetComponent<NavMeshAgent>();
        if (agente != null && agente.isActiveAndEnabled && NavMesh.SamplePosition(p, out NavMeshHit h, 3f, NavMesh.AllAreas))
        {
            agente.Warp(h.position);
            agente.ResetPath();
        }
    }

    IEnumerator Cargar(string escena)
    {
        if (_negro < 0.99f)
            yield return Fundir(1f, 0.6f);
        _rotuloHasta = 0f;
        Soltar();
        _motor = null;
        Time.timeScale = 1f;
        SceneManager.LoadScene(escena);
        yield return null;
        float limite = _reloj + 8f;
        while (_reloj < limite && (SceneManager.GetActiveScene().name != escena || FindAnyObjectByType<PlayerMotor>() == null))
            yield return null;
        yield return null;
        TomarJugador();
        yield return Esperar(0.9f);      // las salas que se cargan por partes, el bootstrap
        QuitarLetrero();
    }

    // ================================================================== tiempo

    float _reloj;

    // al grabar, Recorder fija el paso (captureDeltaTime): el guion va al ritmo del video
    static float Dt => Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Mathf.Min(Time.unscaledDeltaTime, 0.1f);

    IEnumerator Esperar(float segundos)
    {
        float fin = _reloj + segundos;
        while (_reloj < fin)
            yield return null;
    }

    IEnumerator EsperarHasta(Func<bool> listo, float maximo)
    {
        float fin = _reloj + maximo;
        while (_reloj < fin && !listo())
            yield return null;
    }

    /// <summary>Gira despacio por varios rumbos (para que el fondo de las tarjetas no esté quieto).</summary>
    IEnumerator Barrido(float[] rumbos, float segundos)
    {
        float cada = segundos / rumbos.Length;
        foreach (float r in rumbos)
        {
            Fijar(r, 3f, 0.8f);
            yield return Esperar(cada);
        }
    }

    void Update()
    {
        float dt = Dt;
        _reloj += dt;

        _negro = Mathf.MoveTowards(_negro, _negroMeta, _negroVel * dt);
        float metaTarjeta = _tarjeta != null && _tarjetaVisible ? 1f : 0f;
        _aTarjeta = Mathf.MoveTowards(_aTarjeta, metaTarjeta, dt / 0.55f);
        if (_aTarjeta <= 0f && !_tarjetaVisible)
            _tarjeta = null;
        float metaRotulo = _reloj < _rotuloHasta ? 1f : 0f;
        _aRotulo = Mathf.MoveTowards(_aRotulo, metaRotulo, dt / 0.4f);

        // el juego se tiene que oír: volumen general al 100 % (se regresa al salir)
        AudioListener.volume = 1f;

        // la batería no se acaba en el video
        if (_linterna != null && _linterna.CurrentBattery < _linterna.MaxBattery * 0.2f)
            _linterna.SetBattery(_linterna.MaxBattery);
    }

    // ================================================================== lo que se dibuja

    enum TipoTarjeta { Texto, Titulo, Equipo, Controles, Creditos }

    class Tarjeta
    {
        public TipoTarjeta tipo = TipoTarjeta.Texto;
        public string sobre, titulo, subtitulo, cuerpo, pie;
        public string[] nombres;
        public float velo = 0.86f;
        public bool soloSobre;
    }

    float _negro = 1f, _negroMeta = 1f, _negroVel = 1f;
    Tarjeta _tarjeta;
    bool _tarjetaVisible;
    float _aTarjeta;
    string _rotTitulo, _rotTexto;
    bool _rotEnemigo;
    float _rotuloHasta, _aRotulo;

    IEnumerator Fundir(float meta, float segundos)
    {
        _negroMeta = meta;
        _negroVel = 1f / Mathf.Max(0.01f, segundos);
        while (!Mathf.Approximately(_negro, meta))
            yield return null;
    }

    /// <summary>Muestra una tarjeta y espera. Con desdeNegro, la tarjeta sale mientras se aclara el negro.</summary>
    IEnumerator Mostrar(Tarjeta t, float segundos, bool desdeNegro = false)
    {
        _tarjeta = t;
        _tarjetaVisible = true;
        _aTarjeta = 0f;
        if (desdeNegro)
            StartCoroutine(Fundir(0f, 0.8f));
        yield return Esperar(segundos);
        _tarjetaVisible = false;
        yield return Esperar(0.55f);
    }

    void Rotulo(string titulo, string texto, float segundos) => Rotulo(titulo, texto, segundos, false);

    /// <summary>La ficha de un enemigo: "ENEMIGO", su nombre grande y cómo caza.</summary>
    void Ficha(string nombre, string texto, float segundos) => Rotulo(nombre, texto, segundos, true);

    void Rotulo(string titulo, string texto, float segundos, bool enemigo)
    {
        if (_aRotulo > 0.01f && (titulo != _rotTitulo || texto != _rotTexto))
            _aRotulo = 0f;
        _rotTitulo = titulo;
        _rotTexto = texto;
        _rotEnemigo = enemigo;
        _rotuloHasta = _reloj + segundos;
    }

    GUIStyle _sEnemigo, _sSobre, _sTituloGrande, _sUtez, _sTitulo, _sCuerpo, _sPie, _sNombre, _sRotTitulo, _sRotTexto, _sTecla, _sAccion;

    void Estilos()
    {
        if (_sSobre != null)
            return;
        TemaUI.Usar();
        GUIStyle b = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = false, clipping = TextClipping.Overflow };
        b.normal.textColor = TemaUI.Hueso;
        _sSobre = new GUIStyle(b) { font = TemaUI.FuenteFuerte, fontSize = 28 };
        _sSobre.normal.textColor = TemaUI.Fluorescente;
        _sTituloGrande = new GUIStyle(b) { font = TemaUI.FuenteTitulo, fontSize = 150, alignment = TextAnchor.MiddleCenter };
        _sUtez = new GUIStyle(b) { font = TemaUI.FuenteFuerte, fontSize = 64, alignment = TextAnchor.MiddleCenter };
        _sUtez.normal.textColor = TemaUI.Fluorescente;
        _sTitulo = new GUIStyle(b) { font = TemaUI.FuenteTitulo, fontSize = 92 };
        _sCuerpo = new GUIStyle(b) { font = TemaUI.FuenteCuerpo, fontSize = 40, wordWrap = true };
        _sPie = new GUIStyle(b) { font = TemaUI.FuenteFuerte, fontSize = 30 };
        _sPie.normal.textColor = TemaUI.HuesoTenue;
        _sNombre = new GUIStyle(b) { font = TemaUI.FuenteFuerte, fontSize = 50, alignment = TextAnchor.MiddleCenter };
        _sRotTitulo = new GUIStyle(b) { font = TemaUI.FuenteFuerte, fontSize = 30 };
        _sEnemigo = new GUIStyle(b) { font = TemaUI.FuenteTitulo, fontSize = 62 };
        _sRotTitulo.normal.textColor = TemaUI.Fluorescente;
        _sRotTexto = new GUIStyle(b) { font = TemaUI.FuenteCuerpo, fontSize = 38, wordWrap = true };
        _sTecla = new GUIStyle(TemaUI.Tecla) { fontSize = 26, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(10, 10, 2, 2) };
        _sAccion = new GUIStyle(b) { font = TemaUI.FuenteCuerpo, fontSize = 36, alignment = TextAnchor.MiddleLeft };
    }

    void OnGUI()
    {
        if (!Activa)
            return;
        GUI.depth = -300;
        Estilos();
        Color antes = GUI.color;

        float ancho = TemaUI.Escalar(out float alto);
        if (_aRotulo > 0.001f && !string.IsNullOrEmpty(_rotTitulo))
            DibujarRotulo(ancho, alto, Suave(_aRotulo));
        TemaUI.SinEscala();

        if (_tarjeta != null && _aTarjeta > 0.001f)
        {
            float a = Suave(_aTarjeta);
            if (_tarjeta.velo > 0f)
                TemaUI.Velo(new Color(0.008f, 0.008f, 0.012f, _tarjeta.velo * a));
            ancho = TemaUI.Escalar(out alto);
            GUI.color = new Color(1f, 1f, 1f, a);
            DibujarTarjeta(_tarjeta, ancho, alto);
            GUI.color = antes;
            TemaUI.SinEscala();
        }

        if (_negro > 0.001f)
            TemaUI.Velo(new Color(0f, 0f, 0f, _negro));
        GUI.color = antes;
    }

    static float Suave(float t) => t * t * (3f - 2f * t);

    void DibujarRotulo(float ancho, float alto, float a)
    {
        float anchoTexto = 1000f;
        float hTexto = _sRotTexto.CalcHeight(new GUIContent(_rotTexto), anchoTexto);
        float wTexto = Mathf.Min(anchoTexto, _sRotTexto.CalcSize(new GUIContent(_rotTexto)).x);
        float wTitulo = _rotEnemigo
            ? _sEnemigo.CalcSize(new GUIContent(_rotTitulo)).x
            : _sRotTitulo.CalcSize(new GUIContent(_rotTitulo.ToUpperInvariant())).x;
        float alto0 = _rotEnemigo ? 116f : 52f;      // lo que ocupa el encabezado
        float w = Mathf.Max(wTexto, wTitulo) + 70f;
        float h = alto0 + hTexto + 26f;
        float x = 70f;
        float y = alto - 90f - h;
        float desliz = (1f - a) * -24f;

        Color antes = GUI.color;
        GUI.color = new Color(0.01f, 0.01f, 0.015f, 0.72f * a);
        GUI.DrawTexture(new Rect(x + desliz, y, w, h), Texture2D.whiteTexture);
        GUI.color = new Color(TemaUI.VinoClaro.r, TemaUI.VinoClaro.g, TemaUI.VinoClaro.b, a);
        GUI.DrawTexture(new Rect(x + desliz, y, 5f, h), Texture2D.whiteTexture);
        GUI.color = new Color(1f, 1f, 1f, a);
        if (_rotEnemigo)
        {
            GUI.Label(new Rect(x + 32f + desliz, y + 14f, w, 36f), "ENEMIGO", _sRotTitulo);
            TemaUI.ConSombra(new Rect(x + 30f + desliz, y + 40f, w, 76f), _rotTitulo, _sEnemigo, a);
        }
        else
            GUI.Label(new Rect(x + 32f + desliz, y + 16f, w, 40f), _rotTitulo.ToUpperInvariant(), _sRotTitulo);
        TemaUI.ConSombra(new Rect(x + 32f + desliz, y + alto0 + 2f, anchoTexto, hTexto + 4f), _rotTexto, _sRotTexto, a);
        GUI.color = antes;
    }

    void DibujarTarjeta(Tarjeta t, float ancho, float alto)
    {
        switch (t.tipo)
        {
            case TipoTarjeta.Titulo:
            {
                float cy = alto * 0.45f;
                TemaUI.ConSombra(new Rect(0f, cy - 120f, ancho, 170f), "TURNO NOCTURNO", _sTituloGrande);
                TemaUI.ConSombra(new Rect(0f, cy + 40f, ancho, 80f), "U   T   E   Z", _sUtez);
                TemaUI.Raya(ancho * 0.5f - 160f, cy + 132f, 320f);
                if (!string.IsNullOrEmpty(t.subtitulo))
                {
                    var s = new GUIStyle(_sCuerpo) { alignment = TextAnchor.UpperCenter, wordWrap = false };
                    s.normal.textColor = TemaUI.HuesoTenue;
                    TemaUI.ConSombra(new Rect(0f, cy + 156f, ancho, 60f), t.subtitulo, s);
                }
                return;
            }
            case TipoTarjeta.Equipo:
            case TipoTarjeta.Creditos:
            {
                bool creditos = t.tipo == TipoTarjeta.Creditos;
                float y = alto * (creditos ? 0.17f : 0.24f);
                var sobre = new GUIStyle(_sSobre) { alignment = TextAnchor.MiddleCenter };
                if (creditos)
                {
                    var tit = new GUIStyle(_sTitulo) { alignment = TextAnchor.MiddleCenter };
                    TemaUI.ConSombra(new Rect(0f, y, ancho, 110f), "Turno Nocturno: UTEZ", tit);
                    TemaUI.Raya(ancho * 0.5f - 160f, y + 122f, 320f);
                    y += 160f;
                    TemaUI.ConSombra(new Rect(0f, y, ancho, 40f), "UN JUEGO DE", sobre);
                }
                else
                {
                    TemaUI.ConSombra(new Rect(0f, y, ancho, 40f), t.sobre, sobre);
                    TemaUI.Raya(ancho * 0.5f - 160f, y + 52f, 320f);
                }
                y += 80f;
                string[] n = t.nombres ?? Array.Empty<string>();
                int filas = (n.Length + 1) / 2;
                float col = Mathf.Min(760f, ancho * 0.42f);
                for (int i = 0; i < n.Length; i++)
                {
                    int fila = i / 2, lado = i % 2;
                    float x = ancho * 0.5f + (lado == 0 ? -col : 0f);
                    TemaUI.ConSombra(new Rect(x, y + fila * 86f, col, 70f), n[i], _sNombre);
                }
                y += filas * 86f + 50f;
                if (!string.IsNullOrEmpty(t.pie))
                {
                    var pie = new GUIStyle(_sPie) { alignment = TextAnchor.MiddleCenter };
                    TemaUI.ConSombra(new Rect(0f, y, ancho, 44f), t.pie, pie);
                }
                if (creditos)
                {
                    var gracias = new GUIStyle(_sCuerpo) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
                    gracias.normal.textColor = TemaUI.HuesoTenue;
                    TemaUI.ConSombra(new Rect(0f, y + 64f, ancho, 50f), "UTEZ  ·  Hecho en Unity 6  ·  2026  ·  Gracias por ver", gracias);
                }
                return;
            }
        }

        // texto (y controles): un bloque a la izquierda, con sombra lateral
        if (t.velo > 0f)
            TemaUI.SombraLateral(ancho * 0.75f, alto, 0.6f);
        float bx = Mathf.Max(110f, ancho * 0.1f);
        float bw = Mathf.Min(1100f, ancho * 0.62f);

        if (t.soloSobre)
        {
            var s = new GUIStyle(_sSobre) { alignment = TextAnchor.MiddleCenter, fontSize = 34 };
            TemaUI.ConSombra(new Rect(0f, alto * 0.78f, ancho, 50f), t.sobre, s);
            return;
        }

        float yy = t.tipo == TipoTarjeta.Controles ? alto * 0.16f : alto * 0.27f;
        if (!string.IsNullOrEmpty(t.sobre))
        {
            TemaUI.ConSombra(new Rect(bx, yy, bw, 40f), t.sobre, _sSobre);
            yy += 46f;
        }
        if (!string.IsNullOrEmpty(t.titulo))
        {
            TemaUI.ConSombra(new Rect(bx, yy, bw, 110f), t.titulo, _sTitulo);
            yy += 118f;
            TemaUI.Raya(bx, yy, 260f);
            yy += 34f;
        }
        if (!string.IsNullOrEmpty(t.cuerpo))
        {
            float h = _sCuerpo.CalcHeight(new GUIContent(t.cuerpo), bw);
            TemaUI.ConSombra(new Rect(bx, yy, bw, h + 6f), t.cuerpo, _sCuerpo);
            yy += h + 34f;
        }
        if (t.tipo == TipoTarjeta.Controles)
        {
            yy += 6f;
            string[,] teclas =
            {
                { "W A S D", "Moverte" }, { "Shift", "Correr" }, { "Ctrl", "Agacharte" },
                { "E", "Usar, recoger y esconderte" }, { "F", "Linterna" },
                { "Clic der.", "Lanzar algo para distraer" }, { "Tab", "Inventario" }, { "M", "Mapa" },
                { "Esc", "Pausa" }, { "F3", "Ver los FPS" },
            };
            int n = teclas.GetLength(0);
            float colAncho = 560f;
            for (int i = 0; i < n; i++)
            {
                int fila = i % 5, lado = i / 5;
                float x = bx + lado * colAncho;
                float y = yy + fila * 64f;
                Vector2 tam = _sTecla.CalcSize(new GUIContent(teclas[i, 0]));
                float wTecla = Mathf.Max(52f, tam.x + 8f);
                GUI.Label(new Rect(x, y, wTecla, 46f), teclas[i, 0], _sTecla);
                TemaUI.ConSombra(new Rect(x + wTecla + 18f, y - 2f, colAncho - wTecla - 30f, 50f), teclas[i, 1], _sAccion);
            }
            yy += 5 * 64f + 24f;
        }
        if (!string.IsNullOrEmpty(t.pie))
            TemaUI.ConSombra(new Rect(bx, yy, bw, 44f), t.pie, _sPie);
    }
}
