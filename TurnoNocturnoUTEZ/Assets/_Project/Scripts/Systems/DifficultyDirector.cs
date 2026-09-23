using System;
using UnityEngine;

/// <summary>
/// Escala la dificultad del enemigo según progreso (GDD §20).
/// Fácil → Media (llave) → Alta (energía restaurada). Alerta on-screen al cambiar.
/// </summary>
public class DifficultyDirector : MonoBehaviour
{
    public static event Action<EnemyDifficultyProfile, EnemyDifficultyProfile> OnDifficultyChanged;

    [Header("Perfiles")]
    [SerializeField] EnemyDifficultyProfile easyProfile;
    [SerializeField] EnemyDifficultyProfile mediumProfile;
    [SerializeField] EnemyDifficultyProfile hardProfile;

    [Header("Triggers")]
    [SerializeField] string keyItemId = "key_aula";
    [SerializeField] bool escalateOnKey = true;
    [SerializeField] bool escalateOnPower = true;

    [Header("UI alerta")]
    [SerializeField] bool showAlert = true;
    [SerializeField] float alertDuration = 4.5f;

    [Header("Debug")]
    [SerializeField] bool logChanges = true;

    EnemyDifficultyProfile _current;
    EnemyBrain[] _enemies;
    float _alertUntil;
    string _alertTitle = string.Empty;
    string _alertBody = string.Empty;
    Color _alertColor = Color.white;
    bool _gotKey;
    bool _gotPower;

    public EnemyDifficultyProfile CurrentProfile => _current;
    public EnemyDifficultyProfile.Tier CurrentTier =>
        _current != null ? _current.tier : EnemyDifficultyProfile.Tier.Easy;

    public void SetEscalationEnabled(bool enabled)
    {
        escalateOnKey = enabled;
        escalateOnPower = enabled;
    }

    void OnEnable()
    {
        Inventory.OnItemAdded += HandleItemAdded;
        ElectricalPanel.OnPowerRestored += HandlePowerRestored;
    }

    void OnDisable()
    {
        Inventory.OnItemAdded -= HandleItemAdded;
        ElectricalPanel.OnPowerRestored -= HandlePowerRestored;
    }

    void Start()
    {
        _enemies = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None);

        // Si hay LevelBootstrap, él define la dificultad inicial del nivel.
        if (FindFirstObjectByType<LevelBootstrap>() != null)
            return;

        SetTier(EnemyDifficultyProfile.Tier.Easy, "Inicio de partida", forceAlert: false);
    }

    void HandleItemAdded(ItemDefinition item, int amount)
    {
        if (!escalateOnKey || _gotKey || item == null)
            return;

        if (item.Id != keyItemId)
            return;

        _gotKey = true;
        SetTier(EnemyDifficultyProfile.Tier.Medium, "Conseguiste la llave del aula");
    }

    void HandlePowerRestored()
    {
        if (!escalateOnPower || _gotPower)
            return;

        _gotPower = true;
        SetTier(EnemyDifficultyProfile.Tier.Hard, "Energía restaurada en la subestación");
    }

    public void SetTier(EnemyDifficultyProfile.Tier tier, string reason = null, bool forceAlert = true)
    {
        EnemyDifficultyProfile next = ProfileFor(tier);
        if (next == null)
        {
            Debug.LogWarning($"[DifficultyDirector] Falta perfil para {tier}.", this);
            return;
        }

        EnemyDifficultyProfile previous = _current;
        bool changed = previous == null || previous.tier != next.tier || previous != next;
        if (!changed)
            return;

        _current = next;
        ApplyToEnemies(next);

        if (logChanges)
        {
            string from = previous != null ? previous.displayName : "—";
            Debug.Log($"[DifficultyDirector] {from} → {next.displayName}. Motivo: {reason ?? "manual"}", this);
        }

        OnDifficultyChanged?.Invoke(previous, next);

        if (showAlert && forceAlert)
            ShowAlert(previous, next, reason);
    }

    EnemyDifficultyProfile ProfileFor(EnemyDifficultyProfile.Tier tier)
    {
        switch (tier)
        {
            case EnemyDifficultyProfile.Tier.Medium: return mediumProfile;
            case EnemyDifficultyProfile.Tier.Hard: return hardProfile;
            default: return easyProfile;
        }
    }

    void ApplyToEnemies(EnemyDifficultyProfile profile)
    {
        if (_enemies == null || _enemies.Length == 0)
            _enemies = FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None);

        for (int i = 0; i < _enemies.Length; i++)
        {
            if (_enemies[i] != null)
                _enemies[i].ApplyDifficultyProfile(profile);
        }
    }

    void ShowAlert(EnemyDifficultyProfile previous, EnemyDifficultyProfile next, string reason)
    {
        bool up = previous == null || (int)next.tier > (int)previous.tier;
        bool down = previous != null && (int)next.tier < (int)previous.tier;

        if (up)
        {
            _alertTitle = $"⚠ DIFICULTAD AUMENTÓ → {next.displayName.ToUpperInvariant()}";
            _alertColor = next.tier == EnemyDifficultyProfile.Tier.Hard
                ? new Color(1f, 0.25f, 0.2f)
                : new Color(1f, 0.75f, 0.2f);
        }
        else if (down)
        {
            _alertTitle = $"↓ DIFICULTAD BAJÓ → {next.displayName.ToUpperInvariant()}";
            _alertColor = new Color(0.4f, 0.85f, 1f);
        }
        else
        {
            _alertTitle = $"DIFICULTAD: {next.displayName.ToUpperInvariant()}";
            _alertColor = Color.white;
        }

        string reasonLine = string.IsNullOrEmpty(reason) ? string.Empty : reason + "\n";
        _alertBody = reasonLine + next.alertMessage;
        _alertUntil = Time.unscaledTime + alertDuration;
    }

    void OnGUI()
    {
        if (!showAlert || Time.unscaledTime > _alertUntil || string.IsNullOrEmpty(_alertTitle))
            return;

        const float width = 560f;
        const float height = 72f;
        Rect box = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.18f, width, height);

        Color prev = GUI.color;
        GUI.color = new Color(_alertColor.r, _alertColor.g, _alertColor.b, 0.92f);
        GUI.Box(box, GUIContent.none);
        GUI.color = Color.white;

        GUIStyle title = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperCenter,
            fontStyle = FontStyle.Bold,
            fontSize = 16
        };
        GUIStyle body = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperCenter,
            fontSize = 13,
            wordWrap = true
        };

        GUI.Label(new Rect(box.x + 10f, box.y + 8f, box.width - 20f, 24f), _alertTitle, title);
        GUI.Label(new Rect(box.x + 10f, box.y + 32f, box.width - 20f, 36f), _alertBody, body);
        GUI.color = prev;
    }
}
