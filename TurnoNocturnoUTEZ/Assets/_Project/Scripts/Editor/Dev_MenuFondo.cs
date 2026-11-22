#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Fondo del menú principal (2026-11-22, recta final paso 4). El menú era una caja gris sobre un
/// piso de prueba; ahora detrás está el pasillo de Docencia 4 de noche, con el tema de terror:
///   · copia la raíz <c>Pasillo_UTEZ</c> de Level_01 (la versión al día del pasillo, solo arte:
///     el juego vive en otras raíces) y le arma su capa de terror (lámparas que fallan, plafón
///     roto, basura, niebla) con <see cref="Dev_TemaTerror.PrepararEscenaNueva"/>,
///   · copia la luz ambiente y los reflejos de Level_01,
///   · pone la cámara a la entrada del pasillo mirando al EXIT del fondo, con
///     <see cref="CamaraMenu"/> y el posproceso prendido,
///   · y al fondo, en la niebla, el monstruo quieto bajo una lámpara que parpadea: se ve a ratos.
/// Se puede volver a correr: borra lo que creó y lo rehace.
/// </summary>
public static class Dev_MenuFondo
{
    const string MainMenu = "Assets/_Project/Scenes/MainMenu.unity";
    const string Level01 = "Assets/_Project/Scenes/Level_01.unity";
    const string Monstruo = "Assets/_Project/Art/Prefabs/Personajes/Monstruo.prefab";

    static readonly Vector3 PosCamara = new(0f, 1.62f, 14.2f);
    static readonly Vector3 RotCamara = new(1.5f, 180f, 0f);          // hacia -z: el EXIT al fondo
    static readonly Vector3 PosMonstruo = new(0.45f, 0f, -8.5f);

    [MenuItem("Tools/TurnoNocturno/Menú/1 - Fondo del menú principal (pasillo de Docencia 4)")]
    public static void Crear()
    {
        if (Application.isPlaying) { Debug.LogError("[Menú] Sal de Play Mode primero."); return; }
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) { Debug.LogError("[Menú] Guarda las escenas abiertas primero."); return; }

        Scene menu = EditorSceneManager.OpenScene(MainMenu, OpenSceneMode.Single);
        string[] fuera = { "MenuFloor", "Directional Light", "Pasillo_UTEZ", "Terror", "Monstruo_Fondo", "Luz_Monstruo" };
        foreach (GameObject g in menu.GetRootGameObjects())
            if (System.Array.IndexOf(fuera, g.name) >= 0) Object.DestroyImmediate(g);

        // 1. el pasillo y la luz de Level_01
        Scene l1 = EditorSceneManager.OpenScene(Level01, OpenSceneMode.Additive);
        GameObject fuente = null;
        foreach (GameObject g in l1.GetRootGameObjects())
            if (g.name == "Pasillo_UTEZ") { fuente = g; break; }
        if (fuente == null)
        {
            Debug.LogError("[Menú] Level_01 no tiene la raíz Pasillo_UTEZ.");
            EditorSceneManager.CloseScene(l1, true);
            return;
        }
        SceneManager.SetActiveScene(l1);
        var amb = (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor,
                   RenderSettings.ambientGroundColor, RenderSettings.defaultReflectionMode, RenderSettings.customReflectionTexture,
                   RenderSettings.reflectionIntensity);
        SceneManager.SetActiveScene(menu);
        GameObject pasillo = Object.Instantiate(fuente);
        pasillo.name = "Pasillo_UTEZ";
        SceneManager.MoveGameObjectToScene(pasillo, menu);
        // en el menú nada se juega: fuera lo que tenga comportamiento (puertas, escondites...)
        int quitados = 0;
        foreach (MonoBehaviour mb in pasillo.GetComponentsInChildren<MonoBehaviour>(true))
            if (!(mb is LamparaTerror)) { Object.DestroyImmediate(mb); quitados++; }
        EditorSceneManager.CloseScene(l1, true);

        RenderSettings.ambientMode = amb.Item1;
        RenderSettings.ambientSkyColor = amb.Item2;
        RenderSettings.ambientEquatorColor = amb.Item3;
        RenderSettings.ambientGroundColor = amb.Item4;
        RenderSettings.defaultReflectionMode = amb.Item5;
        RenderSettings.customReflectionTexture = amb.Item6;
        RenderSettings.reflectionIntensity = amb.Item7;
        RenderSettings.skybox = null;
        RenderSettings.fog = false;

        // 2. tema de terror (lámparas, plafón, basura, volumen)
        bool terror = Dev_TemaTerror.PrepararEscenaNueva(menu);

        // 3. cámara
        Camera cam = null;
        foreach (GameObject g in menu.GetRootGameObjects())
            if (cam == null) cam = g.GetComponentInChildren<Camera>(true);
        if (cam == null) cam = new GameObject("Main Camera").AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.transform.SetPositionAndRotation(PosCamara, Quaternion.Euler(RotCamara));
        cam.fieldOfView = 58f;
        cam.nearClipPlane = 0.05f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        var datos = cam.GetUniversalAdditionalCameraData();
        datos.renderPostProcessing = true;
        datos.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        if (cam.GetComponent<CamaraMenu>() == null) cam.gameObject.AddComponent<CamaraMenu>();

        // 4. el monstruo al fondo, y la lámpara que lo deja ver a ratos
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Monstruo);
        if (prefab != null)
        {
            var m = (GameObject)PrefabUtility.InstantiatePrefab(prefab, menu);
            m.name = "Monstruo_Fondo";
            m.transform.SetPositionAndRotation(PosMonstruo, Quaternion.identity);   // de frente a la cámara
        }
        var lgo = new GameObject("Luz_Monstruo");
        SceneManager.MoveGameObjectToScene(lgo, menu);
        lgo.transform.position = PosMonstruo + new Vector3(-0.25f, 2.85f, 0.6f);
        var luz = lgo.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.range = 6f;
        luz.intensity = 1.5f;
        luz.color = new Color(1f, 0.88f, 0.7f);
        luz.shadows = LightShadows.Soft;
        var lt = lgo.AddComponent<LamparaTerror>();
        lt.modo = LamparaTerror.Modo.Parpadea;
        lt.radioMonstruo = 0f;

        EditorSceneManager.MarkSceneDirty(menu);
        EditorSceneManager.SaveScene(menu);
        Debug.Log($"[Menú] Fondo listo: pasillo de Level_01 ({quitados} componentes de juego quitados), " +
                  $"tema de terror {(terror ? "armado" : "no (el proyecto está en NORMAL)")}, cámara con CamaraMenu, monstruo al fondo.");
    }
}
#endif
