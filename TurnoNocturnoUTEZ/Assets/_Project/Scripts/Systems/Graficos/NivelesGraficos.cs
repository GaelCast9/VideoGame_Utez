using UnityEngine;

/// <summary>
/// Opciones de gráficos (2026-11-21). Los cinco niveles de calidad y lo que trae cada uno.
///
/// El equipo reportó que el juego no les corre. Lo de ahora (rondas 8-10: niebla volumétrica,
/// sombras suaves, SSAO, SMAA alto, texturas de 2048) queda como ULTRA, tal cual. Los otros cuatro
/// niveles le van quitando lo que más cuesta, de más a menos impacto:
///   1. la niebla volumétrica: por cada píxel, N pasos y en cada paso todas las lámparas con su
///      sombra. Se baja su resolución y sus pasos (o se apaga),
///   2. la resolución interna (escala de render; abajo de 100 % se reescala con FSR),
///   3. las sombras: la linterna y hasta 2 lámparas (cada lámpara de punto son 6 mapas),
///   4. SSAO, bloom y antialiasing,
///   5. las texturas: de ~600 MB de VRAM a la mitad o la cuarta parte.
///
/// Aquí solo viven los VALORES. Los usan:
///   · Dev_Graficos (editor): escribe los URP assets y los niveles de QualitySettings,
///   · ConfigGraficos (juego): los pone al elegir un nivel y deja cambiar cada opción suelta.
///
/// Todas las opciones van de 0 = lo más barato a lo más caro (las flechas del menú suben y bajan
/// igual en todas).
/// </summary>
public static class NivelesGraficos
{
    public const int MuyBajo = 0, Bajo = 1, Medio = 2, Alto = 3, Ultra = 4;
    public const int Cuantos = 5;

    /// <summary>Los nombres son también los de los niveles de QualitySettings: así se encuentran.</summary>
    public static readonly string[] Nombres = { "Muy bajo", "Bajo", "Medio", "Alto", "Ultra" };

    // ------------------------------------------------------------------ lo fijo de cada nivel

    /// <summary>Lo que va en el URP asset y en QualitySettings de cada nivel. Lo escribe
    /// Dev_Graficos; en el juego solo se toca la escala. Ultra es PC_RPAsset como estaba.</summary>
    public struct Base
    {
        public string asset;              // ruta del URP asset
        public float escala;              // escala de render con la que se guarda el asset
        public int atlasSombras;          // atlas de las luces adicionales (linterna y lámparas)
        public int tierBajo, tierMedio, tierAlto;
        public bool sombrasSuaves;        // sin esto, toda sombra sale dura (más barata)
        public float distanciaSombra;     // m
        public int rendererPorDefecto;    // 0 = PC_Renderer (con SSAO), 1 = PC_Renderer_Ligero
        public int cookies;               // atlas de cookies de luz
        public int anisotropico;          // QualitySettings: 0 no, 1 sí, 2 forzado
        public float presupuestoMipmaps;  // MB de texturas residentes (streaming de mipmaps)
        public float lodBias;
    }

    public const string RutaUltra = "Assets/Settings/PC_RPAsset.asset";
    public const string RutaRenderer = "Assets/Settings/PC_Renderer.asset";
    public const string RutaRendererLigero = "Assets/Settings/PC_Renderer_Ligero.asset";

    public static readonly Base[] Bases =
    {
        new Base { asset = "Assets/Settings/PC_RPAsset_MuyBajo.asset", escala = 0.5f,  atlasSombras = 512,
                   tierBajo = 128, tierMedio = 256, tierAlto = 512,  sombrasSuaves = false, distanciaSombra = 12f,
                   rendererPorDefecto = 1, cookies = 1024, anisotropico = 0, presupuestoMipmaps = 128f, lodBias = 1f },
        new Base { asset = "Assets/Settings/PC_RPAsset_Bajo.asset",    escala = 0.7f,  atlasSombras = 1024,
                   tierBajo = 128, tierMedio = 256, tierAlto = 512,  sombrasSuaves = false, distanciaSombra = 14f,
                   rendererPorDefecto = 1, cookies = 1024, anisotropico = 1, presupuestoMipmaps = 192f, lodBias = 1.5f },
        new Base { asset = "Assets/Settings/PC_RPAsset_Medio.asset",   escala = 0.85f, atlasSombras = 1024,
                   tierBajo = 256, tierMedio = 512, tierAlto = 1024, sombrasSuaves = true,  distanciaSombra = 18f,
                   rendererPorDefecto = 1, cookies = 1024, anisotropico = 1, presupuestoMipmaps = 256f, lodBias = 2f },
        new Base { asset = "Assets/Settings/PC_RPAsset_Alto.asset",    escala = 1f,    atlasSombras = 2048,
                   tierBajo = 256, tierMedio = 512, tierAlto = 1024, sombrasSuaves = true,  distanciaSombra = 22f,
                   rendererPorDefecto = 0, cookies = 2048, anisotropico = 2, presupuestoMipmaps = 384f, lodBias = 2f },
        // Ultra = lo que había (PC_RPAsset y el nivel "PC" de QualitySettings, ronda 10)
        new Base { asset = RutaUltra,                                  escala = 1f,    atlasSombras = 2048,
                   tierBajo = 256, tierMedio = 512, tierAlto = 1024, sombrasSuaves = true,  distanciaSombra = 22f,
                   rendererPorDefecto = 0, cookies = 2048, anisotropico = 2, presupuestoMipmaps = 384f, lodBias = 2f },
    };

    // ------------------------------------------------------------------ las opciones del jugador

    /// <summary>Pone en <paramref name="d"/> las opciones que trae el nivel.</summary>
    public static void Opciones(int nivel, ConfigGraficos.Datos d)
    {
        int n = Mathf.Clamp(nivel, 0, Cuantos - 1);
        d.escala       = new[] { 0.5f, 0.7f, 0.85f, 1f, 1f }[n];
        d.texturas     = new[] { 1, 2, 2, 3, 3 }[n];
        d.sombras      = new[] { 0, 1, 2, 3, 3 }[n];
        d.niebla       = new[] { 1, 1, 2, 3, 4 }[n];
        d.ssao         = n >= Alto;
        d.antialiasing = new[] { 0, 1, 1, 2, 3 }[n];
        d.efectos      = new[] { 0, 1, 1, 2, 2 }[n];
        d.espejo       = new[] { 0, 0, 1, 2, 2 }[n];
        d.luces        = new[] { 0, 0, 1, 2, 2 }[n];
    }

    public const float EscalaMin = 0.5f, EscalaMax = 1f, EscalaPaso = 0.05f;

    /// <summary>Texturas: 3 = completa ... 0 = un octavo. El límite de mipmaps es 3 - valor.</summary>
    public static readonly string[] NombresTexturas = { "Muy baja (1/8)", "Baja (1/4)", "Media (1/2)", "Completa" };

    /// <summary>Sombras: la linterna y cuántas lámparas cercanas proyectan.</summary>
    public static readonly string[] NombresSombras = { "Apagadas", "Bajas (solo linterna)", "Medias", "Altas" };
    public static readonly LightShadows[] SombraLinterna = { LightShadows.None, LightShadows.Hard, LightShadows.Soft, LightShadows.Soft };
    public static readonly int[] SombrasLamparas = { 0, 0, 1, 2 };
    public static readonly LightShadows[] SombraLamparas = { LightShadows.None, LightShadows.None, LightShadows.Hard, LightShadows.Soft };

    /// <summary>Niebla volumétrica: tope de resolución y de pasos por rayo. Ultra no topa nada
    /// (queda lo del perfil: media resolución y 28 pasos).</summary>
    public static readonly string[] NombresNiebla = { "Apagada", "Baja", "Media", "Alta", "Ultra" };
    public static readonly float[] NieblaResolucion = { 0f, 0.25f, 0.35f, 0.5f, 1f };
    public static readonly int[] NieblaPasos = { 0, 10, 16, 22, 64 };

    public static readonly string[] NombresAntialiasing = { "Apagado", "FXAA", "SMAA", "SMAA alto" };

    /// <summary>Efectos de cámara. Bajos: sin bloom, grano ni aberración. Medios: bloom a un cuarto
    /// de resolución. Altos: el perfil tal cual.</summary>
    public static readonly string[] NombresEfectos = { "Bajos", "Medios", "Altos" };

    /// <summary>Resolución (alto) del reflejo del espejo del baño.</summary>
    public static readonly string[] NombresEspejo = { "Bajo", "Medio", "Alto" };
    public static readonly int[] EspejoResolucion = { 256, 384, 512 };

    /// <summary>Hasta dónde siguen prendidas las lámparas del tema de terror (GestorSombras).</summary>
    public static readonly string[] NombresLuces = { "Cerca (18 m)", "Media (23 m)", "Lejos (28 m)" };
    public static readonly float[] LucesDistancia = { 18f, 23f, 28f };

    public static readonly string[] NombresModo = { "Pantalla completa", "Completa exclusiva", "Ventana" };
    public static readonly int[] OpcionesFps = { 30, 60, 90, 120, 144, 0 };

    /// <summary>Presupuesto de mipmaps del nivel de QualitySettings que se llama así (o -1).</summary>
    public static float PresupuestoPara(string nombreNivel)
    {
        for (int i = 0; i < Cuantos; i++)
            if (Nombres[i] == nombreNivel)
                return Bases[i].presupuestoMipmaps;
        return -1f;
    }
}
