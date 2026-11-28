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

        if (levelId == "Level_03")
        {
            FindAnyObjectByType<ElectricalPanel>()?.RestaurarCorrienteDeCampana();
            if (progress.RegresoDesdeCedim)
            {
                progress.RegresoDesdeCedim = false;
                if (!appliedCheckpoint) UbicarRegresoCedim();
            }
        }

        EnsureUiSystems();
        ShowEnterLevelBanner();
        Debug.Log($"[LevelBootstrap] {levelId} listo ({startDifficulty}). checkpoint={appliedCheckpoint} legacyHide={hideGlobalObjectiveTracker} keep={keepGlobalObjectiveTracker}", this);
    }

    static void UbicarRegresoCedim()
    {
        foreach (var portal in FindObjectsByType<BuildingPortalDoor>(FindObjectsSortMode.None))
        {
            var llegada = portal.LlegadaDesdeCedim;
            if (!llegada) continue;
            var player = FindAnyObjectByType<PlayerMotor>();
            if (!player || !player.TryGetComponent(out CharacterController controller)) return;
            controller.enabled = false;
            player.transform.position = llegada.position;
            controller.enabled = true;
            player.GetComponent<PlayerLook>().RestaurarMirada(llegada.forward);
            return;
        }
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
        if (FindAnyObjectByType<GuiaNivel>() == null)
        {
            GameObject guia = new GameObject("GuiaNivel");
            guia.AddComponent<Prologo>();
            guia.AddComponent<GuiaNivel>();
            guia.AddComponent<MapaNivel>();
        }
    }
}
