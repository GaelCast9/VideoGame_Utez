using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Tema de terror (2026-09-19): niebla volumétrica para URP (que no la trae). Renderer feature
/// del PC_Renderer; los ajustes vienen del componente NieblaTerror del volumen activo, así que en
/// la versión normal (sin ese componente) no hace nada.
///
/// Dos pasadas, antes del posproceso (el bloom agarra el halo de las lámparas):
///   1. Rayos, a media resolución: de la cámara a lo que haya en cada píxel, en N pasos con un
///      desfase al azar por píxel. En cada paso, la niebla toma la luz del ambiente y la de cada
///      luz del clúster de Forward+ (lámparas y linterna, con su sombra) según el ángulo, y se
///      come lo que queda detrás. Sale: luz de la niebla (rgb) y lo que deja pasar (a).
///   2. Mezcla, a resolución completa: color × paso + luz de la niebla. Para subir de media a
///      completa pesa las 4 muestras vecinas por parecido de profundidad: sin halos alrededor de
///      lo que está enfrente (la silueta del monstruo queda limpia contra la niebla).
/// </summary>
public class NieblaVolumetrica : ScriptableRendererFeature
{
    [Tooltip("Hidden/TurnoNocturno/NieblaVolumetrica")]
    public Shader shader;

    [Tooltip("Resolución de los rayos respecto a la pantalla (0.5 = la mitad).")]
    [Range(0.25f, 1f)] public float resolucion = 0.5f;

    // Opciones de gráficos (2026-11-21): topes que pone ConfigGraficos según la calidad elegida.
    // Son estáticos a propósito: así no se escribe el renderer (es un asset). Por defecto no topan
    // nada, que es lo que se ve en el editor y en Ultra.
    /// <summary>false = no se dibuja la niebla (calidad "Apagada").</summary>
    public static bool Activa = true;
    /// <summary>Tope de la resolución de los rayos (se usa el menor entre esto y <see cref="resolucion"/>).</summary>
    public static float ResolucionMax = 1f;
    /// <summary>Tope de pasos por rayo (se usa el menor entre esto y los del perfil).</summary>
    public static int PasosMax = 64;

    Material _material;
    Texture3D _ruido;
    PasoNiebla _paso;

    static class Ids
    {
        public static readonly int Ruido = Shader.PropertyToID("_Ruido3D");
        public static readonly int Densidad = Shader.PropertyToID("_Densidad");
        public static readonly int Ambiente = Shader.PropertyToID("_AmbienteNiebla");
        public static readonly int Luz = Shader.PropertyToID("_LuzNiebla");
        public static readonly int Anisotropia = Shader.PropertyToID("_Anisotropia");
        public static readonly int Caida = Shader.PropertyToID("_CaidaAltura");
        public static readonly int Jirones = Shader.PropertyToID("_Jirones");
        public static readonly int Velocidad = Shader.PropertyToID("_VelocidadNiebla");
        public static readonly int Distancia = Shader.PropertyToID("_DistanciaNiebla");
        public static readonly int Pasos = Shader.PropertyToID("_PasosNiebla");
        public static readonly int Cuadro = Shader.PropertyToID("_CuadroNiebla");
    }

    public override void Create()
    {
        _paso = new PasoNiebla { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        CameraType tipo = renderingData.cameraData.cameraType;
        if (tipo == CameraType.Preview || tipo == CameraType.Reflection)
            return;
        if (!Activa)
            return;

        NieblaTerror n = VolumeManager.instance.stack.GetComponent<NieblaTerror>();
        if (n == null || !n.IsActive())
            return;

        if (shader == null)
            shader = Shader.Find("Hidden/TurnoNocturno/NieblaVolumetrica");
        if (shader == null || !shader.isSupported)
            return;
        if (_material == null)
            _material = CoreUtils.CreateEngineMaterial(shader);
        if (_ruido == null)
            _ruido = CrearRuido(32);

        _material.SetTexture(Ids.Ruido, _ruido);
        _material.SetFloat(Ids.Densidad, n.densidad.value);
        _material.SetColor(Ids.Ambiente, n.ambiente.value);
        _material.SetFloat(Ids.Luz, n.luz.value);
        _material.SetFloat(Ids.Anisotropia, n.anisotropia.value);
        _material.SetFloat(Ids.Caida, n.caidaAltura.value);
        _material.SetFloat(Ids.Jirones, n.jirones.value);
        _material.SetFloat(Ids.Velocidad, n.velocidad.value);
        _material.SetFloat(Ids.Distancia, n.distancia.value);
        _material.SetFloat(Ids.Pasos, Mathf.Min(n.pasos.value, Mathf.Max(4, PasosMax)));
        _material.SetFloat(Ids.Cuadro, Time.frameCount % 64);

        _paso.Configurar(_material, Mathf.Clamp(Mathf.Min(resolucion, ResolucionMax), 0.2f, 1f));
        _paso.ConfigureInput(ScriptableRenderPassInput.Depth);
        renderer.EnqueuePass(_paso);
    }

    protected override void Dispose(bool disposing)
    {
        CoreUtils.Destroy(_material);
        CoreUtils.Destroy(_ruido);
    }

    /// <summary>Ruido suave de valor en 3D que se repite (dos octavas), para los jirones.</summary>
    static Texture3D CrearRuido(int n)
    {
        var rnd = new System.Random(20260919);
        float[] Red(int c)
        {
            var r = new float[c * c * c];
            for (int i = 0; i < r.Length; i++) r[i] = (float)rnd.NextDouble();
            return r;
        }

        float Muestra(float[] red, int c, float x, float y, float z)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y), z0 = Mathf.FloorToInt(z);
            float fx = x - x0, fy = y - y0, fz = z - z0;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            fz = fz * fz * (3 - 2 * fz);
            float V(int i, int j, int k) =>
                red[(((k % c) + c) % c) * c * c + (((j % c) + c) % c) * c + (((i % c) + c) % c)];
            float a = Mathf.Lerp(V(x0, y0, z0), V(x0 + 1, y0, z0), fx);
            float b = Mathf.Lerp(V(x0, y0 + 1, z0), V(x0 + 1, y0 + 1, z0), fx);
            float d = Mathf.Lerp(V(x0, y0, z0 + 1), V(x0 + 1, y0, z0 + 1), fx);
            float e = Mathf.Lerp(V(x0, y0 + 1, z0 + 1), V(x0 + 1, y0 + 1, z0 + 1), fx);
            return Mathf.Lerp(Mathf.Lerp(a, b, fy), Mathf.Lerp(d, e, fy), fz);
        }

        const int c1 = 6, c2 = 12;
        float[] r1 = Red(c1), r2 = Red(c2);
        var datos = new byte[n * n * n];
        for (int z = 0; z < n; z++)
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float v = 0.68f * Muestra(r1, c1, x * c1 / (float)n, y * c1 / (float)n, z * c1 / (float)n)
                      + 0.32f * Muestra(r2, c2, x * c2 / (float)n, y * c2 / (float)n, z * c2 / (float)n);
            datos[(z * n + y) * n + x] = (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);
        }

        var t = new Texture3D(n, n, n, TextureFormat.R8, false)
        {
            name = "RuidoNiebla",
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave,
        };
        t.SetPixelData(datos, 0);
        t.Apply(false, true);
        return t;
    }

    class PasoNiebla : ScriptableRenderPass
    {
        static readonly int BlitTextureId = Shader.PropertyToID("_BlitTexture");
        static readonly int BlitScaleBiasId = Shader.PropertyToID("_BlitScaleBias");
        static readonly int NieblaTexId = Shader.PropertyToID("_NieblaTex");
        static readonly int NieblaTexelId = Shader.PropertyToID("_NieblaTexel");

        Material _material;
        float _resolucion;
        readonly MaterialPropertyBlock _mpbRayos = new();
        readonly MaterialPropertyBlock _mpbMezcla = new();

        class DatosRayos
        {
            public Material material;
            public MaterialPropertyBlock mpb;
        }

        class DatosMezcla
        {
            public Material material;
            public MaterialPropertyBlock mpb;
            public TextureHandle fuente;
            public TextureHandle niebla;
            public Vector4 texel;
        }

        public PasoNiebla()
        {
            profilingSampler = new ProfilingSampler("Niebla de terror");
            requiresIntermediateTexture = true;
        }

        public void Configurar(Material material, float resolucion)
        {
            _material = material;
            _resolucion = resolucion;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData recursos = frameData.Get<UniversalResourceData>();
            UniversalCameraData camara = frameData.Get<UniversalCameraData>();
            if (recursos.isActiveTargetBackBuffer || !recursos.cameraDepthTexture.IsValid())
                return;

            RenderTextureDescriptor td = camara.cameraTargetDescriptor;
            int w = Mathf.Max(1, Mathf.RoundToInt(td.width * _resolucion));
            int h = Mathf.Max(1, Mathf.RoundToInt(td.height * _resolucion));
            var desc = new TextureDesc(w, h)
            {
                name = "_NieblaTerror",
                format = GraphicsFormat.R16G16B16A16_SFloat,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                clearBuffer = false,
                msaaSamples = MSAASamples.None,
            };
            TextureHandle niebla = renderGraph.CreateTexture(desc);

            using (var b = renderGraph.AddRasterRenderPass<DatosRayos>("Niebla de terror: rayos", out var datos, profilingSampler))
            {
                datos.material = _material;
                datos.mpb = _mpbRayos;
                b.UseTexture(recursos.cameraDepthTexture);
                b.UseAllGlobalTextures(true);
                b.SetRenderAttachment(niebla, 0, AccessFlags.Write);
                b.SetRenderFunc(static (DatosRayos d, RasterGraphContext c) =>
                {
                    d.mpb.Clear();
                    d.mpb.SetVector(BlitScaleBiasId, new Vector4(1f, 1f, 0f, 0f));
                    c.cmd.DrawProcedural(Matrix4x4.identity, d.material, 0, MeshTopology.Triangles, 3, 1, d.mpb);
                });
            }

            TextureDesc descCopia = renderGraph.GetTextureDesc(recursos.cameraColor);
            descCopia.name = "_NieblaTerrorColor";
            descCopia.clearBuffer = false;
            TextureHandle copia = renderGraph.CreateTexture(descCopia);
            renderGraph.AddBlitPass(recursos.cameraColor, copia, Vector2.one, Vector2.zero, passName: "Niebla de terror: copia");

            using (var b = renderGraph.AddRasterRenderPass<DatosMezcla>("Niebla de terror: mezcla", out var datos, profilingSampler))
            {
                datos.material = _material;
                datos.mpb = _mpbMezcla;
                datos.fuente = copia;
                datos.niebla = niebla;
                datos.texel = new Vector4(1f / w, 1f / h, w, h);
                b.UseTexture(copia);
                b.UseTexture(niebla);
                b.UseTexture(recursos.cameraDepthTexture);
                b.UseAllGlobalTextures(true);
                b.SetRenderAttachment(recursos.activeColorTexture, 0, AccessFlags.Write);
                b.SetRenderFunc(static (DatosMezcla d, RasterGraphContext c) =>
                {
                    d.mpb.Clear();
                    d.mpb.SetTexture(BlitTextureId, (RTHandle)d.fuente);
                    d.mpb.SetTexture(NieblaTexId, (RTHandle)d.niebla);
                    d.mpb.SetVector(NieblaTexelId, d.texel);
                    d.mpb.SetVector(BlitScaleBiasId, new Vector4(1f, 1f, 0f, 0f));
                    c.cmd.DrawProcedural(Matrix4x4.identity, d.material, 1, MeshTopology.Triangles, 3, 1, d.mpb);
                });
            }
        }
    }
}
