#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Rendimiento (2026-09-23, ronda 10). El usuario reportó tirones. Lo que se encontró midiendo:
///
///   1. SIETE lámparas con sombras suaves solo en Level_01. Cada luz de punto con sombra son
///      seis mapas por frame: 42 en total, y URP avisaba de que ya no cabían en el atlas.
///   2. Distancia de sombra 50 m y cascadas 4, en un edificio donde no se ve a más de 20.
///   3. SSAO a resolución completa.
///   4. `RequireOpaqueTexture` encendido sin que ningún shader use `_CameraOpaqueTexture`:
///      una copia de toda la pantalla cada frame, para nada.
///   5. 70 texturas de 2048 (y 117 de 1024) residentes a la vez: ~600 MB de VRAM.
///
/// Este menú arregla 1-5 y deja el proyecto medible:
///   1 - Ajustes de render      (URP asset + SSAO + niebla)
///   2 - Streaming de mipmaps   (las texturas horneadas cargan solo el nivel que se ve)
///   3 - Gestor de sombras      (en Level_01: solo las lámparas cercanas proyectan)
///   4 - Hornear occlusion culling
///   5 - Informe                (qué hay cargado y cuánto pesa)
///   Todo (1 + 2 + 3)
/// </summary>
public static class Dev_Optimizacion
{
    const string RPAsset = "Assets/Settings/PC_RPAsset.asset";
    const string Renderer = "Assets/Settings/PC_Renderer.asset";
    const string Level01 = "Assets/_Project/Scenes/Level_01.unity";

    static readonly string[] CarpetasTextura =
    {
        "Assets/_Project/Art/Textures/PasilloUTEZ",
        "Assets/_Project/Art/Textures/AulasUTEZ",
        "Assets/_Project/Art/Textures/Props",
        "Assets/_Project/Art/Textures/Personajes",
        "Assets/_Project/Art/Terror/Textures/Basura",
    };

    /// <summary>Las escenas del edificio, para hornear occlusion y para el informe.</summary>
    public static readonly string[] Escenas =
    {
        "Assets/_Project/Scenes/Level_01.unity",
        "Assets/_Project/Scenes/Aula_101.unity",
        "Assets/_Project/Scenes/Aula_102.unity",
        "Assets/_Project/Scenes/Aula_103.unity",
        "Assets/_Project/Scenes/Lab_Computo.unity",
        "Assets/_Project/Scenes/Bano_Mujeres.unity",
        "Assets/_Project/Scenes/Ala_Soporte.unity",
        "Assets/_Project/Scenes/Vestibulo.unity",
        "Assets/_Project/Scenes/Pasillo_P2.unity",
        // planta alta (2026-11-21)
        "Assets/_Project/Scenes/Aula_201.unity",
        "Assets/_Project/Scenes/Aula_202.unity",
        "Assets/_Project/Scenes/Lab_Computo_P2.unity",
        "Assets/_Project/Scenes/Bano_Mujeres_P2.unity",
    };

    // ------------------------------------------------------------------ 1. render

    [MenuItem("Tools/TurnoNocturno/Rendimiento/1 - Ajustes de render (URP)")]
    public static void AjustesDeRender()
    {
        var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(RPAsset);
        if (rp == null) { Debug.LogError($"[Opt] Falta {RPAsset}"); return; }

        var so = new SerializedObject(rp);
        // 22 m: el pasillo mide 3.7 de ancho y la sala más larga 14. Con 50 m el mapa de
        // sombra reparte su resolución en terreno que nunca se ve.
        Fijar(so, "m_ShadowDistance", 22f);
        Fijar(so, "m_ShadowCascadeCount", 2);
        // suave de baja calidad: la diferencia no se nota con la niebla y el grano encima
        Fijar(so, "m_SoftShadowQuality", 1);
        Fijar(so, "m_AdditionalLightsShadowmapResolution", 2048);
        // nadie usa _CameraOpaqueTexture (se comprobó con grep en shaders y scripts)
        Fijar(so, "m_RequireOpaqueTexture", false);
        Fijar(so, "m_RequireDepthTexture", true);     // la niebla y el SSAO sí la necesitan
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(rp);

        // --- SSAO a media resolución
        int ssao = 0;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(Renderer))
        {
            if (o == null || !o.GetType().Name.Contains("ScreenSpaceAmbientOcclusion")) continue;
            var s = new SerializedObject(o);
            var set = s.FindProperty("m_Settings");
            if (set != null)
            {
                var down = set.FindPropertyRelative("Downsample");
                if (down != null) down.boolValue = true;
                var blur = set.FindPropertyRelative("BlurQuality");
                if (blur != null) blur.enumValueIndex = 1;      // medium
                var inten = set.FindPropertyRelative("Intensity");
                if (inten != null && inten.floatValue > 0.4f) inten.floatValue = 0.4f;
            }
            s.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(o);
            ssao++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[Opt] Render: sombras a 22 m, 2 cascadas, suave baja, sin copia de opacos; " +
                  $"SSAO a media resolución ({ssao}).");
    }

    static void Fijar(SerializedObject so, string prop, float v)
    {
        var p = so.FindProperty(prop);
        if (p == null) { Debug.LogWarning($"[Opt] no existe {prop}"); return; }
        if (p.propertyType == SerializedPropertyType.Float) p.floatValue = v;
        else p.intValue = (int)v;
    }

    static void Fijar(SerializedObject so, string prop, int v)
    {
        var p = so.FindProperty(prop);
        if (p == null) { Debug.LogWarning($"[Opt] no existe {prop}"); return; }
        if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = v;
        else p.intValue = v;
    }

    static void Fijar(SerializedObject so, string prop, bool v)
    {
        var p = so.FindProperty(prop);
        if (p == null) { Debug.LogWarning($"[Opt] no existe {prop}"); return; }
        p.boolValue = v;
    }

    // ------------------------------------------------------------------ 2. texturas

    [MenuItem("Tools/TurnoNocturno/Rendimiento/2 - Streaming de mipmaps en las texturas")]
    public static void StreamingDeMipmaps()
    {
        int n = 0, ya = 0;
        foreach (string carpeta in CarpetasTextura)
        {
            if (!AssetDatabase.IsValidFolder(carpeta)) continue;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { carpeta }))
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(ruta) as TextureImporter;
                if (ti == null) continue;
                if (ti.streamingMipmaps && ti.mipmapEnabled) { ya++; continue; }
                ti.mipmapEnabled = true;
                ti.streamingMipmaps = true;
                ti.streamingMipmapsPriority = 0;
                EditorUtility.SetDirty(ti);
                ti.SaveAndReimport();
                n++;
            }
        }
        // el presupuesto y el interruptor van en QualitySettings (todas las calidades). Desde las
        // opciones de gráficos (2026-11-21) cada nivel trae el suyo (NivelesGraficos.Bases).
        int antes = QualitySettings.GetQualityLevel();
        for (int q = 0; q < QualitySettings.names.Length; q++)
        {
            QualitySettings.SetQualityLevel(q, false);
            QualitySettings.streamingMipmapsActive = true;
            float presupuesto = NivelesGraficos.PresupuestoPara(QualitySettings.names[q]);
            QualitySettings.streamingMipmapsMemoryBudget = presupuesto > 0f ? presupuesto : 384f;
            QualitySettings.streamingMipmapsMaxLevelReduction = 2;
            QualitySettings.streamingMipmapsAddAllCameras = true;
            QualitySettings.streamingMipmapsMaxFileIORequests = 512;
        }
        QualitySettings.SetQualityLevel(antes, true);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Opt] Streaming de mipmaps: {n} texturas cambiadas ({ya} ya lo tenían). " +
                  "Presupuesto: el de cada nivel de gráficos (128 MB en Muy bajo ... 384 en Ultra).");
    }

    // ------------------------------------------------------------------ 3. gestor de sombras

    [MenuItem("Tools/TurnoNocturno/Rendimiento/3 - Gestor de sombras en Level_01")]
    public static void PonerGestorDeSombras()
    {
        if (Application.isPlaying) { Debug.LogError("[Opt] Sal de Play Mode primero."); return; }
        Scene s = SceneManager.GetActiveScene();
        if (s.path != Level01) s = EditorSceneManager.OpenScene(Level01, OpenSceneMode.Single);

        var ya = Object.FindFirstObjectByType<GestorSombras>();
        if (ya == null)
        {
            var padre = GameObject.Find("Sistemas") ?? GameObject.Find("Pasillo_UTEZ");
            var go = new GameObject("GestorSombras");
            if (padre != null) go.transform.SetParent(padre.transform, false);
            go.AddComponent<GestorSombras>();
            Debug.Log("[Opt] GestorSombras añadido a Level_01.");
        }
        else Debug.Log("[Opt] Level_01 ya tenía GestorSombras.");

        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);
    }

    // ------------------------------------------------------------------ 4. occlusion

    [MenuItem("Tools/TurnoNocturno/Rendimiento/4 - Hornear occlusion culling")]
    public static void HornearOcclusion()
    {
        if (Application.isPlaying) { Debug.LogError("[Opt] Sal de Play Mode primero."); return; }
        // Se hornea con TODAS las escenas del edificio abiertas: comparten coordenadas y así
        // los muros de una tapan lo de la otra.
        Scene baseScene = EditorSceneManager.OpenScene(Escenas[0], OpenSceneMode.Single);
        for (int i = 1; i < Escenas.Length; i++)
        {
            if (!File.Exists(Escenas[i])) continue;
            EditorSceneManager.OpenScene(Escenas[i], OpenSceneMode.Additive);
        }
        StaticOcclusionCulling.smallestOccluder = 1.2f;   // un muro de 1.2 m ya tapa
        StaticOcclusionCulling.smallestHole = 0.35f;      // el hueco de una puerta
        StaticOcclusionCulling.backfaceThreshold = 100f;
        StaticOcclusionCulling.Compute();
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[Opt] Occlusion culling horneado con las escenas del edificio abiertas.");
    }

    // ------------------------------------------------------------------ 5. informe

    [MenuItem("Tools/TurnoNocturno/Rendimiento/5 - Informe")]
    public static void Informe()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("[Opt] INFORME");

        var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(RPAsset);
        if (rp != null)
            sb.AppendLine($"  URP: sombras {rp.shadowDistance:F0} m, cascadas {rp.shadowCascadeCount}, " +
                          $"atlas {rp.additionalLightsShadowmapResolution}, opacos={rp.supportsCameraOpaqueTexture}");

        long bytes = 0;
        int n2048 = 0, n1024 = 0, otras = 0, sinStream = 0;
        foreach (string carpeta in CarpetasTextura)
        {
            if (!AssetDatabase.IsValidFolder(carpeta)) continue;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { carpeta }))
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
                if (t == null) continue;
                bytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t);
                if (t.width >= 2048) n2048++;
                else if (t.width >= 1024) n1024++;
                else otras++;
                var ti = AssetImporter.GetAtPath(ruta) as TextureImporter;
                if (ti != null && !ti.streamingMipmaps) sinStream++;
            }
        }
        sb.AppendLine($"  texturas horneadas: {n2048} de 2048, {n1024} de 1024, {otras} menores " +
                      $"= {bytes / 1048576} MB; sin streaming: {sinStream}");

        foreach (string ruta in Escenas)
        {
            if (!File.Exists(ruta)) continue;
            var texto = File.ReadAllText(ruta);
            int luces = System.Text.RegularExpressions.Regex.Matches(texto, "!u!108 &").Count;
            int rends = System.Text.RegularExpressions.Regex.Matches(texto, "!u!23 &").Count;
            sb.AppendLine($"  {Path.GetFileNameWithoutExtension(ruta),-14} {rends,5} renderers, {luces,4} luces, " +
                          $"{new FileInfo(ruta).Length / 1024,6} KB");
        }
        Debug.Log(sb.ToString());
    }

    [MenuItem("Tools/TurnoNocturno/Rendimiento/Todo (1 + 2 + 3)")]
    public static void Todo()
    {
        AjustesDeRender();
        StreamingDeMipmaps();
        PonerGestorDeSombras();
        Informe();
    }
}
#endif
