using UnityEngine;

/// <summary>
/// Bootstrap por nivel: dificultad, HUD, restaurar ítems, alerta de nivel.
/// </summary>
public class LevelBootstrap : MonoBehaviour
{
    public enum StartDifficulty
    {
        Easy,
        Medium,
        Hard
    }

    [SerializeField] string levelId = "Level_01";
    [SerializeField] StartDifficulty startDifficulty = StartDifficulty.Easy;
    [SerializeField] bool disableDynamicEscalation = true;
    [SerializeField] LevelObjectiveHud objectiveHud;
    // Legacy (ya no ocultan el tracker; la lista solo vive en pausa)
    [SerializeField] bool hideGlobalObjectiveTracker = true;
    [SerializeField] bool keepGlobalObjectiveTracker;

    [Header("Run / inventario")]
    [SerializeField] bool clearRunProgressOnThisLevel;
    [SerializeField] bool restoreRunItems = true;
    [SerializeField] ItemDefinition[] itemCatalog;

    [Header("Alertas")]
    [SerializeField] bool showLevelBanner = true;
    [SerializeField] float levelBannerSeconds = 2.8f;

    void Start()
    {
        GameManager.Ensure();
        RunProgress progress = RunProgress.Ensure();

        bool appliedCheckpoint = SaveSystem.TryApplyPendingLoad(itemCatalog);

        if (clearRunProgressOnThisLevel && !appliedCheckpoint)
            progress.Clear();

        if (objectiveHud == null)
            objectiveHud = GetComponent<LevelObjectiveHud>();

        // Siempre activo para toasts + lista en pausa (ya no pinta HUD en gameplay)
        ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
        if (tracker == null)
        {
            GameObject go = new GameObject("ObjectiveTracker");
            tracker = go.AddComponent<ObjectiveTracker>();
        }
        else
            tracker.enabled = true;

        DifficultyDirector diff = FindAnyObjectByType<DifficultyDirector>();
        if (diff != null)
        {
            if (disableDynamicEscalation)
                diff.SetEscalationEnabled(false);

            if (restoreRunItems)
                diff.SetEscalationEnabled(false);

            switch (startDifficulty)
            {
                case StartDifficulty.Medium:
                    diff.SetTier(EnemyDifficultyProfile.Tier.Medium, $"Inicio {levelId}", forceAlert: false);
                    break;
                case StartDifficulty.Hard:
                    diff.SetTier(EnemyDifficultyProfile.Tier.Hard, $"Inicio {levelId}", forceAlert: false);
                    break;
                default:
                    diff.SetTier(EnemyDifficultyProfile.Tier.Easy, $"Inicio {levelId}", forceAlert: false);
                    break;
            }
        }

        if (restoreRunItems && !appliedCheckpoint)
        {
            Inventory inventory = FindAnyObjectByType<Inventory>();
            if (inventory != null)
                progress.ApplyToInventory(inventory, itemCatalog);
        }

        // (2026-11-28) la explanada es el lobby de la campaña: al volver de un edificio apareces
        // frente a su puerta; lo recogido en la visita anterior que no se confirmó (moriste) vuelve
        if (levelId == Campana.EscenaExplanada)
        {
            FindAnyObjectByType<ElectricalPanel>()?.RestaurarCorrienteDeCampana();
            Campana.DescartarPendientes();
            if (!appliedCheckpoint && !string.IsNullOrEmpty(progress.LlegadaDesde))
                UbicarFrenteALaPuerta(progress.LlegadaDesde);
            progress.LlegadaDesde = string.Empty;
        }

        EnsureUiSystems();
        ShowEnterLevelBanner();
        Debug.Log($"[LevelBootstrap] {levelId} listo ({startDifficulty}). checkpoint={appliedCheckpoint} legacyHide={hideGlobalObjectiveTracker} keep={keepGlobalObjectiveTracker}", this);
    }

    /// <summary>Pone al jugador frente a la puerta del edificio del que viene, de espaldas a ella.</summary>
    static void UbicarFrenteALaPuerta(string escenaDeOrigen)
    {
        foreach (var portal in FindObjectsByType<BuildingPortalDoor>())
        {
            if (portal.EscenaDestino != escenaDeOrigen) continue;
            var player = FindAnyObjectByType<PlayerMotor>();
            if (!player || !player.TryGetComponent(out CharacterController controller)) return;
            Vector3 punto = portal.PuntoDeLlegada(out Vector3 mirar);
            controller.enabled = false;
            player.transform.position = punto + Vector3.up * 0.05f;
            controller.enabled = true;
            PlayerLook look = player.GetComponent<PlayerLook>();
            if (look != null) look.RestaurarMirada(mirar);
            Debug.Log($"[LevelBootstrap] Regreso desde {escenaDeOrigen}: frente a {portal.name} {punto}.");
            return;
        }
        Debug.LogWarning($"[LevelBootstrap] No hay puerta hacia {escenaDeOrigen} en la explanada: el jugador queda en el inicio.");
    }

    void ShowEnterLevelBanner()
    {
        if (!showLevelBanner)
            return;

        GameplayHud hud = FindAnyObjectByType<GameplayHud>();
        if (hud == null)
            return;

        string title = objectiveHud != null && !string.IsNullOrEmpty(objectiveHud.LevelTitle)
            ? objectiveHud.LevelTitle
            : levelId;
        hud.ShowLevelBanner(title, levelBannerSeconds);
    }

    static void EnsureUiSystems()
    {
        if (FindAnyObjectByType<PauseMenuController>() == null)
        {
            GameObject pause = new GameObject("PauseMenu");
            pause.AddComponent<PauseMenuController>();
        }

        if (FindAnyObjectByType<GameplayHud>() == null)
        {
            GameObject hud = new GameObject("GameplayHud");
            hud.AddComponent<GameplayHud>();
        }

        // (2026-11-22) nunca dejar al jugador solo: objetivo en pantalla, mapa e introducción
        // (2026-11-28) uno por uno: el CEDIM trae GuiaNivel y MapaNivel en su escena (para configurar
        // su plano) pero no Prologo, y su introducción no salía
        GuiaNivel existente = FindAnyObjectByType<GuiaNivel>();
        GameObject guia = existente != null ? existente.gameObject : new GameObject("GuiaNivel");
        if (FindAnyObjectByType<Prologo>() == null) guia.AddComponent<Prologo>();
        if (existente == null) guia.AddComponent<GuiaNivel>();
        if (FindAnyObjectByType<MapaNivel>() == null) guia.AddComponent<MapaNivel>();
    }
}
