#if UNITY_EDITOR
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Opciones de gráficos (2026-11-21). Prepara el proyecto para los cinco niveles de calidad.
///
///   1 - Crear niveles de calidad
///       · PC_Renderer_Ligero: copia de PC_Renderer con el SSAO apagado. La cámara cambia a él
///         cuando el SSAO está en "No". Hace falta que EXISTA en el build: si todos los renderers
///         llevan SSAO, URP quita del build la variante de shader "sin SSAO" y apagarlo en el juego
///         ya no funciona.
///       · PC_RPAsset_MuyBajo / _Bajo / _Medio / _Alto: copias de PC_RPAsset (Ultra) con sus
///         ajustes (NivelesGraficos.Bases). Se copian como texto para que cada uno conserve su
///         GUID si ya existía: se puede volver a correr cuando cambie PC_RPAsset.
///       · QualitySettings: cinco niveles con esos nombres (el "PC" de antes pasa a "Ultra" sin
///         cambios; el "Mobile" de la plantilla de URP sale, el juego es de PC). Por defecto Ultra,
///         que es lo que se ve en el editor.
///   2 - Informe: qué trae cada nivel y qué sugeriría la detección en ESTA PC.
///   3 - Olvidar lo guardado: la próxima vez que se dé Play, se vuelve a detectar la PC.
///
/// PC_RPAsset (Ultra) solo cambia en una cosa: su lista de renderers suma el ligero (el que usa
/// por defecto sigue siendo PC_Renderer).
/// </summary>
public static class Dev_Graficos
{
    const string Menu = "Tools/TurnoNocturno/Gráficos/";
    const string RutaQuality = "ProjectSettings/QualitySettings.asset";

    // ------------------------------------------------------------------ 1. crear

    [MenuItem(Menu + "1 - Crear niveles de calidad (Muy bajo a Ultra)")]
    public static void CrearNiveles()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[Graficos] Sal de Play Mode primero.");
            return;
        }

        AssetDatabase.SaveAssets();   // lo que se copia como texto tiene que estar en disco

        var ultra = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(NivelesGraficos.RutaUltra);
        var normal = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(NivelesGraficos.RutaRenderer);
        if (ultra == null || normal == null)
        {
            Debug.LogError($"[Graficos] Falta {NivelesGraficos.RutaUltra} o {NivelesGraficos.RutaRenderer}.");
            return;
        }

        // 1. el renderer ligero
        var ligero = CopiarComoTexto<ScriptableRendererData>(NivelesGraficos.RutaRenderer,
            NivelesGraficos.RutaRendererLigero, "PC_Renderer", "PC_Renderer_Ligero");
        if (ligero == null)
            return;
        int apagados = 0;
        foreach (ScriptableRendererFeature f in ligero.rendererFeatures)
        {
            if (f == null || f.GetType().Name != "ScreenSpaceAmbientOcclusion")
                continue;
            f.SetActive(false);
            EditorUtility.SetDirty(f);
            apagados++;
        }
        EditorUtility.SetDirty(ligero);
        if (apagados == 0)
            Debug.LogWarning("[Graficos] PC_Renderer no tenía SSAO: el ligero queda igual al normal.");

        // 2. Ultra lleva los dos renderers (la cámara elige con o sin SSAO)
        PonerRenderers(ultra, normal, ligero);
        AssetDatabase.SaveAssets();

        // 3. los otros cuatro niveles
        var assets = new UniversalRenderPipelineAsset[NivelesGraficos.Cuantos];
        for (int i = 0; i < NivelesGraficos.Cuantos; i++)
        {
            NivelesGraficos.Base b = NivelesGraficos.Bases[i];
            if (b.asset == NivelesGraficos.RutaUltra)
            {
                assets[i] = ultra;
                continue;
            }

            string nombre = Path.GetFileNameWithoutExtension(b.asset);
            var rp = CopiarComoTexto<UniversalRenderPipelineAsset>(NivelesGraficos.RutaUltra, b.asset, "PC_RPAsset", nombre);
            if (rp == null)
                return;
            Configurar(rp, b);
            assets[i] = rp;
        }
        AssetDatabase.SaveAssets();

        // 4. QualitySettings
        ConfigurarQualitySettings(assets);
        AssetDatabase.SaveAssets();

        Debug.Log("[Graficos] Listo: 5 niveles de calidad (Muy bajo, Bajo, Medio, Alto, Ultra) y " +
                  $"PC_Renderer_Ligero ({apagados} SSAO apagado).");
        Informe();
    }

    /// <summary>Copia el .asset como texto con otro m_Name. Si el destino ya existía, su .meta (y su
    /// GUID) se quedan: lo que apunte a él no se rompe.</summary>
    static T CopiarComoTexto<T>(string origen, string destino, string nombreOrigen, string nombreDestino) where T : Object
    {
        string texto = File.ReadAllText(origen);
        string nuevo = Regex.Replace(texto, $@"(?m)^  m_Name: {Regex.Escape(nombreOrigen)}(\r?)$", $"  m_Name: {nombreDestino}$1");
        if (nuevo == texto)
        {
            Debug.LogError($"[Graficos] No encontré \"m_Name: {nombreOrigen}\" en {origen}.");
            return null;
        }

        File.WriteAllText(destino, nuevo);
        AssetDatabase.ImportAsset(destino, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        var a = AssetDatabase.LoadAssetAtPath<T>(destino);
        if (a == null)
            Debug.LogError($"[Graficos] No se pudo importar {destino}.");
        return a;
    }

    static void PonerRenderers(UniversalRenderPipelineAsset rp, ScriptableRendererData normal, ScriptableRendererData ligero)
    {
        var so = new SerializedObject(rp);
        SerializedProperty lista = so.FindProperty("m_RendererDataList");
        lista.arraySize = 2;
        lista.GetArrayElementAtIndex(0).objectReferenceValue = normal;
        lista.GetArrayElementAtIndex(1).objectReferenceValue = ligero;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(rp);
    }

    static void Configurar(UniversalRenderPipelineAsset rp, NivelesGraficos.Base b)
    {
        rp.renderScale = b.escala;
        rp.upscalingFilter = ConfigGraficos.Filtro(b.escala);
        rp.shadowDistance = b.distanciaSombra;
        rp.mainLightShadowmapResolution = b.atlasSombras;
        rp.additionalLightsShadowmapResolution = b.atlasSombras;

        // lo que no tiene setter público
        var so = new SerializedObject(rp);
        Entero(so, "m_AdditionalLightsShadowResolutionTierLow", b.tierBajo);
        Entero(so, "m_AdditionalLightsShadowResolutionTierMedium", b.tierMedio);
        Entero(so, "m_AdditionalLightsShadowResolutionTierHigh", b.tierAlto);
        Entero(so, "m_AdditionalLightsCookieResolution", b.cookies);
        Entero(so, "m_DefaultRendererIndex", b.rendererPorDefecto);
        // (2026-11-21) GPU Resident Drawer apagado: su ObjectDispatcher tumbó el editor dos veces
        // (null en EnsureTypeDispatchData, Unity 6.6.0f1). Ultra (PC_RPAsset) también va apagado.
        Entero(so, "m_GPUResidentDrawerMode", 0);
        SerializedProperty suaves = so.FindProperty("m_SoftShadowsSupported");
        if (suaves != null) suaves.boolValue = b.sombrasSuaves;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(rp);
    }

    static void Entero(SerializedObject so, string nombre, int valor)
    {
        SerializedProperty p = so.FindProperty(nombre);
        if (p == null)
        {
            Debug.LogWarning($"[Graficos] El URP asset no tiene {nombre}.");
            return;
        }
        p.intValue = valor;   // en los enum (resoluciones) guarda el valor, no el índice
    }

    static void ConfigurarQualitySettings(UniversalRenderPipelineAsset[] assets)
    {
        Object[] objs = AssetDatabase.LoadAllAssetsAtPath(RutaQuality);
        if (objs == null || objs.Length == 0)
        {
            Debug.LogError("[Graficos] No pude abrir " + RutaQuality);
            return;
        }

        var so = new SerializedObject(objs[0]);
        SerializedProperty lista = so.FindProperty("m_QualitySettings");

        // plantilla: "Ultra" si ya se corrió esto, si no el "PC" de antes
        int plantilla = -1;
        for (int i = 0; i < lista.arraySize; i++)
        {
            string n = lista.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue;
            if (n == NivelesGraficos.Nombres[NivelesGraficos.Ultra]) { plantilla = i; break; }
            if (n == "PC") plantilla = i;
        }
        if (plantilla < 0)
            plantilla = lista.arraySize - 1;

        // se queda solo la plantilla y se copia: todos parten de lo mismo que Ultra
        for (int i = lista.arraySize - 1; i >= 0; i--)
            if (i != plantilla)
                lista.DeleteArrayElementAtIndex(i);
        for (int i = 1; i < NivelesGraficos.Cuantos; i++)
            lista.InsertArrayElementAtIndex(0);

        for (int i = 0; i < NivelesGraficos.Cuantos; i++)
        {
            NivelesGraficos.Base b = NivelesGraficos.Bases[i];
            SerializedProperty e = lista.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("name").stringValue = NivelesGraficos.Nombres[i];
            e.FindPropertyRelative("customRenderPipeline").objectReferenceValue = assets[i];
            e.FindPropertyRelative("anisotropicTextures").intValue = b.anisotropico;
            e.FindPropertyRelative("streamingMipmapsMemoryBudget").floatValue = b.presupuestoMipmaps;
            e.FindPropertyRelative("lodBias").floatValue = b.lodBias;
            // los pone el juego según las opciones (Texturas, VSync)
            e.FindPropertyRelative("globalTextureMipmapLimit").intValue = 0;
            e.FindPropertyRelative("vSyncCount").intValue = 0;
        }

        so.FindProperty("m_CurrentQuality").intValue = NivelesGraficos.Ultra;
        SerializedProperty porPlataforma = so.FindProperty("m_PerPlatformDefaultQuality");
        if (porPlataforma != null && porPlataforma.isArray)
        {
            for (int i = 0; i < porPlataforma.arraySize; i++)
            {
                SerializedProperty valor = porPlataforma.GetArrayElementAtIndex(i).FindPropertyRelative("second");
                if (valor != null) valor.intValue = NivelesGraficos.Ultra;
            }
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(objs[0]);
        QualitySettings.SetQualityLevel(NivelesGraficos.Ultra, true);
    }

    // ------------------------------------------------------------------ 2. informe

    [MenuItem(Menu + "2 - Informe")]
    public static void Informe()
    {
        var sb = new StringBuilder();
        sb.AppendLine("[Graficos] INFORME");

        string[] nombres = QualitySettings.names;
        int actual = QualitySettings.GetQualityLevel();
        for (int q = 0; q < nombres.Length; q++)
        {
            var rp = QualitySettings.GetRenderPipelineAssetAt(q) as UniversalRenderPipelineAsset;
            string marca = q == actual ? " <- actual" : string.Empty;
            if (rp == null)
            {
                sb.AppendLine($"  {q} {nombres[q],-9} (sin URP asset){marca}");
                continue;
            }

            string renderers = string.Empty;
            foreach (ScriptableRendererData r in rp.rendererDataList)
                renderers += (r != null ? r.name : "null") + " ";
            sb.AppendLine($"  {q} {nombres[q],-9} {rp.name,-20} escala {rp.renderScale:0.00} ({rp.upscalingFilter}), " +
                          $"sombras {rp.shadowDistance:0} m atlas {rp.additionalLightsShadowmapResolution} " +
                          $"suaves={rp.supportsSoftShadows}, renderer {rp.rendererDataList.Length} [{renderers.Trim()}]{marca}");
        }

        var ligero = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(NivelesGraficos.RutaRendererLigero);
        if (ligero != null)
        {
            foreach (ScriptableRendererFeature f in ligero.rendererFeatures)
                if (f != null)
                    sb.AppendLine($"  PC_Renderer_Ligero: {f.name} activo={f.isActive}");
        }
        else sb.AppendLine("  (no existe PC_Renderer_Ligero: corre el 1)");

        int sugerido = ConfigGraficos.Detectar(out string razon);
        sb.AppendLine($"  Esta PC: {razon} -> {NivelesGraficos.Nombres[sugerido]}");
        sb.AppendLine($"  Guardado en PlayerPrefs: {PlayerPrefs.GetString("tn_graficos", "(nada: se detecta al dar Play)")}");
        Debug.Log(sb.ToString());
    }

    // ------------------------------------------------------------------ 3. olvidar

    [MenuItem(Menu + "3 - Olvidar lo guardado (vuelve a detectar la PC)")]
    public static void Olvidar()
    {
        ConfigGraficos.Olvidar();
        Debug.Log("[Graficos] Borrado. La próxima vez que se dé Play se detecta la PC y se elige el nivel.");
    }
}
#endif
