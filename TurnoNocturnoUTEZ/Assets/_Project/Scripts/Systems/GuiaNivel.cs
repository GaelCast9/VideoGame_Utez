using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// "Nunca dejar al usuario solo" (2026-11-22, pedido del usuario). Sabe qué toca hacer en cada
/// nivel y a dónde hay que ir, y lo dice todo el tiempo:
///   · arriba a la izquierda, el OBJETIVO actual, y debajo si está en otra planta y la tecla del
///     mapa; cuando cambia, se ilumina unos segundos;
///   · el mapa (<see cref="MapaNivel"/>) marca <see cref="Destino"/>;
///   · si pasa mucho tiempo sin avanzar, una pista en la franja de avisos.
///
/// El paso se deduce del estado del juego, no de una lista guardada: lo que llevas en el
/// inventario, si el gabinete ya tiene corriente, si cruzaste el portón y en qué planta estás.
/// Así funciona igual al empezar, al continuar una partida y al abrir un nivel directo.
/// La agrega <see cref="LevelBootstrap"/> en cada nivel.
/// </summary>
public class GuiaNivel : MonoBehaviour
{
    public static GuiaNivel Instancia { get; private set; }

    [Tooltip("Segundos de juego en el mismo objetivo antes de la primera pista.")]
    [SerializeField] float primeraPista = 75f;
    [Tooltip("Segundos entre una pista y la siguiente.")]
    [SerializeField] float entrePistas = 150f;

    public string Objetivo { get; private set; } = string.Empty;
    /// <summary>Lo de abajo del objetivo: "Está arriba: sube por la escalera".</summary>
    public string Detalle { get; private set; } = string.Empty;
    public bool TieneDestino { get; private set; }
    public Vector3 Destino { get; private set; }
    public bool TieneSalida { get; private set; }
    public Vector3 Salida { get; private set; }

    string _escena;
    CedimPrototipo _cedim;
    Transform _jugador;
    Inventory _inventario;
    float _proximoCalculo;
    float _enEstePaso;
    float _proximaPista;
    int _pistas;
    float _resaltarDesde = -100f;
    bool _primero = true;

    public static string TeclaMapa => Mando.Conectado ? "Cruceta arriba" : "M";

    void Awake()
    {
        Instancia = this;
        _escena = SceneManager.GetActiveScene().name;
        _cedim = GetComponent<CedimPrototipo>();
        _proximaPista = primeraPista;
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    void Update()
    {
        if (Time.unscaledTime >= _proximoCalculo)
        {
            _proximoCalculo = Time.unscaledTime + 0.25f;
            Calcular();
        }

        // las pistas cuentan tiempo de juego: no corren en pausa ni en la introducción, y sí
        // escondido o con el mapa abierto (es justo cuando uno se pierde)
        if (string.IsNullOrEmpty(Objetivo) || Time.timeScale <= 0.01f || Prologo.Abierto)
            return;
        _enEstePaso += Time.deltaTime;
        if (_enEstePaso < _proximaPista)
            return;

        GameplayHud hud = FindAnyObjectByType<GameplayHud>();
        if (hud == null || MapaNivel.Abierto)
            return;
        string pista = _escena == "Level_Biblioteca"
            ? (_pistas % 2 == 0
                ? "Al Velador le atrae la luz, no el ruido: con la linterna apagada no te encuentra."
                : "Las lámparas que enciendes se quedan prendidas, y él ronda esas salas. Vuelve a oscuras.")
            : _escena == "Level_Docencia3"
            ? "Sigue el punto del mapa. La mirilla permite vigilar el pasillo. Si pierdes de vista al Vigilante, te perseguirá."
            : _cedim != null && _pistas % 2 == 1
            ? "El Operador sigue la corriente. Busca en las lámparas el símbolo del tablero."
            : _pistas % 2 == 0
            ? $"¿No sabes a dónde ir? Abre el mapa ({TeclaMapa}): el círculo rojo es tu objetivo."
            : "Los objetos que brillan se pueden recoger. Si la entidad te ve, rompe la línea de vista y escóndete.";
        hud.ShowFeedback(pista, 6.5f);
        _pistas++;
        _proximaPista = _enEstePaso + entrePistas;
    }

    // ------------------------------------------------------------------ qué toca

    void Calcular()
    {
        if (_jugador == null)
        {
            PlayerMotor m = FindAnyObjectByType<PlayerMotor>();
            if (m != null) { _jugador = m.transform; _inventario = m.GetComponent<Inventory>(); }
        }

        string objetivo;
        Vector3? destino;
        Vector3? salida = BuscarSalida();

        switch (_escena)
        {
            case "Level_01":
                if (Tiene("key_aula")) { objetivo = "Sal por la puerta lateral (EXIT) del pasillo"; destino = salida; }
                else { objetivo = "Consigue la llave del laboratorio de la planta alta"; destino = BuscarObjeto("key_aula"); }
                break;

            case "Level_02":
                if (Tiene("fuse_industrial")) { objetivo = "Sal por el acceso principal del vestíbulo"; destino = salida; }
                else { objetivo = "Busca el fusible en la bodega del ala de Soporte"; destino = BuscarObjeto("fuse_industrial"); }
                break;

            case "Level_03":
            {
                ExitGate porton = FindAnyObjectByType<ExitGate>();
                ElectricalPanel gabinete = FindAnyObjectByType<ElectricalPanel>();
                bool corriente = (gabinete != null && gabinete.IsPowered) || (porton != null && porton.IsUnlocked);
                if (porton != null && porton.HasEscaped) { objetivo = string.Empty; destino = null; }
                else if (corriente)
                {
                    objetivo = porton != null && porton.IsOpening
                        ? "El portón se está abriendo: escóndete y crúzalo en cuanto abra"
                        : "Cruza el portón del campus";
                    destino = porton != null ? porton.transform.position : salida;
                }
                else if (gabinete != null && gabinete.RequiereOrdenCedim && !Campana.Todos)
                {
                    // (2026-11-28) la explanada es el lobby: el siguiente edificio abierto y su puerta
                    Campana.Edificio sig = Campana.Siguiente();
                    if (sig != null)
                    {
                        objetivo = $"Entra {sig.conArticulo} por su puerta (luz verde) · evacuados {Campana.Cuantos}/{Campana.Total}";
                        var portal = System.Array.Find(FindObjectsByType<BuildingPortalDoor>(),
                            puerta => puerta.EscenaDestino == sig.escena);
                        destino = portal != null ? portal.transform.position : (Vector3?)null;
                    }
                    else
                    {
                        objetivo = $"Evacúa los edificios que faltan: {Campana.Faltantes()}";
                        destino = null;
                    }
                }
                else if (Tiene("fuse_industrial"))
                {
                    objetivo = "Mete el fusible en el gabinete eléctrico (esquina noreste del estacionamiento)";
                    destino = gabinete != null ? gabinete.transform.position : (Vector3?)null;
                }
                else { objetivo = "Busca el fusible de repuesto en el estacionamiento"; destino = BuscarObjeto("fuse_industrial"); }
                break;
            }

            case "Level_Cedim_Prototipo" when _cedim != null:
                objetivo = CedimPrototipo.Instruccion(_cedim.PasoActual);
                destino = _cedim.Posicion(_cedim.PasoActual);
                salida = _cedim.Posicion(CedimEstacion.Tipo.Salida);
                break;

            case "Level_Docencia3":
            {
                VigilanteMirada vigilante = FindAnyObjectByType<VigilanteMirada>();
                salida = vigilante != null ? vigilante.PosicionSalida : null;
                if (vigilante != null && !vigilante.RegistroActivo)
                {
                    objetivo = "Pisa el registro de brigada en el aula 101";
                    destino = vigilante.PosicionRegistro;
                }
                else if (vigilante != null && !vigilante.PlacaActivada)
                {
                    objetivo = "Activa la placa del laboratorio en planta alta";
                    destino = vigilante.PosicionPlaca;
                }
                else
                {
                    objetivo = "Sal por la puerta lateral o el atajo de planta alta";
                    destino = salida;
                }
                break;
            }

            case "Level_Poolrooms":
            {
                // (2026-11-28) con el inventario de la campaña ya traes un fusible del nivel 2: la
                // salida depende de las válvulas, no del fusible
                int totalValv = Mathf.Max(3, PoolValve.TotalValves);
                if (PoolValve.ValvesActivated >= totalValv)
                {
                    objetivo = "Esclusa abierta: sal por la Cámara Norte (el fusible de repuesto está ahí)";
                    destino = salida ?? BuscarObjeto("fuse_industrial");
                }
                else
                {
                    objetivo = $"Explora las 3 alas y gira las válvulas en lo seco ({PoolValve.ValvesActivated}/{totalValv})";
                    destino = BuscarValvulaPendiente(_jugador != null ? _jugador.position : Vector3.zero);
                }
                break;
            }

            case "Level_Auditorio":
            {
                int rec = MisionAuditorio.Recogidos;
                int tot = Mathf.Max(3, MisionAuditorio.Total);
                if (rec < tot)
                {
                    objetivo = $"Recoge las piezas del auditorio ({rec}/{tot})";
                    destino = BuscarMision(_jugador != null ? _jugador.position : Vector3.zero);
                }
                else
                {
                    objetivo = "Sal por el ventanal del corredor (al oeste)";
                    destino = salida ?? new Vector3(-20.6f, 1.2f, 0f);
                }
                break;
            }

            // (2026-12-02) la Biblioteca: encender las lámparas del archivo y salir por servicio
            case "Level_Biblioteca":
            {
                int total = LamparaEmergencia.Total;
                if (total > 0 && LamparaEmergencia.Encendidas < total)
                {
                    objetivo = $"Enciende las lámparas de emergencia del archivo ({LamparaEmergencia.Encendidas}/{total})";
                    destino = BuscarLamparaApagada(_jugador != null ? _jugador.position : Vector3.zero);
                }
                else
                {
                    objetivo = "Sal por la puerta de servicio del vestíbulo";
                    destino = salida;
                }
                break;
            }

            default:
                objetivo = "Encuentra la salida";
                destino = salida;
                break;
        }

        // en otra planta: dilo y que el mapa mande a la escalera
        string detalle = string.Empty;
        if (destino.HasValue && _jugador != null)
        {
            PlanoNivel plano = PlanoNivel.Actual;
            int pisoJugador = plano.PisoDe(_jugador.position);
            int pisoDestino = plano.PisoDe(destino.Value);
            if (pisoDestino > pisoJugador) detalle = "Está en la planta alta: sube por la escalera";
            else if (pisoDestino < pisoJugador) detalle = "Está en la planta baja: baja por la escalera";
        }

        if (objetivo != Objetivo)
        {
            if (!_primero) SonidosJuego.Confirmar();
            _resaltarDesde = Time.unscaledTime;
            _enEstePaso = 0f;
            _proximaPista = primeraPista;
            _primero = false;
        }

        Objetivo = objetivo;
        Detalle = detalle;
        TieneDestino = destino.HasValue;
        Destino = destino ?? Vector3.zero;
        TieneSalida = salida.HasValue;
        Salida = salida ?? Vector3.zero;
    }

    bool Tiene(string id) => _inventario != null && _inventario.HasItemId(id);

    static Vector3? BuscarObjeto(string id)
    {
        foreach (ItemPickup p in FindObjectsByType<ItemPickup>())
        {
            if (!p.isActiveAndEnabled) continue;
            ItemDefinition item = p.Item;
            if (item != null && item.Id == id && p.CanInteract(null))
                return p.transform.position;
        }
        return null;
    }

    static Vector3? BuscarMision(Vector3 desde)
    {
        Vector3? mejor = null;
        float dist = float.MaxValue;

        foreach (MisionAuditorio m in FindObjectsByType<MisionAuditorio>())
        {
            if (m == null || !m.isActiveAndEnabled) continue;
            float d = Vector3.Distance(desde, m.transform.position);
            if (d < dist)
            {
                dist = d;
                mejor = m.transform.position;
            }
        }

        return mejor;
    }

    static Vector3? BuscarSalida()
    {
        foreach (LevelCompleteTrigger t in FindObjectsByType<LevelCompleteTrigger>())
            if (t.isActiveAndEnabled) return t.transform.position;
        ExitGate porton = FindAnyObjectByType<ExitGate>();
        return porton != null ? porton.transform.position : (Vector3?)null;
    }

    static Vector3? BuscarLamparaApagada(Vector3 desde)
    {
        LamparaEmergencia mejor = null;
        float mejorDist = float.MaxValue;
        foreach (LamparaEmergencia l in FindObjectsByType<LamparaEmergencia>())
        {
            if (l == null || !l.isActiveAndEnabled || l.Encendida) continue;
            float d = (l.transform.position - desde).sqrMagnitude;
            if (d < mejorDist)
            {
                mejorDist = d;
                mejor = l;
            }
        }
        return mejor != null ? mejor.transform.position : (Vector3?)null;
    }

    static Vector3? BuscarValvulaPendiente(Vector3 desde)
    {
        PoolValve mejor = null;
        float mejorDist = float.MaxValue;
        foreach (PoolValve v in FindObjectsByType<PoolValve>())
        {
            if (v == null || !v.isActiveAndEnabled || v.IsActivated) continue;
            float d = (v.transform.position - desde).sqrMagnitude;
            if (d < mejorDist)
            {
                mejorDist = d;
                mejor = v;
            }
        }
        return mejor != null ? mejor.transform.position : (Vector3?)null;
    }

    /// <summary>Distancia en planta del jugador al destino (o -1).</summary>
    public float DistanciaAlDestino()
    {
        if (!TieneDestino || _jugador == null) return -1f;
        Vector3 d = Destino - _jugador.position;
        d.y = 0f;
        return d.magnitude;
    }

    // ------------------------------------------------------------------ en pantalla

    void OnGUI()
    {
        if (string.IsNullOrEmpty(Objetivo) || !SeVe())
            return;

        TemaUI.Usar();
        TemaUI.Escalar(out float _);

        float t = Time.unscaledTime - _resaltarDesde;
        float brillo = Mathf.Clamp01(1f - (t - 2.5f) / 1.5f);      // 1 recién cambiado → 0

        const float x = 40f, w = 620f;
        float y = 34f;

        var encabezado = new GUIStyle(TemaUI.Encabezado) { fontSize = 15 };
        Color c = Color.Lerp(TemaUI.HuesoTenue, TemaUI.Fluorescente, brillo);
        encabezado.normal.textColor = c;
        TemaUI.ConSombra(new Rect(x, y, w, 22f), brillo > 0.05f ? "NUEVO OBJETIVO" : "OBJETIVO", encabezado);
        TemaUI.Raya(x, y + 23f, 36f + 80f * brillo);

        var texto = new GUIStyle(GUI.skin.label) { fontSize = 22, font = TemaUI.FuenteFuerte, wordWrap = true };
        texto.normal.textColor = Color.Lerp(TemaUI.Hueso, TemaUI.Fluorescente, brillo * 0.6f);
        float alto = texto.CalcHeight(new GUIContent(Objetivo), w);
        TemaUI.ConSombra(new Rect(x, y + 30f, w, alto), Objetivo, texto);

        var nota = new GUIStyle(TemaUI.Nota) { fontSize = 17, wordWrap = true };
        string abajo = string.IsNullOrEmpty(Detalle) ? $"{TeclaMapa}: mapa" : $"{Detalle}   ·   {TeclaMapa}: mapa";
        TemaUI.ConSombra(new Rect(x, y + 32f + alto, w, 24f), abajo, nota);

        TemaUI.SinEscala();
    }

    static bool SeVe()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && (gm.IsPaused || gm.BlockGameplayInput)) return false;
        if (Time.timeScale <= 0.01f) return false;
        return !Prologo.Abierto && !MapaNivel.Abierto && !InventarioUI.IsOpen && !AtrapadaJugador.Activa;
    }
}
