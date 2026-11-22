#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Nivel 3 — El estacionamiento (2026-11-21, fase 7.7). Level_03 deja de ser el bloque gris de
/// la fase 5: es el exterior de Docencia 4 de noche.
///   · Sales por el acceso principal (donde acabó el nivel 2) al andador entre Docencia 4 y su
///     edificio gemelo; el andén y la rampa bajan al estacionamiento.
///   · El portón corredizo está sobre la vialidad, en la cerca norte. No tiene corriente.
///   · El gabinete eléctrico de la esquina noreste pide el fusible que trajiste del nivel 2.
///     Al ponerlo vuelve la luz del estacionamiento (EnergiaExterior) y el portón abre despacio,
///     con el motor haciendo ruido: el monstruo lo oye. Se gana al cruzarlo.
///   · Los coches son la cobertura; los dos contenedores de basura, los escondites.
///
/// Todo sale de Blender (exterior/02_nivel3_piezas.py y 03_exportar_unity.py): el FBX, los
/// mosaicos y el JSON con materiales, luces, coches, contenedores y el portón. Este menú se
/// puede volver a correr: borra lo que creó y lo rehace.
/// </summary>
public static class Dev_Nivel3Exterior
{
    const string Level03 = "Assets/_Project/Scenes/Level_03.unity";
    const string Fbx = "Assets/_Project/Art/Models/ExteriorUTEZ/D4_Exterior.fbx";
    const string FbxHoja = "Assets/_Project/Art/Models/ExteriorUTEZ/D4_PortonHoja.fbx";
    const string Json = "Assets/_Project/Art/Models/ExteriorUTEZ/D4_Exterior.json";
    const string CarpetaMat = "Assets/_Project/Art/Materials/ExteriorUTEZ";
    const string CarpetaTex = "Assets/_Project/Art/Textures/ExteriorUTEZ";
    const string RutaCielo = "Assets/_Project/Art/Textures/Cielo/D4_CieloNoche.png";
    const string RutaMatCielo = "Assets/_Project/Art/Materials/ExteriorUTEZ/Sky_NocheUTEZ.mat";
    const string VolTerror = "Assets/_Project/Art/Terror/Volumen_Terror.asset";
    const string VolExterior = "Assets/_Project/Art/Terror/Volumen_Exterior.asset";

    // lo que este menú crea (se borra al volver a correrlo)
    const string RootExterior = "Exterior_D4";
    const string RootLuces = "Nivel3_Luces";
    const string RootLimites = "Nivel3_Limites";
    const string RootEscondites = "Nivel3_Escondites";
    const string RootVolumen = "Volumen_Exterior";

    // juego (Unity)
    static readonly Vector3 Inicio = new(14.6f, 0.12f, 21.6f);          // en el apron, recién salido
    const float InicioYaw = 20f;                                         // mirando el andador
    static readonly Vector3 Monstruo = new(-14f, -0.63f, 59f);
    static readonly Vector3[] Ronda =
    {
        new(15.8f, 0.03f, 29f), new(15.6f, 0.03f, 36.5f), new(1.5f, 0.03f, 38.5f), new(7.3f, -0.7f, 43.6f),
        new(-12f, -0.7f, 42.6f), new(-20f, -0.7f, 55f), new(-27f, -0.71f, 50f), new(-27.5f, -0.71f, 62.5f),
        new(-6f, -0.7f, 62f), new(4f, -0.7f, 55f), new(18.5f, -0.7f, 60.5f), new(14f, -0.7f, 43f),
    };

    [System.Serializable] class DMat { public string nombre; public float[] color; public float rugosidad, metal; public float[] emision; public float emisionFuerza; public string textura; public float mosaico; }
    [System.Serializable] class DLuz { public string tipo, nombre; public float[] pos, dir; }
    [System.Serializable] class DCoche { public string nombre; public float[] pos; public float yaw; public float[] dim; }
    [System.Serializable] class DCont { public string nombre; public float[] pos; public float yaw; }
    [System.Serializable] class DPorton { public float[] hoja; public float largo; public float[] abrir, baliza, posteO, posteE; }
    [System.Serializable] class DGab { public float[] centro, tam; }
    [System.Serializable] class Datos { public List<DMat> materiales; public List<DLuz> luces; public List<DCoche> coches; public List<DCont> contenedores; public DPorton porton; public DGab gabinete; }

    static Vector3 V(float[] a) => new(a[0], a[1], a[2]);

    [MenuItem("Tools/TurnoNocturno/Nivel 3/1 - Crear Nivel 3 Exterior (estacionamiento y portón)")]
    public static void Crear()
    {
        if (Application.isPlaying) { Debug.LogError("[N3] Sal de Play Mode primero."); return; }
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) { Debug.LogError("[N3] Guarda las escenas abiertas primero."); return; }
        if (!File.Exists(Json)) { Debug.LogError("[N3] Falta " + Json + ": corre exterior/03_exportar_unity.py en Blender."); return; }

        var log = new List<string>();
        Datos d = JsonUtility.FromJson<Datos>(File.ReadAllText(Json));
        Dictionary<string, Material> mats = Materiales(d, log);
        Remapear(Fbx, mats);
        Remapear(FbxHoja, mats);

        Scene s = EditorSceneManager.OpenScene(Level03, OpenSceneMode.Single);
        Limpiar(s, log);
        Transform ext = Exterior(s, log);
        Ambiente(s, d, ext, log);
        Juego(s, d, ext, log);
        Hornear(s, ext, log);

        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);
        Debug.Log("[N3] Nivel 3 listo:\n  " + string.Join("\n  ", log));
    }

    // ------------------------------------------------------------------ materiales

    static Dictionary<string, Material> Materiales(Datos d, List<string> log)
    {
        Directory.CreateDirectory(CarpetaMat);
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        var r = new Dictionary<string, Material>();
        foreach (DMat m in d.materiales)
        {
            string ruta = $"{CarpetaMat}/{m.nombre}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, ruta); }
            mat.shader = lit;
            // los colores de Blender son lineales; SetColor espera sRGB
            Color c = new Color(m.color[0], m.color[1], m.color[2]).gamma;
            if (!string.IsNullOrEmpty(m.textura))
            {
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarpetaTex}/{m.textura}_BaseColor.png"));
                mat.SetColor("_BaseColor", Color.white);
                string rn = $"{CarpetaTex}/{m.textura}_Normal.png";
                // la vegetación sin relieve trae un normal plano: no vale la pena muestrearlo
                bool plano = !File.Exists(rn) || new FileInfo(rn).Length < 40000;
                mat.SetTexture("_BumpMap", plano ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(rn));
                mat.SetFloat("_BumpScale", 1f);
                if (plano) mat.DisableKeyword("_NORMALMAP"); else mat.EnableKeyword("_NORMALMAP");
            }
            else
            {
                mat.SetTexture("_BaseMap", null);
                mat.SetTexture("_BumpMap", null);
                mat.DisableKeyword("_NORMALMAP");
                mat.SetColor("_BaseColor", c);
            }
            mat.SetFloat("_Smoothness", Mathf.Clamp01(1f - m.rugosidad));
            mat.SetFloat("_Metallic", m.metal);

            // emisión: el globo de las farolas y el letrero; la baliza la prende el juego
            float fuerza = m.emisionFuerza * (m.nombre == "Mat_D4_LampGlobe" ? 0.55f : 1f);
            bool baliza = m.nombre == "Mat_D4_Ambar";
            if (fuerza > 0.001f || baliza)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                Color e = new Color(m.emision[0], m.emision[1], m.emision[2]).gamma * fuerza;
                mat.SetColor("_EmissionColor", baliza ? Color.black : e);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(mat);
            r[m.nombre] = mat;
        }
        AssetDatabase.SaveAssets();
        log.Add($"materiales: {r.Count} en {CarpetaMat}");
        return r;
    }

    static void Remapear(string ruta, Dictionary<string, Material> mats)
    {
        var mi = AssetImporter.GetAtPath(ruta) as ModelImporter;
        if (mi == null) { Debug.LogError("[N3] No encuentro " + ruta); return; }
        bool cambio = mi.materialImportMode != ModelImporterMaterialImportMode.ImportStandard;
        Dictionary<AssetImporter.SourceAssetIdentifier, Object> mapa = mi.GetExternalObjectMap();
        foreach (var kv in mats)
        {
            var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key);
            if (mapa.TryGetValue(id, out Object ya) && ya == kv.Value) continue;
            mi.AddRemap(id, kv.Value);
            cambio = true;
        }
        if (cambio) mi.SaveAndReimport();
    }

    // ------------------------------------------------------------------ limpiar

    static void Limpiar(Scene s, List<string> log)
    {
        string[] fuera =
        {
            "LevelBlockout_Dev", "Ground", "NoiseEar_Debug", "JammedLocker_Spawner_OBSOLETE", "EnemyNavLinks",
            "Pickup_Distractor", "Pickup_Key_Aula", "SealedLockerDirector", "Main Camera",
            RootExterior, RootLuces, RootLimites, RootEscondites, RootVolumen,
        };
        int n = 0;
        foreach (GameObject g in s.GetRootGameObjects())
            if (System.Array.IndexOf(fuera, g.name) >= 0) { Object.DestroyImmediate(g); n++; }
        log.Add($"limpieza: {n} raíces del bloque gris (o de una corrida anterior) fuera");
    }

    // ------------------------------------------------------------------ exterior

    static Transform Exterior(Scene s, List<string> log)
    {
        var root = new GameObject(RootExterior);
        SceneManager.MoveGameObjectToScene(root, s);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Fbx), s);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.transform.SetParent(root.transform, false);
        inst.name = "Piezas";

        // Alineado: se prueba el giro (0/90/180/270) que lleva el gabinete y el poste del portón a
        // donde dice el JSON. Así no depende de cómo convierte los ejes el importador del FBX.
        Datos d = JsonUtility.FromJson<Datos>(File.ReadAllText(Json));
        Vector3 a1 = V(d.gabinete.centro);
        Vector3 b1 = V(d.porton.posteO) + new Vector3(0f, 1.39f, 0f);
        Vector3 a0 = Centro(root.transform, "Gabinete");
        Vector3 b0 = Centro(root.transform, "N3_PostePorton");
        float mejor = float.MaxValue; Quaternion qm = Quaternion.identity; Vector3 tm = Vector3.zero;
        for (int k = 0; k < 4; k++)
        {
            Quaternion q = Quaternion.Euler(0f, 90f * k, 0f);
            Vector3 t = a1 - q * a0;
            float e = (q * b0 + t - b1).magnitude;
            if (e < mejor) { mejor = e; qm = q; tm = t; }
        }
        root.transform.SetPositionAndRotation(tm, qm);
        log.Add($"exterior alineado: giro {qm.eulerAngles.y:F0}°, posición {tm:F3}, error {mejor:F3} m");
        if (mejor > 0.05f) Debug.LogWarning($"[N3] El exterior no cuadra con el JSON (error {mejor:F2} m).");

        int colisiones = 0, piezas = 0;
        foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            GameObject go = mr.gameObject;
            piezas++;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
            string n = go.name;
            // pisos: reciben sombra, no la proyectan (son planos de 100 m)
            if (EsPiso(n)) mr.shadowCastingMode = ShadowCastingMode.Off;
            if (n == "N3_PortonHoja") continue;
            bool sinColision = n.StartsWith("Cajones") || n.StartsWith("MarcasVial") || n.StartsWith("CajonAccesible")
                               || n.StartsWith("PuntoReunion") || n == "Azotea" || n.StartsWith("Letrero")
                               || n.StartsWith("LogoUTEZ") || n.StartsWith("N3_LetreroPeligro") || n.StartsWith("N3_Baliza")
                               || n.StartsWith("N3_Contenedor");          // el escondite pone su propia caja
            if (sinColision || go.GetComponent<Collider>() != null) continue;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            colisiones++;
        }
        log.Add($"exterior: {piezas} piezas, {colisiones} con MeshCollider, estáticas para batching");
        return root.transform;
    }

    static bool EsPiso(string n) => n.StartsWith("Terreno") || n == "Lote" || n == "Vialidad" || n.StartsWith("Andador")
                                    || n.StartsWith("Pasto") || n == "Anden_Lote" || n == "Apron_Acceso" || n.StartsWith("Plaza")
                                    || n == "Cajones" || n == "MarcasVial";

    static Transform Hijo(Transform root, string nombre)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == nombre) return t;
        return null;
    }

    static Vector3 Centro(Transform root, string nombre)
    {
        Transform t = Hijo(root, nombre);
        Renderer r = t != null ? t.GetComponent<Renderer>() : null;
        if (r == null) { Debug.LogError("[N3] No encuentro la pieza " + nombre); return Vector3.zero; }
        return r.bounds.center;
    }

    // ------------------------------------------------------------------ ambiente

    static void Ambiente(Scene s, Datos d, Transform ext, List<string> log)
    {
        // luna: la luz direccional que ya traía la escena
        Light luna = null;
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            if (l.type == LightType.Directional && l.gameObject.scene == s) { luna = l; break; }
        if (luna == null) luna = new GameObject("Luna").AddComponent<Light>();
        luna.name = "Luna";
        luna.type = LightType.Directional;
        luna.color = new Color(0.58f, 0.68f, 1f);
        luna.intensity = 0.24f;                                      // se leen las siluetas de coches y cercas
        luna.shadows = LightShadows.Soft;
        luna.shadowStrength = 0.75f;
        luna.transform.rotation = Quaternion.Euler(32f, 168f, 0f);     // viene del norte: se ve sobre el portón

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.046f, 0.056f, 0.086f);
        RenderSettings.ambientEquatorColor = new Color(0.032f, 0.037f, 0.050f);
        RenderSettings.ambientGroundColor = new Color(0.013f, 0.013f, 0.016f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.030f, 0.036f, 0.050f);
        RenderSettings.fogDensity = 0.028f;
        RenderSettings.skybox = Cielo(-luna.transform.forward);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 0.6f;
        RenderSettings.sun = luna;

        // niebla volumétrica: la del tema de terror, más larga y pegada al piso
        if (!File.Exists(VolExterior)) AssetDatabase.CopyAsset(VolTerror, VolExterior);
        var perfil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolExterior);
        if (perfil != null && perfil.TryGet(out NieblaTerror niebla))
        {
            niebla.densidad.Override(0.045f);
            niebla.distancia.Override(70f);
            niebla.caidaAltura.Override(2.2f);
            niebla.ambiente.Override(new Color(0.012f, 0.015f, 0.022f));
            niebla.luz.Override(1.3f);
            niebla.jirones.Override(0.75f);
            niebla.velocidad.Override(0.10f);
            EditorUtility.SetDirty(perfil);
        }
        var vgo = new GameObject(RootVolumen);
        SceneManager.MoveGameObjectToScene(vgo, s);
        var vol = vgo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 10f;
        vol.sharedProfile = perfil;

        // la cámara del jugador tiene que pintar el cielo
        foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            if (cam.gameObject.scene == s) cam.clearFlags = CameraClearFlags.Skybox;

        Luces(s, d, ext, log);
        log.Add("ambiente: luna con sombra, cielo con estrellas, niebla (lineal y volumétrica)");
    }

    static void Luces(Scene s, Datos d, Transform ext, List<string> log)
    {
        var root = new GameObject(RootLuces);
        SceneManager.MoveGameObjectToScene(root, s);
        var lote = new List<Light>();
        var globos = new List<Renderer>();
        int n = 0;
        foreach (DLuz l in d.luces)
        {
            Transform pieza = Hijo(ext, l.nombre);
            Renderer malla = pieza != null ? pieza.GetComponent<Renderer>() : null;
            var go = new GameObject("Luz_" + l.nombre);
            go.transform.SetParent(root.transform, false);
            var luz = go.AddComponent<Light>();
            var lt = go.AddComponent<LamparaTerror>();
            lt.tubo = malla;
            lt.alAireLibre = true;
            lt.radioMonstruo = 9f;
            Vector3 p = V(l.pos);
            if (l.tipo == "farolaLote")
            {
                // farola de estacionamiento (vapor de sodio): un foco hacia abajo, apagada hasta
                // que vuelve la corriente
                go.transform.SetPositionAndRotation(p + Vector3.down * 0.12f, Quaternion.Euler(90f, 0f, 0f));
                luz.type = LightType.Spot;
                luz.spotAngle = 125f;
                luz.innerSpotAngle = 60f;
                luz.range = 18f;
                luz.intensity = 9f;                // es el premio de poner el fusible: que se note
                luz.color = new Color(1f, 0.74f, 0.45f);
                luz.shadows = l.nombre == "FarolaLote_1" || l.nombre == "FarolaLote_0" ? LightShadows.Soft : LightShadows.None;
                lt.modo = l.nombre == "FarolaLote_3" ? LamparaTerror.Modo.Parpadea : LamparaTerror.Modo.Tenue;
                lt.enabled = false;            // la prende EnergiaExterior
                lote.Add(luz);
                globos.Add(malla);
            }
            else
            {
                // farola de globo del andador: luz cálida alrededor
                go.transform.position = p + Vector3.down * 0.3f;
                luz.type = LightType.Point;
                luz.range = 10f;
                luz.intensity = 2.2f;
                luz.color = new Color(1f, 0.83f, 0.6f);
                luz.shadows = LightShadows.None;                 // una puntual con sombra son 6 mapas
                lt.modo = l.nombre == "Farola_3" ? LamparaTerror.Modo.Parpadea
                        : l.nombre == "Farola_1" ? LamparaTerror.Modo.Muriendo : LamparaTerror.Modo.Tenue;
            }
            n++;
        }

        // dos reflectores de la fachada junto al acceso (uno falla)
        foreach (string f in new[] { "Flood_A_05", "Flood_A_06" })
        {
            Transform pieza = Hijo(ext, f);
            if (pieza == null) continue;
            Vector3 p = pieza.GetComponent<Renderer>().bounds.center + Vector3.down * 0.15f;
            var go = new GameObject("Luz_" + f);
            go.transform.SetParent(root.transform, false);
            go.transform.position = p;
            go.transform.rotation = Quaternion.LookRotation(new Vector3(p.x + 5f, 0f, p.z) - p);
            var luz = go.AddComponent<Light>();
            luz.type = LightType.Spot;
            luz.spotAngle = 80f;
            luz.innerSpotAngle = 35f;
            luz.range = 16f;
            luz.intensity = 3.5f;
            luz.color = new Color(0.82f, 0.88f, 1f);
            luz.shadows = f == "Flood_A_05" ? LightShadows.Soft : LightShadows.None;
            var lt = go.AddComponent<LamparaTerror>();
            lt.alAireLibre = true;
            lt.radioMonstruo = 9f;
            lt.modo = f == "Flood_A_06" ? LamparaTerror.Modo.Parpadea : LamparaTerror.Modo.Tenue;
            n++;
        }

        // baliza del portón: un foco que gira (EnergiaExterior)
        var bgo = new GameObject("Luz_Baliza");
        bgo.transform.SetParent(root.transform, false);
        bgo.transform.SetPositionAndRotation(V(d.porton.baliza), Quaternion.Euler(12f, 0f, 0f));
        var bl = bgo.AddComponent<Light>();
        bl.type = LightType.Spot;
        bl.spotAngle = 55f;
        bl.range = 20f;
        bl.intensity = 7f;
        bl.color = new Color(1f, 0.55f, 0.1f);
        bl.shadows = LightShadows.None;

        // testigo del gabinete: un LED rojo que parpadea en lo oscuro (se ve desde el otro lado
        // del estacionamiento) y queda verde cuando hay corriente
        Vector3 gc = V(d.gabinete.centro), gt = V(d.gabinete.tam);
        var tgo = new GameObject("Luz_TestigoGabinete");
        tgo.transform.SetParent(root.transform, false);
        tgo.transform.position = new Vector3(gc.x + 0.35f, gc.y + gt.y * 0.5f - 0.12f, gc.z - gt.z * 0.5f - 0.10f);
        var tl = tgo.AddComponent<Light>();
        tl.type = LightType.Point;
        tl.range = 3.2f;
        tl.intensity = 1.6f;
        tl.color = new Color(1f, 0.08f, 0.04f);
        tl.shadows = LightShadows.None;

        var energia = root.AddComponent<EnergiaExterior>();
        energia.farolas = lote.ToArray();
        energia.globos = globos.ToArray();
        energia.baliza = bl;
        Transform bm = Hijo(ext, "N3_Baliza");
        energia.balizaMalla = bm != null ? bm.GetComponent<Renderer>() : null;
        energia.testigo = tl;
        log.Add($"luces: {n} farolas y reflectores ({lote.Count} del estacionamiento apagadas hasta el fusible) + baliza");
    }

    static Material Cielo(Vector3 haciaLuna)
    {
        if (!File.Exists(RutaCielo))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RutaCielo));
            const int W = 4096, H = 2048;
            var px = new Color[W * H];
            Color cenit = new(0.004f, 0.006f, 0.014f), horizonte = new(0.030f, 0.036f, 0.050f), suelo = new(0.012f, 0.013f, 0.016f);
            for (int y = 0; y < H; y++)
            {
                float alt = Mathf.Cos((1f - (y + 0.5f) / H) * Mathf.PI);     // y del rayo: 1 cenit, -1 nadir
                Color c = alt >= 0f ? Color.Lerp(horizonte, cenit, Mathf.Pow(alt, 0.45f))
                                    : Color.Lerp(horizonte, suelo, Mathf.Clamp01(-alt * 4f));
                for (int x = 0; x < W; x++) px[y * W + x] = c;
            }
            // estrellas (lineales, se suman)
            var rnd = new System.Random(11);
            for (int i = 0; i < 5200; i++)
            {
                Vector3 dir = new((float)(rnd.NextDouble() * 2 - 1), (float)(rnd.NextDouble() * 2 - 1), (float)(rnd.NextDouble() * 2 - 1));
                if (dir.sqrMagnitude > 1f || dir.sqrMagnitude < 0.01f || dir.normalized.y < 0.04f) continue;
                dir.Normalize();
                float b = Mathf.Pow((float)rnd.NextDouble(), 7f) * 1.6f + 0.05f;
                b *= Mathf.Clamp01(dir.y * 5f);                                    // se apagan al horizonte
                Color tinte = Color.Lerp(new Color(0.75f, 0.85f, 1f), new Color(1f, 0.9f, 0.75f), (float)rnd.NextDouble());
                Pixel(px, W, H, dir, tinte * b);
                if (b > 0.7f)
                    for (int k = 0; k < 4; k++) Pixel(px, W, H, dir, tinte * b * 0.25f, k);
            }
            // luna
            Vector3 luna = haciaLuna.normalized;
            float latLuna = Mathf.Acos(Mathf.Clamp(luna.y, -1f, 1f));
            for (int y = 0; y < H; y++)
            {
                float lat = (1f - (y + 0.5f) / H) * Mathf.PI;
                if (Mathf.Abs(lat - latLuna) > 15f * Mathf.Deg2Rad) continue;     // solo los renglones del halo
                for (int x = 0; x < W; x++)
                {
                    float lon = (0.5f - (x + 0.5f) / W) * 2f * Mathf.PI;
                    Vector3 dir = new(Mathf.Sin(lat) * Mathf.Cos(lon), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Sin(lon));
                    float ang = Vector3.Angle(dir, luna);
                    if (ang > 14f) continue;
                    const float radio = 1.7f;
                    Color add = new Color(0.30f, 0.34f, 0.45f) * (0.25f * Mathf.Exp(-ang / 2.5f) + 0.06f * Mathf.Exp(-ang / 7f));
                    if (ang < radio)
                    {
                        float borde = Mathf.Sqrt(1f - (ang / radio) * (ang / radio));
                        float mares = 0.78f + 0.22f * Mathf.PerlinNoise(dir.x * 260f + 7f, dir.z * 260f + dir.y * 90f);
                        add += new Color(1.0f, 0.97f, 0.9f) * (1.4f * (0.55f + 0.45f * borde) * mares);
                    }
                    px[y * W + x] += add;
                }
            }
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false, true);
            for (int i = 0; i < px.Length; i++) px[i] = px[i].gamma;
            tex.SetPixels(px);
            File.WriteAllBytes(RutaCielo, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(RutaCielo);
            var ti = (TextureImporter)AssetImporter.GetAtPath(RutaCielo);
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.mipmapEnabled = false;
            ti.wrapModeU = TextureWrapMode.Repeat;
            ti.wrapModeV = TextureWrapMode.Clamp;
            ti.maxTextureSize = 4096;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }
        Material m = AssetDatabase.LoadAssetAtPath<Material>(RutaMatCielo);
        if (m == null)
        {
            m = new Material(Shader.Find("Skybox/Panoramic"));
            AssetDatabase.CreateAsset(m, RutaMatCielo);
        }
        m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(RutaCielo));
        m.SetFloat("_Exposure", 1f);
        m.SetFloat("_Rotation", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Unity (Skybox/Panoramic): u = 0.5 - atan2(z, x) / 2π, v = 1 - acos(y) / π
    static void Pixel(Color[] px, int W, int H, Vector3 dir, Color c, int vecino = -1)
    {
        float u = 0.5f - Mathf.Atan2(dir.z, dir.x) / (2f * Mathf.PI);
        float v = 1f - Mathf.Acos(Mathf.Clamp(dir.y, -1f, 1f)) / Mathf.PI;
        int x = Mathf.Clamp((int)(u * W), 0, W - 1), y = Mathf.Clamp((int)(v * H), 0, H - 1);
        if (vecino == 0) x = (x + 1) % W; else if (vecino == 1) x = (x + W - 1) % W;
        else if (vecino == 2) y = Mathf.Min(y + 1, H - 1); else if (vecino == 3) y = Mathf.Max(y - 1, 0);
        px[y * W + x] += c;
    }

    // ------------------------------------------------------------------ juego

    static void Juego(Scene s, Datos d, Transform ext, List<string> log)
    {
        // arranque y textos
        var boot = Object.FindAnyObjectByType<LevelBootstrap>(FindObjectsInactive.Include);
        if (boot != null)
        {
            var so = new SerializedObject(boot);
            so.FindProperty("levelId").stringValue = "Level_03";
            SerializedProperty dif = so.FindProperty("startDifficulty");
            dif.enumValueIndex = System.Array.IndexOf(dif.enumNames, "Hard");
            so.FindProperty("clearRunProgressOnThisLevel").boolValue = false;   // el fusible viene del nivel 2
            so.ApplyModifiedPropertiesWithoutUndo();
            var hud = boot.GetComponent<LevelObjectiveHud>();
            if (hud != null)
            {
                var sh = new SerializedObject(hud);
                sh.FindProperty("levelTitle").stringValue = "Nivel 3 — El estacionamiento";
                SerializedProperty lines = sh.FindProperty("lines");
                string[] t =
                {
                    "Baja al estacionamiento: el portón está al norte, sobre la vialidad.",
                    "El portón no tiene corriente: pon el fusible en el gabinete eléctrico (esquina noreste).",
                    "Cuando abra, crúzalo. El motor hace ruido: él lo va a oír.",
                };
                lines.arraySize = t.Length;
                for (int i = 0; i < t.Length; i++) lines.GetArrayElementAtIndex(i).stringValue = t[i];
                sh.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // jugador
        GameObject jugador = GameObject.FindGameObjectWithTag("Player");
        if (jugador != null)
            jugador.transform.SetPositionAndRotation(Inicio, Quaternion.Euler(0f, InicioYaw, 0f));

        // monstruo y su ronda
        var cerebro = Object.FindAnyObjectByType<EnemyBrain>(FindObjectsInactive.Include);
        if (cerebro != null)
        {
            cerebro.transform.SetPositionAndRotation(Monstruo, Quaternion.Euler(0f, 120f, 0f));
            var agente = cerebro.GetComponent<NavMeshAgent>();
            if (agente != null) agente.radius = 0.30f;
            GameObject wps = Raiz(s, "EnemyWaypoints") ?? new GameObject("EnemyWaypoints");
            for (int i = wps.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(wps.transform.GetChild(i).gameObject);
            var lista = new Transform[Ronda.Length];
            for (int i = 0; i < Ronda.Length; i++)
            {
                var w = new GameObject("WP_" + i).transform;
                w.SetParent(wps.transform, false);
                w.position = Ronda[i];
                lista[i] = w;
            }
            var sc = new SerializedObject(cerebro);
            SerializedProperty wp = sc.FindProperty("waypoints");
            wp.arraySize = lista.Length;
            for (int i = 0; i < lista.Length; i++) wp.GetArrayElementAtIndex(i).objectReferenceValue = lista[i];
            sc.ApplyModifiedPropertiesWithoutUndo();
        }

        // objetos
        Mover(s, "Checkpoint_PC", new Vector3(11.6f, 0.045f, 24.6f), 90f);
        GameObject bateria = Mover(s, "Pickup_Battery", new Vector3(-21.4f, -0.70f, 44.2f));
        // (2026-11-22, balance) el nivel más oscuro tenía una sola batería: otra en la esquina
        // este, junto al contenedor, de camino al gabinete
        if (bateria != null && Raiz(s, "Pickup_Battery_2") == null)
        {
            GameObject b2 = Object.Instantiate(bateria);
            b2.name = "Pickup_Battery_2";
            SceneManager.MoveGameObjectToScene(b2, s);
        }
        Mover(s, "Pickup_Battery_2", new Vector3(20.5f, -0.70f, 49.6f));
        Mover(s, "Pickup_Lata", new Vector3(10.6f, 0.03f, 38.6f));     // en el andén, junto a la rampa
        Mover(s, "Pickup_Piedra", new Vector3(13.8f, 0.03f, 30.0f));
        Mover(s, "Pickup_Ladrillo", new Vector3(-24.3f, -0.71f, 41.3f));
        Mover(s, "Pickup_LlaveInglesa", new Vector3(-25.4f, -0.71f, 57.2f));
        Mover(s, "Pickup_Engrane", new Vector3(-21.8f, -0.70f, 64.3f));
        GameObject fusible = Mover(s, "Pickup_Fuse", new Vector3(13.3f, 0.045f, 22.7f));
        if (fusible != null && fusible.GetComponent<SoloSiFalta>() == null)
            fusible.AddComponent<SoloSiFalta>().itemId = "fuse_industrial";

        // gabinete = tablero
        var panel = Object.FindAnyObjectByType<ElectricalPanel>(FindObjectsInactive.Include);
        if (panel != null)
        {
            SinMalla(panel.gameObject);
            panel.transform.SetPositionAndRotation(V(d.gabinete.centro), Quaternion.identity);
            panel.transform.localScale = Vector3.one;          // era el cubo gris escalado de la fase 5
            var bc = Comp<BoxCollider>(panel.gameObject);
            bc.center = Vector3.zero;
            bc.size = V(d.gabinete.tam) + new Vector3(0.10f, 0.05f, 0.10f);
            var sp = new SerializedObject(panel);
            sp.FindProperty("promptNeedFuse").stringValue = "E — Poner el fusible en el tablero";
            sp.FindProperty("promptPowered").stringValue = "El tablero tiene corriente";
            sp.FindProperty("mensajeSinFusible").stringValue = "Necesitas el fusible.";
            sp.FindProperty("mensajeEncendido").stringValue = "Hay corriente: el portón se está abriendo. ¡Corre!";
            sp.ApplyModifiedPropertiesWithoutUndo();
        }

        // portón: la hoja de Blender se desliza; se gana al cruzar el trigger de atrás
        var porton = Object.FindAnyObjectByType<ExitGate>(FindObjectsInactive.Include);
        GameObject gana = Raiz(s, "Exit_WinTrigger");
        if (porton != null)
        {
            SinMalla(porton.gameObject);
            for (int i = porton.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(porton.transform.GetChild(i).gameObject);
            porton.transform.SetPositionAndRotation(V(d.porton.hoja), Quaternion.identity);
            porton.transform.localScale = Vector3.one;         // el cubo de la fase 5 venía a (3.2, 3, 0.25): la caja tapaba el hueco abierto
            var hoja = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FbxHoja), s);
            PrefabUtility.UnpackPrefabInstance(hoja, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            hoja.name = "Hoja";
            hoja.transform.SetParent(porton.transform, false);
            var bc = Comp<BoxCollider>(porton.gameObject);
            bc.center = new Vector3(0f, 1.17f, 0f);
            bc.size = new Vector3(d.porton.largo, 2.34f, 0.16f);
            var rb = Comp<Rigidbody>(porton.gameObject);
            rb.isKinematic = true;
            rb.useGravity = false;
            var sg = new SerializedObject(porton);
            sg.FindProperty("openOffset").vector3Value = V(d.porton.abrir);
            sg.FindProperty("openSpeed").floatValue = 0.7f;                      // ~13 s en abrir del todo
            sg.FindProperty("promptLocked").stringValue = "E — El portón no tiene corriente";
            sg.FindProperty("promptOpen").stringValue = "Cruza el portón";
            sg.FindProperty("ruidoMotorRadio").floatValue = 14f;
            sg.FindProperty("ruidoMotorCada").floatValue = 1.5f;
            sg.FindProperty("mensajeSinCorriente").stringValue = "Sin corriente. El tablero del portón está en la esquina noreste del estacionamiento.";
            sg.FindProperty("mensajeAbriendo").stringValue = "Cruza el portón para salir.";
            if (gana != null) sg.FindProperty("winTrigger").objectReferenceValue = gana.GetComponent<Collider>();
            sg.ApplyModifiedPropertiesWithoutUndo();
        }
        if (gana != null)
        {
            gana.transform.SetPositionAndRotation(new Vector3(-27.95f, 0.6f, 68.4f), Quaternion.identity);
            gana.transform.localScale = Vector3.one;
            var bt = gana.GetComponent<BoxCollider>();
            bt.isTrigger = true;
            bt.center = Vector3.zero;
            bt.size = new Vector3(9.0f, 2.8f, 2.4f);
        }

        Escondites(s, d, log);
        Limites(s, log);
        log.Add("juego: jugador en el apron, monstruo en el estacionamiento (difícil), " +
                $"{Ronda.Length} puntos de ronda, gabinete y portón cableados");
    }

    static void Escondites(Scene s, Datos d, List<string> log)
    {
        var root = new GameObject(RootEscondites);
        SceneManager.MoveGameObjectToScene(root, s);
        foreach (DCont c in d.contenedores)
        {
            // su +z (yaw) es el frente: la tapa entreabierta deja ver hacia allá
            var go = new GameObject("Escondite_" + c.nombre);
            go.transform.SetParent(root.transform, false);
            go.transform.SetPositionAndRotation(V(c.pos), Quaternion.Euler(0f, c.yaw, 0f));
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.62f, 0f);
            bc.size = new Vector3(2.10f, 1.24f, 1.30f);
            var hide = new GameObject("HidePoint").transform;
            hide.SetParent(go.transform, false);
            hide.localPosition = new Vector3(0f, 1.24f, -0.02f);
            var sale = new GameObject("ExitPoint").transform;
            sale.SetParent(go.transform, false);
            sale.localPosition = new Vector3(0f, 0.05f, 1.35f);
            var spot = go.AddComponent<HideSpot>();
            var so = new SerializedObject(spot);
            so.FindProperty("hidePoint").objectReferenceValue = hide;
            so.FindProperty("exitPoint").objectReferenceValue = sale;
            so.FindProperty("interactCollider").objectReferenceValue = bc;
            so.FindProperty("promptEnter").stringValue = "E — Meterse al contenedor";
            so.FindProperty("promptExit").stringValue = "E — Salir del contenedor";
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        log.Add($"escondites: {d.contenedores.Count} contenedores de basura");
    }

    static void Limites(Scene s, List<string> log)
    {
        var root = new GameObject(RootLimites);
        SceneManager.MoveGameObjectToScene(root, s);
        // (centro, tamaño): paredes invisibles donde el modelo no cierra solo
        (string, Vector3, Vector3)[] cajas =
        {
            ("Sur_Apron", new(15.3f, 1.5f, 18.9f), new(11.2f, 3f, 0.4f)),         // el andador sigue al sur: no
            ("Sur_Vialidad", new(-27.6f, 2f, 39.95f), new(10.6f, 4f, 0.5f)),      // tras las barreras de concreto
        };
        foreach (var (nombre, c, t) in cajas)
        {
            var go = new GameObject("Limite_" + nombre);
            go.transform.SetParent(root.transform, false);
            go.transform.position = c;
            go.AddComponent<BoxCollider>().size = t;
        }
        log.Add($"límites: {cajas.Length} paredes invisibles (además de la cerca, los muros y las barreras)");
    }

    static GameObject Raiz(Scene s, string nombre)
    {
        foreach (GameObject g in s.GetRootGameObjects())
            if (g.name == nombre) return g;
        return null;
    }

    static GameObject Mover(Scene s, string nombre, Vector3 pos, float yaw = float.NaN)
    {
        GameObject g = Raiz(s, nombre);
        if (g == null) { Debug.LogWarning("[N3] No encuentro " + nombre); return null; }
        g.transform.position = pos;
        if (!float.IsNaN(yaw)) g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        return g;
    }

    // en el editor GetComponent devuelve un "null falso" que ?? no reconoce
    static T Comp<T>(GameObject g) where T : Component
    {
        T c = g.GetComponent<T>();
        return c != null ? c : g.AddComponent<T>();
    }

    static void SinMalla(GameObject g)
    {
        var mr = g.GetComponent<MeshRenderer>();
        if (mr != null) Object.DestroyImmediate(mr);
        var mf = g.GetComponent<MeshFilter>();
        if (mf != null) Object.DestroyImmediate(mf);
    }

    // ------------------------------------------------------------------ NavMesh

    static void Hornear(Scene s, Transform ext, List<string> log)
    {
        var surface = Comp<NavMeshSurface>(ext.gameObject);
        surface.agentTypeID = 0;
        surface.collectObjects = CollectObjects.Volume;
        // solo la zona jugable: el terreno sigue 100 m pero no hace falta hornearlo
        surface.center = ext.InverseTransformPoint(new Vector3(-5f, 2f, 45f)) ;
        surface.size = new Vector3(62f, 12f, 58f);
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.overrideVoxelSize = true;
        surface.voxelSize = 0.15f;

        // fuera del horneado lo que se mueve o no es piso
        var apagados = new List<GameObject>();
        void Apagar(GameObject g) { if (g != null && g.activeSelf) { g.SetActive(false); apagados.Add(g); } }
        Apagar(GameObject.FindGameObjectWithTag("Player"));
        var cerebro = Object.FindAnyObjectByType<EnemyBrain>();
        if (cerebro != null) Apagar(cerebro.gameObject);
        foreach (ItemPickup p in Object.FindObjectsByType<ItemPickup>()) Apagar(p.gameObject);
        try { surface.BuildNavMesh(); }
        finally { foreach (GameObject g in apagados) g.SetActive(true); }

        // caminos que tienen que existir
        var tri = NavMesh.CalculateTriangulation();
        var camino = new NavMeshPath();
        (string, Vector3, Vector3)[] pruebas =
        {
            ("apron → estacionamiento", new(15.5f, 0.05f, 24f), new(0f, -0.7f, 52f)),
            ("estacionamiento → gabinete", new(0f, -0.7f, 52f), new(19.5f, -0.7f, 61.5f)),
            ("estacionamiento → portón", new(0f, -0.7f, 52f), new(-27.9f, -0.71f, 63.5f)),
        };
        foreach (var (nombre, a, b) in pruebas)
        {
            bool ok = NavMesh.SamplePosition(a, out NavMeshHit ha, 1.5f, NavMesh.AllAreas)
                      && NavMesh.SamplePosition(b, out NavMeshHit hb, 1.5f, NavMesh.AllAreas)
                      && NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, camino);
            log.Add($"camino {nombre}: {(ok ? camino.status.ToString() : "sin NavMesh en un extremo")}");
        }
        log.Add($"NavMesh: {tri.indices.Length / 3} triángulos (voxel 0.15, radio 0.30)");
    }
}
#endif
