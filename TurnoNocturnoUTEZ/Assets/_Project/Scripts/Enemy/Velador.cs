using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// El Velador, el monstruo de la Biblioteca (2026-12-02, ver 02-tecnico/38-nivel-biblioteca.md).
///
/// <b>Le atrae la luz, no el ruido ni el movimiento.</b>
///   · Con la linterna APAGADA no te puede encontrar: ronda despacio y te ignora aunque le pases
///     al lado. La oscuridad es el escondite.
///   · Con la linterna ENCENDIDA y la línea de vista libre hacia ti, se lanza directo y rápido.
///   · Si la apagas mientras te persigue, sigue unos segundos hacia donde vio la luz
///     (<see cref="memoria"/>) y después vuelve a rondar desde ahí.
///   · Rondando prefiere los alrededores de las <see cref="LamparaEmergencia"/> que ya están
///     encendidas: cada tarea que completas deja una luz fija y hace el regreso más peligroso.
///
/// Es un script aparte a propósito, NO un <see cref="EnemyBrain"/>: el
/// <see cref="DifficultyDirector"/> sobreescribe los números de todos los EnemyBrain de la escena
/// con el perfil compartido, así que un monstruo con reglas propias no puede ser uno de ellos
/// (igual que el Vigilante, el Operador y la Araña).
///
/// <b>En la Biblioteca hay tres (2026-12-03), uno por zona:</b> el acervo y la hemeroteca, el ala
/// norte (lectura, salas, cubículos y archivo) y el este (cómputo y el vestíbulo). Cada uno ronda
/// lo suyo y vuelve a su zona cuando te pierde (<see cref="zonaRadio"/>), y <b>solo uno persigue a
/// la vez</b>: los otros dos van hacia la luz despacio. Ver el bloque "los tres a la vez".
///
/// Lo que reusa del proyecto: <see cref="NavMeshAgent"/>, <see cref="FlashlightController.IsOn"/>,
/// <see cref="PlayerHideController.IsHidden"/>, <see cref="BancoSonidos"/> para los pasos y
/// <see cref="GameOverDirector"/> para la derrota. No toca ningún sistema compartido.
/// Lo coloca <c>Tools → TurnoNocturno → Biblioteca</c> (<c>Dev_SetupBiblioteca</c>).
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public sealed class Velador : MonoBehaviour
{
    public enum Estado
    {
        /// <summary>Patrulla despacio: no sabe que existes.</summary>
        Ronda,
        /// <summary>Vio tu luz y va directo por ti.</summary>
        Atraido,
        /// <summary>Apagaste la linterna: va a donde vio la luz por última vez.</summary>
        Perdiendo,
        Atrapado,
    }

    [Header("Referencias")]
    [Tooltip("Puntos de ronda. Vacío = da vueltas al azar sobre el NavMesh.")]
    [SerializeField] Transform[] rondas;
    [Tooltip("De dónde salen los rayos de visión. Vacío = 1.5 m sobre el pivote.")]
    [SerializeField] Transform ojo;
    [Tooltip("Lo que se mueve al caminar (el modelo). Vacío = el primer hijo visual.")]
    [SerializeField] Transform figura;

    [Header("La luz")]
    [Tooltip("Hasta dónde le llega el haz de la linterna, en metros.")]
    [SerializeField] float alcanceLuz = 24f;
    [Tooltip("Segundos que sigue hacia donde vio la luz después de que la apagas.")]
    [SerializeField] float memoria = 2.6f;
    [Tooltip("Después de la memoria, cuánto se queda dando vueltas por ahí antes de volver a rondar.")]
    [SerializeField] float merodeo = 6f;

    [Header("Movimiento")]
    [SerializeField] float velocidadRonda = 1.35f;
    [SerializeField] float velocidadAtraido = 4.15f;
    [SerializeField] float velocidadPerdiendo = 2.6f;
    [SerializeField] float distanciaAtrapar = 1.25f;
    [SerializeField] float llegada = 0.8f;
    [Tooltip("Segundos al empezar el nivel sin moverse (como activationDelay del Espectro).")]
    [SerializeField] float esperaInicial = 9f;

    [Header("Ronda")]
    [Tooltip("Cada cuántos destinos de ronda prefiere una lámpara encendida (0 = nunca).")]
    [SerializeField] int cadaCuantoVaALaLuz = 2;

    [Header("Su zona")]
    [Tooltip("El centro de la zona que le toca vigilar. Lo pone el generador del nivel.")]
    [SerializeField] Vector3 zonaCentro;
    [Tooltip("Radio de su zona, en metros. 0 = sin zona, ronda por donde sea (el de siempre).")]
    [SerializeField] float zonaRadio;

    [Header("Debug")]
    [SerializeField] bool dibujarGizmos = true;

    NavMeshAgent _agente;
    Transform _jugador;
    FlashlightController _linterna;
    PlayerHideController _escondite;
    BancoSonidos _banco;
    AudioSource _vozPasos;
    AudioSource _voz;

    Estado _estado = Estado.Ronda;
    Vector3 _ultimoPunto;
    float _ultimaLuz = -999f;
    float _inicio;
    float _paso;
    float _proximoGrunido;
    float _finMerodeo;
    float _proximoTiro;
    int _indiceRonda = -1;
    int _destinosDeRonda;
    bool _atrapado;
    bool _arrancado;
    readonly RaycastHit[] _impactos = new RaycastHit[24];

    // ------------------------------------------------------------------ los tres a la vez
    //
    // (2026-12-03) La Biblioteca tiene tres Veladores, cada uno en su zona. Dos cosas que con uno
    // solo no existían y hay que compartir entre todos:
    //
    //   · EL AVISO. "Algo vino hacia la luz…" explica la mecánica y va una sola vez por partida,
    //     no una por monstruo.
    //   · QUIÉN SE LANZA. El Velador corre a 4.15 m/s, más que el jugador sin estamina: con tres
    //     persiguiendo a la vez, encender la linterna en medio del acervo sería muerte segura y el
    //     nivel dejaría de tener lectura. Así que SOLO UNO persigue. Los otros sí reaccionan a la
    //     luz, pero en Perdiendo: van hacia donde la vieron a 2.6 m/s. Te cierran el paso en vez de
    //     alcanzarte, que es lo que hace que tres den miedo y uno no.
    //
    // Las dos son estáticas y se reinician solas: cuando la lista se queda vacía (la escena se
    // descargó) el primero que despierta en la siguiente las pone a cero.
    static readonly List<Velador> _vivos = new();
    static Velador _cazador;
    static bool _avisoDado;

    void OnEnable()
    {
        if (_vivos.Count == 0)
        {
            _avisoDado = false;
            _cazador = null;
        }
        if (!_vivos.Contains(this)) _vivos.Add(this);
    }

    void OnDisable()
    {
        _vivos.Remove(this);
        if (_cazador == this) _cazador = null;
    }

    /// <summary>Nadie más está persiguiendo ahora mismo, así que este se puede lanzar.</summary>
    bool LeTocaCazar => _cazador == null || _cazador == this || !_cazador.Persiguiendo;

    /// <summary>¿Ese punto cae dentro de la zona que le toca? Sin zona, todo el nivel es suya.</summary>
    bool EnZona(Vector3 p)
    {
        if (zonaRadio <= 0f) return true;
        Vector2 a = new(p.x, p.z);
        Vector2 b = new(zonaCentro.x, zonaCentro.z);
        return Vector2.Distance(a, b) <= zonaRadio;
    }

    public Estado EstadoActual => _estado;
    /// <summary>Te está persiguiendo ahora mismo (lo usa el HUD y las pruebas).</summary>
    public bool Persiguiendo => _estado == Estado.Atraido;

    void Awake()
    {
        _agente = GetComponent<NavMeshAgent>();
        if (ojo == null) ojo = transform;
        if (figura == null && transform.childCount > 0) figura = transform.GetChild(0);
    }

    void Start()
    {
        _inicio = Time.time;
        _banco = BancoSonidos.Cargar();
        _vozPasos = VozMonstruo.Fuente(gameObject, 1.5f, 26f);

        var cabeza = new GameObject("Voz");
        cabeza.transform.SetParent(transform, false);
        cabeza.transform.localPosition = new Vector3(0f, 1.6f, 0.2f);
        _voz = VozMonstruo.Fuente(cabeza, 2.5f, 34f);
        _proximoGrunido = Time.time + Random.Range(6f, 12f);

        BuscarJugador();

        // (ver E9 de la auditoría 37) un enemigo fuera del NavMesh se queda congelado en silencio:
        // aquí se avisa y, si se puede, se pega al NavMesh más cercano
        if (!_agente.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                _agente.Warp(hit.position);
                Debug.LogWarning($"[Velador] Estaba fuera del NavMesh: lo pego a {hit.position}.", this);
            }
            else
                Debug.LogError("[Velador] No hay NavMesh cerca: el monstruo no va a moverse. " +
                               "Hornea el NavMesh de la Biblioteca.", this);
        }

        _agente.speed = velocidadRonda;
        _agente.isStopped = true;
        _ultimoPunto = transform.position;

        Debug.Log($"[Velador] {name} listo: {(rondas == null ? 0 : rondas.Length)} puntos de ronda, " +
                  $"zona {(zonaRadio > 0f ? $"{zonaRadio:0.#} m alrededor de ({zonaCentro.x:0.#}, {zonaCentro.z:0.#})" : "todo el nivel")}, " +
                  $"luz a {alcanceLuz:0.#} m, arranca en {esperaInicial:0.#} s.", this);
    }

    void BuscarJugador()
    {
        PlayerMotor motor = FindAnyObjectByType<PlayerMotor>();
        if (motor == null)
            return;
        _jugador = motor.transform;
        _linterna = motor.GetComponentInChildren<FlashlightController>(true);
        _escondite = motor.GetComponent<PlayerHideController>();
    }

    bool Esperando => Time.time < _inicio + esperaInicial;

    /// <summary>El juego está parado (pausa, introducción, mapa, inventario, la atrapada).</summary>
    bool JuegoDetenido()
    {
        if (Time.deltaTime <= 0f || Prologo.Abierto || MapaNivel.Abierto || InventarioUI.IsOpen
            || AtrapadaJugador.Activa)
            return true;
        GameManager gm = GameManager.Instance;
        return gm != null && (gm.IsPaused || gm.BlockGameplayInput);
    }

    void Update()
    {
        if (_atrapado)
            return;
        if (_jugador == null)
        {
            BuscarJugador();
            if (_jugador == null) return;
        }
        if (JuegoDetenido() || Esperando || !_agente.isOnNavMesh)
        {
            Detener();
            return;
        }

        // escondido no te encuentra ni con la linterna encendida (el casillero tapa la luz)
        bool escondido = _escondite != null && _escondite.IsHidden;
        bool teDelataLaLuz = !escondido && LuzVisible();

        if (teDelataLaLuz)
        {
            _ultimoPunto = _jugador.position;
            _ultimaLuz = Time.time;
            if (LeTocaCazar)
            {
                _cazador = this;
                CambiarEstado(Estado.Atraido);
            }
            else
                CambiarEstado(Estado.Perdiendo);   // el que no caza converge despacio
        }
        else if (_estado == Estado.Atraido || _estado == Estado.Perdiendo)
        {
            if (Time.time - _ultimaLuz <= memoria)
                CambiarEstado(Estado.Perdiendo);
            else if (_estado == Estado.Perdiendo && Time.time >= _finMerodeo)
                CambiarEstado(Estado.Ronda);
            else if (_estado == Estado.Atraido)
                CambiarEstado(Estado.Perdiendo);
        }

        _agente.isStopped = false;
        switch (_estado)
        {
            case Estado.Atraido:
                _agente.speed = velocidadAtraido;
                _agente.SetDestination(_jugador.position);
                if (CercaParaAtrapar())
                    Atrapar();
                break;

            case Estado.Perdiendo:
                _agente.speed = velocidadPerdiendo;
                // el medio segundo evita que se quede tirando destinos cada cuadro si el punto
                // que vio queda fuera del NavMesh (detrás de una estantería, por ejemplo)
                if (!_agente.pathPending && (!_agente.hasPath || _agente.remainingDistance <= llegada)
                    && Time.time >= _proximoTiro)
                {
                    _proximoTiro = Time.time + 0.5f;
                    IrAUnPuntoCerca(_ultimoPunto, 5f);
                }
                break;

            default:
                _agente.speed = velocidadRonda;
                if (!_agente.pathPending && (!_agente.hasPath || _agente.remainingDistance <= llegada))
                    SiguienteDestinoDeRonda();
                break;
        }

        Pasos();
        Grunir();
    }

    // ------------------------------------------------------------------ la luz

    /// <summary>¿La linterna del jugador está encendida y le llega a este monstruo?</summary>
    bool LuzVisible()
    {
        if (_linterna == null || !_linterna.IsOn)
            return false;

        Vector3 pecho = _jugador.position + Vector3.up * 1.1f;
        Vector3 origen = Origen();
        Vector3 hacia = pecho - origen;
        if (hacia.sqrMagnitude > alcanceLuz * alcanceLuz)
            return false;

        return LineaDespejada(origen, pecho);
    }

    Vector3 Origen() => ojo != null && ojo != transform ? ojo.position : transform.position + Vector3.up * 1.5f;

    /// <summary>
    /// Nada sólido entre los dos puntos (las estanterías de la Biblioteca son justo esto: cortan
    /// la luz y te salvan). Mismo patrón que <see cref="VigilanteMirada.LineaDespejada"/>: un
    /// RaycastNonAlloc con un buffer reutilizado, saltándose al propio monstruo y al jugador.
    /// </summary>
    bool LineaDespejada(Vector3 desde, Vector3 hasta)
    {
        Vector3 rayo = hasta - desde;
        float largo = rayo.magnitude;
        if (largo < 0.01f)
            return true;

        int n = Physics.RaycastNonAlloc(desde, rayo / largo, _impactos, largo,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (n == _impactos.Length)
            return false;        // demasiadas cosas en medio: que no te vea

        for (int i = 0; i < n; i++)
        {
            Transform t = _impactos[i].collider.transform;
            if (t == transform || t.IsChildOf(transform)) continue;
            if (t == _jugador || t.IsChildOf(_jugador)) continue;
            return false;
        }
        return true;
    }

    // ------------------------------------------------------------------ ronda

    void SiguienteDestinoDeRonda()
    {
        _destinosDeRonda++;

        // si una persecución lo sacó de su zona, lo primero es volver: si no, los tres acabarían
        // amontonados donde se vio la última luz y el resto del nivel se quedaría vacío
        if (!EnZona(transform.position))
        {
            IrAUnPuntoCerca(zonaCentro, zonaRadio * 0.5f);
            return;
        }

        // cada tantos destinos se va a una lámpara encendida: la luz que tú dejaste prendida
        if (cadaCuantoVaALaLuz > 0 && _destinosDeRonda % cadaCuantoVaALaLuz == 0)
        {
            Vector3? luz = LamparaEmergencia.LuzAlAzar();
            if (luz.HasValue && EnZona(luz.Value))
            {
                IrAUnPuntoCerca(luz.Value, 3.5f);
                return;
            }
        }

        if (rondas != null && rondas.Length > 0)
        {
            for (int i = 0; i < rondas.Length; i++)
            {
                _indiceRonda = (_indiceRonda + 1) % rondas.Length;
                if (rondas[_indiceRonda] != null)
                {
                    _agente.SetDestination(rondas[_indiceRonda].position);
                    if (!_arrancado)
                    {
                        _arrancado = true;
                        Debug.Log($"[Velador] {name} empieza a rondar hacia {rondas[_indiceRonda].position}.", this);
                    }
                    return;
                }
            }
        }

        IrAUnPuntoCerca(transform.position, 9f);
    }

    void IrAUnPuntoCerca(Vector3 centro, float radio)
    {
        Vector3 tiro = centro + new Vector3(Random.Range(-radio, radio), 0f, Random.Range(-radio, radio));
        if (NavMesh.SamplePosition(tiro, out NavMeshHit hit, Mathf.Max(2f, radio), NavMesh.AllAreas))
            _agente.SetDestination(hit.position);
        else if (NavMesh.SamplePosition(centro, out NavMeshHit casa, 4f, NavMesh.AllAreas))
            _agente.SetDestination(casa.position);
    }

    // ------------------------------------------------------------------ estado

    void CambiarEstado(Estado siguiente)
    {
        if (_estado == siguiente)
            return;

        Estado antes = _estado;
        _estado = siguiente;

        if (siguiente == Estado.Atraido)
        {
            Gritar();
            // la primera vez se le dice al jugador de qué va el nivel: sin esto es injusto
            if (!_avisoDado)
            {
                _avisoDado = true;
                GameplayHud hud = FindAnyObjectByType<GameplayHud>();
                if (hud != null)
                    hud.ShowFeedback("Algo vino hacia la luz. Apaga la linterna (F) y rompe la línea de vista.", 5f);
            }
        }
        else if (siguiente == Estado.Perdiendo)
        {
            // también cuando entra desde Ronda: es el que vio la luz pero no le tocó cazar
            _finMerodeo = Time.time + merodeo;
            IrAUnPuntoCerca(_ultimoPunto, 3f);
        }
        else if (siguiente == Estado.Ronda)
            _destinosDeRonda = 0;

        if (antes == Estado.Atraido && _cazador == this)
            _cazador = null;

        Debug.Log($"[Velador] {antes} → {siguiente}", this);
    }

    bool CercaParaAtrapar()
    {
        Vector3 a = transform.position, b = _jugador.position;
        // mismo piso: la misma regla que usa la IA del Espectro (PlanoNivel.AlturaPlantaAlta)
        if (Mathf.Abs(a.y - b.y) >= PlanoNivel.AlturaPlantaAlta)
            return false;
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b) <= distanciaAtrapar;
    }

    void Atrapar()
    {
        if (_atrapado)
            return;

        _atrapado = true;
        _estado = Estado.Atrapado;
        Detener();
        if (_banco != null && _banco.monstruoAtrapa != null)
            _voz.PlayOneShot(_banco.monstruoAtrapa, _banco.volMonstruo);
        Debug.Log("[Velador] ¡Jugador atrapado! GAME OVER", this);
        GameOverDirector.TriggerGameOver("El Velador siguió tu linterna. En la Biblioteca, la luz te delata.");
    }

    void Detener()
    {
        if (_agente != null && _agente.isOnNavMesh && !_agente.isStopped)
        {
            _agente.isStopped = true;
            _agente.velocity = Vector3.zero;
        }
    }

    // ------------------------------------------------------------------ lo que se oye y se ve

    void Pasos()
    {
        float antes = Mathf.Floor(_paso / Mathf.PI);
        _paso += _agente.velocity.magnitude * 4f * Time.deltaTime;
        bool nuevoPaso = Mathf.Floor(_paso / Mathf.PI) != antes;

        if (nuevoPaso && _banco != null)
        {
            AudioClip clip = BancoSonidos.Azar(_banco.monstruoPaso);
            if (clip != null)
            {
                _vozPasos.pitch = Random.Range(0.85f, 1.05f);
                _vozPasos.PlayOneShot(clip, _banco.volMonstruo * (Persiguiendo ? 0.95f : 0.7f));
            }
        }

        // el modelo (Monstruo.prefab) se anima solo con CriaturaProcedural, que lee cuánto se movió
        // el transform. Esto es solo el balanceo del cuerpo cuando no hay modelo.
        if (figura != null && figura.GetComponent<CriaturaProcedural>() == null)
        {
            figura.localPosition = Vector3.up * (0.045f * Mathf.Abs(Mathf.Sin(_paso)));
            figura.localRotation = Quaternion.Euler(0f, 0f, 3f * Mathf.Sin(_paso));
        }
    }

    void Grunir()
    {
        if (_banco == null || Persiguiendo || Time.time < _proximoGrunido || _voz.isPlaying)
            return;
        _proximoGrunido = Time.time + Random.Range(8f, 17f);
        AudioClip g = BancoSonidos.Azar(_banco.monstruoGrune);
        if (g == null)
            return;
        _voz.pitch = Random.Range(0.8f, 0.95f);
        _voz.PlayOneShot(g, _banco.volMonstruo * 0.8f);
    }

    void Gritar()
    {
        if (_banco == null)
            return;
        AudioClip grito = BancoSonidos.Azar(_banco.monstruoGrito);
        if (grito == null)
            return;
        _voz.Stop();
        _voz.pitch = Random.Range(0.9f, 1.0f);
        _voz.PlayOneShot(grito, _banco.volMonstruo);
    }

    /// <summary>
    /// La usa el generador del nivel para dejarlo listo sin tocar el Inspector.
    /// <paramref name="radioZona"/> en 0 deja al monstruo suelto por todo el nivel (como estaba
    /// cuando solo había uno); con un radio, ronda lo suyo y vuelve ahí después de perseguirte.
    /// </summary>
    public void Configurar(Transform[] puntosDeRonda, Transform puntoDeVista, Transform visual,
        Vector3 centroZona = default, float radioZona = 0f, float alcance = -1f, float espera = -1f)
    {
        rondas = puntosDeRonda;
        ojo = puntoDeVista;
        figura = visual;
        zonaCentro = centroZona;
        zonaRadio = radioZona;
        if (alcance > 0f) alcanceLuz = alcance;
        if (espera >= 0f) esperaInicial = espera;
    }

    void OnDrawGizmosSelected()
    {
        if (!dibujarGizmos)
            return;

        Vector3 origen = Application.isPlaying ? Origen() : transform.position + Vector3.up * 1.5f;
        Gizmos.color = new Color(1f, 0.85f, 0.25f, 0.9f);
        Gizmos.DrawWireSphere(origen, alcanceLuz);

        if (zonaRadio > 0f)
        {
            Gizmos.color = new Color(0.5f, 1f, 0.6f, 0.5f);
            Gizmos.DrawWireSphere(new Vector3(zonaCentro.x, 0.2f, zonaCentro.z), zonaRadio);
        }

        if (rondas == null)
            return;
        Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.9f);
        for (int i = 0; i < rondas.Length; i++)
        {
            if (rondas[i] == null) continue;
            Gizmos.DrawWireCube(rondas[i].position + Vector3.up * 0.2f, Vector3.one * 0.5f);
            Transform siguiente = rondas[(i + 1) % rondas.Length];
            if (siguiente != null)
                Gizmos.DrawLine(rondas[i].position, siguiente.position);
        }
    }
}
