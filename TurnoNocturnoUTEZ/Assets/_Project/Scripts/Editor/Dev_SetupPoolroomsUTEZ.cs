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

/// <summary>
/// Tools/TurnoNocturno/Poolrooms UTEZ/*
/// Construye el complejo no-lineal de 6 alas de las Poolrooms UTEZ (68 x 76 m) con:
///   - 15 piezas arquitectónicas modulares horneadas en Blender (arcos, ventanas, puentes,
///     escalones sumergidos, tragaluces, toboganes, columnas, agua).
///   - Jefe Araña Gigante (PoolSpiderBoss) que camina exclusivamente por suelo seco, paredes y techo
///     (jamás entra al agua).
///   - 3 Válvulas Hidráulicas (PoolValve) repartidas en las alas Oeste, Este y Santuario Norte
///     que desbloquean la esclusa del Fusible Industrial y la salida Norte.
/// </summary>
public static class Dev_SetupPoolroomsUTEZ
{
    const string ModelDir   = "Assets/_Project/Art/Models/PoolroomsUTEZ";
    const string TexDir     = "Assets/_Project/Art/Textures/PoolroomsUTEZ";
    const string MatDir     = "Assets/_Project/Art/Materials/PoolroomsUTEZ";
    const string PrefabDir  = "Assets/_Project/Art/Prefabs/PoolroomsUTEZ";
    const string LayoutPath = ModelDir + "/layout_poolrooms.json";
    const string RootName   = "Poolrooms_UTEZ";

    const string Level01Path        = "Assets/_Project/Scenes/Level_01.unity";
    const string Level03Path        = "Assets/_Project/Scenes/Level_03.unity";
    const string LevelPoolroomsPath = "Assets/_Project/Scenes/Level_Poolrooms.unity";

    // Piezas con huecos, arcos, rampas o curvas que requieren MeshCollider exacto
    static readonly HashSet<string> MallaCollider = new()
    {
        "PoolStairs",
        "PoolWallArch",
        "PoolWallWindow",
        "PoolBridge",
        "PoolSlideTube",
    };

    // pieza -> (textura base en TexDir, lleva collider, emision HDR)
    static readonly Dictionary<string, (string tex, bool col, float emi)> Piezas = new()
    {
        { "PoolFloor",       ("BK_PoolTileCyan",   true,  0f)   },
        { "PoolWalkway",     ("BK_PoolTileWhite",  true,  0f)   },
        { "PoolBridge",      ("BK_PoolTileWhite",  true,  0f)   },
        { "PoolStepEdge",    ("BK_PoolTileCyan",   true,  0f)   },
        { "PoolStairs",      ("BK_PoolTileWhite",  true,  0f)   },
        { "PoolWall",        ("BK_PoolTileWhite",  true,  0f)   },
        { "PoolWallArch",    ("BK_PoolTileWhite",  true,  0f)   },
        { "PoolWallWindow",  ("BK_PoolTileWhite",  true,  0f)   },
        { "PoolPillar",      ("BK_PoolTileWhite",  true,  0f)   },
        { "PoolPillarRound", ("BK_PoolTileCyan",   true,  0f)   },
        { "PoolCeil",        ("BK_PoolTileWhite",  true,  0f)   },
        { "PoolSkylight",    ("BK_PoolSkylight",   true,  3.2f) },
        { "PoolLadder",      ("BK_PoolLadder",     true,  0f)   },
        { "PoolSlideTube",   ("BK_PoolTileCyan",   true,  0f)   },
        { "PoolWater",       (null,                false, 0f)   },
    };

    [Serializable] class Inst   { public string pieza; public string nombre; public float[] pos; public float[] rot_deg; public float[] escala; }
    [Serializable] class Luz    { public string nombre; public string tipo; public float[] pos; public float[] rot_deg; public float[] color; public float watts_blender; public float[] tam_m; }
    [Serializable] class Celda  { public int ix; public int iy; public float x; public float y; public string tipo; public bool seco; }
    [Serializable] class Layout { public Inst[] instancias; public Luz[] luces; public Celda[] celdas; }

    // ---------------------------------------------------------------- 1. Materiales y Prefabs

    [MenuItem("Tools/TurnoNocturno/Poolrooms UTEZ/1 - Crear materiales y prefabs")]
    public static void CrearMaterialesYPrefabs()
    {
        ReimportarModelos();
        AsegurarCarpeta(MatDir);
        AsegurarCarpeta(PrefabDir);

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            Debug.LogError("[PoolroomsUTEZ] No se encontró el shader Universal Render Pipeline/Lit.");
            return;
        }

        // 1. Materiales de azulejos, tragaluz y metal
        var matsPorTex = new Dictionary<string, Material>();
        string[] texBases = { "BK_PoolTileWhite", "BK_PoolTileCyan", "BK_PoolSkylight", "BK_PoolLadder" };
        foreach (string tb in texBases)
        {
            float emi = tb == "BK_PoolSkylight" ? 1.8f : 0f;
            matsPorTex[tb] = CrearMatTexturizado(shader, tb, emi);
        }

        // 2. Material de agua cristalina turquesa
        Material matWater = CrearMatAgua(shader);

        // 3. Materiales del Jefe Araña y de las Válvulas
        Material matChitin   = CrearMatSolido(shader, "Mat_Spider_Chitin", new Color(0.06f, 0.05f, 0.07f, 1f), 0.35f, 0.82f, Color.black);
        Material matEyes     = CrearMatSolido(shader, "Mat_Spider_Eyes",   new Color(0.95f, 0.08f, 0.05f, 1f), 0.10f, 0.90f, new Color(1.0f, 0.10f, 0.06f) * 5.5f);
        Material matValveRed = CrearMatSolido(shader, "Mat_Valve_Red",     new Color(0.78f, 0.11f, 0.09f, 1f), 0.45f, 0.68f, Color.black);

        // 4. Prefabs arquitectónicos modulares (15 piezas)
        int creados = 0;
        foreach (var (pieza, cfg) in Piezas)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelDir}/SM_{pieza}.fbx");
            if (src == null)
            {
                Debug.LogWarning($"[PoolroomsUTEZ] Falta {ModelDir}/SM_{pieza}.fbx");
                continue;
            }
            Material mat = cfg.tex != null ? matsPorTex[cfg.tex] : matWater;
            CrearPrefabPieza(pieza, src, mat, cfg.col);
            creados++;
        }

        // 5. Prefab del Jefe Araña (SM_PoolSpider.fbx)
        CrearPrefabArana(matChitin, matEyes);

        // 6. Prefab de Válvula Hidráulica (SM_PoolValve.fbx)
        CrearPrefabValvula(matsPorTex["BK_PoolLadder"], matValveRed);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[PoolroomsUTEZ] {creados} prefabs arquitectónicos + PoolSpider.prefab + PoolValve.prefab listos en {PrefabDir}.");
    }

    static void ReimportarModelos()
    {
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { ModelDir });
        foreach (string g in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (AssetImporter.GetAtPath(p) is not ModelImporter mi) continue;

            mi.useFileScale = true;
            mi.globalScale = 1f;
            mi.bakeAxisConversion = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importNormals = ModelImporterNormals.Import;
            mi.importTangents = ModelImporterTangents.CalculateMikk;
            mi.generateSecondaryUV = false;
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.addCollider = false;
            mi.SaveAndReimport();
        }
    }

    static Material CrearMatTexturizado(Shader shader, string texBase, float emisionHdr)
    {
        string matName = texBase.Replace("BK_", "Mat_");
        string path = $"{MatDir}/{matName}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader) { name = matName };
            AssetDatabase.CreateAsset(m, path);
        }
        else m.shader = shader;

        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", texBase.Contains("Tile") ? 0.54f : 0.65f);
        m.SetFloat("_Metallic", texBase.Contains("Ladder") ? 0.85f : 0.0f);
        m.enableInstancing = true;

        SetTex(m, "_BaseMap", texBase, "BaseColor", null);
        if (SetTex(m, "_BumpMap", texBase, "Normal", "_NORMALMAP"))
            m.SetFloat("_BumpScale", 1.0f);

        if (emisionHdr > 0f && SetTex(m, "_EmissionMap", texBase, "Emission", "_EMISSION"))
        {
            m.SetColor("_EmissionColor", Color.white * emisionHdr);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
        }

        EditorUtility.SetDirty(m);
        return m;
    }

    static Material CrearMatSolido(Shader shader, string nombre, Color baseCol, float metal, float smooth, Color emissionHdr)
    {
        string path = $"{MatDir}/{nombre}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader) { name = nombre };
            AssetDatabase.CreateAsset(m, path);
        }
        else m.shader = shader;

        m.SetColor("_BaseColor", baseCol);
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Smoothness", smooth);
        m.enableInstancing = true;

        if (emissionHdr.maxColorComponent > 0.01f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emissionHdr);
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
        }

        EditorUtility.SetDirty(m);
        return m;
    }

    static Material CrearMatAgua(Shader shader)
    {
        string path = $"{MatDir}/Mat_PoolWater.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader) { name = "Mat_PoolWater" };
            AssetDatabase.CreateAsset(m, path);
        }
        else m.shader = shader;

        // Agua turquesa translúcida y brillante estilo Poolrooms
        m.SetColor("_BaseColor", new Color(0.18f, 0.82f, 0.88f, 0.44f));
        m.SetFloat("_Smoothness", 0.96f);
        m.SetFloat("_Metallic", 0.05f);
        m.SetFloat("_Surface", 1f); // Transparent
        m.SetFloat("_Blend", 0f);
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.enableInstancing = true;

        EditorUtility.SetDirty(m);
        return m;
    }

    static bool SetTex(Material m, string prop, string texBase, string sufijo, string keyword)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{texBase}_{sufijo}.png");
        if (t == null) return false;
        m.SetTexture(prop, t);
        if (keyword != null) m.EnableKeyword(keyword);
        return true;
    }

    static void CrearPrefabPieza(string pieza, GameObject fbxAsset, Material mat, bool conCollider)
    {
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.name = "Visual";

        // No pisar la rotacion (-90,0,0) ni la escala (100,100,100) del root importado del FBX
        var go = new GameObject(pieza);
        inst.transform.SetParent(go.transform, worldPositionStays: false);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
        {
            var slots = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
            for (int k = 0; k < slots.Length; k++) slots[k] = mat;
            r.sharedMaterials = slots;
            if (pieza == "PoolWater")
                r.shadowCastingMode = ShadowCastingMode.Off;
        }

        if (conCollider)
        {
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.GetComponent<Collider>() != null) continue;
                if (MallaCollider.Contains(pieza))
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
                else
                {
                    mf.gameObject.AddComponent<BoxCollider>();
                }
            }
        }

        PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/{pieza}.prefab");
        UnityEngine.Object.DestroyImmediate(go);
    }

    static void CrearPrefabArana(Material matChitin, Material matEyes)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelDir}/SM_PoolSpider.fbx");
        if (src == null)
        {
            Debug.LogWarning("[PoolroomsUTEZ] No se encontró SM_PoolSpider.fbx.");
            return;
        }

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.name = "Visual";

        var go = new GameObject("PoolSpider");
        inst.transform.SetParent(go.transform, worldPositionStays: false);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.sharedMaterials.Length >= 2)
                r.sharedMaterials = new[] { matChitin, matEyes };
            else
                r.sharedMaterial = matChitin;
        }

        PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/PoolSpider.prefab");
        UnityEngine.Object.DestroyImmediate(go);
    }

    static void CrearPrefabValvula(Material matMetal, Material matWheelRed)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelDir}/SM_PoolValve.fbx");
        if (src == null)
        {
            Debug.LogWarning("[PoolroomsUTEZ] No se encontró SM_PoolValve.fbx.");
            return;
        }

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.name = "Visual";

        var go = new GameObject("PoolValve");
        inst.transform.SetParent(go.transform, worldPositionStays: false);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
        {
            bool esVolante = r.gameObject.name.Contains("Wheel");
            r.sharedMaterial = esVolante ? matWheelRed : matMetal;
        }

        PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/PoolValve.prefab");
        UnityEngine.Object.DestroyImmediate(go);
    }

    // ---------------------------------------------------------------- 2. Construir Escena Level_Poolrooms

    [MenuItem("Tools/TurnoNocturno/Poolrooms UTEZ/2 - Construir nivel Level_Poolrooms (con Jefe Arana)")]
    public static void ConstruirPoolrooms()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[PoolroomsUTEZ] Sal de Play Mode primero.");
            return;
        }
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            if (SceneManager.GetSceneAt(i).isDirty)
            {
                EditorSceneManager.SaveScene(SceneManager.GetSceneAt(i));
            }
        }

        if (!File.Exists(LayoutPath))
        {
            Debug.LogError($"[PoolroomsUTEZ] No existe {LayoutPath}. Corre primero el script de Blender 01_poolrooms.py.");
            return;
        }

        if (!Dev_SetupPasilloUTEZ.DetectarEjes())
            return;

        // Abrir Level_01 antes de copiar para no sobrescribir una escena abierta en memoria
        if (SceneManager.GetActiveScene().path == LevelPoolroomsPath)
            EditorSceneManager.OpenScene(Level01Path, OpenSceneMode.Single);

        // Copiamos Level_01 -> Level_Poolrooms para heredar Player, HUD, Audio y sistemas intactos
        File.Copy(Level01Path, LevelPoolroomsPath, overwrite: true);
        AssetDatabase.ImportAsset(LevelPoolroomsPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

        RegistrarEnBuildSettings(LevelPoolroomsPath);

        Scene s = EditorSceneManager.OpenScene(LevelPoolroomsPath, OpenSceneMode.Single);
        LimpiarEscenaBase(s);

        Layout layout = JsonUtility.FromJson<Layout>(File.ReadAllText(LayoutPath));
        if (layout?.instancias == null || layout.instancias.Length == 0)
        {
            Debug.LogError("[PoolroomsUTEZ] layout_poolrooms.json vacío o ilegible.");
            return;
        }

        // 1. Instanciar arquitectura modular de las 6 alas (980 piezas + 23 luces)
        InstanciarArquitectura(layout, out List<Vector2> puntosMuro);

        // 2. Extraer centros de celdas secas (para la IA de la Araña Jefe)
        var celdasSecas = new List<Vector2>();
        if (layout.celdas != null)
        {
            foreach (Celda c in layout.celdas)
            {
                if (!c.seco) continue;
                Vector3 upos = Dev_SetupPasilloUTEZ.Pos(new[] { c.x, c.y, 0f });
                celdasSecas.Add(new Vector2(upos.x, upos.z));
            }
        }

        // 3. Configurar Gameplay: Jugador, Esclusa del Fusible, 3 Válvulas, Araña Jefe, Lockers y Salida
        ConfigurarGameplayPoolrooms(s, celdasSecas, puntosMuro);

        // 4. Ambiente oscuro con áreas iluminadas bajo tragaluces y sombras reales
        ConfigurarAmbientePoolrooms(s);

        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);

        // Colocar la cámara del Scene View dentro de la Gran Rotonda para ver el interior de inmediato
        if (SceneView.lastActiveSceneView != null)
        {
            SceneView.lastActiveSceneView.LookAt(
                new Vector3(0f, 1.8f, -14f),
                Quaternion.Euler(8f, 0f, 0f),
                12f);
            SceneView.lastActiveSceneView.Repaint();
        }

        Debug.Log($"[PoolroomsUTEZ] Nivel 'Level_Poolrooms' construido con éxito:\n" +
                  $"  · {layout.instancias.Length} piezas arquitectónicas en 6 alas (68 x 76 m)\n" +
                  $"  · {celdasSecas.Count} celdas secas y {puntosMuro.Count} muros/pilares registrados para el Jefe Araña\n" +
                  $"  · 3 Válvulas Hidráulicas (Ala Oeste, Ala Este, Santuario Norte) + Esclusa del Fusible\n" +
                  $"  · Escena guardada en {LevelPoolroomsPath}");
    }

    static void LimpiarEscenaBase(Scene s)
    {
        // Rescatar zonas de lockers antes de apagar LevelBlockout_Dev
        GameObject gameplay = Buscar(s, "Pasillo_Gameplay");
        if (gameplay == null)
        {
            gameplay = new GameObject("Pasillo_Gameplay");
            SceneManager.MoveGameObjectToScene(gameplay, s);
        }

        foreach (BuildingHideZone z in UnityEngine.Object.FindObjectsByType<BuildingHideZone>(FindObjectsInactive.Include))
        {
            if (z.transform.parent != null && z.transform.root.name == "LevelBlockout_Dev")
            {
                bool activa = z.gameObject.activeInHierarchy;
                z.transform.SetParent(gameplay.transform, true);
                z.gameObject.SetActive(activa);
            }
        }

        // Destruir raíces exclusivas del pasillo/aulas/planta alta de Docencia 4
        string[] destruirRaices =
        {
            "Pasillo_UTEZ",
            "PlantaAlta_Gameplay",
            "Puertas",
            "CargadorSalas",
            "Reflejos",
            "Espejo_Vidrio",
            "Terror",
            "Apagon",
            "TutorialInicial",
            "ElectricalPanel_Substation",
            "ExitGate_Porton",
            "ExitWinTrigger",
            "JammedLocker_Spawner_OBSOLETE",
            RootName,
            "Poolrooms_Interactables",
            "PoolSpider_Boss",
        };

        foreach (GameObject r in s.GetRootGameObjects().ToList())
        {
            if (destruirRaices.Contains(r.name))
                UnityEngine.Object.DestroyImmediate(r);
        }

        // Apagar geometría gris y el Espectro (aquí el Jefe es la Araña Gigante)
        string[] apagar =
        {
            "LevelBlockout_Dev",
            "Ground",
            "Enemy_Espectro",
            "EnemyWaypoints",
            "EnemyNavLinks",
            "Pickup_Key_Aula",
            "NoiseEar_Debug",
        };
        foreach (string n in apagar)
        {
            GameObject go = Buscar(s, n);
            if (go != null) go.SetActive(false);
        }
    }

    static GameObject InstanciarArquitectura(Layout layout, out List<Vector2> puntosMuro)
    {
        puntosMuro = new List<Vector2>();
        var root = new GameObject(RootName);
        var grupos = new Dictionary<string, Transform>();
        var prefabs = new Dictionary<string, GameObject>();

        foreach (string p in Piezas.Keys)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{p}.prefab");
            if (pf != null) prefabs[p] = pf;
        }

        var flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic
                  | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;

        try
        {
            for (int i = 0; i < layout.instancias.Length; i++)
            {
                Inst inst = layout.instancias[i];
                if (!prefabs.TryGetValue(inst.pieza, out GameObject pf)) continue;

                if (i % 80 == 0)
                {
                    EditorUtility.DisplayProgressBar(
                        "Poolrooms UTEZ",
                        $"Colocando {inst.pieza} ({i}/{layout.instancias.Length})",
                        i / (float)layout.instancias.Length);
                }

                if (!grupos.TryGetValue(inst.pieza, out Transform grupo))
                {
                    grupo = new GameObject(inst.pieza).transform;
                    grupo.SetParent(root.transform, false);
                    grupos[inst.pieza] = grupo;
                }

                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, grupo);
                go.name = string.IsNullOrEmpty(inst.nombre) ? inst.pieza : inst.nombre;
                Vector3 upos = Dev_SetupPasilloUTEZ.Pos(inst.pos);
                go.transform.SetLocalPositionAndRotation(upos, Dev_SetupPasilloUTEZ.Rot(inst.rot_deg));

                if (inst.escala != null && inst.escala.Length == 3)
                {
                    Vector3 sc = Dev_SetupPasilloUTEZ.Map(new Vector3(inst.escala[0], inst.escala[1], inst.escala[2]));
                    go.transform.localScale = new Vector3(Mathf.Abs(sc.x), Mathf.Abs(sc.y), Mathf.Abs(sc.z));
                }

                if (inst.pieza != "PoolWater")
                    Dev_Estaticos.Marcar(go, flags);

                // Registrar muros y columnas para que la Araña Jefe pueda trepar al techo y bajar a lo seco
                if (inst.pieza == "PoolWall" || inst.pieza == "PoolWallArch" || inst.pieza == "PoolWallWindow"
                    || inst.pieza == "PoolPillar" || inst.pieza == "PoolPillarRound")
                {
                    puntosMuro.Add(new Vector2(upos.x, upos.z));
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        // Colliders globales de respaldo bajo el fondo de la alberca y sobre el techo
        var colRoot = new GameObject("Colisiones_Seguridad");
        colRoot.transform.SetParent(root.transform, false);

        var pisoSeg = new GameObject("Piso_FondoAlberca");
        pisoSeg.transform.SetParent(colRoot.transform, false);
        pisoSeg.transform.localPosition = new Vector3(0f, -0.05f, 0f);
        pisoSeg.AddComponent<BoxCollider>().size = new Vector3(76f, 0.10f, 84f);

        var techoSeg = new GameObject("Techo_Global");
        techoSeg.transform.SetParent(colRoot.transform, false);
        techoSeg.transform.localPosition = new Vector3(0f, 4.25f, 0f);
        techoSeg.AddComponent<BoxCollider>().size = new Vector3(76f, 0.10f, 84f);

        // Luces focalizadas bajo cada tragaluz con sombras reales (solo iluminan su área; el resto queda oscuro)
        if (layout.luces != null)
        {
            var lucesRoot = new GameObject("Luces");
            lucesRoot.transform.SetParent(root.transform, false);
            foreach (Luz l in layout.luces)
            {
                var g = new GameObject(l.nombre);
                g.transform.SetParent(lucesRoot.transform, false);
                Vector3 lpos = Dev_SetupPasilloUTEZ.Pos(l.pos);
                // Foco apuntando hacia abajo (+90 en X) para proyectar un cono de luz y sombras de columnas/arcos
                g.transform.SetLocalPositionAndRotation(lpos, Quaternion.Euler(90f, 0f, 0f));

                Color colLuz = new Color(l.color[0], l.color[1], l.color[2]);
                var spot = g.AddComponent<Light>();
                spot.type = LightType.Spot;
                spot.color = colLuz;
                spot.spotAngle = 112f;
                spot.innerSpotAngle = 44f;
                spot.intensity = 4.2f;
                spot.range = 10.5f;
                spot.shadows = LightShadows.Soft;
                spot.shadowStrength = 0.88f;

                // Relleno local muy tenue para iluminar el marco del tragaluz en el techo sin lavar las sombras
                var fillGo = new GameObject("Fill");
                fillGo.transform.SetParent(g.transform, false);
                fillGo.transform.localPosition = Vector3.zero;
                var fill = fillGo.AddComponent<Light>();
                fill.type = LightType.Point;
                fill.color = colLuz;
                fill.intensity = 0.65f;
                fill.range = 6.0f;
                fill.shadows = LightShadows.None;
            }
        }

        return root;
    }

    static void ConfigurarGameplayPoolrooms(Scene s, List<Vector2> celdasSecas, List<Vector2> puntosMuro)
    {
        // 1. LevelBootstrap
        var boot = UnityEngine.Object.FindAnyObjectByType<LevelBootstrap>(FindObjectsInactive.Include);
        if (boot != null)
        {
            var so = new SerializedObject(boot);
            so.FindProperty("levelId").stringValue = "Level_Poolrooms";
            SerializedProperty dif = so.FindProperty("startDifficulty");
            if (dif != null)
                dif.enumValueIndex = Array.IndexOf(dif.enumNames, "Medium");
            so.FindProperty("clearRunProgressOnThisLevel").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 2. HUD de Objetivos
        var hud = UnityEngine.Object.FindAnyObjectByType<LevelObjectiveHud>(FindObjectsInactive.Include);
        if (hud != null)
        {
            var so = new SerializedObject(hud);
            so.FindProperty("levelTitle").stringValue = "Poolrooms UTEZ — El Nido de la Araña";
            string[] lineas =
            {
                "1. Explora las 3 alas y gira las válvulas en lo seco (0/3)",
                "2. El agua te protege en el suelo: la Araña solo camina por lo seco, paredes y techo",
                "3. Abre las 3 válvulas para desbloquear el Fusible y la salida Norte",
            };
            SerializedProperty propLineas = so.FindProperty("lines");
            propLineas.arraySize = lineas.Length;
            for (int i = 0; i < lineas.Length; i++)
                propLineas.GetArrayElementAtIndex(i).stringValue = lineas[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 3. Jugador en el Vestíbulo Sur seco (ix=0, iy=+8.5 en Blender -> Unity (0, 0.55, -34)) mirando al Norte (+Z)
        GameObject player = Buscar(s, "Player");
        if (player != null)
        {
            player.transform.SetPositionAndRotation(new Vector3(0f, 0.55f, -34f), Quaternion.identity);
            var flash = player.GetComponent<FlashlightController>();
            if (flash != null)
            {
                var soFlash = new SerializedObject(flash);
                soFlash.FindProperty("drainPerSecond").floatValue = 0.8f; // 125 segundos continuos (5x más duración)
                soFlash.FindProperty("range").floatValue = 24f;
                soFlash.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // 4. Checkpoint PC en el Vestíbulo Sur seco
        GameObject cp = Buscar(s, "Checkpoint_PC");
        if (cp != null)
            cp.transform.SetPositionAndRotation(new Vector3(-3.4f, 0.45f, -34f), Quaternion.Euler(0f, 90f, 0f));

        // 5. Contenedor de interactuables de Poolrooms
        var interRoot = new GameObject("Poolrooms_Interactables");
        SceneManager.MoveGameObjectToScene(interRoot, s);

        // 6. Fusible Industrial en la Cámara Norte (0, 0.45, 34.5) protegido por la Esclusa_Fusible
        Vector3 posFusible = new Vector3(0f, 0.45f, 34.5f);
        GameObject fuse = Buscar(s, "Pickup_Fuse");
        if (fuse != null)
        {
            fuse.SetActive(true);
            fuse.transform.position = posFusible;
        }
        GameObject esclusaFusible = CrearEsclusaFusible(interRoot.transform, posFusible);

        // 7. Las 3 Válvulas Hidráulicas en plataformas secas de las 3 alas
        var valvePf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/PoolValve.prefab");
        if (valvePf != null)
        {
            var desbloquear = new[] { esclusaFusible };
            // Ala Oeste — Laberinto de Arcos (Blender ix=-7, iy=-4 -> Unity (28, 0.45, 16))
            CrearValvula(valvePf, interRoot.transform, "Valvula_1_Oeste", "Válvula 1 (Ala Oeste)",
                new Vector3(28f, 0.45f, 16f), Quaternion.Euler(0f, 180f, 0f), desbloquear);

            // Ala Este — Cisterna de Pasarelas (Blender ix=+7, iy=-4 -> Unity (-28, 0.45, 16))
            CrearValvula(valvePf, interRoot.transform, "Valvula_2_Este", "Válvula 2 (Ala Este)",
                new Vector3(-28f, 0.45f, 16f), Quaternion.Euler(0f, 180f, 0f), desbloquear);

            // Santuario Norte — Terraza de Columnas (Blender ix=-4, iy=-7 -> Unity (16, 0.45, 28))
            CrearValvula(valvePf, interRoot.transform, "Valvula_3_Santuario", "Válvula 3 (Santuario Norte)",
                new Vector3(16f, 0.45f, 28f), Quaternion.Euler(0f, 180f, 0f), desbloquear);
        }

        // 8. Jefe Araña Gigante (PoolSpiderBoss)
        var spiderPf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/PoolSpider.prefab");
        if (spiderPf != null)
        {
            var spiderGo = (GameObject)PrefabUtility.InstantiatePrefab(spiderPf, s);
            spiderGo.name = "PoolSpider_Boss";
            // Arranca en la Isla Central de la Rotonda (0, 0.46, 0)
            spiderGo.transform.SetPositionAndRotation(new Vector3(0f, 0.46f, 0f), Quaternion.Euler(0f, 180f, 0f));
            var boss = spiderGo.AddComponent<PoolSpiderBoss>();
            boss.ConfigurarCeldas(celdasSecas.ToArray(), puntosMuro.ToArray());
        }

        // 9. Repartir Baterías y Objetos Lanzables por puentes e islas secas para distraer a la Araña
        MoverSiExiste(s, "Pickup_Battery",      new Vector3(0f,    0.48f, -16f));
        GameObject batBase = Buscar(s, "Pickup_Battery");
        if (batBase != null)
        {
            Vector3[] extraBats =
            {
                new( 26.5f, 0.48f, 14.5f), // Junto a Válvula 1 (Ala Oeste)
                new(-26.5f, 0.48f, 14.5f), // Junto a Válvula 2 (Ala Este)
                new( 14.5f, 0.48f, 26.5f), // Junto a Válvula 3 (Santuario Norte)
            };
            for (int i = 0; i < extraBats.Length; i++)
            {
                GameObject clon = UnityEngine.Object.Instantiate(batBase, interRoot.transform);
                clon.name = $"Pickup_Battery_Pool_{i + 1}";
                clon.transform.position = extraBats[i];
                clon.SetActive(true);
            }
        }
        MoverSiExiste(s, "Pickup_Distractor",   new Vector3(0f,    0.48f,   0f));
        MoverSiExiste(s, "Pickup_Lata",         new Vector3(16f,   0.48f, -12f));
        MoverSiExiste(s, "Pickup_Ladrillo",     new Vector3(-16f,  0.48f, -12f));
        MoverSiExiste(s, "Pickup_LlaveInglesa", new Vector3(24f,   0.48f,   0f));
        MoverSiExiste(s, "Pickup_Engrane",      new Vector3(-24f,  0.48f,   0f));
        MoverSiExiste(s, "Pickup_Piedra",       new Vector3(0f,    0.48f,  16f));

        // 10. Repartir únicamente 5 Lockers pegados a muros perimetrales secos (y eliminar cualquier sobrante)
        GameObject gameplay = Buscar(s, "Pasillo_Gameplay");
        if (gameplay != null)
        {
            // Desactivar zonas de escondite secundarias y quedarse solo con los primeros 5 casilleros en suelo seco
            HideSpot[] allLockers = UnityEngine.Object.FindObjectsByType<HideSpot>(FindObjectsInactive.Include);
            (Vector3 pos, float yaw)[] spots =
            {
                (new Vector3( -9.55f, 0.45f, -36f),   90f), // Vestíbulo Sur (muro Este)
                (new Vector3( 25.55f, 0.45f, -28f),  -90f), // Plataforma Suroeste (muro Oeste)
                (new Vector3( 33.55f, 0.45f,   0f),  -90f), // Ala Oeste (muro perimetral Oeste)
                (new Vector3(-33.55f, 0.45f,   0f),   90f), // Ala Este (muro perimetral Este)
                (new Vector3(-20.00f, 0.45f, 33.55f), 180f), // Santuario Norte (muro perimetral Norte)
            };

            int colocados = 0;
            foreach (HideSpot hs in allLockers)
            {
                if (hs == null) continue;
                if (!hs.gameObject.activeInHierarchy) continue;

                if (colocados < spots.Length)
                {
                    hs.transform.SetPositionAndRotation(spots[colocados].pos, Quaternion.Euler(0f, spots[colocados].yaw, 0f));
                    colocados++;
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(hs.gameObject);
                }
            }
        }

        // 11. Trigger de Salida en la Cámara Norte (0, 1.5, 36.8) -> regresa a Level_03 con el Fusible
        var fin = UnityEngine.Object.FindAnyObjectByType<LevelCompleteTrigger>(FindObjectsInactive.Include);
        if (fin != null)
        {
            fin.gameObject.name = "LevelComplete_Poolrooms";
            fin.transform.SetPositionAndRotation(new Vector3(0f, 1.5f, 36.8f), Quaternion.identity);
            var box = fin.GetComponent<BoxCollider>();
            if (box != null)
            {
                box.isTrigger = true;
                box.center = Vector3.zero;
                box.size = new Vector3(4.5f, 2.8f, 1.8f);
            }
            var so = new SerializedObject(fin);
            so.FindProperty("requiredItemId").stringValue = "fuse_industrial";
            so.FindProperty("nextSceneName").stringValue = "Level_03";
            so.FindProperty("blockedMessage").stringValue = "Esclusa bloqueada: gira las 3 válvulas y recoge el Fusible Industrial.";
            so.FindProperty("completeTitle").stringValue = "POOLROOMS COMPLETADO — REGRESANDO AL CAMPUS";
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static GameObject CrearEsclusaFusible(Transform parent, Vector3 centro)
    {
        var jaula = new GameObject("Esclusa_Fusible");
        jaula.transform.SetParent(parent, false);
        jaula.transform.position = centro;

        // Caja colisionadora que impide tomar el fusible hasta que se abran las 3 válvulas
        var col = jaula.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.9f, 0f);
        col.size = new Vector3(1.8f, 1.9f, 1.8f);

        var matBar = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Spider_Eyes.mat");
        Vector3[] esquinas =
        {
            new(-0.75f, 0.9f, -0.75f),
            new( 0.75f, 0.9f, -0.75f),
            new(-0.75f, 0.9f,  0.75f),
            new( 0.75f, 0.9f,  0.75f),
        };
        for (int i = 0; i < esquinas.Length; i++)
        {
            var barra = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            barra.name = $"LaserBar_{i}";
            barra.transform.SetParent(jaula.transform, false);
            barra.transform.localPosition = esquinas[i];
            barra.transform.localScale = new Vector3(0.06f, 0.9f, 0.06f);
            if (barra.TryGetComponent<Collider>(out var c))
                UnityEngine.Object.DestroyImmediate(c);
            if (matBar != null && barra.TryGetComponent<MeshRenderer>(out var mr))
                mr.sharedMaterial = matBar;
        }

        var luzGo = new GameObject("Luz_Esclusa");
        luzGo.transform.SetParent(jaula.transform, false);
        luzGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        var luz = luzGo.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = new Color(1f, 0.15f, 0.10f);
        luz.intensity = 2.4f;
        luz.range = 5.5f;

        return jaula;
    }

    static void CrearValvula(GameObject valvePf, Transform parent, string objName, string titulo,
                             Vector3 pos, Quaternion rot, GameObject[] desbloquear)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(valvePf, parent);
        go.name = objName;
        go.transform.SetPositionAndRotation(pos, rot);

        var box = go.GetComponent<BoxCollider>();
        if (box == null) box = go.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 1.0f, 0f);
        box.size = new Vector3(0.95f, 1.8f, 0.95f);

        Transform wheel = go.transform.Find("Visual/Wheel") ?? go.transform.Find("Wheel");

        var luzGo = new GameObject("StatusLight");
        luzGo.transform.SetParent(go.transform, false);
        luzGo.transform.localPosition = new Vector3(0f, 1.55f, 0.25f);
        var luz = luzGo.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = new Color(1f, 0.18f, 0.12f);
        luz.intensity = 2.0f;
        luz.range = 4.8f;

        var pv = go.GetComponent<PoolValve>();
        if (pv == null) pv = go.AddComponent<PoolValve>();
        pv.Configurar(titulo, wheel, luz, desbloquear);
    }

    static void ConfigurarAmbientePoolrooms(Scene s)
    {
        // Apagar el Sol / Directional Light heredado de Level_01 para que el nivel sea oscuro
        // y solo iluminen los tragaluces en su área y la linterna del jugador.
        foreach (Light l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
        {
            if (l.gameObject.scene == s && l.type == LightType.Directional)
            {
                l.intensity = 0f;
                l.gameObject.SetActive(false);
            }
        }

        // Quitar el skybox por defecto para que el azulejo y el agua NO reflejen cielo de día
        RenderSettings.skybox = null;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = null;
        RenderSettings.reflectionIntensity = 0.22f;

        // Ambiente oscuro abisal: fuera del alcance de las luces de los tragaluces queda en penumbra
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.022f, 0.045f, 0.058f);
        RenderSettings.ambientEquatorColor = new Color(0.012f, 0.026f, 0.035f);
        RenderSettings.ambientGroundColor = new Color(0.005f, 0.010f, 0.015f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.010f, 0.024f, 0.032f);
        RenderSettings.fogDensity = 0.032f;

        foreach (Camera cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.008f, 0.018f, 0.024f);
        }
    }

    // ---------------------------------------------------------------- 3. Conectar puerta en Level_03

    [MenuItem("Tools/TurnoNocturno/Poolrooms UTEZ/3 - Conectar puerta en Level_03 (Edificio Gemelo)")]
    public static void ConectarPuertaEnLevel03()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[PoolroomsUTEZ] Sal de Play Mode primero.");
            return;
        }
        if (!File.Exists(Level03Path))
        {
            Debug.LogError($"[PoolroomsUTEZ] No existe {Level03Path}.");
            return;
        }

        RegistrarEnBuildSettings(LevelPoolroomsPath);

        Scene s = EditorSceneManager.OpenScene(Level03Path, OpenSceneMode.Single);
        GameObject previo = Buscar(s, "Portal_Poolrooms_EdificioGemelo");
        if (previo != null)
            UnityEngine.Object.DestroyImmediate(previo);

        // El andador en Level_03 está entre Docencia 4 (X ~ 14.6) y su edificio gemelo al este (X ~ 21.5, Z ~ 21.6)
        var portalGo = new GameObject("Portal_Poolrooms_EdificioGemelo");
        SceneManager.MoveGameObjectToScene(portalGo, s);
        portalGo.transform.SetPositionAndRotation(new Vector3(21.2f, 0.15f, 21.6f), Quaternion.Euler(0f, -90f, 0f));

        var box = portalGo.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 1.15f, 0f);
        box.size = new Vector3(2.2f, 2.4f, 0.8f);

        // Luz turquesa liminal que señala la entrada a las Poolrooms en el edificio gemelo
        var luzGo = new GameObject("Luz_PortalPoolrooms");
        luzGo.transform.SetParent(portalGo.transform, false);
        luzGo.transform.localPosition = new Vector3(0f, 2.1f, 0.4f);
        var luz = luzGo.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = new Color(0.25f, 0.92f, 0.98f);
        luz.intensity = 3.2f;
        luz.range = 6.5f;

        var portal = portalGo.AddComponent<BuildingPortalDoor>();
        portal.Configurar(
            "Docencia 3 — Subsuelo Inundado (Poolrooms)",
            "Level_Poolrooms",
            "",
            "E — Cerrado",
            "E — Entrar a Poolrooms (Subsuelo Inundado)");

        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);
        Selection.activeGameObject = portalGo;

        Debug.Log("[PoolroomsUTEZ] Puerta de acceso a Level_Poolrooms colocada en el Edificio Gemelo de Level_03.");
    }

    [MenuItem("Tools/TurnoNocturno/Poolrooms UTEZ/Todo (1 + 2)")]
    public static void Todo()
    {
        CrearMaterialesYPrefabs();
        ConstruirPoolrooms();
    }

    // ---------------------------------------------------------------- Utilidades

    static void RegistrarEnBuildSettings(string scenePath)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (!scenes.Any(sc => sc.path == scenePath))
        {
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }

    static void MoverSiExiste(Scene s, string nombre, Vector3 pos)
    {
        GameObject go = Buscar(s, nombre);
        if (go != null)
        {
            go.SetActive(true);
            go.transform.position = pos;
        }
    }

    static GameObject Buscar(Scene s, string nombre)
    {
        foreach (GameObject r in s.GetRootGameObjects())
        {
            if (r.name == nombre) return r;
            foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
                if (t.name == nombre) return t.gameObject;
        }
        return null;
    }

    static void AsegurarCarpeta(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        AsegurarCarpeta(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
#endif
