using UnityEngine;

/// <summary>
/// Fase 6.5 — Punto de guardado (GDD §26). Desde 2026-09-17 es una grabadora de carrete:
/// el personaje "graba" su progreso en la cinta. Una luz cálida que late despacio marca el
/// lugar seguro; al grabar, los carretes giran y la luz sube.
/// </summary>
public class CheckpointTerminal : MonoBehaviour, IInteractable
{
    [SerializeField] string prompt = "E — Guardar checkpoint";
    [SerializeField] string savedMessage = "Checkpoint guardado.";
    [SerializeField] ItemDefinition[] itemCatalog;

    [Header("Grabadora (opcional)")]
    [Tooltip("Carretes que giran mientras graba (giran sobre su Z local).")]
    [SerializeField] Transform[] reels;
    [SerializeField] float reelSpeed = 300f;
    [SerializeField] float recordSeconds = 2.5f;
    [Tooltip("Luz cálida del punto seguro.")]
    [SerializeField] Light warmLight;
    [SerializeField] float pulse = 0.12f;
    [Tooltip("Carátulas iluminadas (vúmetros): su emisión sigue a la luz.")]
    [SerializeField] Renderer glowRenderer;
    [ColorUsage(false, true)]
    [SerializeField] Color glowColor = new Color(2.2f, 2.2f, 2.2f);

    [Header("Sonido")]
    [Tooltip("Fuente con el loop del motor (suena solo mientras graba).")]
    [SerializeField] AudioSource motor;
    [SerializeField] AudioClip inicio;
    [SerializeField] AudioClip fin;

    static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    MaterialPropertyBlock _block;
    float _baseIntensity;
    float _recordUntil = -1f;
    bool _motorSonando;

    public string GetPrompt() => prompt;

    public bool CanInteract(GameObject interactor) => true;

    void Awake()
    {
        if (warmLight != null)
            _baseIntensity = warmLight.intensity;
    }

    void Update()
    {
        bool grabando = Time.time < _recordUntil;
        if (_motorSonando && !grabando)
        {
            _motorSonando = false;
            if (motor != null)
            {
                if (fin != null) motor.PlayOneShot(fin, 0.9f);
                motor.Stop();
            }
        }

        if (grabando && reels != null)
        {
            // el de la izquierda entrega cinta y el de la derecha la recoge: giran igual
            foreach (Transform reel in reels)
            {
                if (reel != null)
                    reel.Rotate(0f, 0f, -reelSpeed * Time.deltaTime, Space.Self);
            }
        }

        if (warmLight == null && glowRenderer == null)
            return;

        float t = Time.time;
        float k = 1f + pulse * Mathf.Sin(t * 1.6f) + 0.04f * Mathf.Sin(t * 13.7f);
        if (grabando)
            k += 0.5f + 0.15f * Mathf.Sin(t * 22f);

        if (warmLight != null)
            warmLight.intensity = _baseIntensity * k;

        if (glowRenderer != null)
        {
            _block ??= new MaterialPropertyBlock();
            glowRenderer.GetPropertyBlock(_block);
            _block.SetColor(EmissionColorId, glowColor * k);
            glowRenderer.SetPropertyBlock(_block);
        }
    }

    public void Interact(GameObject interactor)
    {
        Inventory inventory = interactor.GetComponent<Inventory>();
        FlashlightController flash = interactor.GetComponentInChildren<FlashlightController>(true);
        PlayerMotor motorJugador = interactor.GetComponent<PlayerMotor>();

        SaveSystem.SaveCheckpoint(interactor.transform, inventory, flash, motorJugador);
        _recordUntil = Time.time + recordSeconds;

        if (motor != null)
        {
            motor.Play();
            if (inicio != null) motor.PlayOneShot(inicio, 1f);
            _motorSonando = true;
        }

        GameplayHud hud = FindAnyObjectByType<GameplayHud>();
        if (hud != null)
            hud.ShowFeedback(savedMessage);
        else
            Debug.Log($"[CheckpointTerminal] {savedMessage}", this);
    }

    public void SetCatalog(ItemDefinition[] catalog) => itemCatalog = catalog;
}
