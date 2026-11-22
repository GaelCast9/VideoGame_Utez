using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Fase 7.3 — Reflejo plano en un vidrio (2026-09-17).
///
/// Las sondas de reflejo (Dev_ReflejosUTEZ) solo guardan el edificio: al jugador no lo ven.
/// Para verse a uno mismo en la puerta de vidrio hace falta un reflejo DE VERDAD, o sea una
/// segunda cámara puesta del otro lado del vidrio que pinta una RenderTexture; el shader
/// TurnoNocturno/EspejoPlano la lee en coordenadas de pantalla.
///
/// Cuesta un render extra, así que solo se enciende cuando el jugador está cerca y mirando
/// hacia el vidrio; el resto del tiempo la cámara está apagada y no cuesta nada.
/// </summary>
[RequireComponent(typeof(Renderer))]
public class EspejoPlano : MonoBehaviour
{
    [Header("Qué refleja")]
    [Tooltip("Capas que entran al reflejo (fuera: las manos de primera persona).")]
    [SerializeField] LayerMask capas = ~0;
    [SerializeField] int resolucion = 512;
    [Tooltip("Cuánto se aleja el plano de corte del vidrio, para no ver lo que hay detrás.")]
    [SerializeField] float margenCorte = 0.04f;

    [Header("Cuándo se enciende")]
    [SerializeField] float distanciaMax = 7f;
    [Tooltip("Coseno mínimo entre la mirada y el vidrio (0.2 ≈ 78°).")]
    [SerializeField] float mirandoMin = 0.15f;

    static readonly int ReflejoId = Shader.PropertyToID("_ReflejoTex");

    // Opciones de gráficos (2026-11-21), los pone ConfigGraficos:
    /// <summary>Alto del reflejo (0 = el del componente). Si cambia, la RenderTexture se rehace.</summary>
    public static int ResolucionGlobal;
    /// <summary>Renderer de la cámara espejo: el ligero (sin SSAO, que en un reflejo no se nota y
    /// le obliga a pintar profundidad y normales otra vez). -1 = el que traiga el asset.</summary>
    public static int RendererGlobal = -1;

    Renderer _sup;
    Camera _espejo;
    RenderTexture _rt;
    MaterialPropertyBlock _bloque;
    bool _invertir;

    void Awake()
    {
        _sup = GetComponent<Renderer>();
        _bloque = new MaterialPropertyBlock();
    }

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += Antes;
        RenderPipelineManager.endCameraRendering += Despues;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= Antes;
        RenderPipelineManager.endCameraRendering -= Despues;
        Apagar();
    }

    /// <summary>El espejo invierte el mundo: hay que voltear el culling o se ve del revés.</summary>
    void Antes(ScriptableRenderContext ctx, Camera cam)
    {
        if (cam == _espejo)
        {
            _invertir = GL.invertCulling;
            GL.invertCulling = true;
        }
    }

    void Despues(ScriptableRenderContext ctx, Camera cam)
    {
        if (cam == _espejo)
            GL.invertCulling = _invertir;
    }

    void LateUpdate()
    {
        Camera principal = Camera.main;
        if (principal == null) { Apagar(); return; }

        // el Quad de Unity mira hacia su -Z: esa es la cara que ve el jugador y la normal
        // buena del espejo
        Vector3 n = -transform.forward;
        Vector3 aOjo = principal.transform.position - transform.position;
        float frente = Vector3.Dot(n, aOjo);

        // desde atrás del vidrio no hay nada que reflejar, y de lejos tampoco vale la pena
        bool sirve = frente > 0.02f && aOjo.magnitude < distanciaMax
                     && Vector3.Dot(principal.transform.forward, -n) > mirandoMin;
        if (!sirve) { Apagar(); return; }

        Encender();

        // cámara reflejada: misma posición y giro, espejeados en el plano del vidrio
        float d = -Vector3.Dot(n, transform.position) - margenCorte;
        Matrix4x4 reflejo = Reflexion(new Vector4(n.x, n.y, n.z, d));
        _espejo.transform.position = reflejo.MultiplyPoint(principal.transform.position);
        _espejo.worldToCameraMatrix = principal.worldToCameraMatrix * reflejo;

        // plano oblicuo: lo que quede detrás del vidrio no entra al reflejo
        Vector4 plano = PlanoDeCamara(_espejo, transform.position, n, 1f);
        _espejo.projectionMatrix = principal.CalculateObliqueMatrix(plano);
        _espejo.fieldOfView = principal.fieldOfView;
        _espejo.farClipPlane = Mathf.Min(principal.farClipPlane, 60f);

        _sup.GetPropertyBlock(_bloque);
        _bloque.SetTexture(ReflejoId, _rt);
        _sup.SetPropertyBlock(_bloque);
    }

    void Encender()
    {
        int alto = ResolucionGlobal > 0 ? ResolucionGlobal : resolucion;
        if (_rt != null && _rt.height != alto)
        {
            if (_espejo != null) _espejo.targetTexture = null;
            _rt.Release();
            Destroy(_rt);
            _rt = null;
        }

        if (_rt == null)
        {
            int ancho = Mathf.Max(64, Mathf.RoundToInt(alto * 16f / 9f));
            _rt = new RenderTexture(ancho, alto, 24, RenderTextureFormat.DefaultHDR)
            {
                name = "RT_" + name,
                antiAliasing = 1,
                useMipMap = false,
            };
            _rt.Create();
        }

        if (_espejo == null)
        {
            var go = new GameObject("CamaraEspejo_" + name) { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(transform, false);
            _espejo = go.AddComponent<Camera>();
            _espejo.gameObject.AddComponent<UniversalAdditionalCameraData>();
            _espejo.targetTexture = _rt;
            _espejo.cullingMask = capas;
            _espejo.clearFlags = CameraClearFlags.SolidColor;
            _espejo.backgroundColor = Color.black;
            _espejo.depth = -20f;          // se pinta antes que la cámara del jugador
            _espejo.allowMSAA = false;
            _espejo.allowHDR = true;
            _espejo.useOcclusionCulling = false;
            var data = _espejo.GetUniversalAdditionalCameraData();
            data.renderShadows = false;    // sombras dobles en un reflejo no se notan y cuestan
            data.requiresColorOption = CameraOverrideOption.Off;
            data.requiresDepthOption = CameraOverrideOption.Off;
            data.renderPostProcessing = false;
        }

        _espejo.targetTexture = _rt;
        if (RendererGlobal > 0)
            _espejo.GetUniversalAdditionalCameraData().SetRenderer(RendererGlobal);
        _espejo.enabled = true;
    }

    void Apagar()
    {
        if (_espejo != null)
            _espejo.enabled = false;
    }

    void OnDestroy()
    {
        if (_rt != null) { _rt.Release(); DestroyImmediate(_rt); }
        if (_espejo != null) DestroyImmediate(_espejo.gameObject);
    }

    static Matrix4x4 Reflexion(Vector4 p)
    {
        var m = new Matrix4x4();
        m.m00 = 1f - 2f * p.x * p.x; m.m01 = -2f * p.x * p.y;      m.m02 = -2f * p.x * p.z;      m.m03 = -2f * p.w * p.x;
        m.m10 = -2f * p.y * p.x;     m.m11 = 1f - 2f * p.y * p.y;  m.m12 = -2f * p.y * p.z;      m.m13 = -2f * p.w * p.y;
        m.m20 = -2f * p.z * p.x;     m.m21 = -2f * p.z * p.y;      m.m22 = 1f - 2f * p.z * p.z;  m.m23 = -2f * p.w * p.z;
        m.m30 = 0f;                  m.m31 = 0f;                   m.m32 = 0f;                   m.m33 = 1f;
        return m;
    }

    static Vector4 PlanoDeCamara(Camera cam, Vector3 punto, Vector3 normal, float lado)
    {
        Matrix4x4 v = cam.worldToCameraMatrix;
        Vector3 p = v.MultiplyPoint(punto + normal * 0.01f);
        Vector3 n = v.MultiplyVector(normal).normalized * lado;
        return new Vector4(n.x, n.y, n.z, -Vector3.Dot(p, n));
    }
}
