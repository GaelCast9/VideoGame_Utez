using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Opciones de gráficos (2026-11-21): la parte que va por escena. Vive todo el juego
/// (DontDestroyOnLoad); lo crea ConfigGraficos al arrancar.
///
///   · Cámaras: antialiasing y SSAO. El SSAO no se apaga tocando el renderer (es un asset):
///     la cámara cambia a PC_Renderer_Ligero, que es el mismo pero sin SSAO. Se vuelve a aplicar
///     cada vez que aparece una cámara nueva (el Player se instancia después de cargar la escena).
///   · Efectos: un volumen global de prioridad alta con un perfil creado en memoria que solo
///     apaga o abarata el bloom, el grano y la aberración. En "Altos" se desactiva y queda el
///     perfil de la escena tal cual.
///   · El contador de FPS (Opciones → Gráficos → Mostrar FPS), para que cada quien vea cómo le va.
/// </summary>
[DefaultExecutionOrder(-100)]
public class AplicadorGraficos : MonoBehaviour
{
    public static AplicadorGraficos Instancia { get; private set; }

    Camera _ultimaPrincipal;
    int _camarasVistas = -1;
    Camera[] _camaras = new Camera[16];

    Volume _volumen;
    VolumeProfile _perfil;
    Bloom _bloom;
    FilmGrain _grano;
    ChromaticAberration _aberracion;

    float _acumulado;
    int _cuadros;
    string _textoFps = string.Empty;
    GUIStyle _estiloFps;

    /// <summary>FPS promedio del último medio segundo (lo muestra también el menú de gráficos).</summary>
    public static float Fps { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        Instancia = null;
        Fps = 0f;
    }

    public static void Crear()
    {
        if (Instancia != null)
            return;
        var go = new GameObject("AplicadorGraficos");
        DontDestroyOnLoad(go);
        Instancia = go.AddComponent<AplicadorGraficos>();
    }

    void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;
        CrearVolumen();
        SceneManager.sceneLoaded += AlCargar;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlCargar;
        if (_perfil != null)
            Destroy(_perfil);
        if (Instancia == this)
            Instancia = null;
    }

    void AlCargar(Scene escena, LoadSceneMode modo) => _ultimaPrincipal = null;

    public void AplicarTodo()
    {
        AplicarCamaras();
        AplicarEfectos();
    }

    void LateUpdate()
    {
        if (Camera.main != _ultimaPrincipal || Camera.allCamerasCount != _camarasVistas)
            AplicarCamaras();

        MedirFps();

        // F3 muestra u oculta los FPS en cualquier pantalla (2026-11-22)
        Keyboard kb = Keyboard.current;
        ConfigGraficos.Datos d = ConfigGraficos.D;
        if (kb != null && kb.f3Key.wasPressedThisFrame && d != null)
        {
            d.verFps = !d.verFps;
            ConfigGraficos.Guardar();
        }
    }

    // ------------------------------------------------------------------ cámaras

    void AplicarCamaras()
    {
        _ultimaPrincipal = Camera.main;
        _camarasVistas = Camera.allCamerasCount;

        ConfigGraficos.Datos d = ConfigGraficos.D;
        if (d == null)
            return;

        if (_camaras.Length < _camarasVistas)
            _camaras = new Camera[_camarasVistas + 8];
        int n = Camera.GetAllCameras(_camaras);
        int ligero = ConfigGraficos.IndiceRendererLigero;

        for (int i = 0; i < n; i++)
        {
            Camera c = _camaras[i];
            // fuera: el espejo (pinta una RenderTexture) y las cámaras de editor
            if (c == null || c.targetTexture != null || c.cameraType != CameraType.Game)
                continue;
            if (!c.TryGetComponent(out UniversalAdditionalCameraData datos) || datos.renderType != CameraRenderType.Base)
                continue;

            datos.antialiasing = d.antialiasing switch
            {
                0 => AntialiasingMode.None,
                1 => AntialiasingMode.FastApproximateAntialiasing,
                _ => AntialiasingMode.SubpixelMorphologicalAntiAliasing,
            };
            datos.antialiasingQuality = d.antialiasing >= 3 ? AntialiasingQuality.High : AntialiasingQuality.Medium;

            // 0 = PC_Renderer (con SSAO); sin el ligero creado, la cámara se queda como esté
            if (ligero > 0)
                datos.SetRenderer(d.ssao ? 0 : ligero);
        }

        for (int i = 0; i < n; i++)
            _camaras[i] = null;
    }

    // ------------------------------------------------------------------ efectos de cámara

    void CrearVolumen()
    {
        _perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        _perfil.name = "Graficos_Efectos (en memoria)";
        _perfil.hideFlags = HideFlags.DontSave;
        _bloom = _perfil.Add<Bloom>(false);
        _grano = _perfil.Add<FilmGrain>(false);
        _aberracion = _perfil.Add<ChromaticAberration>(false);

        _volumen = gameObject.AddComponent<Volume>();
        _volumen.isGlobal = true;
        _volumen.priority = 1000f;   // por encima del perfil de la escena (normal o de terror)
        _volumen.sharedProfile = _perfil;
        _volumen.enabled = false;
    }

    void AplicarEfectos()
    {
        ConfigGraficos.Datos d = ConfigGraficos.D;
        if (d == null || _volumen == null)
            return;

        bool bajos = d.efectos == 0;
        bool medios = d.efectos == 1;
        _volumen.enabled = bajos || medios;

        // bajos: sin bloom (lo más caro del posproceso), sin grano y sin aberración
        _bloom.intensity.overrideState = bajos;
        _bloom.intensity.value = 0f;
        _grano.intensity.overrideState = bajos;
        _grano.intensity.value = 0f;
        _aberracion.intensity.overrideState = bajos;
        _aberracion.intensity.value = 0f;

        // medios: el bloom empieza a un cuarto de resolución y con menos pasadas. No se toca su
        // "alta calidad": quitarla pide variantes de shader que el build no trae.
        _bloom.downscale.overrideState = medios;
        _bloom.downscale.value = BloomDownscaleMode.Quarter;
        _bloom.maxIterations.overrideState = medios;
        _bloom.maxIterations.value = 4;
    }

    // ------------------------------------------------------------------ FPS

    void MedirFps()
    {
        _acumulado += Time.unscaledDeltaTime;
        _cuadros++;
        if (_acumulado < 0.5f)
            return;

        Fps = _cuadros / _acumulado;
        _textoFps = $"{Fps:0} FPS  ·  {1000f / Mathf.Max(Fps, 0.01f):0.0} ms";
        _acumulado = 0f;
        _cuadros = 0;
    }

    void OnGUI()
    {
        ConfigGraficos.Datos d = ConfigGraficos.D;
        if (d == null || !d.verFps || string.IsNullOrEmpty(_textoFps))
            return;
        GUI.depth = -100;      // encima de todo: menús, introducción y mapa

        _estiloFps ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleRight,
        };
        _estiloFps.normal.textColor = Fps >= 50f ? new Color(0.6f, 1f, 0.6f)
                                    : Fps >= 28f ? new Color(1f, 0.9f, 0.45f)
                                    : new Color(1f, 0.5f, 0.45f);

        var r = new Rect(Screen.width - 220f, 8f, 210f, 24f);
        GUI.Box(r, GUIContent.none);
        GUI.Label(new Rect(r.x, r.y, r.width - 8f, r.height), _textoFps, _estiloFps);
    }
}
