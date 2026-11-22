#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Fase 7.5 — Aulas de Docencia 4.
///
/// Cada aula es una ESCENA ADITIVA que se carga desde la puerta del pasillo. Las salas
/// estan modeladas en las mismas coordenadas de mundo que el pasillo (pegadas a el),
/// asi que al cargarlas encajan solas: no hay que reposicionar nada.
///
/// La conversion de ejes se reusa tal cual de <see cref="Dev_SetupPasilloUTEZ"/> — es la
/// misma exportacion y ahi vive la version corregida (ver el comentario de Rot()).
/// </summary>
public static class Dev_SetupAulasUTEZ
{
    const string ModelDir  = "Assets/_Project/Art/Models/AulasUTEZ";
    const string TexDir    = "Assets/_Project/Art/Textures/AulasUTEZ";
    const string MatDir    = "Assets/_Project/Art/Materials/AulasUTEZ";
    const string PrefabDir = "Assets/_Project/Art/Prefabs/AulasUTEZ";
    const string SceneDir  = "Assets/_Project/Scenes";
    const string LayoutPath = ModelDir + "/layout_aulas.json";
    const string Level01 = SceneDir + "/Level_01.unity";

    // pieza -> (lleva collider, multiplicador de emision HDR)
    static readonly Dictionary<string, (bool col, float emi)> Piezas = new()
    {
        { "Floor",        (false, 0f) },   // el piso de la sala es UNA caja, no 12
        { "Ceil",         (false, 0f) },
        { "Wall",         (true,  0f) },
        { "WallVino",     (true,  0f) },
        { "WallWin",      (true,  0f) },
        { "WallDoor",     (true,  0f) },
        { "Grada",        (true,  0f) },
        // las gradas del lab solo traen los peraltes: su colision (y la huella) la pone
        // Dev_LosasPasilloUTEZ con las losetas del pasillo
        { "GradasLab",    (false, 0f) },
        { "LampOn",       (false, 9f) },
        { "LampOff",      (false, 0f) },
        { "Clima",        (false, 0f) },
        { "Mesa",         (true,  0f) },
        { "Equipo",       (false, 0f) },
        { "SillaPaleta",  (true,  0f) },
        { "SillaOficina", (true,  0f) },
        { "Pizarron",     (true,  0f) },
        { "Proyector",    (false, 0f) },
        { "Bote",         (true,  0f) },
        // vestibulo y escaleras (7.6)
        // La escalera es UNA pieza en U (media vuelta con descanso), no tramos sueltos:
        // montarla por partes dejaba los barandales descuadrados.
        { "EscaleraU",      (true,  0f) },
        { "Barandal",       (true,  0f) },
        { "MuroCortina",    (true,  0f) },
        { "AccesoPrincipal",(true,  0f) },
        { "Mostrador",      (true,  0f) },
        { "Locker",         (true,  0f) },
        { "MuroPasillo",    (true,  0f) },
        // canto de losa entre plantas: sin el queda una ranura de 45 cm abierta
        { "Faja",           (true,  0f) },
        // bloque central (2026-09-16): cancel del lobby, acceso al ala norte, pilares
        // y el barandal del hueco de escalera hecho a medida
        { "Cancel",           (true,  0f) },
        { "CancelVidrio",     (false, 0f) },
        { "CancelVano",       (true,  0f) },
        { "CancelVanoVidrio", (false, 0f) },
        { "CancelPuerta",     (true,  0f) },
        { "PilarVino",        (true,  0f) },
        { "BarandalHueco",    (true,  0f) },
        // laboratorio de computo
        { "TV",             (false, 0f) },
        { "Claraboya",      (false, 2.2f) },   // de noche entra algo de luna
        // banos y ala de soporte (ronda 9, 2026-09-23)
        { "WallPuerta",         (true,  0f) },   // modulo de 1 m con la hoja abierta
        { "WallPuertaCerrada",  (true,  0f) },
        { "WallAzulejo",        (false, 0f) },   // forro: el muro de atras ya tiene caja
        { "Lavabo",             (true,  0f) },
        { "Espejo",             (false, 0f) },
        { "Inodoro",            (true,  0f) },
        { "Mingitorio",         (true,  0f) },
        { "MamparaWC",          (true,  0f) },
        { "MamparaPuerta",      (true,  0f) },
        { "MamparaMesa",        (true,  0f) },
        { "PC",                 (false, 0f) },   // va sobre la mesa, que ya estorba
        { "Estante",            (true,  0f) },
        { "Cubeta",             (true,  0f) },
        { "Secador",            (false, 0f) },
        // puertas de verdad (ronda 10): el módulo con hueco y la hoja suelta que gira
        { "WallVano",           (true,  0f) },
        { "HojaPuerta",         (true,  0f) },
    };

    /// <summary>
    /// Piezas donde una caja no vale: hay que poder caminar sobre ellas o a traves de
    /// ellas. La caja del cancel con las puertas abiertas tapaba el paso, y la del
    /// barandal del hueco (6 x 5.6 m, en L) tapaba la escalera entera.
    /// </summary>
    static readonly HashSet<string> MallaCollider = new()
        { "EscaleraU", "CancelVano", "BarandalHueco",
          // la hoja abierta sale 0.85 m del muro: con una caja, el vano se cierra
          "WallPuerta", "MamparaPuerta",
          // el módulo con hueco: con una caja no se podría cruzar la puerta
          "WallVano" };

    /// <summary>
    /// La silla de oficina con caja de 0.60 (la base de estrella) no dejaba pasar al jugador
    /// entre las filas del lab. La capsula cubre asiento y respaldo; la estrella, que va a ras
    /// de piso, la pisa la media esfera baja del CharacterController.
    /// </summary>
    static readonly Dictionary<string, (float radio, float alto)> Capsulas = new()
        { { "SillaOficina", (0.22f, 0.96f) } };

    /// <summary>
    /// Con losas (piso y plafon del pasillo) estas piezas de Blender no se ponen: las
    /// sustituye Dev_LosasPasilloUTEZ. Las lamparas le pasan su posicion.
    /// </summary>
    static readonly HashSet<string> Sustituidas = new() { "Floor", "Ceil", "LampOn", "LampOff" };

    /// <summary>
    /// La loseta del pasillo mide 4 cm y su plafon esta a 3.0775 (el de las losas de Blender
    /// estaba a 3.05): lo que se apoya en el piso sube 4 cm y lo que cuelga del plafon 2.75.
    /// La claraboya no: desde 2026-09-16 se modela ya a la altura del plafon del pasillo.
    /// </summary>
    static readonly Dictionary<string, float> Ajustes = new()
    {
        { "Mesa", 0.04f }, { "Equipo", 0.04f }, { "SillaPaleta", 0.04f }, { "SillaOficina", 0.04f },
        { "Bote", 0.04f }, { "Locker", 0.04f }, { "Mostrador", 0.04f },
        { "EscaleraU", 0.04f }, { "BarandalHueco", 0.04f },
        { "Clima", 0.0275f }, { "Proyector", 0.0275f },
        // lo que se apoya en el piso del bano o del ala (lo que cuelga del muro
        // -mingitorio, secador, espejo, lavabo- se queda donde lo puso Blender)
        { "Inodoro", 0.04f }, { "MamparaWC", 0.04f }, { "MamparaPuerta", 0.04f },
        { "Estante", 0.04f }, { "Cubeta", 0.04f }, { "PC", 0.04f },
        { "MamparaMesa", 0.04f },
    };

    /// <summary>Medio lado en planta de lo que cuelga del plafon: ahi no va lampara.</summary>
    static readonly Dictionary<string, float> Colgados = new()
        { { "Clima", 0.34f }, { "Claraboya", 0.57f }, { "Proyector", 0.22f } };

    /// <summary>
    /// Vidrio que se tiene que ver a traves (cancel del lobby). Cada pieza sale de
    /// Blender con UN material, por eso el vidrio viene en pieza aparte y aqui se le
    /// da un Lit transparente plano, sin horneado.
    /// </summary>
    static readonly HashSet<string> Vidrios = new() { "CancelVidrio", "CancelVanoVidrio" };

    /// <summary>
    /// El espejo del bano tampoco se hornea: con un Lit metalico y liso, el
    /// reflection probe de la sala le pone el reflejo (borroso, pero reflejo).
    /// </summary>
    static readonly HashSet<string> Espejos = new() { "Espejo" };

    // ---------------------------------------------------------------- JSON

    [Serializable] class Inst { public string pieza; public string nombre; public float[] pos; public float[] rot_deg; public float[] escala; }

    /// <summary>Puerta de una sala que NO es la principal (el bano del ala).</summary>
    [Serializable] class PuertaExtra
    {
        public string nombre, puerta_eje;
        public float puerta_x, puerta_y, puerta_ancho;
        public bool hoja;
        public float[] destino_dentro, destino_fuera;
    }

    /// <summary>Caja opaca detras de una fachada con ventanas (ver FondoExterior).</summary>
    [Serializable] class Fondo { public string eje; public float v, s, a, b; }

    [Serializable] class Sala
    {
        public string nombre, escena;
        public float puerta_x, puerta_y, x0, x1, y0, y1;
        /// <summary>"x" = la puerta esta en un muro perpendicular a X (las aulas);
        /// "y" = perpendicular a Y (el vestibulo y el ala). Vacio = "x".</summary>
        public string puerta_eje;
        /// <summary>Ancho del trigger de entrada. 0 = 2.6 (una bahia del pasillo).</summary>
        public float puerta_ancho;
        /// <summary>El aula recortada se construye pero todavia no tiene puerta.</summary>
        public bool sin_puerta;
        /// <summary>true = lleva HOJA que se abre (aulas y baños). false = paso libre: el
        /// vestíbulo y el ala de soporte se cruzan caminando, sin pulsar nada (ronda 10).</summary>
        public bool hoja;
        public PuertaExtra[] puertas_extra;
        public Fondo[] fondos;
        public float[] destino_dentro, destino_fuera;
        /// <summary>El vestibulo tiene doble altura y planta alta: una caja de piso
        /// y otra de techo para toda la sala no sirven, cada losa lleva la suya.</summary>
        public bool piso_por_pieza;
        public Inst[] instancias;
        /// <summary>Piso y plafon con las piezas del pasillo (ver Dev_LosasPasilloUTEZ).</summary>
        public Dev_LosasPasilloUTEZ.Losa[] losas;
        /// <summary>Nivel del piso de la sala en Blender (0 = planta baja, 3.5 = planta alta).
        /// No viene del JSON: lo pone <see cref="SalasPlantaAlta"/>.</summary>
        [NonSerialized] public float baseZ;
    }
    [Serializable] class Layout { public Sala[] salas; }

    // ------------------------------------------------------------ planta alta

    /// <summary>De piso a piso (layout_aulas.json: edificio.piso_a_piso_m).</summary>
    const float PisoAPiso = 3.5f;

    /// <summary>
    /// Planta alta (2026-11-21). Pasillo_P2 es el kit del pasillo repetido 3.50 m arriba, con sus
    /// cuatro bahías con puerta en el mismo sitio que abajo, pero detrás no había nada. No hay
    /// fotos de las salas de arriba, así que se repiten las de abajo, sala por sala, encima de la
    /// suya: misma caja, misma puerta, mismos muebles. No hace falta pasar por Blender: se copian
    /// del layout y se suben 3.50 (instancias, losas y la base de las gradas).
    /// Aula_103 no se repite: abajo no tiene puerta y arriba tampoco tendría.
    /// </summary>
    static readonly (string origen, string nombre)[] PlantaAlta =
    {
        ("Aula_101", "Aula_201"),
        ("Aula_102", "Aula_202"),
        ("Lab_Computo", "Lab_Computo_P2"),
        ("Bano_Mujeres", "Bano_Mujeres_P2"),
    };

    static List<Sala> SalasPlantaAlta(Layout lay)
    {
        var lista = new List<Sala>();
        foreach (var (origen, nombre) in PlantaAlta)
        {
            Sala o = lay.salas.FirstOrDefault(x => x.nombre == origen);
            if (o == null)
            {
                Debug.LogWarning($"[Aulas] Planta alta: no está '{origen}' en el layout; se salta.");
                continue;
            }

            // copia profunda: el JSON de ida y vuelta (los arreglos vacíos quedan vacíos, no null,
            // y todo el código de abajo ya pregunta por Length)
            Sala c = JsonUtility.FromJson<Sala>(JsonUtility.ToJson(o));
            c.nombre = nombre;
            c.escena = nombre;
            c.baseZ = o.baseZ + PisoAPiso;
            if (c.instancias != null)
                foreach (Inst i in c.instancias)
                    if (i.pos != null && i.pos.Length == 3) i.pos[2] += PisoAPiso;
            if (c.losas != null)
                foreach (var l in c.losas)
                {
                    l.z += PisoAPiso;
                    if (l.macizo) l.desde += PisoAPiso;   // la colision de las gradas baja hasta aqui
                }
            lista.Add(c);
        }
        return lista;
    }

    /// <summary>Las del layout más las de la planta alta (para las puertas y el cargador).</summary>
    static List<Sala> Todas(Layout lay) => lay.salas.Concat(SalasPlantaAlta(lay)).ToList();

    static Layout Leer()
    {
        if (!File.Exists(LayoutPath))
        {
            Debug.LogError($"[Aulas] Falta {LayoutPath}. Exporta desde Blender primero.");
            return null;
        }
        var l = JsonUtility.FromJson<Layout>(File.ReadAllText(LayoutPath));
        if (l?.salas == null || l.salas.Length == 0)
        {
            Debug.LogError("[Aulas] layout_aulas.json vacio o ilegible.");
            return null;
        }
        return l;
    }

    // ---------------------------------------------------- 1. materiales y prefabs

    [MenuItem("Tools/TurnoNocturno/Aulas UTEZ/1 - Crear materiales y prefabs")]
    public static void CrearMaterialesYPrefabs()
    {
        Carpeta(MatDir);
        Carpeta(PrefabDir);

        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) { Debug.LogError("[Aulas] No encuentro el shader URP/Lit."); return; }

        int n = 0;
        foreach (var kv in Piezas)
        {
            string pieza = kv.Key;
            string fbx = $"{ModelDir}/SM_{pieza}.fbx";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (src == null) { Debug.LogWarning($"[Aulas] Falta {fbx}"); continue; }

            // --- material
            string matPath = $"{MatDir}/Mat_Aula_{pieza}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = sh;

            Tex(mat, "_BaseMap", $"{TexDir}/BK_{pieza}_BaseColor.png");
            if (Tex(mat, "_BumpMap", $"{TexDir}/BK_{pieza}_Normal.png"))
                mat.EnableKeyword("_NORMALMAP");
            if (Tex(mat, "_MetallicGlossMap", $"{TexDir}/BK_{pieza}_MetallicSmoothness.png"))
            {
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetFloat("_SmoothnessTextureChannel", 0f);   // A del mapa = smoothness
                mat.SetFloat("_Smoothness", 1f);
                mat.SetFloat("_Metallic", 1f);
            }
            if (Vidrios.Contains(pieza)) VidrioTransparente(mat);
            if (Espejos.Contains(pieza)) Espejo(mat);
            float emi = kv.Value.emi;
            if (emi > 0f && Tex(mat, "_EmissionMap", $"{TexDir}/BK_{pieza}_Emission.png"))
            {
                mat.EnableKeyword("_EMISSION");
                // El PNG guarda solo el color; la intensidad va en el color HDR.
                mat.SetColor("_EmissionColor", Color.white * emi);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(mat);

            // --- prefab: se ANIDA el importado bajo un root propio, nunca se le pisa
            //     la rotacion (el FBX lleva el cambio de ejes ahi dentro).
            var imported = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(imported, PrefabUnpackMode.Completely,
                                               InteractionMode.AutomatedAction);
            var go = new GameObject(pieza);
            imported.transform.SetParent(go.transform, worldPositionStays: false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            // sharedMaterial solo toca la ranura 0. Las piezas se exportan colapsadas a un
            // material, pero si alguna volviera con varias submallas, las ranuras sobrantes
            // quedarian sin material y se veria cualquier cosa: se rellenan todas.
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>())
            {
                var slots = new Material[Mathf.Max(1, mr.sharedMaterials.Length)];
                for (int k = 0; k < slots.Length; k++) slots[k] = mat;
                mr.sharedMaterials = slots;
            }

            if (Capsulas.TryGetValue(pieza, out var cap))
            {
                var cc = go.AddComponent<CapsuleCollider>();
                cc.direction = 1;
                cc.radius = cap.radio;
                cc.height = cap.alto;
                cc.center = new Vector3(0f, cap.alto / 2f, 0f);
            }
            else if (kv.Value.col)
            {
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.GetComponent<Collider>() != null) continue;
                    if (MallaCollider.Contains(pieza))
                    {
                        // escalones y gradas: con una caja el jugador no sube
                        var mc = mf.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                    }
                    else mf.gameObject.AddComponent<BoxCollider>();
                }
            }

            PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/{pieza}.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            n++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[Aulas] {n} materiales + prefabs listos en {PrefabDir}.");
    }

    /// <summary>URP/Lit en modo Transparent + Alpha, como lo deja el inspector.</summary>
    static void VidrioTransparente(Material m)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_AlphaClip", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHATEST_ON");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.SetShaderPassEnabled("DepthOnly", false);
        m.SetShaderPassEnabled("SHADOWCASTER", false);

        // de noche el cancel casi no se ve: un reflejo frio y poco mas
        m.SetColor("_BaseColor", new Color(0.62f, 0.70f, 0.74f, 0.16f));
        m.SetFloat("_Smoothness", 0.92f);
        m.SetFloat("_Metallic", 0f);
    }

    /// <summary>Espejo del bano: metal liso, sin textura horneada.</summary>
    static void Espejo(Material m)
    {
        m.SetTexture("_BaseMap", null);
        m.SetTexture("_MetallicGlossMap", null);
        m.DisableKeyword("_METALLICSPECGLOSSMAP");
        m.SetColor("_BaseColor", new Color(0.72f, 0.75f, 0.77f));
        m.SetFloat("_Metallic", 1f);
        m.SetFloat("_Smoothness", 0.94f);
    }

    static bool Tex(Material m, string prop, string path)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (t == null || !m.HasProperty(prop)) return false;
        m.SetTexture(prop, t);
        return true;
    }

    static void Carpeta(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string padre = Path.GetDirectoryName(path).Replace("\\", "/");
        Carpeta(padre);
        AssetDatabase.CreateFolder(padre, Path.GetFileName(path));
    }

    // ------------------------------------------------- 2. escenas aditivas

    [MenuItem("Tools/TurnoNocturno/Aulas UTEZ/2 - Construir escenas de aula")]
    public static void ConstruirEscenas()
    {
        if (Application.isPlaying) { Debug.LogError("[Aulas] Sal de Play Mode primero."); return; }
        var lay = Leer();
        if (lay == null) return;
        if (!Dev_SetupPasilloUTEZ.DetectarEjes()) return;

        var prefabs = new Dictionary<string, GameObject>();
        foreach (var p in Piezas.Keys)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{p}.prefab");
            if (pf != null) prefabs[p] = pf;
        }
        if (prefabs.Count == 0) { Debug.LogError("[Aulas] No hay prefabs. Corre el paso 1."); return; }

        var rutas = new List<string>();
        Scene activaAntes = SceneManager.GetActiveScene();
        foreach (var sala in lay.salas)
            ConstruirSala(sala, prefabs, rutas, false);
        if (activaAntes.IsValid()) EditorSceneManager.SetActiveScene(activaAntes);
        AgregarABuild(rutas);
    }

    /// <summary>
    /// Planta alta (2026-11-21): construye SOLO las salas de arriba. No toca las de abajo (el 2
    /// las rehace todas y les quita la capa de terror). Si el proyecto está en terror, cada sala
    /// nueva sale ya con sus materiales y su capa de terror.
    /// Después: el 3 (puertas y carga) para que se abran y se carguen al subir.
    /// </summary>
    [MenuItem("Tools/TurnoNocturno/Aulas UTEZ/5 - Salas de la planta alta")]
    public static void ConstruirPlantaAlta()
    {
        if (Application.isPlaying) { Debug.LogError("[Aulas] Sal de Play Mode primero."); return; }
        var lay = Leer();
        if (lay == null) return;
        if (!Dev_SetupPasilloUTEZ.DetectarEjes()) return;

        var prefabs = new Dictionary<string, GameObject>();
        foreach (var p in Piezas.Keys)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{p}.prefab");
            if (pf != null) prefabs[p] = pf;
        }
        if (prefabs.Count == 0) { Debug.LogError("[Aulas] No hay prefabs. Corre el paso 1."); return; }

        var rutas = new List<string>();
        Scene activaAntes = SceneManager.GetActiveScene();
        foreach (var sala in SalasPlantaAlta(lay))
            ConstruirSala(sala, prefabs, rutas, true);
        if (activaAntes.IsValid()) EditorSceneManager.SetActiveScene(activaAntes);
        AgregarABuild(rutas);
        Debug.Log($"[Aulas] Planta alta: {rutas.Count} salas. Falta el 3 (puertas y carga por cercanía).");
    }

    static void ConstruirSala(Sala sala, Dictionary<string, GameObject> prefabs, List<string> rutas, bool tema)
    {
        {
            Scene s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SetActiveScene(s);

            var root = new GameObject(sala.nombre);
            SceneManager.MoveGameObjectToScene(root, s);

            // Mismo ajuste que el pasillo: sin cielo que reflejar. Si la escena se abre
            // sola, tiene que verse igual que cargada sobre Level_01.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.055f, 0.062f, 0.085f);
            RenderSettings.skybox = null;
            RenderSettings.defaultReflectionMode =
                UnityEngine.Rendering.DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = null;

            var flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic
                      | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ContributeGI
                      | StaticEditorFlags.ReflectionProbeStatic;

            var grupos = new Dictionary<string, Transform>();
            var lamparas = new List<Vector3>();
            bool conLosas = sala.losas != null && sala.losas.Length > 0;
            var lamparasBlender = new List<Dev_LosasPasilloUTEZ.Lampara>();
            var colgados = new List<Dev_LosasPasilloUTEZ.Obstaculo>();
            int n = 0;

            foreach (var inst in sala.instancias)
            {
                if (conLosas && Sustituidas.Contains(inst.pieza))
                {
                    if (inst.pieza == "LampOn" || inst.pieza == "LampOff")
                        lamparasBlender.Add(new Dev_LosasPasilloUTEZ.Lampara
                        {
                            pos = new Vector3(inst.pos[0], inst.pos[1], inst.pos[2]),
                            encendida = inst.pieza == "LampOn",
                        });
                    continue;
                }
                if (Colgados.TryGetValue(inst.pieza, out float medio))
                    colgados.Add(new Dev_LosasPasilloUTEZ.Obstaculo
                    {
                        x0 = inst.pos[0] - medio, x1 = inst.pos[0] + medio,
                        y0 = inst.pos[1] - medio, y1 = inst.pos[1] + medio, z = inst.pos[2],
                    });
                if (!prefabs.TryGetValue(inst.pieza, out var pf)) continue;
                if (!grupos.TryGetValue(inst.pieza, out var g))
                {
                    g = new GameObject(inst.pieza).transform;
                    g.SetParent(root.transform, false);
                    grupos[inst.pieza] = g;
                }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, g);
                go.name = string.IsNullOrEmpty(inst.nombre) ? inst.pieza : inst.nombre;
                Vector3 lp = Dev_SetupPasilloUTEZ.Pos(inst.pos);
                if (conLosas && Ajustes.TryGetValue(inst.pieza, out float sube)) lp.y += sube;
                go.transform.SetLocalPositionAndRotation(lp, Dev_SetupPasilloUTEZ.Rot(inst.rot_deg));
                // Escala LOCAL de Blender (grosor, largo, alto). El root del prefab ya va
                // girado como la pieza, asi que los ejes locales solo se reordenan:
                // x de Blender -> x, z -> y, y -> z (el signo lo pone la rotacion).
                if (inst.escala != null && inst.escala.Length == 3)
                    go.transform.localScale = new Vector3(Mathf.Abs(inst.escala[0]),
                                                          Mathf.Abs(inst.escala[2]),
                                                          Mathf.Abs(inst.escala[1]));
                Dev_Estaticos.Marcar(go, flags);

                if (sala.piso_por_pieza && (inst.pieza == "Floor" || inst.pieza == "Ceil"))
                    foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                        if (mf.GetComponent<Collider>() == null)
                            mf.gameObject.AddComponent<BoxCollider>();

                if (inst.pieza == "LampOn")
                {
                    // La pieza tiene el origen en el PISO y la lampara modelada a ~3 m.
                    // Hasta 2026-09-16 la luz se ponia en el origen: TODAS las luces de
                    // aulas, lab y vestibulo estaban 12 cm bajo el piso, alumbrando el
                    // plafon desde abajo y dejando el piso sin luz directa. Por eso se
                    // veian peor que el pasillo, cuyas luces van justo bajo el plafon.
                    var mrL = go.GetComponentInChildren<MeshRenderer>();
                    Vector3 pL = go.transform.position;
                    if (mrL != null)
                    {
                        pL = mrL.bounds.center;
                        pL.y = mrL.bounds.min.y - 0.015f;
                    }
                    lamparas.Add(pL);
                }
                n++;
            }

            if (conLosas)
                lamparas.AddRange(Dev_LosasPasilloUTEZ.Generar(root.transform, sala.nombre, sala.losas,
                                                               lamparasBlender, colgados, flags));
            else if (!sala.piso_por_pieza) Colisiones(root.transform, sala);
            // el vestibulo cierra con muro cortina horneado opaco: no tiene fuga que tapar
            if (!sala.piso_por_pieza) FondoExterior(root.transform, sala);
            Luces(root.transform, lamparas);
            // (ronda 10) ya no se pone trigger de salida: las puertas son de verdad y
            // la sala se cruza caminando. Ver PuertasYCarga.

            // planta alta: que nazca con el tema que esté puesto (materiales y capa de terror)
            bool conTema = tema && Dev_TemaTerror.PrepararEscenaNueva(s);

            string ruta = $"{SceneDir}/{sala.escena}.unity";
            EditorSceneManager.MarkSceneDirty(s);
            EditorSceneManager.SaveScene(s, ruta);
            rutas.Add(ruta);
            Debug.Log($"[Aulas] '{sala.nombre}': {n} piezas, {lamparas.Count} luminarias encendidas" +
                      (conTema ? ", con su capa de terror" : "") + $" -> {ruta}");

            EditorSceneManager.CloseScene(s, true);
        }
    }

    /// <summary>Piso y techo como dos cajas por sala, no una por panel.</summary>
    static void Colisiones(Transform root, Sala sala)
    {
        var col = new GameObject("Colisiones");
        col.transform.SetParent(root, false);

        // el interior de la sala, en coordenadas de Blender -> Unity
        Vector3 a = Dev_SetupPasilloUTEZ.Map(new Vector3(sala.x0, sala.y0, sala.baseZ));
        Vector3 b = Dev_SetupPasilloUTEZ.Map(new Vector3(sala.x1, sala.y1, sala.baseZ + 3.05f));
        Vector3 min = Vector3.Min(a, b), max = Vector3.Max(a, b);
        Vector3 centro = (min + max) * 0.5f;
        Vector3 tam = max - min;

        void Caja(string nombre, float y, float alto)
        {
            var g = new GameObject(nombre);
            g.transform.SetParent(col.transform, false);
            g.transform.position = new Vector3(centro.x, y, centro.z);
            g.AddComponent<BoxCollider>().size = new Vector3(tam.x, alto, tam.z);
            Dev_Estaticos.Marcar(g, StaticEditorFlags.BatchingStatic);
        }
        Caja("Piso",  sala.baseZ - 0.02f, 0.04f);
        Caja("Techo", sala.baseZ + 3.09f, 0.08f);
    }

    /// <summary>
    /// Detras de la banda de ventanas hay que poner algo: si no, se ve el skybox y de
    /// noche eso canta muchisimo. Cuando exista el exterior de Docencia 4 en Unity
    /// (Fase 7.7) esta caja se quita y se ve el jardin de verdad.
    /// </summary>
    static void FondoExterior(Transform root, Sala sala)
    {
        // El ala de soporte da a la calle por tres lados: trae su lista en el JSON.
        if (sala.fondos != null && sala.fondos.Length > 0)
        {
            foreach (var f in sala.fondos)
                CajaFondo(root, f.eje == "y" || f.eje == "Y", f.v, f.s, f.a, f.b, sala.baseZ);
            return;
        }
        // el muro exterior es el lado de la sala mas lejano al pasillo
        float xLejos = Mathf.Abs(sala.x0) > Mathf.Abs(sala.x1) ? sala.x0 : sala.x1;
        CajaFondo(root, false, xLejos, Mathf.Sign(xLejos), sala.y0, sala.y1, sala.baseZ);
    }

    static void CajaFondo(Transform root, bool ejeY, float v, float s, float a, float b, float baseZ)
    {
        float largo = Mathf.Abs(b - a) + 6.0f;
        // 8 m de alto centrado 1.5 sobre el piso de la sala (en la planta alta, sube con ella)
        Vector3 centro = Dev_SetupPasilloUTEZ.Map(ejeY
            ? new Vector3((a + b) * 0.5f, v + s * 2.0f, baseZ + 1.5f)
            : new Vector3(v + s * 2.0f, (a + b) * 0.5f, baseZ + 1.5f));

        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = "Fondo_Exterior";
        g.transform.SetParent(root, false);
        g.transform.position = centro;
        g.transform.localScale = ejeY ? new Vector3(largo, 8.0f, 3.0f)
                                      : new Vector3(3.0f, 8.0f, largo);

        var col = g.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);
        g.GetComponent<MeshRenderer>().sharedMaterial = MaterialFondo();
        Dev_Estaticos.Marcar(g, StaticEditorFlags.BatchingStatic);
    }

    static Material MaterialFondo()
    {
        // el mismo que usa el pasillo para tapar la fuga del EndCap
        const string path = "Assets/_Project/Art/Materials/PasilloUTEZ/Mat_UTEZ_Fondo.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;

        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        m = new Material(sh);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.012f, 0.014f, 0.020f));
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0f);
        AssetDatabase.CreateAsset(m, path);
        AssetDatabase.SaveAssets();
        return m;
    }

    static void Luces(Transform root, List<Vector3> lamparas)
    {
        if (lamparas.Count == 0) return;
        var grupo = new GameObject("Luces");
        grupo.transform.SetParent(root, false);
        int i = 0;
        foreach (var p in lamparas)
        {
            var g = new GameObject($"Luz_{i++:00}");
            g.transform.SetParent(grupo.transform, false);
            g.transform.position = p;          // ya viene justo bajo la lampara
            var l = g.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.965f, 0.90f);
            l.intensity = 0.85f;               // la misma que el pasillo
            l.range = 6.0f;
            l.shadows = LightShadows.None;
            l.lightmapBakeType = LightmapBakeType.Mixed;
        }
    }

    /// <summary>"x" salvo que el JSON diga otra cosa (compatibilidad con las aulas).</summary>
    static bool EjeY(string eje) => eje == "y" || eje == "Y";

    /// <summary>
    /// Hacia donde esta la sala vista desde su puerta, en coordenadas de Blender
    /// (+1 / -1 sobre el eje de la puerta). Se saca de la caja de la sala, que es
    /// lo unico que sirve igual para una puerta lateral y para una de frente.
    /// </summary>
    static float Adentro(Sala sala, float px, float py, bool ejeY)
    {
        float centro = ejeY ? (sala.y0 + sala.y1) * 0.5f : (sala.x0 + sala.x1) * 0.5f;
        float d = centro - (ejeY ? py : px);
        return Mathf.Approximately(d, 0f) ? 1f : Mathf.Sign(d);
    }

    static void AgregarABuild(List<string> rutas)
    {
        var lista = EditorBuildSettings.scenes.ToList();
        foreach (var r in rutas)
            if (!lista.Any(s => s.path == r))
                lista.Add(new EditorBuildSettingsScene(r, true));
        EditorBuildSettings.scenes = lista.ToArray();
        Debug.Log($"[Aulas] Build Settings: {rutas.Count} escenas de aula registradas " +
                  "(hace falta para poder cargarlas por nombre en Play).");
    }

    // --------------------------------- 3. puertas de verdad y carga por cercanía

    /// <summary>"Bano_Mujeres" -> "Baño de mujeres": lo que se lee en el prompt.</summary>
    static string Bonito(string nombre)
    {
        switch (nombre)
        {
            case "Bano_Mujeres": return "Baño de mujeres";
            case "Bano_Hombres": return "Baño de hombres";
            case "Lab_Computo": return "Laboratorio de cómputo";
            case "Ala_Soporte": return "Soporte y Sistemas";
            case "Aula_101": return "Aula 101";
            case "Aula_102": return "Aula 102";
            case "Aula_103": return "Aula 103";
            case "Vestibulo": return "Vestíbulo";
            // planta alta (2026-11-21)
            case "Aula_201": return "Aula 201";
            case "Aula_202": return "Aula 202";
            case "Lab_Computo_P2": return "Laboratorio de cómputo 2";
            case "Bano_Mujeres_P2": return "Baño de mujeres";
            default: return nombre.Replace('_', ' ');
        }
    }

    /// <summary>Hueco de la puerta según dónde esté: la bahía del pasillo mide 1.00 m y el
    /// módulo de 1.00 m (los baños) deja 0.86 libres.</summary>
    static float AnchoVano(bool ejeY) => ejeY ? 0.86f : 1.00f;

    [MenuItem("Tools/TurnoNocturno/Aulas UTEZ/3 - Puertas y carga por cercania (Level_01)")]
    public static void PuertasYCarga()
    {
        if (Application.isPlaying) { Debug.LogError("[Aulas] Sal de Play Mode primero."); return; }
        var lay = Leer();
        if (lay == null) return;
        if (!Dev_SetupPasilloUTEZ.DetectarEjes()) return;

        Scene s = SceneManager.GetActiveScene();
        if (s.path != Level01)
            s = EditorSceneManager.OpenScene(Level01, OpenSceneMode.Single);

        // --- fuera los triggers de teletransporte de la etapa anterior
        int viejos = 0;
        foreach (var d in UnityEngine.Object.FindObjectsByType<AulaDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            UnityEngine.Object.DestroyImmediate(d.gameObject);
            viejos++;
        }

        var anterior = GameObject.Find("Puertas");
        if (anterior != null) UnityEngine.Object.DestroyImmediate(anterior);
        var grupo = new GameObject("Puertas");

        var hojaPf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/HojaPuerta.prefab");
        if (hojaPf == null) { Debug.LogError("[Aulas] Falta el prefab HojaPuerta. Corre el paso 1."); return; }

        // el tope invisible que cierra el final del pasillo mientras el vestíbulo no existe
        GameObject tope = GameObject.Find("Tope_Cercano");

        var lista = new List<CargadorSalas.Sala>();
        int puertas = 0;
        // las de abajo y las de la planta alta (que no vienen del JSON: ver SalasPlantaAlta)
        foreach (var sala in Todas(lay))
        {
            if (sala.sin_puerta) continue;

            Vector3 a = Dev_SetupPasilloUTEZ.Map(new Vector3(sala.x0, sala.y0, sala.baseZ));
            Vector3 b = Dev_SetupPasilloUTEZ.Map(new Vector3(sala.x1, sala.y1, sala.baseZ + 3.10f));
            var caja = new Bounds();
            caja.SetMinMax(Vector3.Min(a, b), Vector3.Max(a, b));

            // el tope invisible solo lo levanta el vestíbulo: es el final del pasillo
            GameObject barrera = sala.escena == "Vestibulo" ? tope : null;
            puertas += Puerta(grupo.transform, hojaPf, lista, sala, caja, barrera,
                              sala.nombre, sala.puerta_x, sala.puerta_y, sala.puerta_eje, sala.hoja);
            if (sala.puertas_extra != null)
                foreach (var pe in sala.puertas_extra)
                    puertas += Puerta(grupo.transform, hojaPf, lista, sala, caja, null,
                                      pe.nombre, pe.puerta_x, pe.puerta_y, pe.puerta_eje, pe.hoja);
        }

        // El pasillo de la planta alta no es una sala del layout: se registra a mano. Se sube por
        // la escalera del vestíbulo, así que se carga al llegar al descanso (8 m del punto alto
        // de la escalera).
        // Corregido 2026-11-21: la caja era de 2 x 2 x 2 m en lo alto de la escalera, "para que
        // se descargara". Pero lo que impide descargar es la CAJA, no la distancia, y a mitad del
        // pasillo de arriba ya estabas a más de 20 m de la escalera y fuera de esa cajita: la
        // planta se descargaba bajo los pies. Ahora la caja es todo el piso de arriba (con las
        // salas), entre 3.3 y 6.8 m de alto: con los pies en la planta baja nunca estás dentro, así
        // que se sigue descargando al bajar y alejarse.
        Vector3 altoEscalera = Dev_SetupPasilloUTEZ.Map(new Vector3(6.0f, -20.5f, 3.6f));
        var pisoAlto = new Bounds();
        pisoAlto.SetMinMax(Vector3.Min(Dev_SetupPasilloUTEZ.Map(new Vector3(-10.2f, -18.0f, 3.3f)),
                                       Dev_SetupPasilloUTEZ.Map(new Vector3(10.2f, 18.0f, 6.8f))),
                           Vector3.Max(Dev_SetupPasilloUTEZ.Map(new Vector3(-10.2f, -18.0f, 3.3f)),
                                       Dev_SetupPasilloUTEZ.Map(new Vector3(10.2f, 18.0f, 6.8f))));
        lista.Add(new CargadorSalas.Sala
        {
            escena = "Pasillo_P2",
            puerta = altoEscalera,
            centro = pisoAlto.center,
            tam = pisoAlto.size,
            radioCarga = 8f,
            radioDescarga = 20f,
        });

        var cargador = UnityEngine.Object.FindFirstObjectByType<CargadorSalas>();
        if (cargador == null)
        {
            var go = new GameObject("CargadorSalas");
            cargador = go.AddComponent<CargadorSalas>();
        }
        cargador.Definir(lista);
        EditorUtility.SetDirty(cargador);

        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);
        Debug.Log($"[Aulas] {puertas} hojas puestas y {lista.Count} salas registradas en el " +
                  $"CargadorSalas (se quitaron {viejos} triggers de teletransporte).");
    }

    /// <summary>
    /// Pone (si toca) la hoja que gira y apunta la sala en el cargador por cercanía.
    /// Devuelve 1 si puso hoja.
    /// </summary>
    static int Puerta(Transform grupo, GameObject hojaPf, List<CargadorSalas.Sala> lista,
                      Sala sala, Bounds caja, GameObject barrera,
                      string nombre, float px, float py, string eje, bool conHoja)
    {
        bool ey = EjeY(eje) || (string.IsNullOrEmpty(eje) && Mathf.Approximately(px, 0f));
        Vector3 centro = Dev_SetupPasilloUTEZ.Map(new Vector3(px, py, 0f));
        centro.y = sala.baseZ + 0.04f;                      // sobre la loseta del pasillo (de su piso)
        // el muro corre a lo largo de X si la puerta mira en Y, y al revés
        Vector3 ejeMuro = ey ? Vector3.right : Vector3.forward;
        Vector3 haciaSala = caja.center - centro;
        haciaSala.y = 0f;
        haciaSala.Normalize();

        // La distancia a la puerta solo cuenta desde su piso (2026-11-21): la puerta de arriba
        // está 3.50 m sobre la de abajo y, si no, se cargaban las dos. Las de arriba cuentan
        // pasado el descanso de la escalera (pies a 2 m); las de abajo hasta casi arriba (3.3).
        // El vestíbulo (doble altura, piso_por_pieza) se ve desde los dos pisos: sin límite.
        bool arriba = sala.baseZ > 0.1f;
        bool dosPisos = sala.piso_por_pieza;
        lista.Add(new CargadorSalas.Sala
        {
            escena = sala.escena,
            puerta = centro,
            centro = caja.center,
            tam = caja.size,
            // sin hoja es paso libre: se ve desde lejos, así que se carga antes
            radioCarga = conHoja ? 7f : 15f,
            radioDescarga = conHoja ? 16f : 26f,
            barrera = barrera,
            alturaMin = arriba ? sala.baseZ - 1.5f : -1000f,
            alturaMax = arriba || dosPisos ? 1000f : sala.baseZ + 3.3f,
        });

        if (!conHoja) return 0;

        float vano = AnchoVano(ey);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(hojaPf, grupo);
        go.name = "Puerta_" + nombre;
        go.transform.position = centro + ejeMuro * (vano * 0.5f - 0.02f);
        go.transform.rotation = Quaternion.LookRotation(ejeMuro, Vector3.up);
        // la hoja mide 0.96: se ajusta al hueco por su eje largo (Z local del prefab)
        go.transform.localScale = new Vector3(1f, 1f, Mathf.Clamp((vano - 0.035f) / 0.96f, 0.5f, 1.2f));

        // que abra HACIA LA SALA: el extremo libre se mueve en -(up x eje) al girar en +
        float signo = Vector3.Dot(-Vector3.Cross(Vector3.up, ejeMuro), haciaSala) >= 0f ? 1f : -1f;
        var p = go.AddComponent<PuertaSala>();
        p.Configurar(Bonito(nombre), sala.escena, 95f * signo, cerradaConLlave: false);
        Dev_Estaticos.Marcar(go, (StaticEditorFlags)0);     // se mueve: nada de estático
        return 1;
    }

    [MenuItem("Tools/TurnoNocturno/Aulas UTEZ/Todo (1 + 2 + 3)")]
    public static void Todo()
    {
        CrearMaterialesYPrefabs();
        ConstruirEscenas();
        PuertasYCarga();
    }
}
#endif
