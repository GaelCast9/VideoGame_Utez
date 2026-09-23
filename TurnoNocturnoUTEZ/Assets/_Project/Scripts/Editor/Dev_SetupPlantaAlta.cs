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
/// Fase 7.6 — Planta alta de Docencia 4.
///
/// El pasillo de arriba es el MISMO kit del de abajo, subido 3.50 m (3.05 libres +
/// 0.45 de entrepiso). No hay que modelar nada nuevo: se vuelve a leer layout.json y
/// se instancia todo con un desplazamiento en Y.
///
/// Vive en su propia escena aditiva para no doblar el peso de Level_01: se carga
/// desde el vestibulo al subir la escalera.
/// </summary>
public static class Dev_SetupPlantaAlta
{
    const string ModelDir   = "Assets/_Project/Art/Models/PasilloUTEZ";
    const string PrefabDir  = "Assets/_Project/Art/Prefabs/PasilloUTEZ";
    const string SceneDir   = "Assets/_Project/Scenes";
    const string LayoutPath = ModelDir + "/layout.json";
    const string RutaP2     = SceneDir + "/Pasillo_P2.unity";
    const string RutaVest   = SceneDir + "/Vestibulo.unity";

    /// <summary>Altura de piso a piso. Sale del exterior: 2 plantas bajo el pretil de 7.80.</summary>
    public const float Entrepiso = 3.50f;

    [Serializable] class Inst { public string pieza; public string nombre; public float[] pos; public float[] rot_deg; public float[] escala; }
    [Serializable] class Luz  { public string nombre; public float[] pos; public float[] rot_deg; public float[] color; }
    [Serializable] class Layout { public Inst[] instancias; public Luz[] luces; }

    [MenuItem("Tools/TurnoNocturno/Aulas UTEZ/4 - Planta alta del pasillo (7.6)")]
    public static void Construir()
    {
        if (Application.isPlaying) { Debug.LogError("[P2] Sal de Play Mode primero."); return; }
        if (!File.Exists(LayoutPath)) { Debug.LogError($"[P2] Falta {LayoutPath}."); return; }
        if (!Dev_SetupPasilloUTEZ.DetectarEjes()) return;

        var layout = JsonUtility.FromJson<Layout>(File.ReadAllText(LayoutPath));
        if (layout?.instancias == null || layout.instancias.Length == 0)
        {
            Debug.LogError("[P2] layout.json vacio o ilegible."); return;
        }

        var prefabs = new Dictionary<string, GameObject>();
        foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabDir }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(g);
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (pf != null) prefabs[Path.GetFileNameWithoutExtension(ruta)] = pf;
        }
        if (prefabs.Count == 0) { Debug.LogError("[P2] No hay prefabs del pasillo."); return; }

        Scene antes = SceneManager.GetActiveScene();
        Scene s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        EditorSceneManager.SetActiveScene(s);

        var root = new GameObject("Pasillo_P2");
        SceneManager.MoveGameObjectToScene(root, s);
        Vector3 arriba = Vector3.up * Entrepiso;

        var flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic
                  | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ContributeGI
                  | StaticEditorFlags.ReflectionProbeStatic;

        var grupos = new Dictionary<string, Transform>();
        int n = 0;
        try
        {
            for (int i = 0; i < layout.instancias.Length; i++)
            {
                var inst = layout.instancias[i];
                if (!prefabs.TryGetValue(inst.pieza, out var pf)) continue;
                if (i % 128 == 0)
                    EditorUtility.DisplayProgressBar("Planta alta", $"{inst.pieza} ({i}/{layout.instancias.Length})",
                                                     i / (float)layout.instancias.Length);

                if (!grupos.TryGetValue(inst.pieza, out var g))
                {
                    g = new GameObject(inst.pieza).transform;
                    g.SetParent(root.transform, false);
                    grupos[inst.pieza] = g;
                }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, g);
                go.name = (string.IsNullOrEmpty(inst.nombre) ? inst.pieza : inst.nombre) + "_P2";
                go.transform.SetLocalPositionAndRotation(
                    Dev_SetupPasilloUTEZ.Pos(inst.pos) + arriba,
                    Dev_SetupPasilloUTEZ.Rot(inst.rot_deg));
                Dev_Estaticos.Marcar(go, flags);
                n++;
            }
        }
        finally { EditorUtility.ClearProgressBar(); }

        Colisiones(root.transform, arriba);
        Luces(root.transform, layout.luces, arriba);
        Ambiente();
        BajarAlVestibulo(root.transform);

        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s, RutaP2);
        Debug.Log($"[P2] Planta alta: {n} piezas a +{Entrepiso} m -> {RutaP2}");
        EditorSceneManager.CloseScene(s, true);

        if (antes.IsValid()) EditorSceneManager.SetActiveScene(antes);

        Registrar(RutaP2);
        SubirDesdeVestibulo();
    }

    static void Colisiones(Transform root, Vector3 arriba)
    {
        var col = new GameObject("Colisiones");
        col.transform.SetParent(root, false);
        void Caja(string nombre, float y, float alto)
        {
            var g = new GameObject(nombre);
            g.transform.SetParent(col.transform, false);
            g.transform.localPosition = new Vector3(0f, y, 0f) + arriba;
            g.AddComponent<BoxCollider>().size = new Vector3(4.5f, alto, 35.5f);
            Dev_Estaticos.Marcar(g, StaticEditorFlags.BatchingStatic);
        }
        Caja("Piso", 0.02f, 0.04f);
        Caja("Techo", 3.09f, 0.08f);
    }

    static void Luces(Transform root, Luz[] luces, Vector3 arriba)
    {
        if (luces == null) return;
        var grupo = new GameObject("Luces");
        grupo.transform.SetParent(root, false);
        foreach (var l in luces)
        {
            var g = new GameObject(l.nombre + "_P2");
            g.transform.SetParent(grupo.transform, false);
            g.transform.localPosition = Dev_SetupPasilloUTEZ.Pos(l.pos) + arriba;
            var light = g.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(l.color[0], l.color[1], l.color[2]);
            bool luna = l.nombre.StartsWith("Moon");
            light.intensity = luna ? 1.6f : 0.85f;
            light.range = luna ? 12f : 6.0f;
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Mixed;
        }
    }

    static void Ambiente()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.055f, 0.062f, 0.085f);
        RenderSettings.skybox = null;
        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = null;
    }

    /// <summary>Trigger al final del pasillo de arriba para volver al vestibulo.</summary>
    static void BajarAlVestibulo(Transform root)
    {
        // el extremo del pasillo que da al vestibulo es el opuesto al del EXIT
        Vector3 pos = Dev_SetupPasilloUTEZ.Map(new Vector3(0f, -17.30f, 1.06f))
                    + Vector3.up * Entrepiso;
        Vector3 destino = Dev_SetupPasilloUTEZ.Map(new Vector3(0f, -19.60f, 0f))
                    + Vector3.up * Entrepiso;

        // (ronda 10) Ya no se pone trigger: se baja por la escalera caminando y el
        // CargadorSalas de Level_01 mantiene cargada la planta alta mientras estás cerca.
        var viejo = root.Find("Bajar_Vestibulo");
        if (viejo != null) UnityEngine.Object.DestroyImmediate(viejo.gameObject);
    }

    /// <summary>Trigger en la planta alta del vestibulo para entrar al pasillo de arriba.</summary>
    static void SubirDesdeVestibulo()
    {
        if (!File.Exists(RutaVest)) { Debug.LogWarning("[P2] No existe la escena del vestibulo."); return; }

        Scene antes = SceneManager.GetActiveScene();
        Scene v = EditorSceneManager.OpenScene(RutaVest, OpenSceneMode.Additive);
        EditorSceneManager.SetActiveScene(v);

        var root = v.GetRootGameObjects().FirstOrDefault(o => o.name == "Vestibulo");
        if (root != null)
        {
            var viejo = root.transform.Find("Subir_Pasillo");
            if (viejo != null) UnityEngine.Object.DestroyImmediate(viejo.gameObject);

            Vector3 pos = Dev_SetupPasilloUTEZ.Map(new Vector3(0f, -18.20f, 1.06f))
                        + Vector3.up * Entrepiso;
            Vector3 destino = Dev_SetupPasilloUTEZ.Map(new Vector3(0f, -16.20f, 0f))
                        + Vector3.up * Entrepiso;

            // (ronda 10) La subida ya no teletransporta: se sube por la escalera y la
            // planta alta la carga el CargadorSalas cuando el jugador llega al descanso.
            EditorSceneManager.MarkSceneDirty(v);
            EditorSceneManager.SaveScene(v);
            Debug.Log("[P2] Vestibulo limpio: se sube caminando (sin trigger).");
        }

        EditorSceneManager.CloseScene(v, true);
        if (antes.IsValid()) EditorSceneManager.SetActiveScene(antes);
    }

    static void Registrar(string ruta)
    {
        var lista = EditorBuildSettings.scenes.ToList();
        if (!lista.Any(x => x.path == ruta))
        {
            lista.Add(new EditorBuildSettingsScene(ruta, true));
            EditorBuildSettings.scenes = lista.ToArray();
        }
    }
}
#endif
