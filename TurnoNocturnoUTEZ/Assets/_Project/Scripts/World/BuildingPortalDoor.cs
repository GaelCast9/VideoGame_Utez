using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Puerta de acceso a otro edificio o nivel (por ejemplo, del Exterior Level_03 hacia Level_Poolrooms).
///
/// (2026-11-28) En la campaña con la explanada (<see cref="Campana"/>):
///   · en la explanada, la puerta de cada edificio sabe si está abierta, cerrada (y por qué) o ya
///     evacuada, y lo dice con una luz sobre la puerta: verde, roja o blanca;
///   · al volver de ese edificio el jugador aparece frente a ella (<see cref="PuntoDeLlegada"/>);
///   · dentro de un edificio, la puerta que lleva a la explanada lo da por evacuado.
/// Los campos de antes (Lalo) siguen funcionando: la placa del Vigilante, cerrar con corriente,
/// el ítem requerido y la llegada desde el CEDIM.
/// </summary>
public class BuildingPortalDoor : MonoBehaviour, IInteractable
{
    [Header("Destino")]
    [SerializeField] string portalName = "Complejo Poolrooms";
    [SerializeField] string targetSceneName = "Level_Poolrooms";

    [Header("Acceso")]
    [SerializeField] string requiredItemId = "";
    [SerializeField] string lockedPrompt = "E — Bloqueado";
    [SerializeField] string enterPrompt = "E — Entrar a Poolrooms";
    [SerializeField] string lockedFeedback = "La puerta está cerrada con llave.";
    [SerializeField] ElectricalPanel cerrarSiTieneCorriente;

    [SerializeField] VigilanteMirada controlEvacuacion;
    [SerializeField] bool requiereEvacuacionDocencia3;
    [SerializeField] Transform llegadaDesdeCedim;

    [Header("Explanada (2026-11-28)")]
    [Tooltip("Dónde aparece el jugador al volver de este edificio. Vacío = 2 m frente a la puerta, sobre el NavMesh.")]
    [SerializeField] Transform llegada;
    [SerializeField] bool indicadorDeEstado = true;

    public string EscenaDestino => targetSceneName;
    public Transform LlegadaDesdeCedim => llegadaDesdeCedim;
    public string Nombre => portalName;

    /// <summary>El edificio al que lleva (null si no es una puerta de la campaña).</summary>
    public Campana.Edificio Edificio => Campana.DeEscena(targetSceneName);
    bool VaALaExplanada => targetSceneName == Campana.EscenaExplanada;

    public enum Estado { Abierta, Cerrada, Evacuado }

    public void ConfigurarAccesoCedim(Transform llegada)
    {
        requiereEvacuacionDocencia3 = true;
        llegadaDesdeCedim = llegada;
        lockedFeedback = lockedPrompt = "Completa la evacuación de Docencia 3 para acceder al CEDIM.";
    }

    public void RequerirEvacuacion(VigilanteMirada control)
    {
        controlEvacuacion = control;
        lockedFeedback = lockedPrompt = "Activa el control en el laboratorio de planta alta";
    }

    /// <summary>La usa el armado de la explanada (Dev_Explanada) para las puertas nuevas.</summary>
    public void ConfigurarExplanada(Transform puntoLlegada) => llegada = puntoLlegada;

    Inventory _cachedInventory;
    readonly System.Collections.Generic.List<MeshRenderer> _indicadores = new();
    MaterialPropertyBlock _bloque;
    Light _luzPuerta;

    /// <summary>Cómo está la puerta ahora.</summary>
    public Estado EstadoActual
    {
        get
        {
            Campana.Edificio e = Edificio;
            if (e != null && Campana.Terminado(e.id)) return Estado.Evacuado;
            return HasAccess(null) ? Estado.Abierta : Estado.Cerrada;
        }
    }

    bool HasAccess(GameObject interactor)
    {
        if (controlEvacuacion != null && !controlEvacuacion.PlacaActivada) return false;

        Campana.Edificio e = Edificio;
        if (e != null)
        {
            if (Campana.Terminado(e.id) || !Campana.Abierto(e)) return false;
        }
        else if (requiereEvacuacionDocencia3 && RunProgress.Instance?.Docencia3Evacuada != true)
            return false;

        if (cerrarSiTieneCorriente != null && cerrarSiTieneCorriente.IsPowered)
            return false;
        if (string.IsNullOrEmpty(requiredItemId))
            return true;

        Inventory inv = interactor != null ? interactor.GetComponent<Inventory>() : _cachedInventory;
        if (inv == null)
        {
            _cachedInventory = FindAnyObjectByType<Inventory>();
            inv = _cachedInventory;
        }

        return inv != null && inv.HasItemId(requiredItemId);
    }

    /// <summary>Por qué está cerrada (lo que dicen el aviso y la puerta).</summary>
    string MotivoCerrada()
    {
        Campana.Edificio e = Edificio;
        if (e != null)
        {
            if (Campana.Terminado(e.id)) return $"{e.nombre}: ya evacuado.";
            if (!Campana.Abierto(e)) return e.requisito + ".";
        }
        return lockedFeedback;
    }

    public void CerrarAlActivar(ElectricalPanel gabinete, string aviso)
    {
        cerrarSiTieneCorriente = gabinete;
        lockedPrompt = aviso;
        lockedFeedback = aviso;
    }

    public void Configurar(string nombre, string escenaDestino, string itemRequerido, string promptBloqueado, string promptEntrar)
    {
        portalName = nombre;
        targetSceneName = escenaDestino;
        requiredItemId = itemRequerido;
        lockedPrompt = promptBloqueado;
        enterPrompt = promptEntrar;
    }

    public string GetPrompt()
    {
        // (2026-12-02) la salida de un edificio dice qué le falta antes de pulsar E
        if (HasAccess(null))
            return VaALaExplanada && Campana.Actual != null && !Campana.SalidaLista(out string falta)
                ? falta
                : enterPrompt;
        Campana.Edificio e = Edificio;
        if (e != null && (Campana.Terminado(e.id) || !Campana.Abierto(e))) return MotivoCerrada();
        return lockedPrompt;
    }

    public bool CanInteract(GameObject interactor)
    {
        return !string.IsNullOrEmpty(targetSceneName);
    }

    public void Interact(GameObject interactor)
    {
        if (interactor == null || string.IsNullOrEmpty(targetSceneName))
            return;

        if (!HasAccess(interactor))
        {
            NoiseBus.Emit(transform.position, 3f, "door_locked_rattle", gameObject);
            SonidosJuego.Error();
            GameplayHud hud = FindAnyObjectByType<GameplayHud>();
            if (hud != null)
                hud.ShowFeedback(MotivoCerrada(), 2.6f);
            return;
        }

        // (2026-12-02) la salida de un edificio pide su condicion, igual que LevelCompleteTrigger:
        // sin esto se podia entrar, dar media vuelta y salir con el edificio dado por evacuado
        if (VaALaExplanada && Campana.Actual != null && !Campana.SalidaLista(out string motivoSalida))
        {
            NoiseBus.Emit(transform.position, 3f, "door_locked_rattle", gameObject);
            SonidosJuego.Error();
            GameplayHud avisoSalida = FindAnyObjectByType<GameplayHud>();
            if (avisoSalida != null)
                avisoSalida.ShowFeedback(motivoSalida, 3.5f);
            return;
        }

        NoiseBus.Emit(transform.position, 5f, "door_open", gameObject);
        SonidosJuego.Confirmar();
        Inventory inventario = interactor.GetComponent<Inventory>();

        // de un edificio de vuelta a la explanada: queda evacuado y apareces frente a su puerta
        if (VaALaExplanada && Campana.Actual != null)
        {
            Campana.VolverALaExplanada(inventario);
            return;
        }

        var progreso = RunProgress.Ensure();
        Campana.ConfirmarRecogidos();
        progreso.RememberFromInventory(inventario);
        Prologo.Pedir(targetSceneName);
        SceneManager.LoadScene(targetSceneName);
    }

    // ------------------------------------------------------------------ llegada

    /// <summary>
    /// Dónde aparece el jugador al volver de este edificio y hacia dónde mira (de espaldas a la
    /// puerta). La puerta mira hacia adentro del edificio, así que la explanada queda detrás.
    /// </summary>
    public Vector3 PuntoDeLlegada(out Vector3 mirar)
    {
        Transform fijo = llegada != null ? llegada : llegadaDesdeCedim;
        if (fijo != null)
        {
            mirar = fijo.forward;
            return fijo.position;
        }

        Vector3 afuera = -transform.forward;
        afuera.y = 0f;
        if (afuera.sqrMagnitude < 0.01f) afuera = Vector3.back;
        afuera.Normalize();
        mirar = afuera;

        foreach (float lado in new[] { 1f, -1f })
        {
            Vector3 p = transform.position + afuera * (2.2f * lado);
            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
            {
                mirar = afuera * lado;
                return hit.position;
            }
        }
        return transform.position + afuera * 2.2f;
    }

    // ------------------------------------------------------------------ luz de estado

    void Start()
    {
        if (!indicadorDeEstado || Edificio == null || !Campana.EnExplanada)
            return;
        CrearIndicador();
        ActualizarIndicador();
    }

    static Material s_indicador;

    // Un foco y una franja sobre el dintel con el color del estado, y la luz propia de la puerta
    // (la "Luz" que le puso Lalo, cálida) teñida del mismo color: se lee de lejos en la niebla.
    void CrearIndicador()
    {
        foreach (Light l in GetComponentsInChildren<Light>(true))
            if (l.type == LightType.Point) { _luzPuerta = l; break; }

        if (s_indicador == null)
        {
            Shader brillo = Resources.Load<Shader>("Shaders/BrilloObjeto");
            if (brillo == null) return;
            s_indicador = new Material(brillo) { name = "Indicador (juego)", hideFlags = HideFlags.HideAndDontSave };
        }
        _bloque = new MaterialPropertyBlock();

        Vector3 afuera = -transform.forward;
        afuera.y = 0f;
        afuera.Normalize();
        Collider col = GetComponentInChildren<Collider>();
        Bounds b = col != null ? col.bounds : new Bounds(transform.position, new Vector3(1.8f, 2.4f, 1.8f));
        float ancho = Mathf.Max(0.8f, Mathf.Max(b.size.x, b.size.z));
        Vector3 lado = Vector3.Cross(Vector3.up, afuera);
        Vector3 frente = new Vector3(b.center.x, b.max.y, b.center.z) + afuera * (Mathf.Min(b.extents.x, b.extents.z) + 0.06f);

        Crear(PrimitiveType.Sphere, "Indicador_Foco", frente + Vector3.up * 0.24f, Quaternion.identity, Vector3.one * 0.2f);
        Crear(PrimitiveType.Cube, "Indicador_Franja", frente + Vector3.up * 0.04f, Quaternion.LookRotation(lado, Vector3.up),
            new Vector3(0.04f, 0.07f, ancho));
    }

    void Crear(PrimitiveType tipo, string nombre, Vector3 pos, Quaternion rot, Vector3 escala)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(transform, true);
        go.transform.SetPositionAndRotation(pos, rot);
        go.transform.localScale = Vector3.one;
        go.transform.localScale = new Vector3(escala.x / transform.lossyScale.x, escala.y / transform.lossyScale.y, escala.z / transform.lossyScale.z);
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = s_indicador;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        _indicadores.Add(r);
    }

    public void ActualizarIndicador()
    {
        if (_indicadores.Count == 0) return;
        Color c;
        switch (EstadoActual)
        {
            case Estado.Evacuado: c = new Color(0.62f, 0.78f, 1f); break;
            case Estado.Abierta: c = new Color(0.10f, 1f, 0.25f); break;
            default: c = new Color(1f, 0.06f, 0.04f); break;
        }
        // intensidad moderada: más alto, el tonemapping lo vuelve blanco
        _bloque.SetColor("_Color", c);
        _bloque.SetFloat("_Intensidad", 1.15f);
        _bloque.SetFloat("_Base", 0.85f);
        foreach (MeshRenderer r in _indicadores) if (r != null) r.SetPropertyBlock(_bloque);
        if (_luzPuerta != null) _luzPuerta.color = Color.Lerp(c, Color.white, 0.25f);
    }

    float _siguiente;

    void Update()
    {
        // la corriente del gabinete puede cerrar las puertas mientras estás en la explanada
        if (_indicadores.Count == 0 || Time.unscaledTime < _siguiente) return;
        _siguiente = Time.unscaledTime + 0.5f;
        ActualizarIndicador();
    }
}
