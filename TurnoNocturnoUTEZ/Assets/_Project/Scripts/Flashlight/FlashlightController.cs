using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Linterna en 1ª persona (GDD: tecla F, batería limitada).
/// Encendida consume batería; al llegar a 0 se apaga sola.
/// Con barra rápida (QuickBar) solo alumbra si está en la mano: F la saca y la prende.
/// </summary>
public class FlashlightController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] Light flashlightLight;

    [Header("Battery")]
    [SerializeField] float maxBattery = 100f;
    [SerializeField] float drainPerSecond = 4f;
    [SerializeField] float startBattery = 100f;

    [Header("Light look")]
    [SerializeField] float onIntensity = 2.2f;
    [SerializeField] float range = 18f;
    [SerializeField] float spotAngle = 55f;

    [Header("Modelo en primera persona (opcional)")]
    [Tooltip("La linterna en la mano. Se oculta mientras el jugador esta escondido.")]
    [SerializeField] GameObject viewModel;
    [Tooltip("Renderer de la mica: su emision se prende y se apaga con la luz.")]
    [SerializeField] Renderer lensRenderer;
    [ColorUsage(false, true)]
    [Tooltip("El mapa de emision ya trae el tono calido: aqui solo va la intensidad.")]
    [SerializeField] Color lensOnEmission = new Color(3f, 3f, 3f);
    [Tooltip("Posicion local de la luz mientras esta escondido: a la altura del pecho, dentro " +
             "del casillero y a ~25 cm de la puerta.")]
    [SerializeField] Vector3 hiddenLightPosition = new Vector3(0.05f, -0.12f, -0.02f);
    [Tooltip("Escondido la puerta queda a 25 cm: a intensidad completa el foco la quema.")]
    [Range(0f, 1f)]
    [SerializeField] float hiddenIntensityScale = 0.1f;
    [Tooltip("Escondido la linterna apunta un poco al piso (grados), no a la rejilla.")]
    [SerializeField] float hiddenLightPitch = 30f;

    static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    MaterialPropertyBlock _lensBlock;
    PlayerHideController _hide;
    QuickBar _quickBar;
    bool _equipped = true;
    Vector3 _lightHome;
    Quaternion _lightHomeRotation;
    bool _hiddenPose;

    float LitIntensity => _hiddenPose ? onIntensity * hiddenIntensityScale : onIntensity;

    public float CurrentBattery { get; private set; }
    public float MaxBattery => maxBattery;
    public bool IsOn { get; private set; }
    public bool Equipped => _equipped;

    /// <summary>Titubeo de la luz (0..1, 1 = normal): lo mueve Avistamiento (Terror/Avistamiento.cs) cuando queda poca
    /// batería, cuando el monstruo está cerca y en el susto de verlo. Solo baja la intensidad: no
    /// apaga la linterna ni gasta batería.</summary>
    public float Titubeo { get; set; } = 1f;

    void Awake()
    {
        if (flashlightLight == null)
            flashlightLight = GetComponentInChildren<Light>(true);

        _hide = GetComponent<PlayerHideController>();
        _quickBar = GetComponent<QuickBar>();
        if (lensRenderer == null && viewModel != null)
        {
            // si el prefab visual se regenero, la referencia se pierde: se busca por nombre
            foreach (Renderer r in viewModel.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.Contains("Lente"))
                {
                    lensRenderer = r;
                    break;
                }
            }
        }
        if (flashlightLight != null)
        {
            _lightHome = flashlightLight.transform.localPosition;
            _lightHomeRotation = flashlightLight.transform.localRotation;
        }

        CurrentBattery = Mathf.Clamp(startBattery, 0f, maxBattery);
        ApplyLightSettings();
        SetLightActive(false);
    }

    void Update()
    {
        HandleToggleInput();
        DrainBattery();
        FollowHideState();
        AplicarTitubeo();
    }

    void AplicarTitubeo()
    {
        if (!IsOn || flashlightLight == null)
            return;
        float k = Mathf.Clamp01(Titubeo);
        flashlightLight.intensity = LitIntensity * k;
        if (lensRenderer != null)
        {
            _lensBlock ??= new MaterialPropertyBlock();
            lensRenderer.GetPropertyBlock(_lensBlock);
            _lensBlock.SetColor(EmissionColorId, lensOnEmission * Mathf.Max(k, 0.04f));
            lensRenderer.SetPropertyBlock(_lensBlock);
        }
    }

    /// <summary>
    /// Escondido, la camara queda a 23 cm de la puerta: el modelo la atravesaria y la luz
    /// (que sale de la mica) quedaria del lado de afuera. Se guarda el modelo y la luz se
    /// mete al casillero; asi solo se cuela por las rendijas.
    /// </summary>
    void FollowHideState()
    {
        bool hidden = _hide != null && _hide.IsHidden;
        if (hidden == _hiddenPose)
            return;

        _hiddenPose = hidden;
        if (viewModel != null)
            viewModel.SetActive(!hidden && _equipped);
        if (flashlightLight != null)
        {
            Transform t = flashlightLight.transform;
            t.localPosition = hidden ? hiddenLightPosition : _lightHome;
            t.localRotation = hidden ? Quaternion.Euler(hiddenLightPitch, 0f, 0f) : _lightHomeRotation;
            flashlightLight.intensity = LitIntensity;
        }
    }

    void HandleToggleInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (!(keyboard != null && keyboard.fKey.wasPressedThisFrame) && !Mando.Linterna)
            return;
        if (InventarioUI.IsOpen || (GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.BlockGameplayInput)))
            return;

        // con barra rapida, F saca la linterna si no estaba en la mano y la prende de una vez
        if (!_equipped)
        {
            if (_quickBar == null || !_quickBar.EquipFlashlight())
                return;
            if (CurrentBattery > 0f)
                SetLightActive(true);
            return;
        }

        Toggle();
    }

    public void Toggle()
    {
        if (!IsOn && CurrentBattery <= 0f)
            return;

        SetLightActive(!IsOn);
    }

    /// <summary>La barra rápida avisa si la linterna está en la mano. Guardada no alumbra.</summary>
    public void SetEquipped(bool equipped)
    {
        _equipped = equipped;
        if (!equipped && IsOn)
            SetLightActive(false);
        if (viewModel != null)
            viewModel.SetActive(equipped && !_hiddenPose);
    }

    void DrainBattery()
    {
        if (!IsOn)
            return;

        CurrentBattery = Mathf.Max(0f, CurrentBattery - drainPerSecond * Time.deltaTime);
        if (CurrentBattery <= 0f)
            SetLightActive(false);
    }

    public void AddBattery(float amount)
    {
        CurrentBattery = Mathf.Clamp(CurrentBattery + amount, 0f, maxBattery);
    }

    public void SetBattery(float value)
    {
        CurrentBattery = Mathf.Clamp(value, 0f, maxBattery);
        if (CurrentBattery <= 0f)
            SetLightActive(false);
    }

    /// <summary>Ajusta el gasto por segundo y el alcance en niveles amplios (como Poolrooms) sin afectar otros niveles.</summary>
    public void ConfigurarConsumo(float nuevoDrainPerSecond, float nuevoAlcance = -1f)
    {
        drainPerSecond = Mathf.Max(0.05f, nuevoDrainPerSecond);
        if (nuevoAlcance > 0f)
        {
            range = nuevoAlcance;
            if (flashlightLight != null)
                flashlightLight.range = range;
        }
    }

    public void SetLightActive(bool on)
    {
        IsOn = on && CurrentBattery > 0f && _equipped;
        if (flashlightLight != null)
        {
            flashlightLight.enabled = IsOn;
            if (IsOn)
                flashlightLight.intensity = LitIntensity;
        }
        UpdateLens();
    }

    void UpdateLens()
    {
        if (lensRenderer == null)
            return;

        _lensBlock ??= new MaterialPropertyBlock();
        lensRenderer.GetPropertyBlock(_lensBlock);
        _lensBlock.SetColor(EmissionColorId, IsOn ? lensOnEmission : Color.black);
        lensRenderer.SetPropertyBlock(_lensBlock);
    }

    void ApplyLightSettings()
    {
        if (flashlightLight == null)
            return;

        flashlightLight.type = LightType.Spot;
        flashlightLight.range = range;
        flashlightLight.spotAngle = spotAngle;
        flashlightLight.intensity = onIntensity;
        flashlightLight.shadows = SombraGlobal;
    }

    /// <summary>Opciones de gráficos (2026-11-21): la sombra de la linterna (suave en Alto/Ultra,
    /// dura o ninguna más abajo). La pone ConfigGraficos.</summary>
    public static LightShadows SombraGlobal = LightShadows.Soft;

    /// <summary>Aplica <see cref="SombraGlobal"/> a las linternas que ya existen (solo la sombra:
    /// la intensidad la lleva cada una según si está oculta o no).</summary>
    public static void AplicarSombraATodas()
    {
        foreach (FlashlightController f in FindObjectsByType<FlashlightController>(FindObjectsInactive.Include))
        {
            if (f.flashlightLight != null)
                f.flashlightLight.shadows = SombraGlobal;
        }
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (flashlightLight == null)
            flashlightLight = GetComponentInChildren<Light>(true);
        ApplyLightSettings();
    }
#endif
}
