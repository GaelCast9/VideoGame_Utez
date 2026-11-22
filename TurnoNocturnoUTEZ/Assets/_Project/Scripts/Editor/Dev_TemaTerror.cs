using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Tema de terror (2026-09-19): las dos versiones del edificio, la NORMAL (igual a las fotos de
/// la UTEZ) y la de TERROR (la referencia del usuario: pasillo abandonado, pintura que se cae,
/// plafón roto, casi todas las lámparas fundidas, niebla). Ver TemaTerror.cs.
///
/// Menú Tools/TurnoNocturno/Tema:
///   1 - Crear materiales de terror: por cada material normal del kit (pasillo, aulas y los
///       muebles que no se recogen), uno en Art/Terror/Materials con el mismo horneado y el
///       shader Deterioro, con el deterioro según qué es (muro, piso, plafón, metal, vidrio…).
///       Rehace los ajustes de deterioro desde los presets de abajo.
///   2 - Poner TERROR: prefabs y escenas pasan a los materiales de terror; cada escena del
///       edificio recibe (o prende) su capa "Terror"; la cámara del jugador prende el
///       posproceso y la linterna se vuelve cálida. Guarda.
///   3 - Poner NORMAL: lo contrario. Lo de terror NO se borra: la capa queda apagada.
///   4 - Rehacer la capa de terror de la escena abierta (luces, plafón, volumen), p. ej. tras
///       regenerar el pasillo con los menús del kit.
/// Ojo: los menús del kit (Pasillo UTEZ, Aulas UTEZ, Props UTEZ) escriben materiales NORMALES en
/// los prefabs. Si se corren con el terror puesto, después hay que volver a correr el 2.
/// </summary>
public static class Dev_TemaTerror
{
    const string Raiz = "Assets/_Project/Art/Terror";
    const string Mats = Raiz + "/Materials";
    const string Tex = Raiz + "/Textures";
    const string PerfilRuta = Raiz + "/Volumen_Terror.asset";
    const string RendererRuta = "Assets/Settings/PC_Renderer.asset";
    const string PlayerRuta = "Assets/_Project/Prefabs/Player/Player.prefab";

    static readonly string[] CarpetasNormales =
    {
        "Assets/_Project/Art/Materials/PasilloUTEZ",
        "Assets/_Project/Art/Materials/AulasUTEZ",
        "Assets/_Project/Art/Materials/Props",
    };

    /// <summary>Las escenas del edificio (todas en las mismas coordenadas de mundo).</summary>
    static readonly string[] Escenas =
    {
        "Assets/_Project/Scenes/Level_01.unity",
        "Assets/_Project/Scenes/Aula_101.unity",
        "Assets/_Project/Scenes/Aula_102.unity",
        "Assets/_Project/Scenes/Aula_103.unity",
        "Assets/_Project/Scenes/Lab_Computo.unity",
        "Assets/_Project/Scenes/Vestibulo.unity",
        "Assets/_Project/Scenes/Pasillo_P2.unity",
        // ronda 9 (2026-09-23): baños de alumnos y ala de Soporte y Sistemas
        "Assets/_Project/Scenes/Bano_Mujeres.unity",
        "Assets/_Project/Scenes/Ala_Soporte.unity",
        // planta alta (2026-11-21): las salas de abajo repetidas 3.50 m más arriba
        "Assets/_Project/Scenes/Aula_201.unity",
        "Assets/_Project/Scenes/Aula_202.unity",
        "Assets/_Project/Scenes/Lab_Computo_P2.unity",
        "Assets/_Project/Scenes/Bano_Mujeres_P2.unity",
    };

    /// <summary>
    /// Planta alta (2026-11-21): deja una escena RECIÉN construida como las demás según el tema
    /// que esté puesto. En terror le cambia las piezas sueltas (las losas juntadas) a los
    /// materiales de terror y le arma su capa. En normal no hace nada: ya nace normal.
    /// No guarda la escena; eso lo hace quien la construyó.
    /// </summary>
    /// <summary>La versión normal de un material (él mismo si no es de terror). Para las
    /// herramientas que copian materiales del kit con el proyecto en terror (2026-11-21).</summary>
    public static Material VersionNormal(Material m)
    {
        TemaTerror tema = Tema();
        Material normal = tema != null ? tema.ANormal(m) : null;
        return normal != null ? normal : m;
    }

    public static bool PrepararEscenaNueva(Scene escena)
    {
        TemaTerror tema = Tema();
        if (tema == null || !tema.terrorActivo)
            return false;
        CambiarRenderers(escena, tema, true);
        CapaTerror capa = BuscarCapa(escena) ?? ArmarCapa(escena, Perfil());
        // ArmarCapa la deja apagada (como en el 2 - Poner TERROR, hay que prenderla): apagada,
        // la sala se queda con sus 25 luces normales y se ve como la versión normal
        if (!capa.gameObject.activeSelf)
            capa.gameObject.SetActive(true);
        return true;
    }

    // luz de las lámparas que quedan (tubo fluorescente viejo, amarillento)
    static readonly Color LuzVieja = new(1.0f, 0.88f, 0.70f);
    static readonly Color LinternaCalida = new(1.0f, 0.84f, 0.64f);

    // ------------------------------------------------------------------ presets

    class Preset
    {
        public float escala = 2.4f, envejecido = 0.5f, pelado, peladoAbajo = 0.5f, grietas = 0.3f, relieve = 1f;
        public float mugre = 0.4f, escurrido, agua, oxido, humedad, polvo, protege = 1f, emisionSucia = 0.35f;
        public float emision = 1f;               // multiplica la emisión del material normal
        public Color? tinteEmision;
        public Color sustrato = new(0.50f, 0.49f, 0.45f);
        public Color colorMugre = new(0.60f, 0.52f, 0.42f);
        public Color colorAgua = new(0.74f, 0.58f, 0.36f);
        public Color colorOxido = new(0.42f, 0.20f, 0.08f);
        public bool local;
    }

    /// <summary>El deterioro de cada material según su nombre. null = no tiene versión de terror
    /// (lo que se recoge se queda limpio: en la oscuridad tiene que distinguirse).</summary>
    static Preset PresetDe(string n)
    {
        bool Tiene(params string[] claves)
        {
            foreach (string c in claves)
                if (n.Contains(c)) return true;
            return false;
        }

        if (Tiene("Fondo", "GrabadoraLuz", "EspejoVidrio", "Carrete", "LinternaLente", "MatrazLiquido"))
            return null;
        if (Tiene("WallVino", "PillarRed", "PilarVino"))
            return new Preset { escala = 1.5f, envejecido = 0.55f, pelado = 0.16f, peladoAbajo = 0.5f, grietas = 0.35f, relieve = 1.1f,
                                mugre = 0.5f, escurrido = 0.45f, humedad = 0.45f, polvo = 0.3f, sustrato = new Color(0.55f, 0.53f, 0.49f) };
        if (Tiene("MuroCortina", "DoorGlass", "Claraboya", "CancelVidrio", "CancelVanoVidrio", "AccesoPrincipal", "Cancel"))
            return new Preset { escala = 1.8f, envejecido = 0.3f, mugre = 0.65f, escurrido = 0.45f, agua = 0.18f, polvo = 0.45f };
        // --- baños y ala de soporte (ronda 9). Van ANTES de la regla de muros:
        // "Mat_Aula_WallAzulejo" también contiene "Aula_Wall" y el azulejo no se
        // descarapela, se ensucia y se mancha de agua.
        if (Tiene("Azulejo"))
            return new Preset { escala = 2.2f, envejecido = 0.45f, pelado = 0.05f, peladoAbajo = 0.25f, grietas = 0.45f,
                                relieve = 0.6f, mugre = 0.62f, escurrido = 0.7f, agua = 0.35f, humedad = 0.5f, polvo = 0.3f,
                                sustrato = new Color(0.55f, 0.55f, 0.53f), colorAgua = new Color(0.62f, 0.56f, 0.40f) };
        if (Tiene("Inodoro", "Mingitorio", "Lavabo"))
            return new Preset { escala = 1.6f, envejecido = 0.40f, grietas = 0.30f, relieve = 0.5f, mugre = 0.60f,
                                escurrido = 0.75f, agua = 0.45f, oxido = 0.25f, humedad = 0.5f, polvo = 0.3f,
                                colorAgua = new Color(0.58f, 0.52f, 0.34f) };
        // (óxido bajo: con 0.30 las divisorias del centro de cómputo salían con
        //  manchones rojos que parecían sangre, y eso no estaba en el guion)
        if (Tiene("Mampara"))        // mamparas de WC y divisorias de los puestos
            return new Preset { escala = 1.4f, envejecido = 0.6f, pelado = 0.10f, peladoAbajo = 0.5f, grietas = 0.25f,
                                mugre = 0.60f, escurrido = 0.5f, oxido = 0.12f, humedad = 0.4f, polvo = 0.4f };
        if (Tiene("Estante", "Secador"))
            return new Preset { escala = 1.2f, envejecido = 0.55f, oxido = 0.5f, mugre = 0.55f, polvo = 0.5f };
        if (Tiene("WallBay", "EndCap", "Aula_Wall", "MuroPasillo", "Faja", "JuntaPasillo"))
            return new Preset { escala = 1.6f, envejecido = 0.7f, pelado = 0.2f, peladoAbajo = 0.8f, grietas = 0.5f, relieve = 1.4f,
                                mugre = 0.5f, escurrido = 0.6f, agua = 0.1f, humedad = 0.55f, polvo = 0.35f,
                                sustrato = new Color(0.68f, 0.68f, 0.65f) };
        if (Tiene("FloorGrout"))
            return new Preset { escala = 3f, envejecido = 0.3f, mugre = 0.95f, polvo = 0.4f, relieve = 0f };
        if (Tiene("FloorTile", "Aula_Floor", "Grada", "EscaleraU"))
            return new Preset { escala = 3f, envejecido = 0.3f, mugre = 0.5f, agua = 0.1f, polvo = 0.4f, relieve = 0f,
                                colorAgua = new Color(0.50f, 0.48f, 0.43f) };
        if (Tiene("CeilingTile", "Aula_Ceil"))
            return new Preset { escala = 2.2f, envejecido = 0.55f, mugre = 0.5f, agua = 0.3f, relieve = 0f,
                                colorAgua = new Color(0.78f, 0.66f, 0.48f) };
        if (Tiene("CeilingGrid", "ReticulaPasillo"))
            // (sucia y opaca: limpia reflejaba las sondas horneadas con la luz normal y la retícula
            //  brillaba blanca contra el plafón oscuro)
            return new Preset { escala = 1.5f, envejecido = 0.6f, oxido = 0.5f, mugre = 0.85f, polvo = 0.5f };
        if (Tiene("LampOn"))
            return new Preset { escala = 1.2f, envejecido = 0.5f, mugre = 0.55f, agua = 0.15f, emisionSucia = 0.5f,
                                emision = 0.3f, tinteEmision = LuzVieja };
        if (Tiene("LampOff"))
            return new Preset { escala = 1.2f, envejecido = 0.55f, mugre = 0.65f, agua = 0.2f };
        if (Tiene("ExitSign", "ExitText"))
            return new Preset { escala = 1f, envejecido = 0.4f, mugre = 0.45f, emisionSucia = 0.4f, emision = 0.7f };
        if (Tiene("Extinguisher"))
            return new Preset { escala = 0.8f, envejecido = 0.5f, oxido = 0.2f, mugre = 0.5f, polvo = 0.4f };
        if (Tiene("Bench"))
            return new Preset { escala = 1.2f, envejecido = 0.6f, pelado = 0.12f, oxido = 0.35f, mugre = 0.6f, polvo = 0.5f };
        if (Tiene("Barandal", "Bote", "Cubeta"))
            return new Preset { escala = 1.2f, envejecido = 0.5f, oxido = 0.45f, mugre = 0.5f, polvo = 0.3f };
        if (Tiene("Locker"))
            return new Preset { escala = 1.3f, envejecido = 0.6f, pelado = 0.2f, peladoAbajo = 0.4f, oxido = 0.55f, mugre = 0.55f,
                                escurrido = 0.45f, polvo = 0.4f };
        if (Tiene("Clima"))
            return new Preset { escala = 1.2f, envejecido = 0.5f, oxido = 0.2f, mugre = 0.6f, escurrido = 0.4f, polvo = 0.4f };
        if (Tiene("Equipo", "Proyector", "TV", "Grabadora", "PC"))
            return new Preset { escala = 1f, envejecido = 0.6f, mugre = 0.5f, polvo = 0.6f };
        if (Tiene("Mesa", "Mostrador", "Mesita"))
            return new Preset { escala = 1.5f, envejecido = 0.5f, pelado = 0.06f, mugre = 0.5f, polvo = 0.55f };
        if (Tiene("Silla"))
            return new Preset { escala = 1f, envejecido = 0.5f, oxido = 0.25f, mugre = 0.5f, polvo = 0.45f };
        if (Tiene("Pizarron"))
            return new Preset { escala = 2f, envejecido = 0.5f, mugre = 0.45f, escurrido = 0.25f, protege = 0.3f };
        if (Tiene("Papeles"))
            return new Preset { escala = 0.6f, envejecido = 0.7f, mugre = 0.35f };
        // lo que se recoge o se lanza: sin versión de terror
        return null;
    }

    // ------------------------------------------------------------------ 1. materiales

    [MenuItem("Tools/TurnoNocturno/Tema/1 - Crear materiales de terror")]
    public static void MenuCrearMateriales()
    {
        int n = CrearMateriales(true);
        Debug.Log($"[Tema] {n} materiales de terror en {Mats} (presets rehechos).");
    }

    static TemaTerror Tema()
    {
        var t = AssetDatabase.LoadAssetAtPath<TemaTerror>(TemaTerror.Ruta);
        if (t == null)
        {
            Directory.CreateDirectory(Raiz);
            t = ScriptableObject.CreateInstance<TemaTerror>();
            AssetDatabase.CreateAsset(t, TemaTerror.Ruta);
        }
        return t;
    }

    static void Importar(string ruta)
    {
        var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (imp == null) return;
        bool cambio = imp.sRGBTexture || imp.textureCompression != TextureImporterCompression.CompressedHQ || !imp.mipmapEnabled
                      || imp.wrapMode != TextureWrapMode.Repeat || imp.anisoLevel != 4;
        if (!cambio) return;
        imp.sRGBTexture = false;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.mipmapEnabled = true;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.anisoLevel = 4;
        imp.SaveAndReimport();
    }

    static int CrearMateriales(bool rehacerPresets)
    {
        Shader sh = Shader.Find("TurnoNocturno/Deterioro");
        if (sh == null)
        {
            Debug.LogError("[Tema] Falta el shader TurnoNocturno/Deterioro (Art/Terror/Shaders).");
            return 0;
        }
        Importar($"{Tex}/T_Terror_Descascarado.png");
        Importar($"{Tex}/T_Terror_Mugre.png");
        var descascarado = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}/T_Terror_Descascarado.png");
        var mugre = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}/T_Terror_Mugre.png");
        if (descascarado == null || mugre == null)
            Debug.LogWarning("[Tema] Faltan las texturas del deterioro: corre 05-arte/blender/terror/texturas_deterioro.py.");

        TemaTerror tema = Tema();
        int n = 0;
        foreach (string carpeta in CarpetasNormales)
        {
            if (!AssetDatabase.IsValidFolder(carpeta)) continue;
            string destino = $"{Mats}/{Path.GetFileName(carpeta)}";
            Directory.CreateDirectory(destino);
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { carpeta }))
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetDirectoryName(ruta).Replace('\\', '/') != carpeta) continue;   // solo los de esa carpeta
                var normal = AssetDatabase.LoadAssetAtPath<Material>(ruta);
                Preset p = PresetDe(normal.name);
                if (p == null) continue;

                string rutaTerror = $"{destino}/{normal.name}.mat";
                var terror = AssetDatabase.LoadAssetAtPath<Material>(rutaTerror);
                bool nuevo = terror == null;
                if (nuevo)
                {
                    terror = new Material(normal) { name = normal.name };
                    terror.shader = sh;
                    AssetDatabase.CreateAsset(terror, rutaTerror);
                }
                else
                {
                    // el horneado se toma siempre del normal (por si se volvió a hornear)
                    CopiarBase(normal, terror);
                }

                terror.SetTexture("_DescascaradoTex", descascarado);
                terror.SetTexture("_MugreTex", mugre);
                if (nuevo || rehacerPresets)
                    AplicarPreset(terror, normal, p);
                Palabras(terror);
                terror.enableInstancing = true;
                EditorUtility.SetDirty(terror);
                tema.Registrar(normal, terror);
                n++;
            }
        }
        EditorUtility.SetDirty(tema);
        AssetDatabase.SaveAssets();
        return n;
    }

    static readonly string[] Texturas = { "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_EmissionMap", "_OcclusionMap" };
    static readonly string[] Numeros = { "_BumpScale", "_Smoothness", "_Metallic", "_OcclusionStrength", "_Cutoff" };

    static void CopiarBase(Material normal, Material terror)
    {
        foreach (string t in Texturas)
        {
            if (!normal.HasProperty(t)) continue;
            terror.SetTexture(t, normal.GetTexture(t));
            terror.SetTextureScale(t, normal.GetTextureScale(t));
            terror.SetTextureOffset(t, normal.GetTextureOffset(t));
        }
        foreach (string f in Numeros)
            if (normal.HasProperty(f)) terror.SetFloat(f, normal.GetFloat(f));
        if (normal.HasProperty("_BaseColor")) terror.SetColor("_BaseColor", normal.GetColor("_BaseColor"));
    }

    static void AplicarPreset(Material m, Material normal, Preset p)
    {
        m.SetFloat("_Escala", p.escala);
        m.SetFloat("_Local", p.local ? 1f : 0f);
        m.SetFloat("_Semilla", Mathf.Abs(normal.name.GetHashCode() % 97) * 0.173f);
        m.SetFloat("_Envejecido", p.envejecido);
        m.SetFloat("_Pelado", p.pelado);
        m.SetFloat("_PeladoAbajo", p.peladoAbajo);
        m.SetFloat("_Grietas", p.grietas);
        m.SetFloat("_Relieve", p.relieve);
        m.SetFloat("_Mugre", p.mugre);
        m.SetFloat("_Escurrido", p.escurrido);
        m.SetFloat("_Agua", p.agua);
        m.SetFloat("_Oxido", p.oxido);
        m.SetFloat("_Humedad", p.humedad);
        m.SetFloat("_Polvo", p.polvo);
        m.SetFloat("_Protege", p.protege);
        m.SetFloat("_EmisionSucia", p.emisionSucia);
        m.SetColor("_ColorSustrato", p.sustrato);
        m.SetColor("_ColorMugre", p.colorMugre);
        m.SetColor("_ColorAgua", p.colorAgua);
        m.SetColor("_ColorOxido", p.colorOxido);
        if (normal.HasProperty("_EmissionColor"))
        {
            Color e = normal.GetColor("_EmissionColor") * p.emision;
            if (p.tinteEmision.HasValue)
            {
                float fuerza = e.maxColorComponent;
                e = p.tinteEmision.Value * fuerza;
            }
            m.SetColor("_EmissionColor", e);
        }
    }

    static void Palabras(Material m)
    {
        void Poner(string k, bool si)
        {
            if (si) m.EnableKeyword(k);
            else m.DisableKeyword(k);
        }

        Poner("_NORMALMAP", m.GetTexture("_BumpMap") != null);
        Poner("_METALLICSPECGLOSSMAP", m.GetTexture("_MetallicGlossMap") != null);
        Poner("_OCCLUSIONMAP", m.GetTexture("_OcclusionMap") != null);
        Color e = m.GetColor("_EmissionColor");
        bool emite = e.maxColorComponent > 0.001f;
        Poner("_EMISSION", emite);
        m.globalIlluminationFlags = emite ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
    }

    // ------------------------------------------------------------------ volumen y niebla

    static VolumeProfile Perfil()
    {
        var perfil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PerfilRuta);
        if (perfil == null)
        {
            perfil = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(perfil, PerfilRuta);
        }

        // Los valores de abajo solo se ponen cuando el componente es NUEVO: después el perfil es
        // del usuario (se afina en el inspector de Art/Terror/Volumen_Terror.asset y los menús ya
        // no lo pisan). Para volver a estos valores, se borra el componente o el asset.
        bool Nuevo<T>(out T c) where T : VolumeComponent
        {
            if (perfil.TryGet(out c)) return false;
            c = perfil.Add<T>();
            c.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c, perfil);
            return true;
        }

        // aspecto de la referencia: poco color, sombras verdosas frías, luces cálidas, viñeta
        // oscura, grano de película y el halo de las lámparas
        if (Nuevo(out Tonemapping tono))
            tono.mode.Override(TonemappingMode.ACES);
        if (Nuevo(out ColorAdjustments color))
        {
            color.postExposure.Override(0.9f);
            color.contrast.Override(16f);
            color.saturation.Override(-38f);
            color.colorFilter.Override(new Color(0.96f, 1f, 0.97f));
        }
        if (Nuevo(out WhiteBalance balance))
        {
            balance.temperature.Override(-14f);
            balance.tint.Override(10f);
        }
        if (Nuevo(out SplitToning partido))
        {
            partido.shadows.Override(new Color(0.38f, 0.52f, 0.50f));
            partido.highlights.Override(new Color(0.60f, 0.54f, 0.46f));
            partido.balance.Override(-25f);
        }
        if (Nuevo(out Vignette vineta))
        {
            vineta.color.Override(Color.black);
            vineta.intensity.Override(0.42f);
            vineta.smoothness.Override(0.45f);
            vineta.rounded.Override(false);
        }
        if (Nuevo(out FilmGrain grano))
        {
            grano.type.Override(FilmGrainLookup.Medium3);
            grano.intensity.Override(0.4f);
            grano.response.Override(0.75f);
        }
        if (Nuevo(out ChromaticAberration aberracion))
            aberracion.intensity.Override(0.12f);
        if (Nuevo(out Bloom bloom))
        {
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(0.9f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(1f, 0.93f, 0.82f));
            bloom.highQualityFiltering.Override(true);
        }
        if (Nuevo(out NieblaTerror niebla))
        {
            niebla.densidad.Override(0.04f);
            niebla.ambiente.Override(new Color(0.016f, 0.020f, 0.022f));
            niebla.luz.Override(1.0f);
            niebla.anisotropia.Override(0.55f);
            niebla.caidaAltura.Override(1.4f);
            niebla.jirones.Override(0.6f);
            niebla.velocidad.Override(0.06f);
            niebla.distancia.Override(40f);
            niebla.pasos.Override(28);
        }
        EditorUtility.SetDirty(perfil);
        return perfil;
    }

    /// <summary>Agrega la niebla al PC_Renderer (una vez). En la versión normal no hace nada:
    /// solo dibuja si el volumen activo tiene NieblaTerror.</summary>
    static void AsegurarNiebla()
    {
        var datos = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererRuta);
        if (datos == null)
        {
            Debug.LogWarning($"[Tema] No encontré {RendererRuta}: la niebla no se agregó.");
            return;
        }
        var shader = AssetDatabase.LoadAssetAtPath<Shader>($"{Raiz}/Shaders/NieblaVolumetrica.shader");
        foreach (ScriptableRendererFeature f in datos.rendererFeatures)
        {
            if (f is NieblaVolumetrica ya)
            {
                if (ya.shader != shader)
                {
                    ya.shader = shader;
                    EditorUtility.SetDirty(ya);
                }
                return;
            }
        }
        var nueva = ScriptableObject.CreateInstance<NieblaVolumetrica>();
        nueva.name = "NieblaVolumetrica";
        nueva.shader = shader;
        AssetDatabase.AddObjectToAsset(nueva, datos);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(nueva, out string _, out long id);
        var so = new SerializedObject(datos);
        SerializedProperty lista = so.FindProperty("m_RendererFeatures");
        SerializedProperty mapa = so.FindProperty("m_RendererFeatureMap");
        lista.arraySize++;
        lista.GetArrayElementAtIndex(lista.arraySize - 1).objectReferenceValue = nueva;
        mapa.arraySize++;
        mapa.GetArrayElementAtIndex(mapa.arraySize - 1).longValue = id;
        so.ApplyModifiedPropertiesWithoutUndo();
        datos.SetDirty();
        EditorUtility.SetDirty(datos);
        AssetDatabase.SaveAssets();
        Debug.Log("[Tema] Niebla volumétrica agregada al PC_Renderer.");
    }

    // ------------------------------------------------------------------ 2 y 3. cambiar

    [MenuItem("Tools/TurnoNocturno/Tema/2 - Poner TERROR (todo el proyecto)")]
    public static void PonerTerror() => Cambiar(true);

    [MenuItem("Tools/TurnoNocturno/Tema/3 - Poner NORMAL (todo el proyecto)")]
    public static void PonerNormal() => Cambiar(false);

    static bool EscenasLimpias()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            if (SceneManager.GetSceneAt(i).isDirty)
            {
                Debug.LogWarning("[Tema] Hay escenas sin guardar: guárdalas y vuelve a correr el menú.");
                return false;
            }
        }
        return true;
    }

    public static void Cambiar(bool terror)
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[Tema] Sal de Play Mode primero.");
            return;
        }
        if (!EscenasLimpias()) return;
        string activa = SceneManager.GetActiveScene().path;

        TemaTerror tema = Tema();
        CrearMateriales(false);
        Perfil();
        AsegurarNiebla();

        int prefabs = CambiarPrefabs(tema, terror);
        int enEscenas = 0, capas = 0;
        foreach (string ruta in Escenas)
        {
            if (!File.Exists(ruta)) continue;
            Scene escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
            // abrir una escena sola descarga los assets que nadie usa: se vuelve a cargar el tema
            tema = Tema();
            enEscenas += CambiarRenderers(escena, tema, terror);
            CapaTerror capa = BuscarCapa(escena);
            if (terror)
            {
                if (capa == null)
                {
                    capa = ArmarCapa(escena, Perfil());
                    capas++;
                }
                if (!capa.gameObject.activeSelf) capa.gameObject.SetActive(true);
            }
            else if (capa != null && capa.gameObject.activeSelf)
            {
                capa.gameObject.SetActive(false);
            }
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
        }

        CamaraYLinterna(terror);
        tema = Tema();
        tema.terrorActivo = terror;
        EditorUtility.SetDirty(tema);
        AssetDatabase.SaveAssets();
        if (!string.IsNullOrEmpty(activa) && File.Exists(activa))
            EditorSceneManager.OpenScene(activa, OpenSceneMode.Single);
        Debug.Log($"[Tema] Puesto {(terror ? "TERROR" : "NORMAL")}: {prefabs} prefabs, {enEscenas} piezas sueltas en escenas" +
                  (capas > 0 ? $", {capas} capas de terror nuevas." : "."));
    }

    static Material Cambio(TemaTerror tema, Material m, bool terror) => terror ? tema.ATerror(m) : tema.ANormal(m);

    static int CambiarPrefabs(TemaTerror tema, bool terror)
    {
        int n = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (!ruta.EndsWith(".prefab") || ruta.StartsWith(Raiz)) continue;
            // mirar antes de abrir: la mayoría no tiene nada que cambiar
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            bool hay = false;
            foreach (Renderer r in asset.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material m in r.sharedMaterials)
                    if (Cambio(tema, m, terror) != null) hay = true;
            }
            if (!hay) continue;

            GameObject contenido = PrefabUtility.LoadPrefabContents(ruta);
            foreach (Renderer r in contenido.GetComponentsInChildren<Renderer>(true))
            {
                Material[] ms = r.sharedMaterials;
                bool cambio = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    Material otro = Cambio(tema, ms[i], terror);
                    if (otro == null) continue;
                    ms[i] = otro;
                    cambio = true;
                }
                if (cambio) r.sharedMaterials = ms;
            }
            PrefabUtility.SaveAsPrefabAsset(contenido, ruta);
            PrefabUtility.UnloadPrefabContents(contenido);
            n++;
        }
        return n;
    }

    /// <summary>Las piezas de la escena que no heredan el material de un prefab (mallas juntadas
    /// de las aulas, piezas sueltas) o que lo tienen sobrescrito.</summary>
    static int CambiarRenderers(Scene escena, TemaTerror tema, bool terror)
    {
        int n = 0;
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(true))
            {
                if (PrefabUtility.IsPartOfPrefabInstance(r))
                {
                    var so = new SerializedObject(r);
                    SerializedProperty prop = so.FindProperty("m_Materials");
                    if (prop == null || !prop.prefabOverride) continue;   // lo cambia su prefab
                }
                Material[] ms = r.sharedMaterials;
                bool cambio = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    Material otro = Cambio(tema, ms[i], terror);
                    if (otro == null) continue;
                    ms[i] = otro;
                    cambio = true;
                }
                if (!cambio) continue;
                r.sharedMaterials = ms;
                n++;
            }
        }
        return n;
    }

    /// <summary>En terror, la cámara prende el posproceso (viñeta, grano, niebla…) y la linterna
    /// es de foco viejo, cálida. En normal, como estaba.</summary>
    static void CamaraYLinterna(bool terror)
    {
        if (!File.Exists(PlayerRuta)) return;
        GameObject contenido = PrefabUtility.LoadPrefabContents(PlayerRuta);
        foreach (Camera c in contenido.GetComponentsInChildren<Camera>(true))
        {
            var datos = c.GetComponent<UniversalAdditionalCameraData>();
            if (datos == null) continue;
            datos.renderPostProcessing = terror;
            datos.antialiasing = terror ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;
        }
        foreach (FlashlightController f in contenido.GetComponentsInChildren<FlashlightController>(true))
        {
            foreach (Light l in f.GetComponentsInChildren<Light>(true))
                if (l.type == LightType.Spot) l.color = terror ? LinternaCalida : Color.white;
        }
        PrefabUtility.SaveAsPrefabAsset(contenido, PlayerRuta);
        PrefabUtility.UnloadPrefabContents(contenido);
    }

    // ------------------------------------------------------------------ 4. la capa de una escena

    [MenuItem("Tools/TurnoNocturno/Tema/4 - Rehacer la capa de terror de la escena abierta")]
    public static void MenuRehacerCapa()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[Tema] Sal de Play Mode primero.");
            return;
        }
        Scene escena = SceneManager.GetActiveScene();
        CapaTerror vieja = BuscarCapa(escena);
        bool estaba = vieja == null || vieja.gameObject.activeSelf;
        if (vieja != null)
        {
            vieja.gameObject.SetActive(false);   // devuelve lo normal antes de rehacer
            Object.DestroyImmediate(vieja.gameObject);
        }
        CapaTerror capa = ArmarCapa(escena, Perfil());
        capa.gameObject.SetActive(estaba);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log($"[Tema] Capa de terror rehecha en {escena.name}.");
    }

    [MenuItem("Tools/TurnoNocturno/Tema/5 - Rehacer las capas de terror de todas las escenas")]
    public static void MenuRehacerTodas()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[Tema] Sal de Play Mode primero.");
            return;
        }
        if (!EscenasLimpias()) return;
        string activa = SceneManager.GetActiveScene().path;
        bool terror = Tema().terrorActivo;
        foreach (string ruta in Escenas)
        {
            if (!File.Exists(ruta)) continue;
            Scene escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
            CapaTerror vieja = BuscarCapa(escena);
            if (vieja != null)
            {
                vieja.gameObject.SetActive(false);
                Object.DestroyImmediate(vieja.gameObject);
            }
            CapaTerror capa = ArmarCapa(escena, Perfil());
            capa.gameObject.SetActive(terror);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
        }
        if (!string.IsNullOrEmpty(activa) && File.Exists(activa))
            EditorSceneManager.OpenScene(activa, OpenSceneMode.Single);
        Debug.Log($"[Tema] Capas de terror rehechas en {Escenas.Length} escenas ({(terror ? "prendidas" : "apagadas")}).");
    }

    static CapaTerror BuscarCapa(Scene escena)
    {
        foreach (GameObject g in escena.GetRootGameObjects())
        {
            var c = g.GetComponent<CapaTerror>();
            if (c != null) return c;
        }
        return null;
    }

    enum Estado { Fundida, Tenue, Parpadea, Muriendo }

    /// <summary>Qué pasa con cada lámpara. En el pasillo de Level_01 está puesto a mano, como la
    /// referencia: adelante a la derecha una que alumbra, más allá otra, y al fondo, junto al
    /// EXIT, una que ilumina la niebla por detrás del monstruo; entre ellas tramos oscuros, alguna
    /// que parpadea y alguna que intenta prender. En las demás salas, al azar (siempre igual).</summary>
    static Estado EstadoLampara(string escena, Vector3 p)
    {
        if (escena == "Level_01" || escena == "MainMenu")      // el menú copia el pasillo de Level_01 (2026-11-22)
        {
            int x = Mathf.RoundToInt(p.x);
            float z = Mathf.Round(p.z * 2f) / 2f;
            bool Es(int xx, float zz) => x == xx && Mathf.Abs(z - zz) < 0.01f;
            // (1, 1.0): a media distancia, para que el monstruo quede en silueta contra la niebla
            if (Es(-1, 12.5f) || Es(1, 10f) || Es(-1, 8f) || Es(1, 1f) || Es(-1, -10f) || Es(1, -15.5f) || Es(0, -19.5f)) return Estado.Tenue;
            if (Es(1, 4f) || Es(1, -5f) || Es(-1, -13f)) return Estado.Parpadea;
            if (Es(1, 17.5f) || Es(1, -0.5f)) return Estado.Muriendo;
            return Estado.Fundida;
        }
        float a = Azar(p, 11);
        if (a < 0.14f) return Estado.Tenue;
        if (a < 0.26f) return Estado.Parpadea;
        if (a < 0.36f) return Estado.Muriendo;
        return Estado.Fundida;
    }

    static float Azar(Vector3 p, int sal)
    {
        float v = Mathf.Sin(p.x * 12.9898f + p.y * 78.233f + p.z * 37.719f + sal * 4.1414f) * 43758.5453f;
        return v - Mathf.Floor(v);
    }

    static CapaTerror ArmarCapa(Scene escena, VolumeProfile perfil)
    {
        Scene antes = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(escena);
        var raiz = new GameObject("Terror");
        raiz.SetActive(false);                 // se arma apagada; la prende quien la llama
        SceneManager.MoveGameObjectToScene(raiz, escena);
        var capa = raiz.AddComponent<CapaTerror>();
        capa.GuardarAmbienteNormal();

        // --- luces: las normales se apagan; quedan pocas, viejas, y fallando
        var grupos = new List<GameObject>();
        var normales = new List<Light>();
        foreach (GameObject g in escena.GetRootGameObjects())
        {
            if (g == raiz) continue;
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "Luces") continue;
                Light[] ls = t.GetComponentsInChildren<Light>(true);
                if (ls.Length == 0) continue;
                grupos.Add(t.gameObject);
                normales.AddRange(ls);
            }
        }
        capa.apagarEnTerror = grupos.ToArray();

        var tubos = new List<Renderer>();
        foreach (GameObject g in escena.GetRootGameObjects())
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
                if (r.sharedMaterial != null && r.sharedMaterial.name.Contains("LampOn"))
                    tubos.Add(r);

        var lucesTerror = new GameObject("Luces");
        lucesTerror.transform.SetParent(raiz.transform, false);
        var fundidas = new List<Renderer>();
        int vivas = 0;
        foreach (Light l in normales)
        {
            if (l.type != LightType.Point) continue;
            Vector3 p = l.transform.position;
            Renderer tubo = null;
            float mejor = 0.36f;   // (0.6 m)²
            foreach (Renderer r in tubos)
            {
                Vector3 c = r.bounds.center;
                float d = (c.x - p.x) * (c.x - p.x) + (c.z - p.z) * (c.z - p.z);
                if (d < mejor && Mathf.Abs(c.y - p.y) < 0.6f)
                {
                    mejor = d;
                    tubo = r;
                }
            }

            Estado e = EstadoLampara(escena.name, p);
            if (e == Estado.Fundida)
            {
                if (tubo != null) fundidas.Add(tubo);
                continue;
            }
            var go = new GameObject($"Lampara_{e}_{vivas:00}");
            go.transform.SetParent(lucesTerror.transform, false);
            go.transform.position = p;
            var luz = go.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = LuzVieja;
            // pocas, pero las que quedan alumbran lejos: el resto del pasillo es de la linterna
            luz.range = l.range * (e == Estado.Tenue ? 1.8f : 1.45f);
            luz.intensity = l.intensity * (e == Estado.Tenue ? 1.6f : 1.0f);
            luz.shadows = e == Estado.Tenue ? LightShadows.Soft : LightShadows.None;
            luz.shadowStrength = 0.9f;
            luz.lightmapBakeType = LightmapBakeType.Realtime;
            var lt = go.AddComponent<LamparaTerror>();
            lt.modo = e == Estado.Tenue ? LamparaTerror.Modo.Tenue
                    : e == Estado.Parpadea ? LamparaTerror.Modo.Parpadea : LamparaTerror.Modo.Muriendo;
            lt.tubo = tubo;
            vivas++;
        }
        capa.lamparasFundidas = fundidas.ToArray();

        // --- plafón: losetas que faltan y alguna colgando (donde el plafón son losetas sueltas)
        ArmarPlafon(escena, raiz, capa, tubos);

        // --- basura en el piso (bajo los huecos, junto a los muros y regada)
        ArmarBasura(escena, raiz, capa);

        // --- el volumen: posproceso y niebla de terror (con la capa apagada no cuenta)
        var vol = new GameObject("Volumen");
        vol.transform.SetParent(raiz.transform, false);
        var v = vol.AddComponent<Volume>();
        v.isGlobal = true;
        v.priority = 20;
        v.sharedProfile = perfil;

        if (antes.IsValid()) SceneManager.SetActiveScene(antes);
        Debug.Log($"[Tema] {escena.name}: {vivas} lámparas vivas, {fundidas.Count} fundidas, {grupos.Count} grupos de luz normal apagados.");
        return capa;
    }

    /// <summary>Quita algunas losetas del plafón (a veces de a dos o tres), cuelga otras de un
    /// lado y pone la losa oscura de arriba para que el hueco no sea un negro plano. Solo donde el
    /// plafón son losetas sueltas (los pasillos); en las aulas va en mallas juntadas.</summary>
    static void ArmarPlafon(Scene escena, GameObject raiz, CapaTerror capa, List<Renderer> tubos)
    {
        var losetas = new List<Renderer>();
        foreach (GameObject g in escena.GetRootGameObjects())
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
                if (r.name.StartsWith("SM_CeilingTile") || r.transform.parent != null && r.transform.parent.name.StartsWith("CeilTile_"))
                    losetas.Add(r);
        if (losetas.Count < 20) return;

        // el pasillo va a lo largo de Z con el centro en x = 0; solo lo que se ve (|x| <= 1.3)
        var candidatas = new List<Renderer>();
        foreach (Renderer r in losetas)
        {
            Vector3 c = r.bounds.center;
            if (Mathf.Abs(c.x) > 1.3f) continue;
            bool junto = false;
            foreach (Renderer t in tubos)
            {
                Vector3 d = t.bounds.center - c;
                if (Mathf.Abs(d.x) < 0.6f && Mathf.Abs(d.z) < 0.6f && Mathf.Abs(d.y) < 0.5f) junto = true;
            }
            if (!junto) candidatas.Add(r);
        }

        var faltan = new HashSet<Renderer>();
        foreach (Renderer r in candidatas)
        {
            Vector3 c = r.bounds.center;
            if (Azar(c, 3) > 0.045f) continue;
            faltan.Add(r);
            // a veces se cayó también la de al lado
            if (Azar(c, 5) < 0.45f)
            {
                foreach (Renderer o in candidatas)
                {
                    Vector3 d = o.bounds.center - c;
                    if (Mathf.Abs(Mathf.Abs(d.z) - 0.5f) < 0.05f && Mathf.Abs(d.x) < 0.05f && Azar(c, 7) < 0.5f) faltan.Add(o);
                    if (Mathf.Abs(Mathf.Abs(d.x) - 0.5f) < 0.05f && Mathf.Abs(d.z) < 0.05f && Azar(c, 9) < 0.35f) faltan.Add(o);
                }
            }
        }
        // en Level_01, además, unos a la vista desde el arranque (como la referencia): un hueco
        // de dos, uno más adelante y dos losetas colgando
        var colgarSiempre = new HashSet<Renderer>();
        if (escena.name == "Level_01")
        {
            Vector2[] huecos = { new(0f, 11f), new(0.5f, 11f), new(0f, 4.5f) };
            Vector2[] colgando = { new(0f, 9.5f), new(-0.5f, 6f) };
            foreach (Renderer r in candidatas)
            {
                Vector3 c = r.bounds.center;
                foreach (Vector2 h in huecos)
                    if (Mathf.Abs(c.x - h.x) < 0.1f && Mathf.Abs(c.z - h.y) < 0.1f) faltan.Add(r);
                foreach (Vector2 h in colgando)
                {
                    if (Mathf.Abs(c.x - h.x) >= 0.1f || Mathf.Abs(c.z - h.y) >= 0.1f) continue;
                    faltan.Add(r);
                    colgarSiempre.Add(r);
                }
            }
        }
        capa.ocultar = new List<Renderer>(faltan).ToArray();
        if (faltan.Count == 0) return;

        var plafon = new GameObject("Plafon");
        plafon.transform.SetParent(raiz.transform, false);

        // colgando: una de cada cuatro que faltan queda agarrada de un lado
        int colgadas = 0;
        foreach (Renderer r in faltan)
        {
            Vector3 c = r.bounds.center;
            if (!colgarSiempre.Contains(r) && Azar(c, 13) > 0.3f) continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null) continue;
            Vector3 lado = Azar(c, 17) < 0.5f ? new Vector3(0f, 0f, Azar(c, 19) < 0.5f ? 0.25f : -0.25f)
                                               : new Vector3(Azar(c, 19) < 0.5f ? 0.25f : -0.25f, 0f, 0f);
            var bisagra = new GameObject($"Colgando_{colgadas:00}");
            bisagra.transform.SetParent(plafon.transform, false);
            bisagra.transform.position = c + lado + Vector3.up * 0.005f;
            var pieza = new GameObject("Loseta");
            pieza.transform.SetParent(bisagra.transform, false);
            pieza.transform.position = r.transform.position;
            pieza.transform.rotation = r.transform.rotation;
            pieza.transform.localScale = r.transform.lossyScale;
            pieza.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            pieza.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
            // gira hacia ABAJO sobre el lado que quedó agarrado (con el ángulo positivo el lado
            // suelto subía y la loseta quedaba encima del plafón, tapando el hueco)
            Vector3 eje = Vector3.Cross(Vector3.up, lado.normalized);
            float angulo = Mathf.Lerp(28f, 72f, Azar(c, 23));
            bisagra.transform.rotation = Quaternion.AngleAxis(-angulo, eje) * Quaternion.AngleAxis(Mathf.Lerp(-8f, 8f, Azar(c, 29)), lado.normalized);
            colgadas++;
        }

        // la losa de arriba: lo que se ve por los huecos (concreto sucio, no un negro plano)
        Bounds b = losetas[0].bounds;
        foreach (Renderer r in losetas) b.Encapsulate(r.bounds);
        var losa = GameObject.CreatePrimitive(PrimitiveType.Quad);
        losa.name = "Losa";
        Object.DestroyImmediate(losa.GetComponent<Collider>());
        losa.transform.SetParent(plafon.transform, false);
        losa.transform.position = new Vector3(b.center.x, b.max.y + 0.55f, b.center.z);
        losa.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);   // mirando hacia abajo
        losa.transform.localScale = new Vector3(b.size.x, b.size.z, 1f);
        losa.GetComponent<MeshRenderer>().sharedMaterial = MaterialLosa();
        Debug.Log($"[Tema] {escena.name}: faltan {faltan.Count} losetas de plafón, {colgadas} colgando.");
    }

    // ------------------------------------------------------------------ 6. basura

    const string BasuraModelos = Raiz + "/Models/Basura";
    const string BasuraTexturas = Raiz + "/Textures/Basura";
    const string BasuraMats = Mats + "/Basura";
    const string BasuraPrefabs = Raiz + "/Prefabs/Basura";

    [MenuItem("Tools/TurnoNocturno/Tema/6 - Basura: materiales y prefabs")]
    public static void MenuBasura()
    {
        int n = CrearBasura();
        Debug.Log($"[Tema] {n} prefabs de basura en {BasuraPrefabs} (de 05-arte/blender/terror/basura.py). " +
                  "Para repartirla: Tema/5 (todas las escenas) o Tema/4 (la abierta).");
    }

    static int CrearBasura()
    {
        if (!AssetDatabase.IsValidFolder(BasuraModelos)) return 0;
        Directory.CreateDirectory(BasuraMats);
        Directory.CreateDirectory(BasuraPrefabs);
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        int n = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { BasuraModelos }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            string pieza = Path.GetFileNameWithoutExtension(ruta).Substring(3);   // SM_Basura_X → Basura_X

            string rutaMat = $"{BasuraMats}/Mat_{pieza}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(rutaMat);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, rutaMat);
            }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{BasuraTexturas}/BK_{pieza}_BaseColor.png"));
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BasuraTexturas}/BK_{pieza}_Normal.png");
            mat.SetTexture("_BumpMap", normal);
            if (normal != null) mat.EnableKeyword("_NORMALMAP");
            var ms = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BasuraTexturas}/BK_{pieza}_MetallicSmoothness.png");
            mat.SetTexture("_MetallicGlossMap", ms);
            if (ms != null)
            {
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetFloat("_SmoothnessTextureChannel", 0f);
                mat.SetFloat("_Smoothness", 1f);
                mat.SetFloat("_Metallic", 1f);
            }
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);

            // el prefab anida el modelo bajo un root propio (el FBX trae la rotación de ejes)
            var raiz = new GameObject(pieza);
            var hijo = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
            hijo.transform.SetParent(raiz.transform, false);
            foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.On;
            }
            GameObjectUtility.SetStaticEditorFlags(raiz, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic);
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            PrefabUtility.SaveAsPrefabAsset(raiz, $"{BasuraPrefabs}/{pieza}.prefab");
            Object.DestroyImmediate(raiz);
            n++;
        }
        AssetDatabase.SaveAssets();
        return n;
    }

    static Dictionary<string, GameObject> PrefabsBasura()
    {
        var d = new Dictionary<string, GameObject>();
        if (!AssetDatabase.IsValidFolder(BasuraPrefabs)) return d;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { BasuraPrefabs }))
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            d[p.name] = p;
        }
        return d;
    }

    /// <summary>
    /// Reparte la basura de la capa, como en la referencia:
    ///   · bajo cada loseta que falta, los pedazos que cayeron (y un poco de tierra); bajo las que
    ///     cuelgan, un pedazo chico,
    ///   · junto a los muros, las escamas de pintura que se cayeron y escombro,
    ///   · por todo el piso, hojas, bolas de papel, latas, tierra y cartón.
    /// Busca el piso con rayos (no se sube a mesas ni queda dentro de un muro) y deja libre lo
    /// que se usa: objetos que se recogen, casilleros, puertas, grabadora y el arranque.
    /// </summary>
    static void ArmarBasura(Scene escena, GameObject raiz, CapaTerror capa)
    {
        Dictionary<string, GameObject> prefabs = PrefabsBasura();
        if (prefabs.Count == 0) return;
        Physics.SyncTransforms();
        var rnd = new System.Random(escena.name.GetHashCode());
        var basura = new GameObject("Basura");
        basura.transform.SetParent(raiz.transform, false);

        // lo que hay que dejar libre
        var libres = new List<Vector3>();
        foreach (GameObject g in escena.GetRootGameObjects())
        {
            foreach (MonoBehaviour mb in g.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb is ItemPickup || mb is HideSpot || mb is CheckpointTerminal || mb is AulaDoor || mb is Door
                    || mb is ElectricalPanel || mb is ExitGate || mb is PlayerMotor)
                    libres.Add(mb.transform.position);
            }
        }

        // el piso: donde están las losetas (o las piezas de piso de las salas)
        var pisos = new List<Renderer>();
        foreach (GameObject g in escena.GetRootGameObjects())
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
                if (r.sharedMaterial != null && (r.sharedMaterial.name.Contains("FloorTile") || r.sharedMaterial.name.Contains("Aula_Floor")))
                    pisos.Add(r);
        if (pisos.Count == 0) return;
        Bounds area = pisos[0].bounds;
        foreach (Renderer r in pisos) area.Encapsulate(r.bounds);

        var puestos = new List<Vector3>();
        int n = 0;

        // en los pasillos el piso sigue abajo de los muros (las losetas llegan a ±2.25): la basura
        // se queda entre ellos
        bool pasillo = escena.name == "Level_01" || escena.name == "Pasillo_P2";

        bool Piso(float x, float z, out Vector3 punto)
        {
            punto = default;
            if (pasillo && Mathf.Abs(x) > 1.5f) return false;
            Vector3 o = new(x, area.max.y + 1.1f, z);
            if (!Physics.Raycast(o, Vector3.down, out RaycastHit hit, 2.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;
            if (Mathf.Abs(hit.point.y - area.max.y) > 0.06f) return false;                 // una mesa, una grada
            if (Physics.CheckSphere(hit.point + Vector3.up * 0.35f, 0.18f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;                                                              // pegado a un muro o un mueble
            foreach (Vector3 l in libres)
            {
                Vector3 d = l - hit.point;
                d.y = 0f;
                if (d.sqrMagnitude < 0.8f * 0.8f) return false;
            }
            punto = hit.point;
            return true;
        }

        bool Espacio(Vector3 p, float minimo)
        {
            foreach (Vector3 q in puestos)
                if ((q - p).sqrMagnitude < minimo * minimo) return false;
            return true;
        }

        void Poner(string pieza, Vector3 p, float yaw, float separacion = 0.22f)
        {
            if (!prefabs.TryGetValue(pieza, out GameObject pf)) return;
            if (!Espacio(p, separacion)) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, escena);
            go.transform.SetParent(basura.transform, true);
            go.transform.position = p + Vector3.up * 0.002f;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            puestos.Add(p);
            n++;
        }

        float R(float a, float b) => (float)(a + rnd.NextDouble() * (b - a));
        string Una(params string[] piezas) => piezas[rnd.Next(piezas.Length)];

        // 1. lo que cayó del plafón
        foreach (Renderer hueco in capa.ocultar)
        {
            if (hueco == null) continue;
            Vector3 c = hueco.bounds.center;
            bool cuelga = false;
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Colgando_") && (t.position - c).sqrMagnitude < 0.3f * 0.3f) cuelga = true;
            // la loseta que cayó entera (casi siempre) y sus pedazos alrededor; si cuelga, solo
            // lo que se le desprendió
            if (!cuelga && Piso(c.x + R(-0.15f, 0.15f), c.z + R(-0.15f, 0.15f), out Vector3 grande))
                Poner(rnd.NextDouble() < 0.65 ? "Basura_PlafonMitad" : "Basura_Plafon2", grande, R(0f, 360f), 0.1f);
            int pedazos = cuelga ? 1 : rnd.Next(1, 3);
            for (int i = 0; i < pedazos; i++)
            {
                float ang = R(0f, Mathf.PI * 2f), r = R(0.25f, 0.6f);
                if (Piso(c.x + Mathf.Cos(ang) * r, c.z + Mathf.Sin(ang) * r, out Vector3 p))
                    Poner(cuelga ? Una("Basura_Plafon3", "Basura_Plafon1") : Una("Basura_Plafon1", "Basura_Plafon2", "Basura_Plafon3"),
                          p, R(0f, 360f), 0.12f);
            }
            if (!cuelga && rnd.NextDouble() < 0.6 && Piso(c.x + R(-0.2f, 0.2f), c.z + R(-0.2f, 0.2f), out Vector3 t2))
                Poner("Basura_Tierra2", t2, R(0f, 360f), 0.05f);
        }

        // 2. junto a los muros (en el pasillo, a lo largo de Z; en las salas, cerca de la orilla)
        float largo = Mathf.Max(area.size.x, area.size.z);
        int junto = Mathf.RoundToInt(largo / 3.5f);
        for (int i = 0; i < junto * 3; i++)
        {
            bool aLoLargoZ = area.size.z >= area.size.x;
            float s = R(0f, 1f);
            float lado = rnd.NextDouble() < 0.5 ? -1f : 1f;
            for (float hacia = 0.5f; hacia < 3f; hacia += 0.25f)
            {
                // desde el centro hacia el muro hasta que ya no haya piso libre: ahí va
                float x = aLoLargoZ ? area.center.x + lado * hacia : Mathf.Lerp(area.min.x, area.max.x, s);
                float z = aLoLargoZ ? Mathf.Lerp(area.min.z, area.max.z, s) : area.center.z + lado * hacia;
                float xs = aLoLargoZ ? area.center.x + lado * (hacia + 0.25f) : x;
                float zs = aLoLargoZ ? z : area.center.z + lado * (hacia + 0.25f);
                if (Piso(x, z, out Vector3 p) && !Piso(xs, zs, out _))
                {
                    string pieza = i % 3 == 0 ? "Basura_Escamas" : i % 3 == 1 ? Una("Basura_Tierra1", "Basura_Escombro") : Una("Basura_Hoja1", "Basura_Bola2");
                    Poner(pieza, p, aLoLargoZ ? R(-12f, 12f) + 90f : R(-12f, 12f), 0.5f);
                    break;
                }
            }
        }

        // 3. por todo el piso
        float superficie = area.size.x * area.size.z;
        int sueltos = Mathf.Clamp(Mathf.RoundToInt(superficie / 3.2f), 6, 60);
        // (como en la referencia: sobre todo papeles y pedazos de plafón, que son claros y se ven)
        string[] mezcla =
        {
            "Basura_Hoja1", "Basura_Hoja2", "Basura_Hoja3", "Basura_Hoja1", "Basura_Hoja2", "Basura_Hoja3",
            "Basura_Hoja1", "Basura_Bola1", "Basura_Bola2", "Basura_Lata1", "Basura_Lata2", "Basura_Tierra1",
            "Basura_Carton", "Basura_Escombro", "Basura_Plafon1", "Basura_Plafon2", "Basura_Plafon1",
        };
        for (int i = 0, intentos = 0; i < sueltos && intentos < sueltos * 8; intentos++)
        {
            float x = R(area.min.x, area.max.x), z = R(area.min.z, area.max.z);
            if (!Piso(x, z, out Vector3 p)) continue;
            int antes = n;
            Poner(mezcla[rnd.Next(mezcla.Length)], p, R(0f, 360f), 0.45f);
            if (n > antes) i++;
        }
        Debug.Log($"[Tema] {escena.name}: {n} piezas de basura.");
    }

    static Material MaterialLosa()
    {
        string ruta = $"{Mats}/Mat_Terror_Losa.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m != null) return m;
        m = new Material(Shader.Find("TurnoNocturno/Deterioro")) { name = "Mat_Terror_Losa" };
        m.SetColor("_BaseColor", new Color(0.23f, 0.22f, 0.21f));
        m.SetFloat("_Smoothness", 0.1f);
        m.SetTexture("_DescascaradoTex", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}/T_Terror_Descascarado.png"));
        m.SetTexture("_MugreTex", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}/T_Terror_Mugre.png"));
        m.SetFloat("_Escala", 2.5f);
        m.SetFloat("_Envejecido", 0f);
        m.SetFloat("_Mugre", 0.8f);
        m.SetFloat("_Agua", 0.35f);
        Directory.CreateDirectory(Mats);
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }
}
