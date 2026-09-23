using UnityEngine;

/// <summary>
/// Objetivos de la run. Lista solo en pausa; toasts al completar.
/// </summary>
public class ObjectiveTracker : MonoBehaviour
{
    [SerializeField] bool toastOnComplete = true;
    [SerializeField] float toastSeconds = 2.4f;

    bool _hasKey;
    bool _hasFuse;
    bool _powerRestored;
    bool _escaped;

    bool _prevKey;
    bool _prevFuse;
    bool _prevPower;
    bool _prevEscaped;
    bool _initialized;

    public bool HasKey => _hasKey || _powerRestored;
    public bool HasFuse => _hasFuse || _powerRestored;
    public bool PowerRestored => _powerRestored;
    public bool Escaped => _escaped;

    public void NotifyEscaped()
    {
        _escaped = true;
    }

    void OnEnable()
    {
        ElectricalPanel.OnPowerRestored += HandlePower;
    }

    void OnDisable()
    {
        ElectricalPanel.OnPowerRestored -= HandlePower;
    }

    void HandlePower()
    {
        _powerRestored = true;
    }

    void Update()
    {
        Inventory inventory = FindAnyObjectByType<Inventory>();
        if (inventory != null)
        {
            _hasKey = inventory.HasItemId("key_aula");
            _hasFuse = inventory.HasItemId("fuse_industrial") || _powerRestored;
        }

        if (!_initialized)
        {
            _prevKey = HasKey;
            _prevFuse = HasFuse;
            _prevPower = _powerRestored;
            _prevEscaped = _escaped;
            _initialized = true;
            return;
        }

        if (!toastOnComplete)
            return;

        if (!_prevKey && HasKey)
            Toast("Objetivo completado: llave de aula");
        if (!_prevFuse && HasFuse)
            Toast("Objetivo completado: fusible");
        if (!_prevPower && _powerRestored)
            Toast("Objetivo completado: energía restaurada");
        if (!_prevEscaped && _escaped)
            Toast("Objetivo completado: escapar");

        _prevKey = HasKey;
        _prevFuse = HasFuse;
        _prevPower = _powerRestored;
        _prevEscaped = _escaped;
    }

    void Toast(string message)
    {
        SonidosJuego.Confirmar();
        GameplayHud hud = FindAnyObjectByType<GameplayHud>();
        if (hud != null)
            hud.ShowFeedback(message, toastSeconds);
        else
            Debug.Log($"[ObjectiveTracker] {message}");
    }
}
