using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Fase 7.3 — Reflejos de ambiente (2026-09-17).
///
/// Las escenas del interior no tienen cielo: el reflejo de ambiente estaba en "Custom" con el
/// cubemap vacío, o sea negro, y por eso los metales (casilleros, llave, extintor, la mica de la
/// linterna) se veían planos y muertos. Aquí se ponen sondas de reflejo horneadas a lo largo del
/// pasillo y una por sala, y el cubemap de la sonda del centro se usa como reflejo de ambiente
/// para lo que quede fuera de las cajas.
///
/// Se hornea, no es en tiempo real: cuesta cero en ejecución. Las sondas solo capturan lo que
/// está marcado "Reflection Probe Static" (el edificio y las lámparas), así que ni el jugador ni
/// los objetos que se mueven salen dentro del reflejo. Para verse a uno mismo en el vidrio hace
/// falta el espejo plano (EspejoPlano.cs), no estas sondas.
///
/// Menú: Tools/TurnoNocturno/Reflejos/...
/// </summary>
public static class Dev_ReflejosUTEZ
{
    const string CubeDir   = "Assets/_Project/Art/Textures/Reflejos";
    const string Contenedor = "Reflejos";

    /// <summary>Escenas con interior (el menú "Todo" las recorre en este orden).</summary>
    static readonly string[] Escenas =
    {
        "Assets/_Project/Scenes/Level_01.unity",
        "Assets/_Project/Scenes/Level_02.unity",
        "Assets/_Project/Scenes/Level_03.unity",
        "Assets/_Project/Scenes/Vestibulo.unity",
        "Assets/_Project/Scenes/Pasillo_P2.unity",
        "Assets/_Project/Scenes/Lab_Computo.unity",
        "Assets/_Project/Scenes/Aula_101.unity",
        "Assets/_Project/Scenes/Aula_102.unity",
        "Assets/_Project/Scenes/Aula_103.unity",
    };

    // Un pasillo de 36 m con una sola sonda se ve mal: el box projection estira el reflejo.
    // Con una cada 7 m y 1.6 m de traslape, URP mezcla entre vecinas sin costuras.
    const float Paso     = 7f;
    const float Traslape = 1.6f;
    const float AlturaOjo = 1.50f;

    // ------------------------------------------------------------------ menús

    [MenuItem("Tools/TurnoNocturno/Reflejos/1 - Poner sondas (escena abierta)")]
    public static void SondasEscenaAbierta()
    {
        if (!Comprobar()) return;
        int n = Sondas(SceneManager.GetActiveScene());
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log($"[Reflejos] {SceneManager.GetActiveScene().name}: {n} sondas puestas (sin hornear).");
    }

    [MenuItem("Tools/TurnoNocturno/Reflejos/2 - Hornear sondas (escena abierta)")]
    public static void HornearEscenaAbierta()
    {
        if (!Comprobar()) return;
        Scene esc = SceneManager.GetActiveScene();
        int n = Hornear(esc);
        Ambiente(esc);
        EditorSceneManager.SaveScene(esc);
        Debug.Log($"[Reflejos] {esc.name}: {n} sondas horneadas.");
    }

    [MenuItem("Tools/TurnoNocturno/Reflejos/Todo (sondas y horneado en todas las escenas)")]
    public static void Todo()
    {
        if (!Comprobar()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string volver = SceneManager.GetActiveScene().path;
        var resumen = new List<string>();
        foreach (string ruta in Escenas)
        {
            if (!File.Exists(ruta))
            {
                resumen.Add($"{Path.GetFileNameWithoutExtension(ruta)}: no existe");
                continue;
            }

            Scene esc = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
            int puestas = Sondas(esc);
            int horneadas = Hornear(esc);
            Ambiente(esc);
            EditorSceneManager.SaveScene(esc);
            resumen.Add($"{esc.name}: {puestas} sondas, {horneadas} horneadas");
        }

        if (!string.IsNullOrEmpty(volver) && File.Exists(volver))
            EditorSceneManager.OpenScene(volver, OpenSceneMode.Single);

        Debug.Log("[Reflejos] " + string.Join(" | ", resumen));
    }

    static bool Comprobar()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[Reflejos] Sal de Play Mode primero.");
            return false;
        }
        if (!Directory.Exists(CubeDir))
            Directory.CreateDirectory(CubeDir);
        return true;
    }

    // ------------------------------------------------------------------ 1. colocar

    /// <summary>Crea (o recoloca) las sondas de una escena según el tamaño de su interior.</summary>
    static int Sondas(Scene esc)
    {
        // el kit del pasillo guarda la malla en un hijo y los flags estaban solo en el padre:
        // sin esto, el horneado no ve el edificio (ver Dev_Estaticos)
        int heredados = Dev_Estaticos.Propagar(esc);
        if (heredados > 0)
            Debug.Log($"[Reflejos] {esc.name}: {heredados} renderers heredaron los flags estáticos de su padre.");

        Bounds caja;
        if (!InteriorDe(esc, out caja))
        {
            Debug.LogWarning($"[Reflejos] {esc.name}: no hay geometría estática, no pongo sondas.");
            return 0;
        }

        GameObject raiz = Raiz(esc);
        // se rehacen siempre: así mover el pasillo no deja sondas viejas flotando
        for (int i = raiz.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(raiz.transform.GetChild(i).gameObject);

        float alto  = Mathf.Min(caja.size.y + 0.30f, 4.0f);
        float ancho = caja.size.x + 0.40f;
        float y     = Mathf.Min(AlturaOjo, caja.min.y + alto * 0.5f);

        // el pasillo es largo en Z: cadena de sondas; una sala entra en una sola
        int cuantas = Mathf.Max(1, Mathf.CeilToInt(caja.size.z / Paso));
        float largo = caja.size.z / cuantas;

        for (int i = 0; i < cuantas; i++)
        {
            float z = caja.min.z + largo * (i + 0.5f);
            var go = new GameObject($"Sonda_Reflejo_{i:00}");
            go.transform.SetParent(raiz.transform, false);
            go.transform.position = new Vector3(caja.center.x, y, z);

            var p = go.AddComponent<ReflectionProbe>();
            p.mode = UnityEngine.Rendering.ReflectionProbeMode.Baked;
            p.size = new Vector3(ancho, alto, largo + (cuantas > 1 ? Traslape : 0.4f));
            p.center = Vector3.zero;
            p.resolution = 128;              // interior oscuro: 128 alcanza y pesa poco
            p.hdr = true;
            p.boxProjection = true;          // si no, las paredes reflejadas no cuadran
            p.shadowDistance = 12f;
            p.nearClipPlane = 0.12f;
            p.farClipPlane = 45f;
            p.intensity = 0.85f;             // sutil: es un edificio abandonado, no un showroom
            p.importance = 1;
            p.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.SolidColor;
            p.backgroundColor = RenderSettings.ambientLight;
            p.cullingMask = ~0;
        }

        return cuantas;
    }

    /// <summary>Caja del interior: lo estático de la escena, sin los fondos de utilería.</summary>
    static bool InteriorDe(Scene esc, out Bounds caja)
    {
        caja = new Bounds();
        bool hay = false;

        foreach (GameObject raiz in esc.GetRootGameObjects())
        {
            foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(false))
            {
                var flags = GameObjectUtility.GetStaticEditorFlags(r.gameObject);
                if ((flags & StaticEditorFlags.ReflectionProbeStatic) == 0)
                    continue;
                // los "Fondos" son telones enormes detrás de los vidrios: falsearían la caja
                if (EnRamaLlamada(r.transform, "Fondos") || EnRamaLlamada(r.transform, "Fondo"))
                    continue;

                if (!hay) { caja = r.bounds; hay = true; }
                else caja.Encapsulate(r.bounds);
            }
        }

        return hay;
    }

    static bool EnRamaLlamada(Transform t, string nombre)
    {
        for (Transform p = t; p != null; p = p.parent)
            if (p.name == nombre) return true;
        return false;
    }

    static GameObject Raiz(Scene esc)
    {
        foreach (GameObject g in esc.GetRootGameObjects())
            if (g.name == Contenedor) return g;

        var nuevo = new GameObject(Contenedor);
        SceneManager.MoveGameObjectToScene(nuevo, esc);
        return nuevo;
    }

    // ------------------------------------------------------------------ 2. hornear

    static int Hornear(Scene esc)
    {
        GameObject raiz = null;
        foreach (GameObject g in esc.GetRootGameObjects())
            if (g.name == Contenedor) raiz = g;
        if (raiz == null) return 0;

        string dir = $"{CubeDir}/{esc.name}";
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        int n = 0;
        var probes = raiz.GetComponentsInChildren<ReflectionProbe>(true);
        for (int i = 0; i < probes.Length; i++)
        {
            ReflectionProbe p = probes[i];
            EditorUtility.DisplayProgressBar("Reflejos", $"{esc.name}: horneando {p.name}",
                                             (i + 1f) / probes.Length);
            string ruta = $"{dir}/{p.name}.exr";
            if (Lightmapping.BakeReflectionProbe(p, ruta))
                n++;
            else
                Debug.LogWarning($"[Reflejos] {esc.name}/{p.name}: no se pudo hornear.");
        }
        EditorUtility.ClearProgressBar();
        return n;
    }

    // ------------------------------------------------------------------ 3. ambiente

    /// <summary>
    /// Fuera de las cajas de las sondas el reflejo lo pone el ambiente. Se usa el cubemap de la
    /// sonda del medio: un promedio oscuro del pasillo, que es justo lo que uno esperaría ver.
    /// </summary>
    static void Ambiente(Scene esc)
    {
        GameObject raiz = null;
        foreach (GameObject g in esc.GetRootGameObjects())
            if (g.name == Contenedor) raiz = g;
        if (raiz == null) return;

        var probes = raiz.GetComponentsInChildren<ReflectionProbe>(true);
        if (probes.Length == 0) return;

        Texture cube = probes[probes.Length / 2].bakedTexture;
        if (cube == null) return;

        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = cube;
        RenderSettings.reflectionIntensity = 0.5f;   // el ambiente es el relleno, manda la sonda
        RenderSettings.reflectionBounces = 1;
        EditorSceneManager.MarkSceneDirty(esc);
    }
}
