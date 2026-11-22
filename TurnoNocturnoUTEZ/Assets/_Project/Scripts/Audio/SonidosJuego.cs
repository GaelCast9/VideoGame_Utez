using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Fase 7.3 — El sonido del juego (2026-09-18, ronda 7).
///
/// Se crea solo al cargar cualquier escena y dura toda la partida. Oye lo que ya pasa en el
/// juego (casi sin tocar los scripts de juego) y pone el sonido que va con cada cosa, con los
/// clips del BancoSonidos (Kenney + Mixkit, ver 05-arte/audio/CREDITOS.md):
///   · NoiseBus (el mismo aviso de ruido que oye la IA): pasos del jugador (caminar, correr,
///     agachado), puertas que abren/cierran/están cerradas (con llave se oye la cerradura; si
///     la abre el monstruo persiguiéndote, portazo), panel eléctrico, portón,
///   · casilleros (entrar y salir), linterna (clic, batería), lanzar, recoger, cambiar de
///     objeto, abrir y cerrar el inventario,
///   · la interfaz: clic de los menús, casillas y barra del inventario, "no se pudo" y
///     objetivo cumplido (Tick/Cambiar/Soltar/Error/Confirmar, llamadas de una línea),
///   · el cuerpo: el latido sube de ritmo con el miedo (monstruo cerca o persiguiendo) y la
///     respiración se agita cuando se acaba la estamina,
///   · el edificio: una cama de ambiente y viento que no para, sustos sueltos lejos (crujidos,
///     golpes en una puerta, llaves que caen), goteo, zumbido de las lámparas cercanas y del
///     panel eléctrico,
///   · la persecución: golpe de susto al empezar, música de persecución mientras dura y el
///     cierre al atraparte. El monstruo mismo suena con VozMonstruo,
///   · el final: al completar el nivel o escapar, una campana grave y el edificio se calla;
///     en el menú principal queda la cama de ambiente bajita.
/// En pausa se detiene todo menos los clics del menú.
/// </summary>
[DefaultExecutionOrder(-40)]
public class SonidosJuego : MonoBehaviour
{
    static SonidosJuego _instancia;
    BancoSonidos _b;

    // fuentes 2D (el jugador las oye "adentro")
    AudioSource _ui, _cuerpo, _pasos, _respira, _latido, _ambBase, _ambCapa, _tension, _cama;
    // fuentes 3D que se mueven: lámparas cercanas, goteo, zumbido de paneles
    readonly List<AudioSource> _lamparas = new();
    AudioSource _goteo;

    GameObject _jugador;
    PlayerMotor _motor;
    FlashlightController _linterna;
    QuickBar _barra;
    readonly List<EnemyBrain> _enemigos = new();
    readonly List<Light> _luces = new();

    bool _linternaOn, _inventario, _hayJugador;
    float _bateria;
    ItemDefinition _enMano;
    float _proximoSusto, _proximoLatido, _proximaLuz, _proximoGoteo, _finPersecucion = -100f;
    float _miedo;
    int _ultimoPaso = -1;
    // al empezar el nivel la barra saca la linterna (QuickBar.Start) y el guardado repone
    // batería e inventario (en Start): eso no suena. Por cuadros y por tiempo, porque el
    // primer cuadro de una escena pesada puede tardar más que la ventana
    float _calmaHasta;
    int _cuadroCalma;
    // la puerta que se acaba de abrir con llave: su "door_open" va más bajo (se oye la cerradura)
    GameObject _conLlave;
    // el juego está congelado (timeScale 0) y, de eso, si fue por terminar el nivel o escapar
    bool _congelado, _fin;
    // al ver al monstruo el edificio se calla un momento (Avistamiento)
    float _silencioHasta;
    float _proximoChispazo;

    // ------------------------------------------------------------------ arranque

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        if (_instancia != null) return;
        if (BancoSonidos.Cargar() == null)
        {
            Debug.LogWarning("[Sonido] No hay Resources/Audio/BancoSonidos: corre Tools/TurnoNocturno/Sonido/1.");
            return;
        }
        var go = new GameObject("SonidosJuego");
        DontDestroyOnLoad(go);
        _instancia = go.AddComponent<SonidosJuego>();
    }

    /// <summary>Clic de un botón de menú (se oye aunque el juego esté en pausa).</summary>
    public static void Clic() => Interfaz(b => BancoSonidos.Azar(b.uiClic));

    /// <summary>Inventario: se eligió otra casilla.</summary>
    public static void Tick() => Interfaz(b => b.uiTick, 0.7f);

    /// <summary>Inventario: algo se puso en la barra rápida.</summary>
    public static void Cambiar() => Interfaz(b => BancoSonidos.Azar(b.uiCambiar));

    /// <summary>Inventario: algo se quitó de la barra rápida.</summary>
    public static void Soltar() => Interfaz(b => b.uiSoltar);

    /// <summary>No se pudo: no cabe, no hay qué lanzar, la linterna ya está llena.</summary>
    public static void Error() => Interfaz(b => b.uiError, 0.8f);

    /// <summary>Objetivo completado.</summary>
    public static void Confirmar() => Interfaz(b => b.uiConfirmar, 1.1f);

    /// <summary>
    /// Se vio al monstruo (lo llama Avistamiento, la primera vez en un rato): golpe grave y
    /// zumbido de oído, el edificio se calla un momento y el corazón da un salto. `cercania`
    /// 0..1 (1 = encima).
    /// </summary>
    public static void Avistamiento(float cercania)
    {
        if (_instancia == null || _instancia._b == null) return;
        SonidosJuego s = _instancia;
        BancoSonidos b = s._b;
        s.Uno(s._tension, b.avistamientoGolpe, b.volTension * Mathf.Lerp(0.6f, 1f, cercania), 1f, 1f);
        s.Uno(s._tension, b.avistamientoZumbido, b.volTension * 0.45f, 1f, 1f);
        s._silencioHasta = Time.unscaledTime + 2.5f;
        s._miedo = Mathf.Max(s._miedo, 0.55f + 0.35f * cercania);
        s._proximoLatido = 0f;
    }

    /// <summary>El chasquido de un tubo que vuelve a prender (LamparaTerror al parpadear).</summary>
    public static void Chispazo(Vector3 donde)
    {
        if (_instancia == null || _instancia._b == null || _instancia._jugador == null) return;
        if (Time.unscaledTime < _instancia._proximoChispazo) return;
        if ((_instancia._jugador.transform.position - donde).sqrMagnitude > 15f * 15f) return;
        _instancia._proximoChispazo = Time.unscaledTime + 0.12f;
        AudioClip c = _instancia._b.panelInterruptor;
        if (c != null)
            Sonido.Reproducir(c, donde, _instancia._b.volMundo * 0.18f, 0.6f, 10f, 1.35f, 1.9f);
    }

    static void Interfaz(System.Func<BancoSonidos, AudioClip> clip, float vol = 1f)
    {
        if (_instancia == null || _instancia._b == null) return;
        _instancia.Uno(_instancia._ui, clip(_instancia._b), _instancia._b.volInterfaz * vol, 0.98f, 1.02f);
    }

    /// <summary>GUI.Button que suena al apretarlo (los menús de OnGUI).</summary>
    public static bool Boton(Rect r, string texto)
    {
        if (!GUI.Button(r, texto)) return false;
        Clic();
        return true;
    }

    /// <summary>Igual, con un estilo propio (los botones grandes del menú, 2026-11-22).</summary>
    public static bool Boton(Rect r, string texto, GUIStyle estilo)
    {
        if (!GUI.Button(r, texto, estilo)) return false;
        Clic();
        return true;
    }

    void Awake()
    {
        _b = BancoSonidos.Cargar();
        _ui = Fuente2D("Interfaz");
        _ui.ignoreListenerPause = true;
        _cuerpo = Fuente2D("Cuerpo");
        _pasos = Fuente2D("Pasos");
        _respira = Fuente2D("Respiracion", _b.respiracion, true);
        _latido = Fuente2D("Latido");
        _ambBase = Fuente2D("Ambiente", _b.ambienteBase, true);
        _ambCapa = Fuente2D("AmbienteCapa", BancoSonidos.Azar(_b.ambienteCapas), true);
        _tension = Fuente2D("Tension");
        _cama = Fuente2D("Persecucion", _b.camaPersecucion, true);
        for (int i = 0; i < 6; i++)
            _lamparas.Add(Fuente3D("Lampara" + i, _b.lamparas, true, 0.8f, 7f));
        _goteo = Fuente3D("Goteo", _b.goteo, true, 1f, 14f);

        NoiseBus.OnNoise += AlRuido;
        PlayerHideController.Escondite += AlEsconderse;
        DistractorThrower.Lanzado += AlLanzar;
        ItemPickup.Recogido += AlRecoger;
        Door.Desbloqueada += AlDesbloquear;
        SceneManager.sceneLoaded += AlCargar;
        Preparar();
    }

    void OnDestroy()
    {
        NoiseBus.OnNoise -= AlRuido;
        PlayerHideController.Escondite -= AlEsconderse;
        DistractorThrower.Lanzado -= AlLanzar;
        ItemPickup.Recogido -= AlRecoger;
        Door.Desbloqueada -= AlDesbloquear;
        SceneManager.sceneLoaded -= AlCargar;
        foreach (var e in _enemigos)
            if (e != null) e.CambioEstado -= AlCambiarEnemigo;
        if (_instancia == this) _instancia = null;
    }

    AudioSource Fuente2D(string nombre, AudioClip clip = null, bool bucle = false)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.clip = clip;
        s.loop = bucle;
        s.volume = 0f;
        return s;
    }

    AudioSource Fuente3D(string nombre, AudioClip clip, bool bucle, float min, float max)
    {
        var s = Fuente2D(nombre, clip, bucle);
        s.spatialBlend = 1f;
        Sonido.Caida(s, min, max);
        s.dopplerLevel = 0f;
        return s;
    }

    void AlCargar(Scene escena, LoadSceneMode modo) => Preparar();

    /// <summary>Busca al jugador, a los monstruos, las luces y los paneles de lo que hay cargado.</summary>
    void Preparar()
    {
        _motor = FindAnyObjectByType<PlayerMotor>();
        _jugador = _motor != null ? _motor.gameObject : null;
        _linterna = _jugador != null ? _jugador.GetComponent<FlashlightController>() : null;
        _barra = _jugador != null ? _jugador.GetComponent<QuickBar>() : null;
        _hayJugador = _jugador != null;
        if (_linterna != null)
        {
            _linternaOn = _linterna.IsOn;
            _bateria = _linterna.CurrentBattery;
        }
        _enMano = _barra != null ? _barra.Held : null;
        _calmaHasta = Time.unscaledTime + 0.75f;
        _cuadroCalma = Time.frameCount + 3;

        foreach (var e in _enemigos)
            if (e != null) e.CambioEstado -= AlCambiarEnemigo;
        _enemigos.Clear();
        bool alguienPersigue = false;
        foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include))
        {
            _enemigos.Add(e);
            e.CambioEstado += AlCambiarEnemigo;
            if (e.GetComponent<VozMonstruo>() == null)
                e.gameObject.AddComponent<VozMonstruo>().Iniciar(e, _b);
            if (e.CurrentState == EnemyBrain.State.Chase) alguienPersigue = true;
        }
        // la música de persecución sigue solo si alguien persigue en lo cargado: al pasar de
        // nivel (aunque hayas escapado perseguido) se acaba; al entrar a un aula, no
        if (!alguienPersigue && float.IsPositiveInfinity(_finPersecucion))
            _finPersecucion = Time.unscaledTime;

        // el zumbido de cada panel eléctrico
        foreach (var p in FindObjectsByType<ElectricalPanel>(FindObjectsInactive.Exclude))
        {
            if (p.transform.Find("ZumbidoPanel") != null) continue;
            var go = new GameObject("ZumbidoPanel");
            go.transform.SetParent(p.transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = _b.panelZumbido;
            s.loop = true;
            s.spatialBlend = 1f;
            Sonido.Caida(s, 0.6f, 9f);
            s.dopplerLevel = 0f;
            s.volume = 0.35f * _b.volMundo;
            if (s.clip != null) s.Play();
        }

        // las lámparas: luces encendidas del edificio (no la linterna, ni lo que brille en el
        // monstruo, ni la luz cálida de la grabadora: esa tiene su propio motor)
        _luces.Clear();
        foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            if (l.type != LightType.Directional && (_jugador == null || !l.transform.IsChildOf(_jugador.transform))
                && l.GetComponentInParent<EnemyBrain>() == null && l.GetComponentInParent<CheckpointTerminal>() == null)
                _luces.Add(l);

        _proximoSusto = Time.unscaledTime + Random.Range(12f, 25f);
        _proximoGoteo = 0f;
        // la cama de ambiente suena también en el menú (bajita: el "dron" del menú); la capa
        // de viento o aullido solo en el edificio
        Arrancar(_ambBase);
        if (_hayJugador) Arrancar(_ambCapa);
        else _ambCapa.Stop();
    }

    static void Arrancar(AudioSource s)
    {
        if (s.clip != null && !s.isPlaying)
        {
            s.time = Random.Range(0f, s.clip.length * 0.8f);
            s.Play();
        }
    }

    // ------------------------------------------------------------------ cada cuadro

    void Update()
    {
        if (_b == null) return;
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;

        GameManager gm = GameManager.Instance;
        AudioListener.pause = gm != null && gm.IsPaused;
        if (AudioListener.pause) return;

        if (_jugador == null)
        {
            if (_hayJugador) Preparar();
            Fundir(_ambBase, _b.volAmbiente * 0.6f, dt, 0.3f);
            Fundir(_ambCapa, 0f, dt, 1f);
            if (_cama.isPlaying) { _cama.Stop(); _cama.volume = 0f; }
            if (_respira.isPlaying) { _respira.Stop(); _respira.volume = 0f; }
            _miedo = 0f;
            // lo que suena en un lugar del edificio se queda allá
            foreach (var l in _lamparas) if (l.isPlaying) l.Stop();
            if (_goteo.isPlaying) _goteo.Stop();
            _proximaLuz = 0f;
            _proximoGoteo = 0f;
            return;
        }

        // game over, victoria o nivel completo congelan el juego (timeScale 0, sin pausa): ya
        // no hay sustos y el latido se calma solo. Si no es game over (nivel completo o
        // victoria) suena la campana y el edificio se va callando: alivio
        bool congelado = Time.timeScale < 0.01f;
        if (congelado != _congelado)
        {
            _congelado = congelado;
            GameOverDirector go = congelado ? FindAnyObjectByType<GameOverDirector>() : null;
            _fin = congelado && (go == null || !go.IsGameOver);
            if (_fin) Uno(_tension, _b.finNivel, _b.volTension, 0.8f, 0.8f);
        }

        // ambiente del edificio (la persecución lo tapa un poco; al ver al monstruo se calla un
        // momento y vuelve despacio)
        bool persigue = t < _finPersecucion && !_fin;
        bool callado = t < _silencioHasta;
        float queda = (_fin ? 0f : 1f) * (callado ? 0.15f : 1f);
        float ritmo = callado ? 2f : _fin ? 0.12f : 0.25f;
        Fundir(_ambBase, _b.volAmbiente * (persigue ? 0.5f : 1f) * queda, dt, ritmo);
        Fundir(_ambCapa, _b.volAmbiente * 0.65f * (persigue ? 0.4f : 1f) * queda, dt, ritmo);

        // música de persecución: entra con el golpe de susto y se va 4 s después de que te pierde
        // (o en 2 s si escapaste con él detrás)
        Fundir(_cama, persigue ? _b.volTension : 0f, dt, persigue ? 1.2f : 0.35f);
        if (_cama.volume > 0.001f && !_cama.isPlaying && _cama.clip != null) _cama.Play();
        if (_cama.volume <= 0.001f && _cama.isPlaying) _cama.Stop();

        Cuerpo(t, dt, congelado);
        Linterna();
        Inventario();
        if (!congelado) Sustos(t);
        Lamparas(t);
    }

    static void Fundir(AudioSource s, float meta, float dt, float porSegundo)
    {
        s.volume = Mathf.MoveTowards(s.volume, meta, dt * porSegundo);
    }

    void Uno(AudioSource s, AudioClip c, float vol, float tonoMin = 0.95f, float tonoMax = 1.05f)
    {
        if (s == null || c == null) return;
        s.pitch = Random.Range(tonoMin, tonoMax);
        s.PlayOneShot(c, Mathf.Clamp01(vol));
    }

    void En(Vector3 punto, AudioClip c, float vol, float min = 1.5f, float max = 25f)
    {
        if (c != null) Sonido.Reproducir(c, punto, Mathf.Clamp01(vol), min, max);
    }

    // ------------------------------------------------------------------ el cuerpo

    /// <summary>Latido que se acelera con el miedo y respiración agitada sin estamina.</summary>
    void Cuerpo(float t, float dt, bool congelado)
    {
        _miedo = Mathf.MoveTowards(_miedo, congelado ? 0f : Miedo(), dt * 0.5f);
        if (_miedo > 0.12f && t >= _proximoLatido)
        {
            float ppm = Mathf.Lerp(66f, 150f, _miedo);
            _proximoLatido = t + 60f / ppm;
            AudioClip c = _miedo > 0.75f && _b.latidoFuerte != null ? _b.latidoFuerte : BancoSonidos.Azar(_b.latido);
            Uno(_latido, c, _b.volCuerpo * Mathf.SmoothStep(0.15f, 1f, _miedo), 0.98f, 1.02f);
        }

        float cansancio = 0f;
        if (_motor != null && _motor.MaxStamina > 0.01f && !congelado)
            cansancio = 1f - Mathf.Clamp01(_motor.CurrentStamina / _motor.MaxStamina / 0.45f);
        float meta = _b.volCuerpo * 0.8f * Mathf.Max(cansancio, _miedo > 0.6f ? (_miedo - 0.6f) * 1.5f : 0f);
        Fundir(_respira, meta, dt, 0.6f);
        if (_respira.volume > 0.001f && !_respira.isPlaying && _respira.clip != null) _respira.Play();
        if (_respira.volume <= 0.001f && _respira.isPlaying) _respira.Stop();
    }

    float Miedo()
    {
        if (_jugador == null) return 0f;
        float m = 0f;
        Vector3 p = _jugador.transform.position;
        foreach (var e in _enemigos)
        {
            if (e == null || !e.isActiveAndEnabled) continue;
            float d = Vector3.Distance(e.transform.position, p);
            float cerca = Mathf.Clamp01(1f - d / 14f);
            switch (e.CurrentState)
            {
                case EnemyBrain.State.Chase:
                case EnemyBrain.State.Catch: cerca = Mathf.Max(cerca, 0.85f); break;
                case EnemyBrain.State.Search:
                case EnemyBrain.State.Investigate: cerca = Mathf.Max(cerca * 1.2f, 0.3f); break;
            }
            m = Mathf.Max(m, Mathf.Clamp01(cerca));
        }
        return m;
    }

    // ------------------------------------------------------------------ lo que hace el jugador

    void AlRuido(NoiseEvent r)
    {
        if (_b == null) return;
        switch (r.Tag)
        {
            case "footstep_walk": Paso(0.75f); break;
            case "footstep_sprint": Paso(1f); break;
            case "footstep_crouch": Paso(0.35f); break;
            case "door_open": PuertaAbre(r); break;
            case "door_close": En(r.Position, BancoSonidos.Azar(_b.puertaCierra), _b.volMundo * 0.8f, 1.5f, 22f); break;
            case "door_locked_rattle": En(r.Position, BancoSonidos.Azar(_b.puertaCerrada), _b.volMundo, 1f, 15f); break;
            case "panel_denied": En(r.Position, _b.panelNegado, _b.volMundo * 0.7f, 1f, 10f); break;
            case "power_restored":
                En(r.Position, _b.panelInterruptor, _b.volMundo, 1f, 12f);
                En(r.Position, _b.panelEncendido, _b.volMundo * 0.8f, 2f, 30f);
                break;
            case "gate_unlock": En(r.Position, _b.portonAbre, _b.volMundo, 2f, 35f); break;
            case "gate_locked": En(r.Position, _b.portonCerrado, _b.volMundo * 0.8f, 1f, 12f); break;
        }
    }

    /// <summary>Una puerta que se abre. Aparte de la normal: la de un aula (el jugador se va
    /// de ahí en el mismo momento, así que suena "en él" y la cierra tras de sí), la que se
    /// acaba de abrir con llave (más bajo, para que se oiga la cerradura) y la que abre el
    /// monstruo persiguiéndote (portazo).</summary>
    void PuertaAbre(NoiseEvent r)
    {
        AudioClip c = BancoSonidos.Azar(_b.puertaAbre);
        // (ronda 10) Antes, la puerta de un aula teletransportaba al jugador: el sonido se
        // tocaba "en el" y se le añadía un cierre. Ahora la hoja gira de verdad y se queda
        // donde está, así que suena en su sitio como cualquier otra puerta.

        float vol = _b.volMundo * 0.8f;
        if (r.Source != null && r.Source == _conLlave)
            vol *= 0.55f;
        else if (_b.puertaPortazo != null && MonstruoPersigueCerca(r.Position, 3.5f))
        {
            c = _b.puertaPortazo;
            vol = _b.volMundo;
        }
        _conLlave = null;
        En(r.Position, c, vol, 1.5f, 22f);
    }

    bool MonstruoPersigueCerca(Vector3 punto, float radio)
    {
        foreach (var e in _enemigos)
            if (e != null && e.isActiveAndEnabled && e.CurrentState == EnemyBrain.State.Chase
                && (e.transform.position - punto).sqrMagnitude < radio * radio)
                return true;
        return false;
    }

    void AlDesbloquear(Door puerta)
    {
        if (_b == null || puerta == null) return;
        _conLlave = puerta.gameObject;
        En(puerta.transform.position, _b.puertaLlave, _b.volMundo, 1f, 12f);
    }

    /// <summary>Un paso: sin repetir el mismo clip dos veces seguidas.</summary>
    void Paso(float fuerza)
    {
        if (_b.pasos == null || _b.pasos.Length == 0) return;
        int i = Random.Range(0, _b.pasos.Length);
        if (i == _ultimoPaso) i = (i + 1) % _b.pasos.Length;
        _ultimoPaso = i;
        Uno(_pasos, _b.pasos[i], _b.volPasos * fuerza, 0.92f, 1.06f);
    }

    void AlEsconderse(HideSpot casillero, bool adentro)
    {
        if (_b == null || casillero == null) return;
        Vector3 p = casillero.transform.position + Vector3.up * 1.2f;
        if (adentro)
        {
            En(p, _b.casilleroAbre, _b.volMundo * 0.8f, 1f, 16f);
            StartCoroutine(Despues(0.55f, () => En(p, _b.casilleroCierra, _b.volMundo * 0.9f, 1f, 16f)));
        }
        else
        {
            En(p, _b.casilleroPestillo, _b.volMundo * 0.8f, 1f, 12f);
            En(p, _b.casilleroAbre, _b.volMundo * 0.7f, 1f, 16f);
        }
    }

    System.Collections.IEnumerator Despues(float s, System.Action que)
    {
        yield return new WaitForSeconds(s);
        que();
    }

    void AlLanzar() => Uno(_cuerpo, BancoSonidos.Azar(_b.lanzar), _b.volCuerpo, 0.9f, 1.1f);

    void AlRecoger(Vector3 donde) => Uno(_cuerpo, BancoSonidos.Azar(_b.recoger), _b.volCuerpo);

    /// <summary>Clic al prender o apagar, la batería nueva, y el roce al sacar o guardar algo
    /// (con el inventario abierto eso lo dicen los sonidos de la interfaz).</summary>
    void Linterna()
    {
        bool calla = Time.unscaledTime < _calmaHasta || Time.frameCount <= _cuadroCalma;
        if (_linterna != null)
        {
            if (_linterna.IsOn != _linternaOn)
            {
                _linternaOn = _linterna.IsOn;
                if (!calla) Uno(_cuerpo, BancoSonidos.Azar(_b.linterna), _b.volCuerpo * 0.9f, 0.96f, 1.04f);
            }
            if (_linterna.CurrentBattery > _bateria + 3f && !calla)
                Uno(_cuerpo, _b.bateria, _b.volCuerpo);
            _bateria = _linterna.CurrentBattery;
        }
        ItemDefinition enMano = _barra != null ? _barra.Held : null;
        if (enMano != _enMano)
        {
            _enMano = enMano;
            if (!calla && !InventarioUI.IsOpen)
                Uno(_cuerpo, enMano != null ? BancoSonidos.Azar(_b.recoger) : _b.guardar, _b.volCuerpo * 0.6f);
        }
    }

    void Inventario()
    {
        if (InventarioUI.IsOpen == _inventario) return;
        _inventario = InventarioUI.IsOpen;
        Uno(_ui, _inventario ? _b.uiAbrir : _b.uiCerrar, _b.volInterfaz);
    }

    // ------------------------------------------------------------------ el edificio

    /// <summary>Cada tanto, algo suena lejos: un crujido, golpes en una puerta, llaves que caen.</summary>
    void Sustos(float t)
    {
        if (t < _proximoSusto) return;
        _proximoSusto = t + Random.Range(22f, 55f);
        AudioClip c = BancoSonidos.Azar(_b.sustos);
        if (c == null) return;
        Vector3 p = _jugador.transform.position;
        float ang = Random.Range(0f, Mathf.PI * 2f), dist = Random.Range(7f, 15f);
        p += new Vector3(Mathf.Cos(ang) * dist, Random.Range(-0.5f, 1.5f), Mathf.Sin(ang) * dist);
        En(p, c, _b.volSustos * Random.Range(0.6f, 1f), 2f, 30f);
    }

    /// <summary>El zumbido va en las 6 lámparas encendidas más cercanas (y el goteo, en algún
    /// lugar a unos metros; se muda de vez en cuando).</summary>
    void Lamparas(float t)
    {
        if (t < _proximaLuz) return;
        _proximaLuz = t + 1.5f;
        Vector3 p = _jugador.transform.position;
        _luces.RemoveAll(l => l == null);
        _luces.Sort((a, c) => (a.transform.position - p).sqrMagnitude.CompareTo((c.transform.position - p).sqrMagnitude));
        int k = 0;
        foreach (var l in _luces)
        {
            if (k >= _lamparas.Count) break;
            if (!l.enabled || l.intensity <= 0.01f || (l.transform.position - p).sqrMagnitude > 144f) continue;
            AudioSource s = _lamparas[k++];
            s.transform.position = l.transform.position;
            s.volume = 0.22f * _b.volMundo;
            if (!s.isPlaying && s.clip != null) { s.time = Random.Range(0f, s.clip.length); s.Play(); }
        }
        for (; k < _lamparas.Count; k++)
            if (_lamparas[k].isPlaying) _lamparas[k].Stop();

        if (t >= _proximoGoteo && _goteo.clip != null)
        {
            _proximoGoteo = t + Random.Range(60f, 120f);
            float ang = Random.Range(0f, Mathf.PI * 2f);
            _goteo.transform.position = p + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * Random.Range(6f, 12f);
            _goteo.volume = 0.5f * _b.volSustos;
            if (!_goteo.isPlaying) _goteo.Play();
        }
    }

    // ------------------------------------------------------------------ el monstruo

    void AlCambiarEnemigo(EnemyBrain.State estado)
    {
        float t = Time.unscaledTime;
        switch (estado)
        {
            case EnemyBrain.State.Chase:
                // el golpe de susto solo si no venía persiguiendo ya
                if (t >= _finPersecucion)
                {
                    Uno(_tension, _b.golpeSusto, _b.volTension, 1f, 1f);
                    Uno(_tension, _b.inicioPersecucion, _b.volTension * 0.8f, 1f, 1f);
                }
                _finPersecucion = float.PositiveInfinity;
                break;
            case EnemyBrain.State.Catch:
                _finPersecucion = t;
                _cama.Stop();
                _cama.volume = 0f;
                Uno(_tension, _b.finPartida, _b.volTension, 1f, 1f);
                break;
            default:
                // ya no persigue: la música se va sola en 4 s
                bool alguno = false;
                foreach (var e in _enemigos)
                    if (e != null && e.CurrentState == EnemyBrain.State.Chase) alguno = true;
                if (!alguno && float.IsPositiveInfinity(_finPersecucion))
                    _finPersecucion = t + 4f;
                break;
        }
    }
}
