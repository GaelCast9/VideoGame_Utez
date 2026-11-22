using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Opciones de gráficos (2026-11-21): lo que eligió el jugador, guardado y aplicado.
///
///   · Al abrir el juego por primera vez se mira la tarjeta de video (Detectar) y se elige un
///     nivel solo. Después manda lo guardado (PlayerPrefs "tn_graficos", en JSON).
///   · Un NIVEL (Muy bajo ... Ultra) cambia el nivel de QualitySettings, y con él su URP asset
///     (sombras suaves o duras, atlas de sombras, distancia), y pone todas las opciones como las
///     trae ese nivel. Cambiar una opción suelta deja el nivel en "Personalizado".
///   · Las opciones que no son del URP asset se aplican con estáticos de cada sistema
///     (NieblaVolumetrica, EspejoPlano, GestorSombras, FlashlightController) o por escena
///     (AplicadorGraficos: cámaras y volumen de efectos). Así no se toca ningún asset.
///
/// Lo único que sí se escribe en un asset es la escala de render y el filtro de reescalado (URP no
/// los tiene por cámara) y, en QualitySettings, el límite de mipmaps y el VSync. En un build eso
/// vive solo en memoria; en el EDITOR se guarda lo de antes y se devuelve al salir de Play, para
/// que probar en "Muy bajo" no deje el proyecto en "Muy bajo".
///
/// OJO: el proyecto tiene desactivada la recarga de dominio al entrar a Play (EditorSettings), así
/// que los estáticos sobreviven entre sesiones: se limpian en SubsystemRegistration.
/// </summary>
public static class ConfigGraficos
{
    const string Clave = "tn_graficos";
    // 2 (2026-11-22): los FPS se ven desde el inicio (verFps = true); lo guardado en la versión 1
    // se conserva y solo prende los FPS
    const int VersionDatos = 2;

    [Serializable]
    public class Datos
    {
        public int version = VersionDatos;
        public int nivel = NivelesGraficos.Ultra;
        public bool personalizado;

        // calidad (todas: 0 = lo más barato)
        public float escala = 1f;
        public int texturas = 3;
        public int sombras = 3;
        public int niebla = 4;
        public bool ssao = true;
        public int antialiasing = 3;
        public int efectos = 2;
        public int espejo = 2;
        public int luces = 2;

        // pantalla
        public int ancho;            // 0 = no tocar (la que ya tenga la ventana)
        public int alto;
        public int modo = -1;        // -1 = no tocar; 0 completa, 1 completa exclusiva, 2 ventana
        public bool vsync = true;
        public int fpsMax;           // 0 = sin límite (solo cuenta sin VSync)
        public bool verFps = true;   // se ocultan con F3 o en Opciones → Gráficos
    }

    public static Datos D { get; private set; }

    /// <summary>El nivel que sugiere la tarjeta de video de esta PC, y por qué.</summary>
    public static int NivelDetectado { get; private set; } = -1;
    public static string RazonDeteccion { get; private set; } = "";

    /// <summary>Están los 5 niveles en QualitySettings (Tools → TurnoNocturno → Gráficos → 1).</summary>
    public static bool NivelesListos { get; private set; }

    /// <summary>Índice de PC_Renderer_Ligero (sin SSAO) en el URP asset activo, o -1.</summary>
    public static int IndiceRendererLigero { get; private set; } = -1;

    public static event Action Cambio;

    static bool s_avisoNiveles;

    // ------------------------------------------------------------------ arranque

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        D = null;
        Cambio = null;
        NivelDetectado = -1;
        IndiceRendererLigero = -1;
        s_avisoNiveles = false;
        RestablecerEstaticos();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Iniciar()
    {
        Asegurar();
        AplicadorGraficos.Crear();
        Aplicar();
        AplicarPantalla();
    }

    /// <summary>Carga lo guardado; la primera vez, detecta la PC y elige el nivel.</summary>
    public static void Asegurar()
    {
        if (D != null)
            return;

        NivelDetectado = Detectar(out string razon);
        RazonDeteccion = razon;

        D = Cargar();
        if (D == null)
        {
            D = new Datos { nivel = NivelDetectado };
            NivelesGraficos.Opciones(D.nivel, D);
            Guardar();
            Debug.Log($"[Graficos] Primera vez en esta PC: {RazonDeteccion} → nivel {NivelesGraficos.Nombres[D.nivel]}.");
        }
    }

    static Datos Cargar()
    {
        string json = PlayerPrefs.GetString(Clave, string.Empty);
        if (string.IsNullOrEmpty(json))
            return null;
        try
        {
            Datos d = JsonUtility.FromJson<Datos>(json);
            if (d != null && d.version == 1)
            {
                d.version = VersionDatos;
                d.verFps = true;
                PlayerPrefs.SetString(Clave, JsonUtility.ToJson(d));
                PlayerPrefs.Save();
            }
            if (d == null || d.version != VersionDatos)
                return null;
            Acotar(d);
            return d;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Graficos] Lo guardado no se pudo leer ({e.Message}); se detecta de nuevo.");
            return null;
        }
    }

    static void Acotar(Datos d)
    {
        d.nivel = Mathf.Clamp(d.nivel, 0, NivelesGraficos.Cuantos - 1);
        d.escala = Mathf.Clamp(d.escala, NivelesGraficos.EscalaMin, NivelesGraficos.EscalaMax);
        d.texturas = Mathf.Clamp(d.texturas, 0, NivelesGraficos.NombresTexturas.Length - 1);
        d.sombras = Mathf.Clamp(d.sombras, 0, NivelesGraficos.NombresSombras.Length - 1);
        d.niebla = Mathf.Clamp(d.niebla, 0, NivelesGraficos.NombresNiebla.Length - 1);
        d.antialiasing = Mathf.Clamp(d.antialiasing, 0, NivelesGraficos.NombresAntialiasing.Length - 1);
        d.efectos = Mathf.Clamp(d.efectos, 0, NivelesGraficos.NombresEfectos.Length - 1);
        d.espejo = Mathf.Clamp(d.espejo, 0, NivelesGraficos.NombresEspejo.Length - 1);
        d.luces = Mathf.Clamp(d.luces, 0, NivelesGraficos.NombresLuces.Length - 1);
        d.modo = Mathf.Clamp(d.modo, -1, NivelesGraficos.NombresModo.Length - 1);
        d.fpsMax = Mathf.Max(0, d.fpsMax);
    }

    public static void Guardar()
    {
        if (D == null)
            return;
        PlayerPrefs.SetString(Clave, JsonUtility.ToJson(D));
        PlayerPrefs.Save();
    }

    /// <summary>Borra lo guardado: la próxima vez que arranque, vuelve a detectar la PC.</summary>
    public static void Olvidar()
    {
        PlayerPrefs.DeleteKey(Clave);
        PlayerPrefs.Save();
    }

    // ------------------------------------------------------------------ lo que llama el menú

    /// <summary>Elige un nivel completo: todas las opciones de calidad como las trae.</summary>
    public static void PonerNivel(int nivel)
    {
        Asegurar();
        D.nivel = Mathf.Clamp(nivel, 0, NivelesGraficos.Cuantos - 1);
        NivelesGraficos.Opciones(D.nivel, D);
        D.personalizado = false;
        Aplicar();
        Guardar();
    }

    /// <summary>El menú cambió una opción suelta de calidad en <see cref="D"/>.</summary>
    public static void OpcionCambiada()
    {
        Asegurar();
        Acotar(D);
        D.personalizado = !IgualAlNivel(D);
        Aplicar();
        Guardar();
    }

    /// <summary>El menú cambió resolución, modo de ventana, VSync o FPS.</summary>
    public static void PantallaCambiada()
    {
        Asegurar();
        Acotar(D);
        Aplicar();
        AplicarPantalla();
        Guardar();
    }

    static bool IgualAlNivel(Datos d)
    {
        var t = new Datos();
        NivelesGraficos.Opciones(d.nivel, t);
        return Mathf.Abs(t.escala - d.escala) < 0.001f && t.texturas == d.texturas && t.sombras == d.sombras
               && t.niebla == d.niebla && t.ssao == d.ssao && t.antialiasing == d.antialiasing
               && t.efectos == d.efectos && t.espejo == d.espejo && t.luces == d.luces;
    }

    // ------------------------------------------------------------------ aplicar

    public static void Aplicar()
    {
        Asegurar();
        RecordarEstadoEditor();

        // 1. el nivel de QualitySettings (y con él su URP asset)
        int q = IndiceNivel(D.nivel);
        if (q >= 0 && QualitySettings.GetQualityLevel() != q)
            QualitySettings.SetQualityLevel(q, true);

        // 2. escala de render y reescalado: van en el URP asset activo
        var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        IndiceRendererLigero = -1;
        if (rp != null)
        {
            RecordarAsset(rp);
            rp.renderScale = D.escala;
            rp.upscalingFilter = Filtro(D.escala);
            IndiceRendererLigero = BuscarLigero(rp);
        }

        // 3. lo del nivel activo de QualitySettings
        RecordarNivel(QualitySettings.GetQualityLevel());
        QualitySettings.globalTextureMipmapLimit = 3 - D.texturas;
        QualitySettings.vSyncCount = D.vsync ? 1 : 0;
        Application.targetFrameRate = D.vsync || D.fpsMax <= 0 ? -1 : D.fpsMax;

        // 4. los sistemas del juego: estáticos que leen ellos mismos (no se toca ningún asset)
        NieblaVolumetrica.Activa = D.niebla > 0;
        NieblaVolumetrica.ResolucionMax = NivelesGraficos.NieblaResolucion[D.niebla];
        NieblaVolumetrica.PasosMax = NivelesGraficos.NieblaPasos[D.niebla];

        EspejoPlano.ResolucionGlobal = NivelesGraficos.EspejoResolucion[D.espejo];
        EspejoPlano.RendererGlobal = IndiceRendererLigero;

        GestorSombras.LimiteGlobal = NivelesGraficos.SombrasLamparas[D.sombras];
        GestorSombras.TipoGlobal = NivelesGraficos.SombraLamparas[D.sombras];
        GestorSombras.DistanciaApagadoGlobal = NivelesGraficos.LucesDistancia[D.luces];

        FlashlightController.SombraGlobal = NivelesGraficos.SombraLinterna[D.sombras];
        FlashlightController.AplicarSombraATodas();

        // 5. lo que va por escena: cámaras (antialiasing, SSAO) y el volumen de efectos
        if (AplicadorGraficos.Instancia != null)
            AplicadorGraficos.Instancia.AplicarTodo();

        Cambio?.Invoke();
    }

    /// <summary>Resolución y modo de ventana. En el editor no hace nada: manda la ventana de Game.</summary>
    public static void AplicarPantalla()
    {
        if (Application.isEditor || D == null)
            return;

        FullScreenMode modo = D.modo switch
        {
            0 => FullScreenMode.FullScreenWindow,
            1 => FullScreenMode.ExclusiveFullScreen,
            2 => FullScreenMode.Windowed,
            _ => Screen.fullScreenMode,
        };

        if (D.ancho > 0 && D.alto > 0)
            Screen.SetResolution(D.ancho, D.alto, modo);
        else if (D.modo >= 0 && Screen.fullScreenMode != modo)
            Screen.fullScreenMode = modo;
    }

    /// <summary>Abajo de 100 % se reescala: FSR (más nítido) hasta 60 %, bilineal más abajo
    /// (FSR también cuesta, y en "Muy bajo" cada décima de ms cuenta).</summary>
    public static UpscalingFilterSelection Filtro(float escala)
    {
        if (escala >= 0.999f) return UpscalingFilterSelection.Auto;
        if (escala < 0.6f) return UpscalingFilterSelection.Linear;
        return UpscalingFilterSelection.FSR;
    }

    /// <summary>Índice en QualitySettings del nivel con ese nombre, o -1 si los niveles no
    /// están creados (entonces solo se aplican las opciones que no dependen del nivel).</summary>
    static int IndiceNivel(int nivel)
    {
        string[] nombres = QualitySettings.names;
        int encontrados = 0, indice = -1;
        for (int i = 0; i < nombres.Length; i++)
        {
            for (int n = 0; n < NivelesGraficos.Cuantos; n++)
            {
                if (nombres[i] != NivelesGraficos.Nombres[n]) continue;
                encontrados++;
                if (n == nivel) indice = i;
            }
        }

        NivelesListos = encontrados == NivelesGraficos.Cuantos;
        if (!NivelesListos && !s_avisoNiveles)
        {
            s_avisoNiveles = true;
            Debug.LogWarning("[Graficos] Faltan los niveles de calidad en QualitySettings. Corre " +
                             "Tools → TurnoNocturno → Gráficos → 1 - Crear niveles de calidad. Mientras, solo " +
                             "se aplican las opciones sueltas.");
        }
        return indice;
    }

    static int BuscarLigero(UniversalRenderPipelineAsset rp)
    {
        ReadOnlySpan<ScriptableRendererData> lista = rp.rendererDataList;
        for (int i = 1; i < lista.Length; i++)
            if (lista[i] != null && lista[i].name.EndsWith("_Ligero", StringComparison.Ordinal))
                return i;
        return -1;
    }

    /// <summary>Los estáticos de los sistemas a como estaban (sin topes): lo que se ve en el editor.</summary>
    static void RestablecerEstaticos()
    {
        NieblaVolumetrica.Activa = true;
        NieblaVolumetrica.ResolucionMax = 1f;
        NieblaVolumetrica.PasosMax = 64;
        EspejoPlano.ResolucionGlobal = 0;
        EspejoPlano.RendererGlobal = -1;
        GestorSombras.LimiteGlobal = -1;
        GestorSombras.TipoGlobal = LightShadows.Soft;
        GestorSombras.DistanciaApagadoGlobal = 0f;
        FlashlightController.SombraGlobal = LightShadows.Soft;
    }

    // ------------------------------------------------------------------ detectar la PC

    /// <summary>
    /// Nivel sugerido por la tarjeta de video. No mide nada: es un punto de partida razonable
    /// para que el juego abra jugable en cualquier PC, y luego cada quien ajusta en Opciones.
    /// </summary>
    public static int Detectar(out string razon)
    {
        string gpu = SystemInfo.graphicsDeviceName ?? string.Empty;
        string g = gpu.ToLowerInvariant();
        int vram = SystemInfo.graphicsMemorySize;
        int ram = SystemInfo.systemMemorySize;
        int nucleos = SystemInfo.processorCount;

        int nivel;
        string por;
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || g.Contains("basic render")
            || g.Contains("llvmpipe") || g.Contains("swiftshader") || g.Contains("warp"))
        {
            nivel = NivelesGraficos.MuyBajo;
            por = "sin tarjeta de video (dibuja el procesador)";
        }
        else if (g.Contains("intel") && !g.Contains("arc"))
        {
            bool iris = g.Contains("iris");
            nivel = iris ? NivelesGraficos.Bajo : NivelesGraficos.MuyBajo;
            por = iris ? "gráfica integrada Intel Iris" : "gráfica integrada Intel";
        }
        else if (EsIntegradaAmd(g))
        {
            nivel = NivelesGraficos.Bajo;
            por = "gráfica integrada AMD";
        }
        else if (Regex.IsMatch(g, @"geforce (mx|gt )\s?\d"))
        {
            nivel = NivelesGraficos.Bajo;
            por = "gráfica dedicada de entrada";
        }
        else if (vram < 1800)
        {
            nivel = NivelesGraficos.Bajo;
            por = "poca memoria de video";
        }
        else if (vram < 3500)
        {
            nivel = NivelesGraficos.Medio;
            por = "gráfica dedicada";
        }
        else if (vram < 7000)
        {
            nivel = NivelesGraficos.Alto;
            por = "gráfica dedicada";
        }
        else
        {
            nivel = NivelesGraficos.Ultra;
            por = "gráfica dedicada potente";
        }

        if (ram > 0 && ram < 6000 && nivel > NivelesGraficos.Bajo)
        {
            nivel = NivelesGraficos.Bajo;
            por += ", poca RAM";
        }
        if (nucleos > 0 && nucleos <= 2 && nivel > NivelesGraficos.Bajo)
        {
            nivel = NivelesGraficos.Bajo;
            por += ", procesador de 2 núcleos";
        }

        razon = $"{gpu} ({vram} MB de video, {ram} MB de RAM): {por}";
        return nivel;
    }

    /// <summary>APU de AMD: "AMD Radeon(TM) Graphics", "Vega 8", "Radeon 780M"... Las dedicadas
    /// llevan RX / Pro / R9 en el nombre.</summary>
    static bool EsIntegradaAmd(string g)
    {
        if (!g.Contains("radeon")) return false;
        if (g.Contains(" rx") || g.Contains("rx ") || g.Contains(" pro") || g.Contains("r9 ")) return false;
        return g.Contains("graphics") || g.Contains("vega") || Regex.IsMatch(g, @"\b[6-8]\d0m\b");
    }

    // ------------------------------------------------------------------ editor: dejar todo como estaba

#if UNITY_EDITOR
    static readonly Dictionary<UniversalRenderPipelineAsset, (float escala, UpscalingFilterSelection filtro)> s_assets = new();
    static readonly Dictionary<int, (int mip, int vsync)> s_niveles = new();
    static int s_nivelOriginal = -1;

    static void RecordarEstadoEditor()
    {
        if (!Application.isPlaying || s_nivelOriginal >= 0)
            return;
        s_nivelOriginal = QualitySettings.GetQualityLevel();
        UnityEditor.EditorApplication.playModeStateChanged -= AlCambiarModo;
        UnityEditor.EditorApplication.playModeStateChanged += AlCambiarModo;
    }

    static void RecordarAsset(UniversalRenderPipelineAsset rp)
    {
        if (Application.isPlaying && !s_assets.ContainsKey(rp))
            s_assets[rp] = (rp.renderScale, rp.upscalingFilter);
    }

    static void RecordarNivel(int q)
    {
        if (Application.isPlaying && !s_niveles.ContainsKey(q))
            s_niveles[q] = (QualitySettings.globalTextureMipmapLimit, QualitySettings.vSyncCount);
    }

    static void AlCambiarModo(UnityEditor.PlayModeStateChange cambio)
    {
        if (cambio != UnityEditor.PlayModeStateChange.EnteredEditMode)
            return;
        UnityEditor.EditorApplication.playModeStateChanged -= AlCambiarModo;

        foreach (var par in s_niveles)
        {
            QualitySettings.SetQualityLevel(par.Key, false);
            QualitySettings.globalTextureMipmapLimit = par.Value.mip;
            QualitySettings.vSyncCount = par.Value.vsync;
        }
        if (s_nivelOriginal >= 0 && s_nivelOriginal < QualitySettings.names.Length)
            QualitySettings.SetQualityLevel(s_nivelOriginal, false);

        foreach (var par in s_assets)
        {
            if (par.Key == null) continue;
            par.Key.renderScale = par.Value.escala;
            par.Key.upscalingFilter = par.Value.filtro;
        }

        s_niveles.Clear();
        s_assets.Clear();
        s_nivelOriginal = -1;
        Application.targetFrameRate = -1;
        RestablecerEstaticos();
    }
#else
    static void RecordarEstadoEditor() { }
    static void RecordarAsset(UniversalRenderPipelineAsset rp) { }
    static void RecordarNivel(int q) { }
#endif
}
