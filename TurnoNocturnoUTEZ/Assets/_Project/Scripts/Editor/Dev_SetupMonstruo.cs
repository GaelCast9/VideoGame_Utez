using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// Fase 7.3 — El monstruo (2026-09-18).
///
/// Monta lo que sale de Blender (props/11_monstruo.py + 12_monstruo_exportar.py):
///   · Mat_Monstruo con las texturas horneadas de la malla alta,
///   · el prefab Monstruo (FBX con armadura + CriaturaProcedural),
///   · y lo pone como lo que se VE del Enemy_Espectro de cada nivel: la cápsula se apaga pero
///     su lógica (EnemyBrain, NavMeshAgent, collider) sigue igual.
///
/// Menú: Tools/TurnoNocturno/Monstruo/...
/// </summary>
public static class Dev_SetupMonstruo
{
    const string Fbx       = "Assets/_Project/Art/Models/Personajes/SM_Monstruo.fbx";
    const string TexDir    = "Assets/_Project/Art/Textures/Personajes";
    const string MatDir    = "Assets/_Project/Art/Materials/Personajes";
    const string PrefabDir = "Assets/_Project/Art/Prefabs/Personajes";
    const string Prefab    = PrefabDir + "/Monstruo.prefab";

    static readonly string[] Niveles =
    {
        "Assets/_Project/Scenes/Level_01.unity",
        "Assets/_Project/Scenes/Level_02.unity",
        "Assets/_Project/Scenes/Level_03.unity",
    };

    [MenuItem("Tools/TurnoNocturno/Monstruo/1 - Material y prefab")]
    public static void MaterialYPrefab()
    {
        if (Application.isPlaying) { Debug.LogError("[Monstruo] Sal de Play Mode primero."); return; }
        Carpeta(MatDir);
        Carpeta(PrefabDir);

        // Trampa: si el FBX y las texturas llegaron en la misma pasada en que se tocó el
        // importador, se importaron con las reglas de fábrica (el normal map como textura
        // común en sRGB: Unity lo desempaqueta mal y oscurece islas al azar). Se reimporta.
        foreach (string dir in new[] { TexDir, Path.GetDirectoryName(Fbx).Replace('\\', '/') })
            AssetDatabase.ImportAsset(dir, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);

        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
        if (src == null) { Debug.LogError($"[Monstruo] Falta {Fbx}."); return; }

        Material mat = Material();
        var root = new GameObject("Monstruo");
        try
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.transform.SetParent(root.transform, false);
            inst.name = "SM_Monstruo";
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.sharedMaterial = mat;
                // la IK mueve las patas lejos de la pose de reposo: que los límites se
                // recalculen, si no la criatura desaparece al borde de la pantalla
                smr.updateWhenOffscreen = true;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            var cria = root.AddComponent<CriaturaProcedural>();
            Efectos(root.transform, cria);
            PrefabUtility.SaveAsPrefabAsset(root, Prefab);
        }
        finally { Object.DestroyImmediate(root); }
        AssetDatabase.SaveAssets();
        Debug.Log($"[Monstruo] Material y prefab listos en {PrefabDir}.");
    }

    [MenuItem("Tools/TurnoNocturno/Monstruo/2 - Ponerlo en los niveles")]
    public static void EnLosNiveles()
    {
        if (Application.isPlaying) { Debug.LogError("[Monstruo] Sal de Play Mode primero."); return; }
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        if (pf == null) { Debug.LogError("[Monstruo] Falta el prefab: corre el paso 1."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string volver = SceneManager.GetActiveScene().path;
        int n = 0;
        foreach (string ruta in Niveles)
        {
            if (!File.Exists(ruta)) continue;
            Scene esc = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
            foreach (var cerebro in Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include))
            {
                Transform en = cerebro.transform;
                Transform viejo = en.Find("Visual_Monstruo");
                if (viejo != null) Object.DestroyImmediate(viejo.gameObject);

                var vis = (GameObject)PrefabUtility.InstantiatePrefab(pf, en);
                vis.name = "Visual_Monstruo";
                var ag = en.GetComponent<NavMeshAgent>();
                float offset = ag != null ? ag.baseOffset : 0f;
                vis.transform.SetLocalPositionAndRotation(new Vector3(0f, -offset, 0f), Quaternion.identity);
                var so = new SerializedObject(vis.GetComponent<CriaturaProcedural>());
                so.FindProperty("raiz").objectReferenceValue = en;
                so.FindProperty("cerebro").objectReferenceValue = cerebro;
                so.ApplyModifiedPropertiesWithoutUndo();

                // la cápsula ya no se ve (su collider y la IA siguen)
                var mr = en.GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
                n++;
            }
            EditorSceneManager.MarkSceneDirty(esc);
            EditorSceneManager.SaveScene(esc);
        }
        if (!string.IsNullOrEmpty(volver) && File.Exists(volver))
            EditorSceneManager.OpenScene(volver, OpenSceneMode.Single);
        Debug.Log($"[Monstruo] {n} enemigos con el modelo nuevo.");
    }

    [MenuItem("Tools/TurnoNocturno/Monstruo/Todo (1 y 2)")]
    public static void Todo()
    {
        MaterialYPrefab();
        EnLosNiveles();
    }

    // ------------------------------------------------------------------ efectos (ronda 5)

    // Puntos del modelo (metros de Blender, 11_monstruo.py) pasados a Unity (-x, z, -y).
    static readonly Vector3[] Ojos = { new(0.036f, 1.680f, 0.559f), new(-0.036f, 1.680f, 0.559f) };
    static readonly (string hueso, Vector3 pos, float gotas)[] Goteros =
    {
        ("Cabeza", new Vector3(0f, 1.552f, 0.590f), 5f),      // la boca, entre los tentáculos
        ("Pecho", new Vector3(0f, 1.25f, 0.33f), 1.5f),       // lo que escurre al costillar
        ("Mano.R", new Vector3(0.68f, 0.19f, 0.93f), 2f),     // las garras (reptando: deja rastro)
        ("Mano.L", new Vector3(-0.68f, 0.19f, 0.93f), 2f),
    };

    /// <summary>
    /// Ojos que brillan (CriaturaProcedural los hace titilar) y sangre que gotea: cada gota que
    /// toca el piso deja una mancha que dura unos segundos, así que al caminar deja rastro.
    /// </summary>
    static void Efectos(Transform root, CriaturaProcedural cria)
    {
        var todos = root.GetComponentsInChildren<Transform>(true);
        Transform Hueso(string n)
        {
            foreach (var t in todos) if (t.name == n) return t;
            return null;
        }

        // ojos
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        var matOjo = MaterialEn($"{MatDir}/Mat_Mon_OjoBrillo.mat", unlit);
        matOjo.SetColor("_BaseColor", new Color(1f, 0.55f, 0.18f));
        EditorUtility.SetDirty(matOjo);
        Transform cabeza = Hueso("Cabeza");
        var ojos = new System.Collections.Generic.List<Renderer>();
        if (cabeza != null)
            foreach (Vector3 p in Ojos)
            {
                var o = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                o.name = "OjoBrillo";
                Object.DestroyImmediate(o.GetComponent<Collider>());
                o.transform.position = root.TransformPoint(p);
                o.transform.localScale = Vector3.one * 0.013f;
                o.transform.SetParent(cabeza, true);
                var r = o.GetComponent<Renderer>();
                r.sharedMaterial = matOjo;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ojos.Add(r);
            }
        var so = new SerializedObject(cria);
        var prop = so.FindProperty("ojos");
        prop.arraySize = ojos.Count;
        for (int i = 0; i < ojos.Count; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = ojos[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        // sangre
        Shader lit = Shader.Find("Universal Render Pipeline/Particles/Lit") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
        var matGota = MaterialEn($"{MatDir}/Mat_Mon_Gota.mat", lit);
        matGota.SetTexture("_BaseMap", TexturaSangre("Gota_Sangre", false));
        Transparente(matGota, new Color(0.30f, 0.012f, 0.010f, 1f));
        if (matGota.HasProperty("_Smoothness")) matGota.SetFloat("_Smoothness", 0.85f);
        var matMancha = MaterialEn($"{MatDir}/Mat_Mon_Mancha.mat", lit);
        matMancha.SetTexture("_BaseMap", TexturaSangre("Mancha_Sangre", true));
        Transparente(matMancha, new Color(0.22f, 0.008f, 0.006f, 0.95f));
        if (matMancha.HasProperty("_Smoothness")) matMancha.SetFloat("_Smoothness", 0.8f);
        foreach (var (nombre, pos, gotas) in Goteros)
        {
            Transform h = Hueso(nombre);
            if (h != null) Gotero(h, root.TransformPoint(pos), gotas, matGota, matMancha);
        }
    }

    static void Gotero(Transform padre, Vector3 pos, float porSegundo, Material gota, Material mancha)
    {
        var go = new GameObject("GotasSangre");
        go.transform.position = pos;
        go.transform.SetParent(padre, true);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 5f;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.12f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.017f);
        main.startColor = Color.white;
        main.gravityModifier = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 40;
        var em = ps.emission;
        em.rateOverTime = porSegundo;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.025f;
        var col = ps.collision;
        col.enabled = true;
        col.type = ParticleSystemCollisionType.World;
        col.mode = ParticleSystemCollisionMode.Collision3D;
        col.bounce = 0f;
        col.lifetimeLoss = 1f;
        col.quality = ParticleSystemCollisionQuality.Medium;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.035f;
        r.lengthScale = 1.6f;
        r.sharedMaterial = gota;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // la mancha: aparece donde cae la gota, se extiende un poco y se va secando
        var gm = new GameObject("Manchas");
        gm.transform.SetParent(go.transform, false);
        var pm = gm.AddComponent<ParticleSystem>();
        var mm = pm.main;
        mm.loop = false;
        mm.playOnAwake = false;
        mm.startLifetime = new ParticleSystem.MinMaxCurve(12f, 20f);
        mm.startSpeed = 0f;
        mm.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.10f);
        mm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        mm.startColor = Color.white;
        mm.simulationSpace = ParticleSystemSimulationSpace.World;
        mm.maxParticles = 120;
        var me = pm.emission;
        me.rateOverTime = 0f;
        me.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)1) });
        var tam = pm.sizeOverLifetime;
        tam.enabled = true;
        tam.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.02f, 1f), new Keyframe(1f, 1.05f)));
        var col2 = pm.colorOverLifetime;
        col2.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.55f, 0.45f, 0.45f), 1f) },
                     new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        col2.color = grad;
        var rm = gm.GetComponent<ParticleSystemRenderer>();
        rm.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        rm.sharedMaterial = mancha;
        rm.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var sub = ps.subEmitters;
        sub.enabled = true;
        sub.AddSubEmitter(pm, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing);
    }

    /// <summary>Textura de gota (redonda) o de mancha (salpicada, con gotitas alrededor).</summary>
    static Texture2D TexturaSangre(string nombre, bool mancha)
    {
        string path = $"{TexDir}/{nombre}.png";
        int n = mancha ? 128 : 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var rnd = new System.Random(mancha ? 17 : 3);
        var satelites = new System.Collections.Generic.List<Vector3>();
        if (mancha)
            for (int k = 0; k < 9; k++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = 0.30f + 0.17f * (float)rnd.NextDouble();
                satelites.Add(new Vector3(Mathf.Cos(a) * d, Mathf.Sin(a) * d, 0.02f + 0.04f * (float)rnd.NextDouble()));
            }
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n - 0.5f, v = (y + 0.5f) / n - 0.5f;
                float r = Mathf.Sqrt(u * u + v * v);
                float a;
                if (!mancha)
                    a = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.30f, 0.5f, r));
                else
                {
                    float ang = Mathf.Atan2(v, u);
                    float borde = 0.22f + 0.07f * Mathf.PerlinNoise(Mathf.Cos(ang) * 2.5f + 3f, Mathf.Sin(ang) * 2.5f + 3f)
                                  + 0.04f * Mathf.PerlinNoise(Mathf.Cos(ang) * 7f + 9f, Mathf.Sin(ang) * 7f + 9f);
                    a = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(borde - 0.015f, borde + 0.01f, r));
                    foreach (var s in satelites)
                    {
                        float ds = Mathf.Sqrt((u - s.x) * (u - s.x) + (v - s.y) * (v - s.y));
                        a = Mathf.Max(a, Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(s.z - 0.006f, s.z + 0.006f, ds)));
                    }
                }
                // el borde de la mancha, más oscuro (la sangre se seca de afuera hacia adentro)
                float c = mancha ? Mathf.Lerp(0.75f, 1f, Mathf.InverseLerp(0.26f, 0.05f, r)) : 1f;
                tex.SetPixel(x, y, new Color(c, c, c, a));
            }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.mipmapEnabled = true;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material MaterialEn(string path, Shader sh)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = sh;
        return m;
    }

    static void Transparente(Material m, Color tinte)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetColor("_BaseColor", tinte);
        // "conservar el brillo" deja el reflejo aunque el píxel sea transparente: cada gota
        // se veía como un cuadrito claro sobre el piso
        if (m.HasProperty("_BlendModePreserveSpecular")) m.SetFloat("_BlendModePreserveSpecular", 0f);
        var gui = System.Type.GetType("UnityEditor.BaseShaderGUI, Unity.RenderPipelines.Universal.Editor");
        var setup = gui?.GetMethod("SetupMaterialBlendMode", new[] { typeof(Material) });
        if (setup != null) setup.Invoke(null, new object[] { m });
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
    }

    static Material Material()
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        string path = $"{MatDir}/Mat_Monstruo.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = sh;
        Tex(mat, "_BaseMap", $"{TexDir}/BK_Monstruo_BaseColor.png");
        if (Tex(mat, "_BumpMap", $"{TexDir}/BK_Monstruo_Normal.png"))
        {
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_BumpScale", 1.2f);    // las estrías del músculo se tienen que leer
        }
        if (Tex(mat, "_MetallicGlossMap", $"{TexDir}/BK_Monstruo_MetallicSmoothness.png"))
        {
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_SmoothnessTextureChannel", 0f);
            mat.SetFloat("_Smoothness", 1f);
            mat.SetFloat("_Metallic", 1f);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static bool Tex(Material m, string prop, string path)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (t == null) return false;
        m.SetTexture(prop, t);
        return true;
    }

    static void Carpeta(string ruta)
    {
        if (!Directory.Exists(ruta))
        {
            Directory.CreateDirectory(ruta);
            AssetDatabase.Refresh();
        }
    }
}
