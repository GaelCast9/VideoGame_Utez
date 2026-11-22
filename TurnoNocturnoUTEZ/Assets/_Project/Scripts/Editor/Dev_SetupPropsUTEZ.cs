#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// Objetos del juego hechos en Blender (05-arte/blender/props): los dos casilleros
/// (normal y sellado), la linterna, la bateria, la llave de aula y los cinco lanzables,
/// con las versiones rotas del matraz y la taza.
///
/// Cada FBX trae UNA pieza con UN material horneado, como el kit de aulas. Aqui se hacen
/// los materiales y unos prefabs solo visuales (Art/Prefabs/Props), y esos se cuelgan de
/// los prefabs de gameplay que ya existian: Locker_HideSpot, Player y los pickups de cada
/// nivel. La logica no cambia de dueno; los scripts solo ganaron campos opcionales
/// (HideSpot.visualNormal/visualSellado, FlashlightController.viewModel/lensRenderer,
/// DistractorThrower.projectileVariants, DistractorProjectile.brokenPrefab).
/// </summary>
public static class Dev_SetupPropsUTEZ
{
    const string ModelDir   = "Assets/_Project/Art/Models/Props";
    const string TexDir     = "Assets/_Project/Art/Textures/Props";
    const string MatDir     = "Assets/_Project/Art/Materials/Props";
    const string VisualDir  = "Assets/_Project/Art/Prefabs/Props";
    const string GameDir    = "Assets/_Project/Prefabs/Props";
    const string LockerPath = "Assets/_Project/Prefabs/Interactables/Locker_HideSpot.prefab";
    const string PlayerPath = "Assets/_Project/Prefabs/Player/Player.prefab";
    const string SceneDir   = "Assets/_Project/Scenes";
    const string Level01    = SceneDir + "/Level_01.unity";
    const string ItemDir    = "Assets/_Project/ScriptableObjects/Items";
    const string AudioDir   = "Assets/_Project/Audio/SFX";
    const string UiDir      = "Assets/_Project/Art/Textures/UI";
    const string IconDir    = UiDir + "/Iconos";

    static readonly string[] Niveles = { Level01, SceneDir + "/Level_02.unity", SceneDir + "/Level_03.unity" };

    /// <summary>
    /// Las salas de Level_01 son escenas aditivas en las mismas coordenadas. La llave vive
    /// en el laboratorio: para bajarla a su piso hay que tener cargada esa escena.
    /// </summary>
    static readonly string[] Aditivas =
    {
        SceneDir + "/Lab_Computo.unity", SceneDir + "/Aula_101.unity", SceneDir + "/Aula_102.unity",
        SceneDir + "/Aula_103.unity", SceneDir + "/Vestibulo.unity",
        // (2026-11-21) planta alta: la llave y los objetos de arriba se bajan a SU piso; sin estas
        // caerían al plafón de la planta baja
        SceneDir + "/Pasillo_P2.unity", SceneDir + "/Lab_Computo_P2.unity",
        SceneDir + "/Aula_201.unity", SceneDir + "/Aula_202.unity", SceneDir + "/Bano_Mujeres_P2.unity",
    };

    enum Acabado { Opaco, Vidrio, Liquido, Lente, Luz }

    static readonly Dictionary<string, Acabado> Piezas = new()
    {
        { "LockerNormal",  Acabado.Opaco },
        { "LockerSellado", Acabado.Opaco },
        { "Linterna",      Acabado.Opaco },
        { "LinternaLente", Acabado.Lente },
        { "Bateria",       Acabado.Opaco },
        { "LlaveAula",     Acabado.Opaco },
        { "Libro",         Acabado.Opaco },
        { "Grapadora",     Acabado.Opaco },
        { "Teclado",       Acabado.Opaco },
        { "Taza",          Acabado.Opaco },
        { "TazaRota",      Acabado.Opaco },
        { "Matraz",        Acabado.Vidrio },
        { "MatrazRoto",    Acabado.Vidrio },
        { "MatrazLiquido", Acabado.Liquido },
        // 2026-09-17: lanzables extra, fusible y el punto de guardado
        { "Lata",          Acabado.Opaco },
        { "Ladrillo",      Acabado.Opaco },
        { "LlaveInglesa",  Acabado.Opaco },
        { "Engrane",       Acabado.Opaco },
        { "Piedra",        Acabado.Opaco },
        { "Fusible",       Acabado.Opaco },
        { "Grabadora",     Acabado.Opaco },
        { "GrabadoraLuz",  Acabado.Luz },
        { "Carrete",       Acabado.Opaco },
        { "Mesita",        Acabado.Opaco },
        { "Papeles",       Acabado.Opaco },
    };

    /// <summary>Prefab visual -> piezas. Todas comparten origen: asi salieron de Blender.</summary>
    static readonly Dictionary<string, string[]> Visuales = new()
    {
        { "LockerNormal",  new[] { "LockerNormal" } },
        { "LockerSellado", new[] { "LockerSellado" } },
        { "Linterna",      new[] { "Linterna", "LinternaLente" } },
        { "Bateria",       new[] { "Bateria" } },
        { "LlaveAula",     new[] { "LlaveAula" } },
        { "Libro",         new[] { "Libro" } },
        { "Grapadora",     new[] { "Grapadora" } },
        { "Teclado",       new[] { "Teclado" } },
        { "Taza",          new[] { "Taza" } },
        { "TazaRota",      new[] { "TazaRota" } },
        { "Matraz",        new[] { "Matraz", "MatrazLiquido" } },
        { "MatrazRoto",    new[] { "MatrazRoto" } },
        { "Lata",          new[] { "Lata" } },
        { "Ladrillo",      new[] { "Ladrillo" } },
        { "LlaveInglesa",  new[] { "LlaveInglesa" } },
        { "Engrane",       new[] { "Engrane" } },
        { "Piedra",        new[] { "Piedra" } },
        { "Fusible",       new[] { "Fusible" } },
        { "Grabadora",     new[] { "Grabadora", "GrabadoraLuz" } },   // los carretes van aparte: giran
        { "Carrete",       new[] { "Carrete" } },
        { "Mesita",        new[] { "Mesita" } },
        { "Papeles",       new[] { "Papeles" } },
    };

    struct Lanzable
    {
        public string nombre, roto, etiqueta, titulo, texto;
        public float masa, ruido;
    }

    /// <summary>
    /// Lo que se lanza con clic derecho. El vidrio y la ceramica se rompen y se oyen mas
    /// lejos; el libro, la grapadora y el teclado se quedan tirados.
    /// </summary>
    static readonly Lanzable[] Lanzables =
    {
        new() { nombre = "Libro", roto = null, etiqueta = "libro", masa = 1.30f, ruido = 13f,
                titulo = "Libro de texto",
                texto = "Biología molecular, 4a edición. Pesa: al caer se oye en todo el pasillo." },
        new() { nombre = "Matraz", roto = "MatrazRoto", etiqueta = "vidrio", masa = 0.30f, ruido = 16f,
                titulo = "Matraz de laboratorio",
                texto = "Erlenmeyer de 250 ml con un líquido turbio. Se rompe al caer y hace mucho ruido." },
        new() { nombre = "Grapadora", roto = null, etiqueta = "grapadora", masa = 0.70f, ruido = 14f,
                titulo = "Grapadora de metal",
                texto = "Vieja y pesada, con cinta en el brazo. Da un golpe seco." },
        new() { nombre = "Teclado", roto = null, etiqueta = "teclado", masa = 0.90f, ruido = 14f,
                titulo = "Teclado viejo",
                texto = "Beige, amarillento y con teclas de menos. Suena a plástico al caer." },
        new() { nombre = "Taza", roto = "TazaRota", etiqueta = "ceramica", masa = 0.35f, ruido = 15f,
                titulo = "Taza de cerámica",
                texto = "Taza de la UTEZ, despostillada. Se rompe al caer." },
        new() { nombre = "Lata", roto = null, etiqueta = "lata", masa = 0.05f, ruido = 15f,
                titulo = "Lata aplastada",
                texto = "Lata de refresco vacía. Ligera y ruidosa: el distractor de siempre." },
        new() { nombre = "Ladrillo", roto = null, etiqueta = "ladrillo", masa = 2.20f, ruido = 16f,
                titulo = "Ladrillo",
                texto = "Tabique rojo con restos de mezcla. Pesado; el golpe se oye lejos." },
        new() { nombre = "LlaveInglesa", roto = null, etiqueta = "metal", masa = 0.45f, ruido = 16f,
                titulo = "Llave inglesa",
                texto = "Oxidada y fría. El golpe metálico retumba por el pasillo." },
        new() { nombre = "Engrane", roto = null, etiqueta = "metal", masa = 0.60f, ruido = 15f,
                titulo = "Engrane",
                texto = "Engrane de 16 dientes, lleno de grasa. Rebota con ruido metálico." },
        new() { nombre = "Piedra", roto = null, etiqueta = "piedra", masa = 0.50f, ruido = 13f,
                titulo = "Piedra",
                texto = "Una piedra del jardín. Silenciosa en la bolsa, ruidosa al caer." },
    };

    /// <summary>
    /// Pickups nuevos de Level_01 (un lanzable de cada uno), en coordenadas del pasillo:
    /// x y metros desde el extremo tapado (igual que Dev_SetupPasilloLevel01).
    /// </summary>
    static readonly (string nombre, string lanzable, float x, float d, float giro)[] NuevosLevel01 =
    {
        ("Pickup_Lata",         "Lata",         -1.00f, 16.56f,  35f),
        ("Pickup_Ladrillo",     "Ladrillo",      1.25f, 11.46f, -20f),
        ("Pickup_LlaveInglesa", "LlaveInglesa", -1.25f, 23.36f,  60f),
        ("Pickup_Engrane",      "Engrane",       1.25f, 27.06f,  15f),
        ("Pickup_Piedra",       "Piedra",       -1.20f, 30.76f, -45f),
    };

    /// <summary>Con qué suena cada lanzable al caer (los WAV los hace 05-arte/audio).</summary>
    static readonly Dictionary<string, string> SonidoPorLanzable = new()
    {
        { "Libro", "Libro" }, { "Matraz", "Vidrio" }, { "Grapadora", "Grapadora" },
        { "Teclado", "Plastico" }, { "Taza", "Ceramica" }, { "Lata", "Lata" },
        { "Ladrillo", "Ladrillo" }, { "LlaveInglesa", "Metal" }, { "Engrane", "Metal" },
        { "Piedra", "Piedra" },
    };

    /// <summary>Giro en planta de los pickups (para que no queden todos alineados).</summary>
    static readonly Dictionary<ItemType, float> GiroPorTipo = new()
    {
        { ItemType.Battery, 25f }, { ItemType.Key, -35f }, { ItemType.Distractor, 10f }, { ItemType.Fuse, -15f },
    };

    // linterna en la mano: abajo a la derecha, con la mica a 33 cm de la camara. Mas lejos
    // atraviesa los muros (el CharacterController mide 35 cm de radio).
    static readonly Vector3 VistaPos = new(0.15f, -0.165f, 0.20f);
    static readonly Vector3 VistaRot = new(-2f, -6f, 0f);
    /// <summary>Punto de la mica en el modelo (el borde del bisel esta en z 0.1275).</summary>
    static readonly Vector3 Mica = new(0f, 0f, 0.135f);

    // ------------------------------------------------ 1. materiales y visuales

    [MenuItem("Tools/TurnoNocturno/Props UTEZ/1 - Materiales y prefabs visuales")]
    public static void CrearMaterialesYVisuales()
    {
        Carpeta(MatDir);
        Carpeta(VisualDir);

        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) { Debug.LogError("[Props] No encuentro el shader URP/Lit."); return; }

        var mats = new Dictionary<string, Material>();
        foreach (var kv in Piezas)
            mats[kv.Key] = CrearMaterial(kv.Key, kv.Value, sh);

        int n = 0;
        foreach (var kv in Visuales)
            if (CrearVisual(kv.Key, kv.Value, mats) != null) n++;

        if (CrearMontonLanzables() != null) n++;

        AssetDatabase.SaveAssets();
        Debug.Log($"[Props] {mats.Count} materiales y {n} prefabs visuales en {VisualDir}.");
    }

    static Material CrearMaterial(string pieza, Acabado acabado, Shader sh)
    {
        string path = $"{MatDir}/Mat_Prop_{pieza}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, path);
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

        switch (acabado)
        {
            case Acabado.Vidrio:
                // Alpha con "Preserve Specular" (lo de fabrica en URP): el cuerpo casi no se ve
                // pero el brillo queda entero. Premultiply NO: suma el color entero y sale blanco.
                Transparente(mat, new Color(0.86f, 0.93f, 0.90f, 0.30f));
                break;
            case Acabado.Liquido:
                Transparente(mat, new Color(0.80f, 0.88f, 0.62f, 0.78f));
                // dentro del matraz: se dibuja antes que el vidrio
                mat.renderQueue = (int)RenderQueue.Transparent - 1;
                break;
            case Acabado.Luz:
                if (Tex(mat, "_EmissionMap", $"{TexDir}/BK_{pieza}_Emission.png"))
                {
                    mat.EnableKeyword("_EMISSION");
                    // el PNG trae el tono calido; CheckpointTerminal la hace latir
                    mat.SetColor("_EmissionColor", Color.white * 2.2f);
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                break;
            case Acabado.Lente:
                if (Tex(mat, "_EmissionMap", $"{TexDir}/BK_{pieza}_Emission.png"))
                {
                    mat.EnableKeyword("_EMISSION");
                    // El PNG ya trae el tono calido; en juego lo prende y apaga FlashlightController.
                    mat.SetColor("_EmissionColor", Color.white * 3f);
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                break;
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>Lo mismo que hace el inspector de URP al cambiar Surface Type.</summary>
    static void Transparente(Material m, Color tinte)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_AlphaClip", 0f);
        if (m.HasProperty("_BlendModePreserveSpecular")) m.SetFloat("_BlendModePreserveSpecular", 1f);
        m.SetColor("_BaseColor", tinte);

        var gui = Type.GetType("UnityEditor.BaseShaderGUI, Unity.RenderPipelines.Universal.Editor");
        var setup = gui?.GetMethod("SetupMaterialBlendMode", new[] { typeof(Material) });
        if (setup != null)
        {
            setup.Invoke(null, new object[] { m });
        }
        else
        {
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        m.SetShaderPassEnabled("DepthOnly", false);
        m.SetShaderPassEnabled("ShadowCaster", false);
    }

    /// <summary>
    /// Se anida el FBX desempacado bajo un root propio y nunca se le pisa la rotacion
    /// (el FBX lleva ahi el cambio de ejes), igual que en el kit de aulas.
    /// </summary>
    static GameObject CrearVisual(string nombre, string[] piezas, Dictionary<string, Material> mats)
    {
        var root = new GameObject(nombre);
        foreach (string pieza in piezas)
        {
            string fbx = $"{ModelDir}/SM_{pieza}.fbx";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (src == null) { Debug.LogWarning($"[Props] Falta {fbx}"); continue; }

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.transform.SetParent(root.transform, worldPositionStays: false);

            bool transparente = Piezas[pieza] == Acabado.Vidrio || Piezas[pieza] == Acabado.Liquido;
            foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>())
            {
                var slots = new Material[Mathf.Max(1, mr.sharedMaterials.Length)];
                for (int k = 0; k < slots.Length; k++) slots[k] = mats[pieza];
                mr.sharedMaterials = slots;
                if (transparente) mr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        if (root.transform.childCount == 0)
        {
            Object.DestroyImmediate(root);
            return null;
        }

        var pf = PrefabUtility.SaveAsPrefabAsset(root, $"{VisualDir}/{nombre}.prefab");
        Object.DestroyImmediate(root);
        return pf;
    }

    /// <summary>El pickup de distractores (x3): un libro con la grapadora encima y una taza.</summary>
    static GameObject CrearMontonLanzables()
    {
        var root = new GameObject("Lanzables");
        Poner(root.transform, "Libro", new Vector3(0f, 0f, 0f), 12f);
        Poner(root.transform, "Grapadora", new Vector3(-0.005f, 0.0575f, 0.02f), -28f);
        Poner(root.transform, "Taza", new Vector3(0.19f, 0f, -0.04f), 140f);

        var pf = PrefabUtility.SaveAsPrefabAsset(root, $"{VisualDir}/Lanzables.prefab");
        Object.DestroyImmediate(root);
        return pf;
    }

    static void Poner(Transform padre, string visual, Vector3 pos, float giro)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{VisualDir}/{visual}.prefab");
        if (pf == null) return;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, padre);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, giro, 0f);
    }

    // ----------------------------------------------------------- 2. casilleros

    [MenuItem("Tools/TurnoNocturno/Props UTEZ/2 - Casilleros (normal y sellado)")]
    public static void Casilleros()
    {
        if (Application.isPlaying) { Debug.LogError("[Props] Sal de Play Mode primero."); return; }
        if (!EscenasGuardadas()) return;   // antes de tocar el prefab: o todo, o nada

        var normal = AssetDatabase.LoadAssetAtPath<GameObject>($"{VisualDir}/LockerNormal.prefab");
        var sellado = AssetDatabase.LoadAssetAtPath<GameObject>($"{VisualDir}/LockerSellado.prefab");
        if (normal == null || sellado == null) { Debug.LogError("[Props] Corre primero el paso 1."); return; }

        var root = PrefabUtility.LoadPrefabContents(LockerPath);
        try
        {
            foreach (string viejo in new[] { "Visual_Normal", "Visual_Sellado" })
            {
                var t = root.transform.Find(viejo);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }

            // Las cajas grises se quedan como colision (el HideSpot y la IA las usan),
            // pero ya no se dibujan.
            foreach (string grupo in new[] { "Shell", "DoorSlats" })
            {
                var g = root.transform.Find(grupo);
                if (g == null) continue;
                foreach (var mr in g.GetComponentsInChildren<MeshRenderer>(true)) Object.DestroyImmediate(mr);
                foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true)) Object.DestroyImmediate(mf);
            }

            // El modelo mira a +Z, igual que la puerta del HideSpot: va sin girar.
            var vn = (GameObject)PrefabUtility.InstantiatePrefab(normal, root.transform);
            vn.name = "Visual_Normal";
            var vs = (GameObject)PrefabUtility.InstantiatePrefab(sellado, root.transform);
            vs.name = "Visual_Sellado";
            vs.SetActive(false);   // lo prende SealedLockerDirector cuando le toca a este

            var so = new SerializedObject(root.GetComponent<HideSpot>());
            so.FindProperty("visualNormal").objectReferenceValue = vn;
            so.FindProperty("visualSellado").objectReferenceValue = vs;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, LockerPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("[Props] Locker_HideSpot con los dos modelos (Visual_Normal / Visual_Sellado).");

        string activa = SceneManager.GetActiveScene().path;

        foreach (string nivel in Niveles)
        {
            if (!File.Exists(nivel)) continue;
            var s = EditorSceneManager.OpenScene(nivel, OpenSceneMode.Single);
            int limpios = LimpiarLockers(s);

            if (nivel == Level01)
            {
                // Mide el pasillo, reparte los 5 casilleros esquivando pilares y puertas,
                // hornea el NavMesh y guarda.
                Dev_SetupPasilloLevel01.RecolocarLockers();
            }
            else
            {
                EditorSceneManager.MarkSceneDirty(s);
                EditorSceneManager.SaveScene(s);
            }
            Debug.Log($"[Props] {Path.GetFileNameWithoutExtension(nivel)}: {limpios} casilleros sin el armario viejo.");
        }

        Reabrir(activa);
    }

    /// <summary>Quita el armario del kit de aulas que colgaba Level_01 y los overrides que ya no aplican.</summary>
    static int LimpiarLockers(Scene s)
    {
        int n = 0;
        var instancias = new List<GameObject>();
        foreach (var r in s.GetRootGameObjects())
        {
            foreach (var hs in r.GetComponentsInChildren<HideSpot>(true))
            {
                var viejo = hs.transform.Find("Visual_Locker");
                if (viejo != null) { Object.DestroyImmediate(viejo.gameObject); n++; }
                if (PrefabUtility.IsOutermostPrefabInstanceRoot(hs.gameObject)) instancias.Add(hs.gameObject);
            }
        }
        // los "MeshRenderer.m_Enabled = 0" de las cajas grises apuntan a componentes que ya no existen
        if (instancias.Count > 0)
            PrefabUtility.RemoveUnusedOverrides(instancias.ToArray(), InteractionMode.AutomatedAction);
        return n;
    }

    // ------------------------------------------------------------ 3. lanzables

    [MenuItem("Tools/TurnoNocturno/Props UTEZ/3 - Lanzables")]
    public static void CrearLanzables()
    {
        Carpeta(GameDir);
        var variantes = new List<DistractorProjectile>();

        foreach (var l in Lanzables)
        {
            var visual = AssetDatabase.LoadAssetAtPath<GameObject>($"{VisualDir}/{l.nombre}.prefab");
            if (visual == null) { Debug.LogError($"[Props] Falta el visual {l.nombre}: corre el paso 1."); return; }

            GameObject roto = null;
            if (l.roto != null)
            {
                var visRoto = AssetDatabase.LoadAssetAtPath<GameObject>($"{VisualDir}/{l.roto}.prefab");
                if (visRoto != null) roto = CrearRoto(l.nombre, visRoto);
            }
            variantes.Add(CrearProyectil(l, visual, roto));
        }

        var root = PrefabUtility.LoadPrefabContents(PlayerPath);
        try
        {
            var thrower = root.GetComponent<DistractorThrower>();
            var so = new SerializedObject(thrower);
            var arr = so.FindProperty("projectileVariants");
            arr.arraySize = variantes.Count;
            for (int i = 0; i < variantes.Count; i++)
                arr.GetArrayElementAtIndex(i).objectReferenceValue = variantes[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[Props] {variantes.Count} lanzables en {GameDir}; el Player tira uno al azar.");
    }

    static DistractorProjectile CrearProyectil(Lanzable l, GameObject visual, GameObject roto)
    {
        var root = new GameObject("Proj_" + l.nombre);
        var vis = (GameObject)PrefabUtility.InstantiatePrefab(visual, root.transform);
        vis.name = "Visual";

        // Caja a la medida. Lo plano (libro, teclado) lleva los cantos en punta: con una caja
        // se quedaba parado de canto a media pasillo despues de rebotar.
        Bounds b = BoundsLocal(root.transform);
        bool plano = b.size.y < 0.35f * Mathf.Max(b.size.x, b.size.z)
                     && b.size.y <= Mathf.Min(b.size.x, b.size.z);
        if (plano)
        {
            var mc = root.AddComponent<MeshCollider>();
            mc.sharedMesh = CuerpoSinCanto(l.nombre, b);
            mc.convex = true;
        }
        else
        {
            var box = root.AddComponent<BoxCollider>();
            box.center = b.center;
            box.size = b.size;
        }

        var rb = root.AddComponent<Rigidbody>();
        rb.mass = l.masa;
        rb.linearDamping = 0.05f;
        rb.angularDamping = 0.4f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;   // sale a 14 m/s

        var dp = root.AddComponent<DistractorProjectile>();
        var so = new SerializedObject(dp);
        so.FindProperty("noiseRange").floatValue = l.ruido;
        so.FindProperty("noiseTag").stringValue = "distractor_" + l.etiqueta;
        so.FindProperty("lifeAfterImpact").floatValue = 0f;   // se queda tirado
        so.FindProperty("maxLifetime").floatValue = 0f;
        so.FindProperty("brokenPrefab").objectReferenceValue = roto;
        so.FindProperty("brokenLifetime").floatValue = 0f;
        so.ApplyModifiedPropertiesWithoutUndo();

        var pf = PrefabUtility.SaveAsPrefabAsset(root, $"{GameDir}/Proj_{l.nombre}.prefab");
        Object.DestroyImmediate(root);
        return pf.GetComponent<DistractorProjectile>();
    }

    /// <summary>
    /// La caja del objeto con los cuatro costados en punta (dos anillos de la caja y uno en
    /// medio, abierto hacia afuera). De plano se apoya igual que la caja; de canto queda sobre
    /// una arista y se va de lado.
    /// </summary>
    static Mesh CuerpoSinCanto(string nombre, Bounds b)
    {
        string path = $"{GameDir}/Col_{nombre}.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m == null)
        {
            m = new Mesh { name = "Col_" + nombre };
            AssetDatabase.CreateAsset(m, path);
        }

        float punta = 0.08f * Mathf.Min(b.size.x, b.size.z);
        Vector3 lo = b.min, hi = b.max;
        var anillo = new[] { new Vector2(lo.x, lo.z), new Vector2(hi.x, lo.z),
                             new Vector2(hi.x, hi.z), new Vector2(lo.x, hi.z) };
        var v = new List<Vector3>();
        foreach (var p in anillo) v.Add(new Vector3(p.x, hi.y, p.y));                       // 0-3 arriba
        foreach (var p in anillo)                                                            // 4-7 medio
            v.Add(new Vector3(p.x + Mathf.Sign(p.x - b.center.x) * punta, b.center.y,
                              p.y + Mathf.Sign(p.y - b.center.z) * punta));
        foreach (var p in anillo) v.Add(new Vector3(p.x, lo.y, p.y));                       // 8-11 abajo

        var t = new List<int> { 0, 2, 1, 0, 3, 2, 8, 9, 10, 8, 10, 11 };
        for (int i = 0; i < 4; i++)
        {
            int j = (i + 1) % 4;
            t.AddRange(new[] { i, j, 4 + j, i, 4 + j, 4 + i });
            t.AddRange(new[] { 4 + i, 4 + j, 8 + j, 4 + i, 8 + j, 8 + i });
        }

        m.Clear();
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Los pedazos: solo visual, sin fisica. Los pone DistractorProjectile en el piso.</summary>
    static GameObject CrearRoto(string nombre, GameObject visual)
    {
        var root = new GameObject("Roto_" + nombre);
        var vis = (GameObject)PrefabUtility.InstantiatePrefab(visual, root.transform);
        vis.name = "Visual";
        var pf = PrefabUtility.SaveAsPrefabAsset(root, $"{GameDir}/Roto_{nombre}.prefab");
        Object.DestroyImmediate(root);
        return pf;
    }

    // ---------------------------------------------------- 4. linterna en la mano

    [MenuItem("Tools/TurnoNocturno/Props UTEZ/4 - Linterna en primera persona")]
    public static void LinternaEnMano()
    {
        var visual = AssetDatabase.LoadAssetAtPath<GameObject>($"{VisualDir}/Linterna.prefab");
        if (visual == null) { Debug.LogError("[Props] Falta el visual Linterna: corre el paso 1."); return; }

        var root = PrefabUtility.LoadPrefabContents(PlayerPath);
        try
        {
            var cam = root.GetComponentInChildren<Camera>(true);
            var fc = root.GetComponent<FlashlightController>();
            if (cam == null || fc == null) { Debug.LogError("[Props] El Player no tiene camara o FlashlightController."); return; }

            // (con las manos animadas la linterna cuelga de AnclaLinterna, no directo de la cámara)
            Transform padre = cam.transform;
            foreach (var t in cam.GetComponentsInChildren<Transform>(true))
                if (t.name == "Linterna_Vista")
                {
                    padre = t.parent;
                    Object.DestroyImmediate(t.gameObject);
                    break;
                }

            var vis = (GameObject)PrefabUtility.InstantiatePrefab(visual, padre);
            vis.name = "Linterna_Vista";
            vis.transform.localPosition = VistaPos;
            vis.transform.localRotation = Quaternion.Euler(VistaRot);

            Renderer mica = null;
            foreach (var r in vis.GetComponentsInChildren<Renderer>(true))
            {
                // en primera persona no proyecta sombra: con otra luz saldria una linterna flotando
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                if (r.name.Contains("Lente")) mica = r;
            }

            // La luz sale de la mica, un poco por delante del bisel para que el modelo no la
            // tape. Sigue colgada de la camara: el haz apunta a donde se mira, no a donde
            // apunta el modelo (que va algo girado).
            var luz = root.GetComponentInChildren<Light>(true);
            if (luz != null)
            {
                luz.transform.localPosition = VistaPos + Quaternion.Euler(VistaRot) * Mica;
                luz.transform.localRotation = Quaternion.identity;
            }

            var so = new SerializedObject(fc);
            so.FindProperty("viewModel").objectReferenceValue = vis;
            so.FindProperty("lensRenderer").objectReferenceValue = mica;
            so.FindProperty("lensOnEmission").colorValue = Color.white * 3f;
            so.FindProperty("hiddenLightPosition").vector3Value = new Vector3(0.05f, -0.12f, -0.02f);
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPath);
            Debug.Log($"[Props] Linterna en la mano del Player; luz en {luz?.transform.localPosition:F3}.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ------------------------------------------------------ 5. pickups en niveles

    [MenuItem("Tools/TurnoNocturno/Props UTEZ/5 - Pickups en los niveles")]
    public static void PickupsEnNiveles()
    {
        if (Application.isPlaying) { Debug.LogError("[Props] Sal de Play Mode primero."); return; }
        if (!EscenasGuardadas()) return;
        string activa = SceneManager.GetActiveScene().path;

        foreach (string nivel in Niveles)
        {
            if (!File.Exists(nivel)) continue;
            var s = EditorSceneManager.OpenScene(nivel, OpenSceneMode.Single);

            var extras = new List<Scene>();
            if (nivel == Level01)
                foreach (string a in Aditivas)
                    if (File.Exists(a)) extras.Add(EditorSceneManager.OpenScene(a, OpenSceneMode.Additive));
            Physics.SyncTransforms();

            MontonDeLanzables(s);
            int nuevos = PickupsNuevos(s, nivel == Level01);

            int n = 0;
            foreach (var r in s.GetRootGameObjects())
                foreach (var p in r.GetComponentsInChildren<ItemPickup>(true))
                    if (VestirPickup(p)) n++;
            Debug.Log($"[Props] {Path.GetFileNameWithoutExtension(nivel)}: {nuevos} lanzables nuevos en el piso.");

            foreach (var e in extras) EditorSceneManager.CloseScene(e, true);
            EditorSceneManager.MarkSceneDirty(s);
            EditorSceneManager.SaveScene(s);
            Debug.Log($"[Props] {Path.GetFileNameWithoutExtension(nivel)}: {n} pickups con modelo nuevo.");
        }

        Reabrir(activa);
    }

    /// <summary>
    /// Cambia el primitivo por el modelo sin tocar el ItemPickup (ni sus datos ni quien lo
    /// referencie). El pivote baja al piso y el collider pasa a trigger: el Interactor lo
    /// sigue viendo (lanza el rayo con triggers), pero ya no se le puede pisar encima.
    /// </summary>
    static bool VestirPickup(ItemPickup p)
    {
        var so = new SerializedObject(p);
        var item = so.FindProperty("item").objectReferenceValue as ItemDefinition;
        if (item == null) return false;
        // un monton (varios items) se ve como el monton; uno solo, con su propio modelo
        bool monton = so.FindProperty("extraItems").arraySize > 0;
        GameObject visual = monton
            ? AssetDatabase.LoadAssetAtPath<GameObject>($"{VisualDir}/Lanzables.prefab")
            : item.HandModel;
        if (visual == null) return false;   // p. ej. un item sin modelo todavia

        GameObject go = p.gameObject;
        Transform t = go.transform;

        var previo = t.Find("Visual");
        bool yaVestido = previo != null;
        if (previo != null) Object.DestroyImmediate(previo.gameObject);

        float piso = Piso(t.position, t);
        if (float.IsNaN(piso))
            Debug.LogWarning($"[Props] '{go.name}' no tiene piso debajo; se queda a y={t.position.y:F2}.", go);

        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) Object.DestroyImmediate(mr);
        var mf = go.GetComponent<MeshFilter>();
        if (mf != null) Object.DestroyImmediate(mf);

        Vector3 pos = t.position;
        if (!float.IsNaN(piso)) pos.y = piso;
        // el giro solo se pone la primera vez (los nuevos traen el suyo)
        Quaternion giro = yaVestido ? t.rotation
            : Quaternion.Euler(0f, GiroPorTipo.TryGetValue(item.ItemType, out float g) ? g : 0f, 0f);
        t.SetPositionAndRotation(pos, giro);
        t.localScale = Vector3.one;

        var vis = (GameObject)PrefabUtility.InstantiatePrefab(visual, t);
        vis.name = "Visual";
        vis.transform.localPosition = Vector3.zero;
        vis.transform.localRotation = Quaternion.identity;

        // Trigger con holgura: la llave mide 12 cm y hay que atinarle con la mira.
        Bounds b = BoundsLocal(t);
        var tam = new Vector3(Mathf.Max(b.size.x + 0.08f, 0.30f),
                              Mathf.Max(b.size.y + 0.08f, 0.20f),
                              Mathf.Max(b.size.z + 0.08f, 0.30f));
        var box = go.GetComponent<BoxCollider>();
        if (box == null) box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(b.center.x, tam.y / 2f - 0.01f, b.center.z);
        box.size = tam;

        // ItemPickup exige un Collider: primero existe la caja, luego se quita el primitivo
        foreach (var c in go.GetComponents<Collider>())
        {
            if (c == box) continue;
            Object.DestroyImmediate(c);
            if (c != null) c.enabled = false;   // si Unity no lo dejo borrar, que al menos no estorbe
        }
        return true;
    }

    /// <summary>
    /// El pickup de distractores daba "Tiza / lata" x3 (el item legado). Ahora son los tres
    /// objetos que se ven en el monton: libro, grapadora y taza.
    /// </summary>
    static void MontonDeLanzables(Scene s)
    {
        var libro = Item("Libro");
        var grapadora = Item("Grapadora");
        var taza = Item("Taza");
        if (libro == null || grapadora == null || taza == null) return;

        foreach (var r in s.GetRootGameObjects())
        {
            foreach (var p in r.GetComponentsInChildren<ItemPickup>(true))
            {
                if (p.name != "Pickup_Distractor") continue;
                var so = new SerializedObject(p);
                so.FindProperty("item").objectReferenceValue = libro;
                so.FindProperty("amount").intValue = 1;
                so.FindProperty("promptOverride").stringValue = "E — Recoger libro, grapadora y taza";
                var extra = so.FindProperty("extraItems");
                extra.arraySize = 2;
                extra.GetArrayElementAtIndex(0).FindPropertyRelative("item").objectReferenceValue = grapadora;
                extra.GetArrayElementAtIndex(0).FindPropertyRelative("count").intValue = 1;
                extra.GetArrayElementAtIndex(1).FindPropertyRelative("item").objectReferenceValue = taza;
                extra.GetArrayElementAtIndex(1).FindPropertyRelative("count").intValue = 1;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }

    /// <summary>
    /// Un pickup por cada lanzable nuevo. En Level_01 van en su lugar del pasillo; en los
    /// niveles de blockout, junto a los pickups que ya hay, donde quepan.
    /// </summary>
    static int PickupsNuevos(Scene s, bool esLevel01)
    {
        GameObject gameplay = null;
        var anclas = new List<Transform>();
        foreach (var r in s.GetRootGameObjects())
        {
            if (r.name == "Pasillo_Gameplay") gameplay = r;
            foreach (var p in r.GetComponentsInChildren<ItemPickup>(true))
            {
                // los pickups de siempre sirven de ancla; los nuevos no
                if (p.name.StartsWith("Pickup_") && !System.Array.Exists(NuevosLevel01, x => x.nombre == p.name))
                    anclas.Add(p.transform);
            }
        }

        int n = 0;
        for (int i = 0; i < NuevosLevel01.Length; i++)
        {
            var cfg = NuevosLevel01[i];
            var item = Item(cfg.lanzable);
            if (item == null) continue;

            GameObject go = null;
            foreach (var r in s.GetRootGameObjects())
            {
                var t = r.name == cfg.nombre ? r.transform : BuscarHijo(r.transform, cfg.nombre);
                if (t != null) { go = t.gameObject; break; }
            }

            Vector3 pos;
            if (esLevel01)
            {
                pos = new Vector3(cfg.x, 0.3f, 17.76f - cfg.d);
            }
            else
            {
                if (go != null) { n++; continue; }   // ya acomodado en una corrida anterior
                if (anclas.Count == 0) continue;
                if (!HuecoCerca(anclas[i % anclas.Count].position, i, out pos)) continue;
            }

            if (go == null)
            {
                go = new GameObject(cfg.nombre);
                if (gameplay != null) go.transform.SetParent(gameplay.transform, false);
                else SceneManager.MoveGameObjectToScene(go, s);
                go.AddComponent<BoxCollider>().isTrigger = true;
                var pk = go.AddComponent<ItemPickup>();
                var so = new SerializedObject(pk);
                so.FindProperty("item").objectReferenceValue = item;
                so.FindProperty("amount").intValue = 1;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, cfg.giro, 0f));
            // que VestirPickup no le cambie el giro
            if (go.transform.Find("Visual") == null)
                new GameObject("Visual").transform.SetParent(go.transform, false);
            n++;
        }
        Physics.SyncTransforms();
        return n;
    }

    static Transform BuscarHijo(Transform raiz, string nombre)
    {
        foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
            if (t.name == nombre) return t;
        return null;
    }

    /// <summary>Un lugar libre de 30 x 30 cm con piso, alrededor de un punto.</summary>
    static bool HuecoCerca(Vector3 centro, int semilla, out Vector3 pos)
    {
        for (int k = 0; k < 24; k++)
        {
            float a = (semilla * 97f + k * 47f) * Mathf.Deg2Rad;
            float r = 0.7f + 0.12f * k;
            Vector3 c = new Vector3(centro.x + r * Mathf.Cos(a), centro.y + 0.3f, centro.z + r * Mathf.Sin(a));
            float piso = Piso(c, null);
            if (float.IsNaN(piso)) continue;
            Vector3 caja = new Vector3(c.x, piso + 0.20f, c.z);
            if (Physics.CheckBox(caja, new Vector3(0.18f, 0.17f, 0.18f), Quaternion.identity, ~0,
                                 QueryTriggerInteraction.Ignore))
                continue;
            pos = new Vector3(c.x, piso + 0.3f, c.z);
            return true;
        }
        pos = default;
        return false;
    }

    static ItemDefinition Item(string lanzable)
    {
        return AssetDatabase.LoadAssetAtPath<ItemDefinition>($"{ItemDir}/Item_Lanzable_{lanzable}.asset");
    }

    /// <summary>Altura del piso bajo el punto (ignora triggers y al propio objeto). NaN si no hay.</summary>
    static float Piso(Vector3 p, Transform ignorar)
    {
        float y = float.NaN, mejor = float.MaxValue;
        foreach (var h in Physics.RaycastAll(p + Vector3.up * 0.3f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore))
        {
            if ((ignorar != null && h.collider.transform.IsChildOf(ignorar)) || h.distance >= mejor) continue;
            mejor = h.distance;
            y = h.point.y;
        }
        return y;
    }

    // --------------------------------------------- 6. inventario: objetos e iconos

    [MenuItem("Tools/TurnoNocturno/Props UTEZ/6 - Inventario: objetos, iconos y barra rápida")]
    public static void Inventario()
    {
        if (Application.isPlaying) { Debug.LogError("[Props] Sal de Play Mode primero."); return; }
        Carpeta(ItemDir);
        Carpeta(IconDir);

        var ui = TexturasUI();

        var fichas = new List<ItemDefinition>();
        var linterna = Ficha("Item_Linterna", "linterna", "Linterna", ItemType.Flashlight,
            "Linterna vieja de latón con la mica estrellada. Encendida delata dónde estás; apagada, no ves nada.",
            "Linterna", false, 1);
        fichas.Add(linterna);
        // las fichas que ya existian conservan su id: puertas, panel y dificultad los buscan por id
        fichas.Add(Ficha("Item_Battery_Small", null, "Batería", ItemType.Battery,
            "TERROR-D de 9 V, oxidada pero con carga. Recarga la linterna.", "Bateria", true, 5));
        fichas.Add(Ficha("Item_Key_Aula", null, null, ItemType.Key,
            "Llave de latón con la ficha A3. Abre las aulas del edificio D-4.", "LlaveAula", null, null));
        fichas.Add(Ficha("Item_Fuse_Industrial", null, null, ItemType.Fuse,
            "Fusible cerámico de 600 V y 100 A, envuelto en cinta negra deshilachada. Indispensable para " +
            "devolver la energía. No lo pierdas.", "Fusible", null, null));
        fichas.Add(Ficha("Item_Distractor_Chalk", null, null, ItemType.Distractor, null, "Lata", null, null));
        foreach (var l in Lanzables)
        {
            var proj = AssetDatabase.LoadAssetAtPath<GameObject>($"{GameDir}/Proj_{l.nombre}.prefab");
            fichas.Add(Ficha($"Item_Lanzable_{l.nombre}", "lanzable_" + l.nombre.ToLowerInvariant(), l.titulo,
                             ItemType.Distractor, l.texto, l.nombre, true, 5,
                             proj != null ? proj.GetComponent<DistractorProjectile>() : null));
        }
        AssetDatabase.SaveAssets();

        Iconos(fichas);
        ConfigurarPlayer(linterna, ui);
        Catalogos();
        AssetDatabase.SaveAssets();
        Debug.Log($"[Props] {fichas.Count} objetos con icono; inventario y barra rápida en el Player.");
    }

    static ItemDefinition Ficha(string archivo, string id, string nombre, ItemType tipo, string texto, string visual,
                                bool? apilable, int? max, DistractorProjectile proyectil = null)
    {
        string path = $"{ItemDir}/{archivo}.asset";
        var def = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
        if (def == null)
        {
            def = ScriptableObject.CreateInstance<ItemDefinition>();
            AssetDatabase.CreateAsset(def, path);
        }

        var so = new SerializedObject(def);
        if (id != null) so.FindProperty("id").stringValue = id;
        if (nombre != null) so.FindProperty("displayName").stringValue = nombre;
        so.FindProperty("itemType").enumValueIndex = (int)tipo;
        if (texto != null) so.FindProperty("description").stringValue = texto;
        if (apilable.HasValue) so.FindProperty("stackable").boolValue = apilable.Value;
        if (max.HasValue) so.FindProperty("maxStack").intValue = max.Value;
        so.FindProperty("projectile").objectReferenceValue = proyectil;

        var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{VisualDir}/{visual}.prefab");
        so.FindProperty("handModel").objectReferenceValue = pf;
        if (pf != null)
        {
            PoseEnMano(pf, out Vector3 pos, out Vector3 rot, out float escala);
            so.FindProperty("handPosition").vector3Value = pos;
            so.FindProperty("handEuler").vector3Value = rot;
            so.FindProperty("handScale").floatValue = escala;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(def);
        return def;
    }

    /// <summary>Abajo a la derecha, como la linterna. Lo plano se inclina para verle la cara.</summary>
    static void PoseEnMano(GameObject visual, out Vector3 pos, out Vector3 rot, out float escala)
    {
        var tmp = (GameObject)Object.Instantiate(visual);
        Bounds b = BoundsLocal(tmp.transform);
        Object.DestroyImmediate(tmp);
        float mayor = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        bool plano = b.size.y < 0.35f * Mathf.Max(b.size.x, b.size.z);
        // lo grande (teclado, libro) se achica: en la mano no cabe a 35 cm de la cara
        escala = Mathf.Min(1f, 0.22f / Mathf.Max(0.01f, mayor));
        rot = plano ? new Vector3(-58f, -18f, 6f) : new Vector3(12f, -32f, 0f);
        var punto = new Vector3(0.19f, -0.20f, 0.34f);
        pos = punto - Quaternion.Euler(rot) * (b.center * escala);
    }

    static void Iconos(List<ItemDefinition> fichas)
    {
        var ps = EditorSceneManager.NewPreviewScene();
        try
        {
            var camGo = new GameObject("CamIconos");
            SceneManager.MoveGameObjectToScene(camGo, ps);
            var cam = camGo.AddComponent<Camera>();
            cam.scene = ps;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = 20f;
            cam.nearClipPlane = 0.005f;
            cam.farClipPlane = 20f;
            LuzIcono(ps, new Vector3(48f, 150f, 0f), 1.6f, new Color(1f, 0.95f, 0.88f));
            LuzIcono(ps, new Vector3(18f, -115f, 0f), 0.75f, new Color(0.75f, 0.82f, 1f));
            LuzIcono(ps, new Vector3(-25f, 15f, 0f), 0.7f, Color.white);

            foreach (var def in fichas)
            {
                GameObject vis = def != null ? def.HandModel : null;
                if (vis == null) continue;
                var go = (GameObject)Object.Instantiate(vis);
                SceneManager.MoveGameObjectToScene(go, ps);
                Bounds b = BoundsLocal(go.transform);
                bool plano = b.size.y < 0.35f * Mathf.Max(b.size.x, b.size.z);
                float az = (def.ItemType == ItemType.Flashlight ? 70f : 28f) * Mathf.Deg2Rad;
                float el = (plano ? 58f : 24f) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el));
                float d = b.extents.magnitude / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.02f;
                cam.transform.SetPositionAndRotation(b.center + dir * d, Quaternion.LookRotation(-dir));

                Texture2D tex = RenderTransparente(cam, 256);
                string path = $"{IconDir}/Icono_{def.Id}.png";
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(go);

                var icono = ImportarUI(path, 256);
                var so = new SerializedObject(def);
                so.FindProperty("icon").objectReferenceValue = icono;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(def);
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(ps);
        }
    }

    static void LuzIcono(Scene ps, Vector3 euler, float intensidad, Color color)
    {
        var go = new GameObject("LuzIcono");
        SceneManager.MoveGameObjectToScene(go, ps);
        var l = go.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = intensidad;
        l.color = color;
        go.transform.rotation = Quaternion.Euler(euler);
    }

    /// <summary>Dos pasadas (fondo negro y blanco): de la diferencia sale la transparencia.</summary>
    static Texture2D RenderTransparente(Camera cam, int tam)
    {
        var rt = new RenderTexture(tam, tam, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        cam.targetTexture = rt;
        cam.backgroundColor = Color.black;
        cam.Render();
        Color[] negro = Leer(rt, tam);
        cam.backgroundColor = Color.white;
        cam.Render();
        Color[] blanco = Leer(rt, tam);
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);

        var px = new Color[negro.Length];
        for (int i = 0; i < px.Length; i++)
        {
            float a = 1f - ((blanco[i].r - negro[i].r) + (blanco[i].g - negro[i].g) + (blanco[i].b - negro[i].b)) / 3f;
            a = Mathf.Clamp01(a);
            px[i] = a > 0.002f
                ? new Color(Mathf.Clamp01(negro[i].r / a), Mathf.Clamp01(negro[i].g / a), Mathf.Clamp01(negro[i].b / a), a)
                : Color.clear;
        }
        var tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    static Color[] Leer(RenderTexture rt, int tam)
    {
        var previo = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, tam, tam), 0, 0);
        tex.Apply();
        RenderTexture.active = previo;
        Color[] px = tex.GetPixels();
        Object.DestroyImmediate(tex);
        return px;
    }

    struct TexturasInventario
    {
        public Texture2D lugar, elegido, panel, mano, vineta;
    }

    static TexturasInventario TexturasUI()
    {
        Carpeta(UiDir);
        return new TexturasInventario
        {
            lugar = GuardarUI(InventarioTexturas.Lugar(128, false), "UI_Lugar"),
            elegido = GuardarUI(InventarioTexturas.Lugar(128, true), "UI_LugarElegido"),
            panel = GuardarUI(InventarioTexturas.Panel(512), "UI_Panel"),
            mano = GuardarUI(InventarioTexturas.Mano(256), "UI_Mano"),
            vineta = GuardarUI(InventarioTexturas.Vineta(256), "UI_Vineta"),
        };
    }

    static Texture2D GuardarUI(Texture2D tex, string nombre)
    {
        string path = $"{UiDir}/{nombre}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        return ImportarUI(path, 512);
    }

    static Texture2D ImportarUI(string path, int max)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Default;
        ti.sRGBTexture = true;
        ti.alphaSource = TextureImporterAlphaSource.FromInput;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.filterMode = FilterMode.Bilinear;
        ti.maxTextureSize = max;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void ConfigurarPlayer(ItemDefinition linterna, TexturasInventario ui)
    {
        var inicio = new List<(ItemDefinition item, int n)> { (linterna, 1) };
        if (Item("Piedra") != null) inicio.Add((Item("Piedra"), 3));
        if (Item("Lata") != null) inicio.Add((Item("Lata"), 2));

        var root = PrefabUtility.LoadPrefabContents(PlayerPath);
        try
        {
            var so = new SerializedObject(root.GetComponent<Inventory>());
            var lista = so.FindProperty("startingItems");
            lista.arraySize = inicio.Count;
            for (int i = 0; i < inicio.Count; i++)
            {
                var e = lista.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("item").objectReferenceValue = inicio[i].item;
                e.FindPropertyRelative("count").intValue = inicio[i].n;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            if (root.GetComponent<QuickBar>() == null)
                root.AddComponent<QuickBar>();
            // (desde la ronda 5 la barra y el inventario son sencillos, sin texturas: cuadros con
            // borde fino e iconos de línea que InventarioUI dibuja al empezar)
            if (root.GetComponent<InventarioUI>() == null)
                root.AddComponent<InventarioUI>();

            // las 3 piedras y 2 latas con que empieza sustituyen a los 5 tiros libres de antes
            var st = new SerializedObject(root.GetComponent<DistractorThrower>());
            st.FindProperty("freeThrows").intValue = 0;
            st.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Guardado y paso de nivel restauran por catálogo: tiene que traer todos los objetos.</summary>
    static void Catalogos()
    {
        if (!EscenasGuardadas()) return;
        var todos = AssetDatabase.FindAssets("t:ItemDefinition", new[] { ItemDir })
            .Select(g => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(d => d != null)
            .OrderBy(d => d.name)
            .ToArray();
        string activa = SceneManager.GetActiveScene().path;

        foreach (string nivel in Niveles)
        {
            if (!File.Exists(nivel)) continue;
            var s = EditorSceneManager.OpenScene(nivel, OpenSceneMode.Single);
            int n = 0;
            foreach (var r in s.GetRootGameObjects())
            {
                foreach (var b in r.GetComponentsInChildren<LevelBootstrap>(true)) { AsignarLista(b, "itemCatalog", todos); n++; }
                foreach (var t in r.GetComponentsInChildren<CheckpointTerminal>(true)) { AsignarLista(t, "itemCatalog", todos); n++; }
            }
            EditorSceneManager.MarkSceneDirty(s);
            EditorSceneManager.SaveScene(s);
            Debug.Log($"[Props] {Path.GetFileNameWithoutExtension(nivel)}: catálogo de {todos.Length} objetos en {n} componentes.");
        }

        Reabrir(activa);
    }

    static void AsignarLista(Object o, string campo, Object[] lista)
    {
        var so = new SerializedObject(o);
        var p = so.FindProperty(campo);
        p.arraySize = lista.Length;
        for (int i = 0; i < lista.Length; i++)
            p.GetArrayElementAtIndex(i).objectReferenceValue = lista[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------- 7. punto de guardado

    /// <summary>Level_01: contra el muro -X, a 1.4 m del arranque, mirando al pasillo.</summary>
    static readonly Vector3 MesaLevel01 = new(-1.45f, 0.30f, 12.90f);

    [MenuItem("Tools/TurnoNocturno/Props UTEZ/7 - Punto de guardado (grabadora)")]
    public static void PuntoGuardado()
    {
        if (Application.isPlaying) { Debug.LogError("[Props] Sal de Play Mode primero."); return; }
        var pf = CrearPuntoGuardado();
        if (pf == null) { Debug.LogError("[Props] Faltan los visuales de la grabadora: corre el paso 1."); return; }
        if (!EscenasGuardadas()) return;
        string activa = SceneManager.GetActiveScene().path;

        foreach (string nivel in Niveles)
        {
            if (!File.Exists(nivel)) continue;
            var s = EditorSceneManager.OpenScene(nivel, OpenSceneMode.Single);
            Physics.SyncTransforms();
            int n = 0;
            foreach (var r in s.GetRootGameObjects())
            {
                foreach (var t in r.GetComponentsInChildren<CheckpointTerminal>(true))
                {
                    // antes era un cubo encimado en la banca de la entrada
                    if (nivel == Level01 && t.name == "Checkpoint_PC")
                        t.transform.SetPositionAndRotation(MesaLevel01, Quaternion.LookRotation(Vector3.right));
                    VestirTerminal(t, pf);
                    n++;
                }
            }
            EditorSceneManager.MarkSceneDirty(s);
            EditorSceneManager.SaveScene(s);
            Debug.Log($"[Props] {Path.GetFileNameWithoutExtension(nivel)}: {n} puntos de guardado con la grabadora.");
        }

        Reabrir(activa);
    }

    static GameObject VisualProp(string nombre) =>
        AssetDatabase.LoadAssetAtPath<GameObject>($"{VisualDir}/{nombre}.prefab");

    static GameObject Instanciar(GameObject pf, Transform padre, Vector3 pos, float giro, string nombre)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, padre);
        go.name = nombre;
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, giro, 0f);
        return go;
    }

    /// <summary>
    /// Mesita + grabadora (con sus carretes, que giran al grabar) + papeles + luz cálida.
    /// Los carretes van en el eje de la grabadora: Blender (+-0.078, -0.0897, 0.292).
    /// </summary>
    static GameObject CrearPuntoGuardado()
    {
        var mesa = VisualProp("Mesita");
        var grabadora = VisualProp("Grabadora");
        var carrete = VisualProp("Carrete");
        var papeles = VisualProp("Papeles");
        if (mesa == null || grabadora == null || carrete == null) return null;

        var root = new GameObject("PuntoGuardado");
        Instanciar(mesa, root.transform, Vector3.zero, 0f, "Mesita");
        var g = Instanciar(grabadora, root.transform, new Vector3(0.05f, 0.74f, 0.03f), -9f, "Grabadora");
        var ejes = new GameObject("Carretes").transform;
        ejes.SetParent(g.transform, false);
        var izq = Instanciar(carrete, ejes, new Vector3(0.078f, 0.292f, 0.0897f), 0f, "CarreteIzq");
        izq.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
        var der = Instanciar(carrete, ejes, new Vector3(-0.078f, 0.292f, 0.0897f), 0f, "CarreteDer");
        der.transform.localRotation = Quaternion.Euler(0f, 0f, 70f);
        if (papeles != null)
            Instanciar(papeles, root.transform, new Vector3(-0.19f, 0.741f, -0.01f), 16f, "Papeles");

        var luz = new GameObject("LuzCalida");
        luz.transform.SetParent(g.transform, false);
        luz.transform.localPosition = new Vector3(0f, 0.28f, 0.40f);
        var l = luz.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.66f, 0.36f);
        l.intensity = 1.3f;
        l.range = 3.2f;
        l.shadows = LightShadows.None;

        // el zumbido bajito suena siempre (ayuda a encontrarla a oscuras); el motor, solo
        // mientras graba (lo prende CheckpointTerminal)
        Fuente(g.transform, "Zumbido", Clip("Grabadora_Zumbido"), 0.10f, true, true, 7f);
        Fuente(g.transform, "Motor", Clip("Grabadora_Motor"), 0.45f, true, false, 15f);

        var pf = PrefabUtility.SaveAsPrefabAsset(root, $"{VisualDir}/PuntoGuardado.prefab");
        Object.DestroyImmediate(root);
        return pf;
    }

    static void VestirTerminal(CheckpointTerminal t, GameObject pf)
    {
        GameObject go = t.gameObject;
        Transform tr = go.transform;
        var previo = tr.Find("Visual");
        if (previo != null) Object.DestroyImmediate(previo.gameObject);

        float piso = Piso(tr.position, tr);
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) Object.DestroyImmediate(mr);
        var mf = go.GetComponent<MeshFilter>();
        if (mf != null) Object.DestroyImmediate(mf);
        Vector3 pos = tr.position;
        if (!float.IsNaN(piso)) pos.y = piso;
        tr.position = pos;
        tr.localScale = Vector3.one;

        var vis = (GameObject)PrefabUtility.InstantiatePrefab(pf, tr);
        vis.name = "Visual";
        vis.transform.localPosition = Vector3.zero;
        vis.transform.localRotation = Quaternion.identity;

        // solida (la mesita estorba de verdad); el rayo del Interactor la encuentra igual
        Bounds b = BoundsLocal(tr);
        var box = go.GetComponent<BoxCollider>();
        if (box == null) box = go.AddComponent<BoxCollider>();
        box.isTrigger = false;
        box.center = b.center;
        box.size = b.size;
        foreach (var c in go.GetComponents<Collider>())
            if (c != box) Object.DestroyImmediate(c);

        var carretes = vis.GetComponentsInChildren<Transform>(true)
                          .Where(x => x.name == "CarreteIzq" || x.name == "CarreteDer").ToArray();
        var luz = vis.GetComponentInChildren<Light>(true);
        Renderer brillo = vis.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name.Contains("GrabadoraLuz"));

        AudioSource motor = null;
        foreach (var src in vis.GetComponentsInChildren<AudioSource>(true))
            if (src.name == "Motor") motor = src;

        var so = new SerializedObject(t);
        so.FindProperty("motor").objectReferenceValue = motor;
        so.FindProperty("inicio").objectReferenceValue = Clip("Grabadora_Inicio");
        so.FindProperty("fin").objectReferenceValue = Clip("Grabadora_Fin");
        so.FindProperty("prompt").stringValue = "E — Grabar en la cinta (guardar)";
        so.FindProperty("savedMessage").stringValue = "Progreso grabado en la cinta.";
        var arr = so.FindProperty("reels");
        arr.arraySize = carretes.Length;
        for (int i = 0; i < carretes.Length; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = carretes[i];
        so.FindProperty("warmLight").objectReferenceValue = luz;
        so.FindProperty("glowRenderer").objectReferenceValue = brillo;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------------------------------------------------- 9. sonidos (WAV sintetizados)

    [MenuItem("Tools/TurnoNocturno/Props UTEZ/9 - Sonidos (impactos y grabadora)")]
    public static void Sonidos()
    {
        if (!Directory.Exists(AudioDir))
        {
            Debug.LogError($"[Props] Falta {AudioDir}: corre 05-arte/audio/sintetizar.py primero.");
            return;
        }

        int n = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioDir }))
        {
            ImportarAudio(AssetDatabase.GUIDToAssetPath(guid));
            n++;
        }

        int m = 0;
        foreach (var l in Lanzables)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{GameDir}/Proj_{l.nombre}.prefab");
            if (pf == null) continue;
            string familia = SonidoPorLanzable.TryGetValue(l.nombre, out string f) ? f : "Piedra";
            if (AsignarClips(pf, ClipsDe(familia))) m++;
        }
        // el proyectil viejo (la esfera naranja del sandbox) suena a piedra
        var viejo = AssetDatabase.LoadAssetAtPath<GameObject>($"{GameDir}/DistractorProjectile.prefab");
        if (viejo != null && AsignarClips(viejo, ClipsDe("Piedra"))) m++;

        AssetDatabase.SaveAssets();
        Debug.Log($"[Props] {n} sonidos importados; {m} lanzables con su golpe.");

        // el punto de guardado se rehace para que traiga sus fuentes de audio
        PuntoGuardado();

        // desde la ronda 7 los golpes y el botón de la grabadora son grabaciones (Kenney y
        // Mixkit): si ya están, van encima de los sintetizados
        if (Directory.Exists("Assets/_Project/Audio/Impactos"))
            Dev_SetupSonidos.Armar();
    }

    static bool AsignarClips(GameObject prefab, AudioClip[] clips)
    {
        var dp = prefab.GetComponent<DistractorProjectile>();
        if (dp == null || clips.Length == 0) return false;
        var so = new SerializedObject(dp);
        var arr = so.FindProperty("impactClips");
        arr.arraySize = clips.Length;
        for (int i = 0; i < clips.Length; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(prefab);
        return true;
    }

    static AudioClip[] ClipsDe(string familia)
    {
        var lista = new List<AudioClip>();
        for (int i = 1; i <= 4; i++)
        {
            var c = Clip($"Impacto_{familia}_{i}");
            if (c != null) lista.Add(c);
        }
        return lista.ToArray();
    }

    static AudioClip Clip(string nombre) =>
        AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}/{nombre}.wav");

    /// <summary>Clips cortos: PCM y en memoria, que no haya latencia al golpear.</summary>
    static void ImportarAudio(string path)
    {
        var ai = AssetImporter.GetAtPath(path) as AudioImporter;
        if (ai == null) return;
        var ajustes = ai.defaultSampleSettings;
        ajustes.loadType = AudioClipLoadType.DecompressOnLoad;
        ajustes.compressionFormat = AudioCompressionFormat.PCM;
        ajustes.preloadAudioData = true;
        ai.defaultSampleSettings = ajustes;
        ai.forceToMono = true;
        ai.loadInBackground = false;
        ai.SaveAndReimport();
    }

    static AudioSource Fuente(Transform padre, string nombre, AudioClip clip, float volumen, bool loop,
                              bool autoPlay, float maxDist)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = new Vector3(0f, 0.20f, 0f);
        var src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.volume = volumen;
        src.loop = loop;
        src.playOnAwake = autoPlay;
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Logarithmic;
        src.minDistance = 0.8f;
        src.maxDistance = maxDist;
        src.dopplerLevel = 0f;
        return src;
    }

    // ------------------------------------------- 8. catalogo para la documentacion

    const string CatalogoDir = @"C:\Users\oscar\Documents\Documentacion juego\05-arte\catalogo";

    /// <summary>
    /// Una miniatura por prefab visual (props, aulas y pasillo) para
    /// `Documentacion juego/05-arte/CATALOGO-OBJETOS.md`: asi se puede pedir un objeto por su
    /// nombre sin describirlo.
    /// </summary>
    [MenuItem("Tools/TurnoNocturno/Props UTEZ/8 - Catálogo: miniaturas de los objetos")]
    public static void CatalogoMiniaturas()
    {
        string[] carpetas = { VisualDir, "Assets/_Project/Art/Prefabs/AulasUTEZ",
                              "Assets/_Project/Art/Prefabs/PasilloUTEZ",
                              "Assets/_Project/Art/Prefabs/Personaje",
                              "Assets/_Project/Art/Prefabs/Personajes" };
        Directory.CreateDirectory(CatalogoDir);
        var ps = EditorSceneManager.NewPreviewScene();
        int n = 0;
        try
        {
            var camGo = new GameObject("CamCatalogo");
            SceneManager.MoveGameObjectToScene(camGo, ps);
            var cam = camGo.AddComponent<Camera>();
            cam.scene = ps;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = 22f;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 200f;
            LuzIcono(ps, new Vector3(48f, 150f, 0f), 1.55f, new Color(1f, 0.95f, 0.88f));
            LuzIcono(ps, new Vector3(18f, -115f, 0f), 0.75f, new Color(0.75f, 0.82f, 1f));
            LuzIcono(ps, new Vector3(-25f, 15f, 0f), 0.70f, Color.white);

            foreach (string carpeta in carpetas)
            {
                string grupo = Path.GetFileName(carpeta);
                foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { carpeta }))
                {
                    var pf = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                    if (pf == null) continue;
                    var go = (GameObject)Object.Instantiate(pf);
                    SceneManager.MoveGameObjectToScene(go, ps);
                    var rs = go.GetComponentsInChildren<Renderer>(true);
                    if (rs.Length == 0) { Object.DestroyImmediate(go); continue; }
                    Bounds b = rs[0].bounds;
                    foreach (var r in rs) b.Encapsulate(r.bounds);
                    bool plano = b.size.y < 0.3f * Mathf.Max(b.size.x, b.size.z);
                    float el = (plano ? 42f : 22f) * Mathf.Deg2Rad;
                    float az = 32f * Mathf.Deg2Rad;
                    var dir = new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el));
                    float d = b.extents.magnitude / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.04f;
                    cam.transform.SetPositionAndRotation(b.center + dir * d, Quaternion.LookRotation(-dir));
                    Texture2D tex = RenderTransparente(cam, 320);
                    File.WriteAllBytes(Path.Combine(CatalogoDir, grupo + "_" + pf.name + ".png"), tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                    Object.DestroyImmediate(go);
                    n++;
                }
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(ps);
        }
        Debug.Log($"[Props] {n} miniaturas en {CatalogoDir} (ver 05-arte/CATALOGO-OBJETOS.md).");
    }

    // ------------------------------------------------------------------- todo

    [MenuItem("Tools/TurnoNocturno/Props UTEZ/Todo (1 a 9)")]
    public static void Todo()
    {
        if (Application.isPlaying) { Debug.LogError("[Props] Sal de Play Mode primero."); return; }
        if (!EscenasGuardadas()) return;

        CrearMaterialesYVisuales();
        CrearLanzables();
        Inventario();          // los items necesitan los lanzables; los pickups, los items
        LinternaEnMano();
        Sonidos();             // incluye el paso 7 (rehace el punto de guardado con su audio)
        Casilleros();          // hornea el NavMesh de Level_01 ya con la mesita puesta
        PickupsEnNiveles();
    }

    // ------------------------------------------------------------------ utiles

    /// <summary>Caja que envuelve las mallas de los hijos, en el espacio de 'root'.</summary>
    static Bounds BoundsLocal(Transform root)
    {
        bool hay = false;
        Bounds b = default;
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            Bounds mb = mf.sharedMesh.bounds;
            Matrix4x4 m = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                var esquina = new Vector3((i & 1) == 0 ? mb.min.x : mb.max.x,
                                          (i & 2) == 0 ? mb.min.y : mb.max.y,
                                          (i & 4) == 0 ? mb.min.z : mb.max.z);
                Vector3 q = m.MultiplyPoint3x4(esquina);
                if (!hay) { b = new Bounds(q, Vector3.zero); hay = true; }
                else b.Encapsulate(q);
            }
        }
        return b;
    }

    static bool EscenasGuardadas()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var s = SceneManager.GetSceneAt(i);
            if (s.isDirty)
            {
                Debug.LogError($"[Props] '{s.name}' tiene cambios sin guardar. Guardala (o descartala) y vuelve a correr.");
                return false;
            }
        }
        return true;
    }

    static void Reabrir(string ruta)
    {
        if (!string.IsNullOrEmpty(ruta) && SceneManager.GetActiveScene().path != ruta)
            EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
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
}
#endif
