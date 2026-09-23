#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools/TurnoNocturno/Pasillo UTEZ/*
/// Arma el pasillo modular de la UTEZ a partir del kit horneado en Blender.
///
/// La conversion de ejes Blender -> Unity NO se asume: se mide comparando la malla
/// del extintor ya importada contra sus cotas conocidas en Blender (ver DetectarEjes).
/// </summary>
public static class Dev_SetupPasilloUTEZ
{
    const string ModelDir  = "Assets/_Project/Art/Models/PasilloUTEZ";
    const string TexDir    = "Assets/_Project/Art/Textures/PasilloUTEZ";
    const string MatDir    = "Assets/_Project/Art/Materials/PasilloUTEZ";
    const string PrefabDir = "Assets/_Project/Art/Prefabs/PasilloUTEZ";
    const string LayoutPath = ModelDir + "/layout.json";
    const string RootName  = "Pasillo_UTEZ";

    /// <summary>Piezas con hueco: necesitan collider de malla para poder pasar.</summary>
    static readonly HashSet<string> MallaCollider = new() { "WallBayDoor" };

    // pieza -> (necesita BoxCollider, multiplicador de emision HDR)
    static readonly Dictionary<string, (bool col, float emi)> Piezas = new()
    {
        { "FloorTile",      (false, 0f)    },
        { "CeilingTile",    (false, 0f)    },
        { "PillarRed",      (true,  0f)    },
        { "WallBay",        (true,  0f)    },   // bahia lisa (ya no se usa en el layout actual)
        { "WallBayDoor",    (true,  0f)    },   // bahia con puerta de aula pegada al pilar
        { "EndCap",         (true,  0f)    },
        { "Bench",          (true,  0f)    },
        { "Extinguisher",   (false, 0f)    },
        { "DoorGlass",      (true,  0f)    },
        { "CeilingLampOn",  (false, 11f)   },
        { "CeilingLampOff", (false, 0f)    },
        { "ExitSign",       (false, 1.7f)  },
        { "ExitText",       (false, 12f)   },
        { "FloorGrout",     (false, 0f)    },
        { "CeilingGrid",    (false, 0f)    },
    };

    /// <summary>
    /// Piezas del pasillo que se arman con un modelo del kit de AULAS. El pilar del
    /// pasillo (SM_PillarRed) salia naranja junto al pilar vino del bloque central, y
    /// el usuario eligio el vino: misma planta de 0.50 x 0.50 y misma altura de 3.10.
    /// Se sustituye en el PREFAB, asi que Level_01, Pasillo_P2 y la escena de arte
    /// cambian solos sin reconstruir nada.
    ///
    /// OJO con el origen: el pilar del pasillo lo tiene al CENTRO (el layout lo pone a
    /// 1.55 m) y el del kit de aulas en la BASE. Sin el desfase el pilar quedaba
    /// flotando 1.55 m y por debajo se veia lo de atras.
    /// </summary>
    static readonly Dictionary<string, (string fbx, string mat, Vector3 desfase)> Sustitutos = new()
    {
        { "PillarRed", ("Assets/_Project/Art/Models/AulasUTEZ/SM_PilarVino.fbx",
                        "Assets/_Project/Art/Materials/AulasUTEZ/Mat_Aula_PilarVino.mat",
                        new Vector3(0f, -1.55f, 0f)) },
    };

    // ---------------------------------------------------------------- JSON

    [Serializable] class Inst { public string pieza; public string nombre; public float[] pos; public float[] rot_deg; public float[] escala; }
    [Serializable] class Luz  { public string nombre; public string tipo; public float[] pos; public float[] rot_deg; public float[] color; public float watts_blender; public float[] tam_m; }
    [Serializable] class Layout { public Inst[] instancias; public Luz[] luces; }

    // ------------------------------------------------------- conversion de ejes

    // Cotas locales conocidas de BK_Extinguisher en Blender (asimetricas en X y en Y,
    // que es justo lo que permite deducir el mapeo sin adivinar).
    const float BX_MIN = -0.079f, BX_MAX = 0.099f;   // X de Blender
    const float BY_MIN = -0.079f, BY_MAX = 0.099f;   // Y de Blender
    const float BZ_MIN = -0.304f, BZ_MAX = 0.297f;   // Z de Blender

    static int _sx = 1, _sy = 1;   // signos del mapeo: unity = (sx*bx, bz, sy*by)
    static bool _ejesListos;

    public static bool DetectarEjes()
    {
        if (_ejesListos) return true;

        // Se mide sobre el PREFAB instanciado, no sobre la malla cruda: el FBX de Blender
        // guarda los vertices en coordenadas de Blender y mete la rotacion correctora en el
        // root del objeto importado. Solo el bounds en mundo dice la orientacion real.
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Extinguisher.prefab");
        if (pf == null)
        {
            Debug.LogError("[PasilloUTEZ] Falta Extinguisher.prefab. Corre primero el paso 1.");
            return false;
        }

        Vector3 min, max;
        var tmp = (GameObject)PrefabUtility.InstantiatePrefab(pf);
        try
        {
            tmp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var rends = tmp.GetComponentsInChildren<MeshRenderer>();
            if (rends.Length == 0) { Debug.LogError("[PasilloUTEZ] El prefab del extintor no tiene MeshRenderer."); return false; }
            var b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            min = b.min; max = b.max;
        }
        finally { UnityEngine.Object.DestroyImmediate(tmp); }

        // El eje vertical es inequivoco: Y de Unity debe medir lo que Z en Blender.
        if (Mathf.Abs((max.y - min.y) - (BZ_MAX - BZ_MIN)) > 0.02f)
        {
            Debug.LogError($"[PasilloUTEZ] La malla no quedo Y-arriba (alto={max.y - min.y:F3}, esperaba {BZ_MAX - BZ_MIN:F3}). " +
                           "Revisa que el importer tenga Bake Axis Conversion activo y reimporta los FBX.");
            return false;
        }

        // X de Unity: +1 si conserva el signo de X de Blender, -1 si lo invierte.
        _sx = Mathf.Abs(min.x - BX_MIN) < Mathf.Abs(min.x + BX_MAX) ? 1 : -1;
        // Z de Unity: viene de Y de Blender, mismo criterio.
        _sy = Mathf.Abs(min.z - BY_MIN) < Mathf.Abs(min.z + BY_MAX) ? 1 : -1;

        // Blender es diestro y Unity zurdo: el mapeo tiene que invertir la quiralidad.
        // det(map) = sx*sy*det(swap Y<->Z) = -sx*sy, asi que sx*sy debe ser +1.
        if (_sx * _sy != 1)
            Debug.LogWarning($"[PasilloUTEZ] Mapeo de ejes raro (sx={_sx}, sy={_sy}): el pasillo podria salir espejeado. " +
                             "Si lo ves al reves, avisa.");

        _ejesListos = true;
        Debug.Log($"[PasilloUTEZ] Ejes detectados: unity = ({(_sx > 0 ? "" : "-")}bx, bz, {(_sy > 0 ? "" : "-")}by)");
        return true;
    }

    public static Vector3 Map(Vector3 b) => new Vector3(_sx * b.x, b.z, _sy * b.y);

    /// <summary>Inversa de <see cref="Map"/>: de un vector de Unity al espacio de Blender.</summary>
    static Vector3 MapInv(Vector3 u) => new Vector3(_sx * u.x, _sy * u.z, u.y);

    public static Vector3 Pos(float[] p) => Map(new Vector3(p[0], p[1], p[2]));

    /// <summary>Rota un vector con el Euler XYZ de Blender (X primero, luego Y, luego Z).</summary>
    static Vector3 RotB(float[] r, Vector3 v)
    {
        float rx = r[0] * Mathf.Deg2Rad, ry = r[1] * Mathf.Deg2Rad, rz = r[2] * Mathf.Deg2Rad;
        float cx = Mathf.Cos(rx), sx = Mathf.Sin(rx);
        float cy = Mathf.Cos(ry), sy = Mathf.Sin(ry);
        float cz = Mathf.Cos(rz), sz = Mathf.Sin(rz);

        float x1 = v.x,                 y1 = v.y * cx - v.z * sx, z1 = v.y * sx + v.z * cx;
        float x2 = x1 * cy + z1 * sy,   y2 = y1,                  z2 = -x1 * sy + z1 * cy;
        return new Vector3(x2 * cz - y2 * sz, x2 * sz + y2 * cz, z2);
    }

    /// <summary>
    /// Rotacion de Unity equivalente a la rotacion de Blender de la instancia.
    ///
    /// OJO con la tentacion de construirla mirando a donde apunta el +Y de Blender: eso
    /// deja un giro de 180 grados colado, porque el mapeo de ejes INVIERTE LA QUIRALIDAD
    /// (su determinante es -1) y ademas la malla importada ya trae ese cambio de ejes
    /// dentro. Sintoma: el letrero del fondo se leia "TIX3" y las puertas de aula caian
    /// junto al pilar equivocado.
    ///
    /// Lo correcto es conjugar: R_unity = Map . R_blender . Map⁻¹. Se calcula viendo a
    /// donde van los ejes +Z y +Y de Unity al pasar por esa cadena.
    /// </summary>
    public static Quaternion Rot(float[] r)
    {
        if (r == null || (r[0] == 0f && r[1] == 0f && r[2] == 0f)) return Quaternion.identity;
        Vector3 fwd = Map(RotB(r, MapInv(Vector3.forward)));
        Vector3 up  = Map(RotB(r, MapInv(Vector3.up)));
        return Quaternion.LookRotation(fwd, up);
    }

    // ---------------------------------------------------------------- 1. materiales

    /// <summary>
    /// Aplica los ajustes de importacion a mano y reimporta. No se confia en el
    /// AssetPostprocessor porque los FBX pueden haberse importado antes de que
    /// ese script compilara, quedando con los ajustes por defecto.
    /// </summary>
    [MenuItem("Tools/TurnoNocturno/Pasillo UTEZ/0 - Reimportar FBX")]
    public static void ReimportarModelos()
    {
        var guids = AssetDatabase.FindAssets("t:Model", new[] { ModelDir });
        int n = 0;
        foreach (var g in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (AssetImporter.GetAtPath(p) is not ModelImporter mi) continue;

            mi.useFileScale = true;
            mi.globalScale = 1f;
            mi.bakeAxisConversion = false;   // la rotacion vive en el root; el prefab la anida
            mi.importCameras = false;
            mi.importLights = false;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importNormals = ModelImporterNormals.Import;
            mi.importTangents = ModelImporterTangents.Import;
            mi.generateSecondaryUV = true;
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.addCollider = false;
            mi.SaveAndReimport();
            n++;
        }
        _ejesListos = false;   // hay que volver a medir
        Debug.Log($"[PasilloUTEZ] {n} FBX reimportados con ajustes explicitos.");
    }

    [MenuItem("Tools/TurnoNocturno/Pasillo UTEZ/1 - Crear materiales y prefabs")]
    public static void CrearMaterialesYPrefabs()
    {
        ReimportarModelos();
        AsegurarCarpeta(MatDir);
        AsegurarCarpeta(PrefabDir);

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) { Debug.LogError("[PasilloUTEZ] No encuentro el shader URP/Lit."); return; }

        int nMat = 0, nPre = 0;
        foreach (var kv in Piezas)
        {
            string pieza = kv.Key;
            string matPath = $"{MatDir}/Mat_UTEZ_{pieza}.mat";

            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, matPath); }
            mat.shader = shader;

            SetTex(mat, "_BaseMap", pieza, "BaseColor", null);
            mat.SetColor("_BaseColor", Color.white);

            if (SetTex(mat, "_BumpMap", pieza, "Normal", "_NORMALMAP"))
                mat.SetFloat("_BumpScale", 1f);

            if (SetTex(mat, "_MetallicGlossMap", pieza, "MetallicSmoothness", "_METALLICSPECGLOSSMAP"))
            {
                mat.SetFloat("_Metallic", 1f);
                mat.SetFloat("_Smoothness", 1f);
                mat.SetFloat("_SmoothnessTextureChannel", 0f);   // 0 = alpha del mapa metallic
            }

            if (SetTex(mat, "_OcclusionMap", pieza, "Occlusion", "_OCCLUSIONMAP"))
                mat.SetFloat("_OcclusionStrength", 1f);

            float emi = kv.Value.emi;
            if (emi > 0f && SetTex(mat, "_EmissionMap", pieza, "Emission", "_EMISSION"))
            {
                mat.SetColor("_EmissionColor", Color.white * emi);   // el PNG trae el color, esto la intensidad
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }

            EditorUtility.SetDirty(mat);
            nMat++;

            // ---- prefab ----
            if (Sustitutos.ContainsKey(pieza))
            {
                if (CrearSustituto(pieza)) nPre++;
                continue;
            }

            string fbx = $"{ModelDir}/SM_{pieza}.fbx";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (src == null) { Debug.LogWarning($"[PasilloUTEZ] Falta {fbx}"); continue; }

            CrearPrefab(pieza, src, mat, kv.Value.col);
            nPre++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[PasilloUTEZ] {nMat} materiales y {nPre} prefabs listos en {MatDir} / {PrefabDir}");
    }

    static void CrearPrefab(string pieza, GameObject src, Material mat, bool col, Vector3 desfase = default)
    {
        var imported = (GameObject)PrefabUtility.InstantiatePrefab(src);
        PrefabUtility.UnpackPrefabInstance(imported, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

        // El objeto importado trae la rotacion que endereza la malla de Blender.
        // Se anida bajo un root propio en vez de pisarla, asi el builder puede
        // rotar el root libremente sin acostar la pieza.
        var go = new GameObject(pieza);
        imported.transform.SetParent(go.transform, worldPositionStays: false);
        imported.transform.localPosition += desfase;
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
        {
            var slots = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
            for (int k = 0; k < slots.Length; k++) slots[k] = mat;
            r.sharedMaterials = slots;
        }

        if (col)
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.GetComponent<Collider>() != null) continue;
                if (MallaCollider.Contains(pieza))
                {
                    // (ronda 10) la bahia con puerta tiene un HUECO de verdad: con una caja
                    // el jugador no podria cruzarla, que es justo lo que se queria arreglar.
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
                else mf.gameObject.AddComponent<BoxCollider>();
            }

        PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/{pieza}.prefab");
        UnityEngine.Object.DestroyImmediate(go);
    }

    static bool CrearSustituto(string pieza)
    {
        var (fbx, matPath, desfase) = Sustitutos[pieza];
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (src == null || mat == null)
        {
            Debug.LogError($"[PasilloUTEZ] '{pieza}' se arma con {fbx} + {matPath} y falta alguno. " +
                           "Corre antes 'Aulas UTEZ/1 - Crear materiales y prefabs'.");
            return false;
        }
        CrearPrefab(pieza, src, mat, Piezas[pieza].col, desfase);
        Debug.Log($"[PasilloUTEZ] Prefab '{pieza}' armado con {System.IO.Path.GetFileName(fbx)}.");
        return true;
    }

    [MenuItem("Tools/TurnoNocturno/Pasillo UTEZ/5 - Pilares vino (solo el prefab)")]
    public static void PilaresVino()
    {
        if (CrearSustituto("PillarRed"))
        {
            AssetDatabase.SaveAssets();
            Debug.Log("[PasilloUTEZ] Pilares del pasillo cambiados al pilar vino en todas las escenas " +
                      "(son instancias del prefab).");
        }
    }

    static bool SetTex(Material m, string prop, string pieza, string sufijo, string keyword)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{pieza}_{sufijo}.png");
        if (t == null) return false;
        m.SetTexture(prop, t);
        if (keyword != null) m.EnableKeyword(keyword);
        return true;
    }

    static void AsegurarCarpeta(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        AsegurarCarpeta(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    // ---------------------------------------------------------------- 2. construir

    [MenuItem("Tools/TurnoNocturno/Pasillo UTEZ/2 - Construir en la escena abierta")]
    public static void ConstruirPasillo()
    {
        if (Application.isPlaying) { Debug.LogError("Sal de Play Mode primero."); return; }
        if (!DetectarEjes()) return;

        string json = File.ReadAllText(LayoutPath);
        var layout = JsonUtility.FromJson<Layout>(json);
        if (layout?.instancias == null || layout.instancias.Length == 0)
        {
            Debug.LogError("[PasilloUTEZ] layout.json vacio o ilegible."); return;
        }

        var viejo = GameObject.Find(RootName);
        if (viejo != null) UnityEngine.Object.DestroyImmediate(viejo);

        var root = new GameObject(RootName);
        var grupos = new Dictionary<string, Transform>();
        var prefabs = new Dictionary<string, GameObject>();

        foreach (var p in Piezas.Keys)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{p}.prefab");
            if (pf != null) prefabs[p] = pf;
        }
        if (prefabs.Count == 0)
        {
            Debug.LogError("[PasilloUTEZ] No hay prefabs. Corre primero el paso 1.");
            UnityEngine.Object.DestroyImmediate(root);
            return;
        }

        var flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic
                  | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ContributeGI
                  | StaticEditorFlags.ReflectionProbeStatic;

        int n = 0;
        try
        {
            for (int i = 0; i < layout.instancias.Length; i++)
            {
                var inst = layout.instancias[i];
                if (!prefabs.TryGetValue(inst.pieza, out var pf)) continue;

                if (i % 64 == 0)
                    EditorUtility.DisplayProgressBar("Pasillo UTEZ", $"{inst.pieza} ({i}/{layout.instancias.Length})",
                                                     i / (float)layout.instancias.Length);

                if (!grupos.TryGetValue(inst.pieza, out var grupo))
                {
                    grupo = new GameObject(inst.pieza).transform;
                    grupo.SetParent(root.transform, false);
                    grupos[inst.pieza] = grupo;
                }

                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, grupo);
                go.name = string.IsNullOrEmpty(inst.nombre) ? inst.pieza : inst.nombre;
                go.transform.SetLocalPositionAndRotation(Pos(inst.pos), Rot(inst.rot_deg));
                if (inst.escala != null && inst.escala.Length == 3)
                {
                    var s = Map(new Vector3(inst.escala[0], inst.escala[1], inst.escala[2]));
                    go.transform.localScale = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                }
                Dev_Estaticos.Marcar(go, flags);
                n++;
            }
        }
        finally { EditorUtility.ClearProgressBar(); }

        CrearColisionesGlobales(root.transform);
        CrearLuces(root.transform, layout.luces);

        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Selection.activeGameObject = root;
        Debug.Log($"[PasilloUTEZ] {n} piezas colocadas bajo '{RootName}'. " +
                  "Sin Undo: para rehacer usa 'Borrar pasillo' y vuelve a construir.");

        VerificarDimensiones(root.transform);
    }

    /// <summary>
    /// El pasillo debe medir 4.5 (ancho) x 3.1 (alto) x 35.5 (largo) en Unity.
    /// Si no cuadra, el mapeo de ejes salio mal y hay que verlo antes de seguir.
    /// </summary>
    static void VerificarDimensiones(Transform root)
    {
        var rends = root.GetComponentsInChildren<MeshRenderer>();
        if (rends.Length == 0) return;
        var b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);

        Vector3 s = b.size;
        bool ok = Mathf.Abs(s.x - 4.5f) < 0.6f && Mathf.Abs(s.y - 3.1f) < 0.6f && Mathf.Abs(s.z - 35.5f) < 0.6f;
        string msg = $"[PasilloUTEZ] Medidas: ancho={s.x:F2} alto={s.y:F2} largo={s.z:F2} " +
                     "(esperado 4.50 x 3.10 x 35.50)";
        if (ok) Debug.Log(msg + "  OK");
        else    Debug.LogError(msg + "  NO CUADRA: el mapeo de ejes esta mal, avisa antes de seguir.");
    }

    /// <summary>Piso y techo como dos cajas, en vez de 1278 colliders de loseta.</summary>
    static void CrearColisionesGlobales(Transform root)
    {
        var col = new GameObject("Colisiones");
        col.transform.SetParent(root, false);

        void Caja(string nombre, Vector3 centro, Vector3 tam)
        {
            var g = new GameObject(nombre);
            g.transform.SetParent(col.transform, false);
            g.transform.localPosition = centro;
            g.AddComponent<BoxCollider>().size = tam;
            Dev_Estaticos.Marcar(g, StaticEditorFlags.BatchingStatic);
        }

        // en Blender: piso z=0..0.04, techo z=3.05..3.11, pasillo y=-17.75..17.75, ancho x=+-2.25
        Caja("Piso",  Map(new Vector3(0f, 0f, 0.02f)), Abs(Map(new Vector3(4.5f, 35.5f, 0.04f))));
        Caja("Techo", Map(new Vector3(0f, 0f, 3.09f)), Abs(Map(new Vector3(4.5f, 35.5f, 0.08f))));
    }

    static void CrearLuces(Transform root, Luz[] luces)
    {
        if (luces == null || luces.Length == 0) return;

        var grupo = new GameObject("Luces");
        grupo.transform.SetParent(root, false);

        foreach (var l in luces)
        {
            var g = new GameObject(l.nombre);
            g.transform.SetParent(grupo.transform, false);
            g.transform.SetLocalPositionAndRotation(Pos(l.pos), Rot(l.rot_deg));

            var light = g.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(l.color[0], l.color[1], l.color[2]);
            bool esLuna = l.nombre.StartsWith("Moon");
            light.intensity = esLuna ? 3.5f : 1.8f;
            light.range = esLuna ? 14f : 7f;
            light.shadows = LightShadows.None;   // 35 luces: las sombras se activan solo donde valga la pena
            light.lightmapBakeType = LightmapBakeType.Mixed;
        }

        Debug.Log($"[PasilloUTEZ] {luces.Length} luces creadas como Point (referencia de posicion y color " +
                  "traida de Blender, NO afinada para el juego: ajusta intensidad/rango o pasalas a Area + bake).");
    }

    [MenuItem("Tools/TurnoNocturno/Pasillo UTEZ/3 - Borrar pasillo de la escena")]
    public static void BorrarPasillo()
    {
        var root = GameObject.Find(RootName);
        if (root == null) { Debug.Log("[PasilloUTEZ] No hay nada que borrar."); return; }
        UnityEngine.Object.DestroyImmediate(root);
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("[PasilloUTEZ] Pasillo borrado.");
    }

    [MenuItem("Tools/TurnoNocturno/Pasillo UTEZ/Todo (1 + 2)")]
    public static void Todo()
    {
        CrearMaterialesYPrefabs();
        ConstruirPasillo();
    }

    static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
}
#endif
