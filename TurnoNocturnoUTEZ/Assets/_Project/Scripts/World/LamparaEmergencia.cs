using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lámpara de emergencia del archivo de la Biblioteca (2026-12-02, ver
/// 02-tecnico/38-nivel-biblioteca.md). La misión del nivel: encender todas.
///
/// Al encenderla con E:
///   · su luz QUEDA prendida para siempre (no se vuelve a apagar),
///   · hace ruido (el balastro arrancando), y
///   · el <see cref="Velador"/> empieza a rondar sus alrededores
///     (<see cref="LuzAlAzar"/>): cada tarea que completas deja una luz fija y hace el camino de
///     vuelta más peligroso. Esa es la mecánica del nivel.
///
/// Con todas encendidas se abre la salida (<see cref="Campana.SalidaLista"/>, caso "biblioteca").
///
/// <b>Los contadores se cuentan, no se suman.</b> <see cref="PoolValve"/> y
/// <see cref="MisionAuditorio"/> suman en <c>Start</c> y resetean en <c>Awake</c>, y eso se
/// desincroniza si un objeto entra en escena más tarde o si Unity reutiliza el handle de la escena
/// al recargarla (E3 y E6 de la auditoría 37). Aquí cada <c>Start</c> y cada interacción recuentan
/// desde la escena, así que es imposible que el total mienta.
/// </summary>
public sealed class LamparaEmergencia : MonoBehaviour, IInteractable
{
    /// <summary>Cuántas están encendidas ahora mismo.</summary>
    public static int Encendidas { get; private set; }
    /// <summary>Cuántas hay en la escena (0 si el nivel no tiene ninguna).</summary>
    public static int Total { get; private set; }

    [SerializeField] string nombre = "lámpara de emergencia";
    [Tooltip("La luz que se prende. Vacío = la primera Light de los hijos.")]
    [SerializeField] Light luz;
    [Tooltip("Las mallas que se ponen a brillar (el tubo). Vacío = las de los hijos con _EmissionColor.")]
    [SerializeField] Renderer[] tubos;
    [ColorUsage(false, true)]
    [SerializeField] Color emisionEncendida = new Color(2.4f, 2.5f, 2.1f);
    [Tooltip("Radio del ruido del balastro al arrancar, en metros.")]
    [SerializeField] float radioRuido = 14f;

    [Header("Al completar todas")]
    [Tooltip("Objetos que se desactivan (el bloqueo de la salida).")]
    [SerializeField] GameObject[] desbloquearAlCompletar;
    [Tooltip("Objetos que se activan (el trigger de salida).")]
    [SerializeField] GameObject[] activarAlCompletar;

    static readonly int EmisionId = Shader.PropertyToID("_EmissionColor");
    static readonly List<Vector3> s_luces = new List<Vector3>();

    MaterialPropertyBlock _bloque;
    bool _encendida;

    public bool Encendida => _encendida;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        Encendidas = 0;
        Total = 0;
        s_luces.Clear();
    }

    void Awake()
    {
        if (luz == null) luz = GetComponentInChildren<Light>(true);
        if (tubos == null || tubos.Length == 0) tubos = GetComponentsInChildren<Renderer>(true);
        _bloque = new MaterialPropertyBlock();
    }

    void Start()
    {
        Recontar();
        Pintar();
        // igual que los objetos que se pueden recoger: brilla para que se vea que se puede usar
        if (GetComponent<BrilloObjeto>() == null)
            gameObject.AddComponent<BrilloObjeto>();
    }

    /// <summary>Vuelve a leer la escena: así los contadores nunca se desincronizan.</summary>
    static void Recontar()
    {
        LamparaEmergencia[] todas = FindObjectsByType<LamparaEmergencia>(FindObjectsInactive.Include);
        Total = todas.Length;
        int n = 0;
        s_luces.Clear();
        for (int i = 0; i < todas.Length; i++)
        {
            if (todas[i] == null || !todas[i]._encendida) continue;
            n++;
            s_luces.Add(todas[i].transform.position);
        }
        Encendidas = n;
    }

    /// <summary>
    /// La posición de una lámpara encendida al azar, o null si todas siguen apagadas.
    /// La usa la ronda del <see cref="Velador"/>.
    /// </summary>
    public static Vector3? LuzAlAzar()
    {
        if (s_luces.Count == 0)
            return null;
        return s_luces[Random.Range(0, s_luces.Count)];
    }

    // ------------------------------------------------------------------ interacción

    public string GetPrompt()
    {
        if (_encendida)
            return $"Encendida ({Encendidas}/{Mathf.Max(1, Total)})";
        return $"E — Encender la {nombre} ({Encendidas}/{Mathf.Max(1, Total)})";
    }

    public bool CanInteract(GameObject interactor) => !_encendida;

    public void Interact(GameObject interactor)
    {
        if (_encendida)
            return;

        _encendida = true;
        Recontar();
        Pintar();

        SonidosJuego.Confirmar();
        // el balastro arranca con un chasquido: el Espectro no está aquí, pero el ruido avisa
        // al jugador de que acaba de hacer algo que se oye
        NoiseBus.Emit(transform.position, radioRuido, "power_restored", gameObject);

        bool completo = Total > 0 && Encendidas >= Total;
        GameplayHud hud = FindAnyObjectByType<GameplayHud>();
        if (hud != null)
            hud.ShowFeedback(completo
                ? "Archivo iluminado. La puerta de servicio ya abre... y el Velador tiene dónde rondar."
                : $"Lámpara encendida ({Encendidas}/{Total}). La luz se queda prendida: cuidado al volver.", 3.6f);

        ActualizarObjetivos(completo);

        if (!completo)
            return;

        if (desbloquearAlCompletar != null)
            foreach (GameObject go in desbloquearAlCompletar)
                if (go != null) go.SetActive(false);

        if (activarAlCompletar != null)
            foreach (GameObject go in activarAlCompletar)
                if (go != null) go.SetActive(true);
    }

    static void ActualizarObjetivos(bool completo)
    {
        LevelObjectiveHud hud = FindAnyObjectByType<LevelObjectiveHud>();
        if (hud == null)
            return;

        hud.SetLines(completo ? "Biblioteca UTEZ — ¡Archivo iluminado!" : "Biblioteca UTEZ — El Velador",
            completo
                ? new[]
                {
                    $"1. Lámparas de emergencia encendidas ({Encendidas}/{Total}) — COMPLETADO",
                    "2. Sal por la puerta de servicio del vestíbulo",
                    "3. Apaga la linterna para cruzar las salas iluminadas",
                }
                : new[]
                {
                    $"1. Enciende las lámparas de emergencia del archivo ({Encendidas}/{Total})",
                    "2. Con la linterna encendida, el Velador va directo por ti: apágala (F)",
                    "3. Las estanterías cortan la línea de vista; los casilleros también valen",
                });
    }

    // ------------------------------------------------------------------ lo que se ve

    void Pintar()
    {
        if (luz != null)
            luz.enabled = _encendida;

        if (tubos == null)
            return;
        _bloque ??= new MaterialPropertyBlock();
        Color c = _encendida ? emisionEncendida : Color.black;
        foreach (Renderer r in tubos)
        {
            if (r == null) continue;
            r.GetPropertyBlock(_bloque);
            _bloque.SetColor(EmisionId, c);
            r.SetPropertyBlock(_bloque);
        }
    }

    /// <summary>La usa el generador del nivel para dejarla lista sin tocar el Inspector.</summary>
    public void Configurar(string comoSeLlama, Light suLuz, Renderer[] susTubos,
        GameObject[] desbloquear, GameObject[] activar)
    {
        nombre = comoSeLlama;
        luz = suLuz;
        tubos = susTubos;
        desbloquearAlCompletar = desbloquear;
        activarAlCompletar = activar;
    }
}
