using UnityEngine;

/// <summary>
/// Misión pequeña del Auditorio UTEZ: recoger 3 piezas repartidas por el nivel.
/// Al completarlas se abre la salida del corredor (ventanal).
/// </summary>
public class MisionAuditorio : MonoBehaviour, IInteractable
{
    public static int Recogidos { get; private set; }
    public static int Total { get; private set; }

    [SerializeField] string nombreObjeto = "pieza";
    [SerializeField] GameObject[] desbloquearAlCompletar;
    [SerializeField] GameObject[] activarAlCompletar;

    bool _recogido;

    // (2026-11-28) los contadores son de la escena: al morir y reintentar (o volver a entrar) la
    // escena se recarga y antes seguían sumando (2/6), así que el ventanal ya no se abría
    static UnityEngine.SceneManagement.Scene s_escena;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        Recogidos = 0;
        Total = 0;
        s_escena = default;
    }

    void Awake()
    {
        if (gameObject.scene != s_escena)
        {
            s_escena = gameObject.scene;
            Recogidos = 0;
            Total = 0;
        }
    }

    void Start()
    {
        Total++;
        // (2026-11-28) brillan como todo lo que se puede recoger
        if (GetComponent<BrilloObjeto>() == null)
            gameObject.AddComponent<BrilloObjeto>();
    }

    /// <summary>Ya están todas las piezas (la pausa marca el objetivo).</summary>
    public static bool Completa => Total > 0 && Recogidos >= Mathf.Max(3, Total);

    /// <summary>La usa el generador del nivel para dejar lista la pieza.</summary>
    public void Configurar(string nombre, GameObject[] desbloquear, GameObject[] activar)
    {
        nombreObjeto = nombre;
        desbloquearAlCompletar = desbloquear;
        activarAlCompletar = activar;
    }

    public string GetPrompt()
    {
        if (_recogido) return string.Empty;
        int total = Mathf.Max(3, Total);
        return $"E — Recoger {nombreObjeto} ({Recogidos}/{total})";
    }

    public bool CanInteract(GameObject interactor) => !_recogido;

    public void Interact(GameObject interactor)
    {
        if (_recogido) return;
        _recogido = true;
        Recogidos++;

        SonidosJuego.Confirmar();
        NoiseBus.Emit(transform.position, 9f, "pickup", gameObject);

        int total = Mathf.Max(3, Total);

        GameplayHud hud = FindAnyObjectByType<GameplayHud>();
        if (hud != null)
            hud.ShowFeedback(Recogidos >= total
                ? "¡Todo listo! Sal por el ventanal del corredor"
                : $"Pieza recogida ({Recogidos}/{total})", 3.2f);

        LevelObjectiveHud obj = FindAnyObjectByType<LevelObjectiveHud>();
        if (obj != null && Recogidos < total)
        {
            obj.SetLines("Auditorio UTEZ — Misión", new[]
            {
                $"Recoge las 3 piezas ({Recogidos}/{total})",
                "El monstruo patrulla el salón: escucha el ruido",
                "Al terminar, sal por el ventanal del corredor",
            });
        }

        if (Recogidos >= total)
        {
            if (desbloquearAlCompletar != null)
                foreach (GameObject go in desbloquearAlCompletar)
                    if (go != null) go.SetActive(false);

            if (activarAlCompletar != null)
                foreach (GameObject go in activarAlCompletar)
                    if (go != null) go.SetActive(true);

            if (obj != null)
            {
                obj.SetLines("Auditorio UTEZ — ¡Completado!", new[]
                {
                    "Las 3 piezas están contigo",
                    "Sal por el ventanal del corredor (al oeste)",
                    "La puerta ya está abierta",
                });
            }
        }

        gameObject.SetActive(false);
    }
}
