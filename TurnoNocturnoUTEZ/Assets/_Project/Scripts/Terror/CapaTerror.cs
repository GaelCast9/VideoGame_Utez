using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Tema de terror (2026-09-19): la capa de terror de UNA escena. Es el objeto "Terror" de la
/// escena, y de él cuelga todo lo que solo existe en la versión de terror (sus luces, el plafón
/// que cuelga, la basura, la niebla y el posproceso). Prenderlo o apagarlo pone o quita el terror
/// de esa escena SIN tocar lo normal:
///   · apaga los grupos normales que el terror reemplaza (las luces de siempre),
///   · no dibuja las losetas de plafón que faltan ni la luz de las lámparas fundidas
///     (Renderer.forceRenderingOff y MaterialPropertyBlock no se guardan en la escena: la
///     escena normal queda intacta),
///   · pone el ambiente oscuro y, al apagarla, devuelve el que tenía la escena,
///   · le dice al shader Deterioro dónde está el piso (humedad al pie del muro).
/// Funciona también en el editor: lo que se ve en la escena es lo que se juega. La arma y la
/// cambia `Tools → TurnoNocturno → Tema` (Dev_TemaTerror).
/// </summary>
[ExecuteAlways]
[DefaultExecutionOrder(-50)]
public class CapaTerror : MonoBehaviour
{
    [Tooltip("Grupos de la versión normal que el terror reemplaza (se apagan con la capa).")]
    public GameObject[] apagarEnTerror = new GameObject[0];
    [Tooltip("Losetas de plafón que faltan: no se dibujan mientras la capa esté prendida.")]
    public Renderer[] ocultar = new Renderer[0];
    [Tooltip("Lámparas fundidas: el tubo sin luz propia.")]
    public Renderer[] lamparasFundidas = new Renderer[0];

    [Header("Ambiente (solo cuenta en la escena activa)")]
    [ColorUsage(false, true)] public Color ambienteCielo = new(0.042f, 0.047f, 0.052f);
    [ColorUsage(false, true)] public Color ambienteEcuador = new(0.046f, 0.050f, 0.048f);
    [ColorUsage(false, true)] public Color ambienteSuelo = new(0.020f, 0.019f, 0.017f);
    [Range(0, 1)] public float reflejos = 0.15f;

    [Header("Piso (humedad al pie del muro)")]
    public float pisoY = 0.04f;
    public float entrepiso = 3.5f;

    // el ambiente normal de la escena, para devolverlo al apagar la capa
    [SerializeField, HideInInspector] bool _normalGuardado;
    [SerializeField, HideInInspector] AmbientMode _modoNormal;
    [SerializeField, HideInInspector] Color _cieloNormal, _ecuadorNormal, _sueloNormal, _planoNormal;
    [SerializeField, HideInInspector] float _reflejosNormal;

    static readonly int EmisionId = Shader.PropertyToID("_EmissionColor");
    static MaterialPropertyBlock _mpb;

    /// <summary>La capa prendida de la escena activa (null en la versión normal).</summary>
    public static CapaTerror Activa { get; private set; }

    void OnEnable() => Aplicar(true);
    void OnDisable() => Aplicar(false);

    bool EsDeLaEscenaActiva => gameObject.scene == SceneManager.GetActiveScene();

    /// <summary>Guarda el ambiente actual de la escena como el normal (lo llama el menú antes de
    /// prender la capa por primera vez).</summary>
    public void GuardarAmbienteNormal()
    {
        _modoNormal = RenderSettings.ambientMode;
        _cieloNormal = RenderSettings.ambientSkyColor;
        _ecuadorNormal = RenderSettings.ambientEquatorColor;
        _sueloNormal = RenderSettings.ambientGroundColor;
        _planoNormal = RenderSettings.ambientLight;
        _reflejosNormal = RenderSettings.reflectionIntensity;
        _normalGuardado = true;
    }

    public void Aplicar(bool terror)
    {
        foreach (GameObject g in apagarEnTerror)
            if (g != null && g.activeSelf == terror) g.SetActive(!terror);
        foreach (Renderer r in ocultar)
            if (r != null) r.forceRenderingOff = terror;

        _mpb ??= new MaterialPropertyBlock();
        foreach (Renderer r in lamparasFundidas)
        {
            if (r == null) continue;
            if (terror)
            {
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmisionId, Color.black);
                r.SetPropertyBlock(_mpb);
            }
            else
            {
                r.SetPropertyBlock(null);
            }
        }

        if (terror)
        {
            Shader.SetGlobalFloat("_TN_PisoY", pisoY);
            Shader.SetGlobalFloat("_TN_Entrepiso", entrepiso);
        }

        if (EsDeLaEscenaActiva) Ambiente(terror);
        if (terror && EsDeLaEscenaActiva) Activa = this;
        else if (Activa == this) Activa = null;
    }

    void Ambiente(bool terror)
    {
        if (terror)
        {
            if (!_normalGuardado) GuardarAmbienteNormal();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambienteCielo;
            RenderSettings.ambientEquatorColor = ambienteEcuador;
            RenderSettings.ambientGroundColor = ambienteSuelo;
            RenderSettings.reflectionIntensity = reflejos;
        }
        else if (_normalGuardado)
        {
            RenderSettings.ambientMode = _modoNormal;
            RenderSettings.ambientSkyColor = _cieloNormal;
            RenderSettings.ambientEquatorColor = _ecuadorNormal;
            RenderSettings.ambientGroundColor = _sueloNormal;
            if (_modoNormal == AmbientMode.Flat) RenderSettings.ambientLight = _planoNormal;
            RenderSettings.reflectionIntensity = _reflejosNormal;
        }
    }
}
