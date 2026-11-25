using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class Dev_SetupDocencia3
{
    const string Scenes = "Assets/_Project/Scenes/";
    const string Exterior = Scenes + "Level_03.unity";
    const string Nivel = Scenes + "Level_Docencia3.unity";
    const string Arte = "Assets/_Project/Art/";

    [MenuItem("Tools/TurnoNocturno/Docencia 3/Construir nivel y conectar acceso")]
    public static void Construir()
    {
        if (Application.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EditorSceneManager.OpenScene(Scenes + "Level_01.unity");
        File.Copy(Scenes + "Level_01.unity", Nivel, overwrite: true);
        AssetDatabase.ImportAsset(Nivel, ImportAssetOptions.ForceSynchronousImport);
        Scene escena = EditorSceneManager.OpenScene(Nivel);
        string[] conservar = { "Player", "Directional Light", "GameOverDirector",
            "LevelBootstrap", "PauseMenu", "GameplayHud", "Global Volume" };
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            if (!conservar.Contains(raiz.name))
                Object.DestroyImmediate(raiz);
        }

        var jugador = escena.GetRootGameObjects().Single(o => o.name == "Player");
        jugador.transform.SetPositionAndRotation(new Vector3(2.2f, 0.05f, 1f), Quaternion.identity);
        // La escena base conserva datos de oclusión horneados para Docencia 4.
        var camara = jugador.GetComponentInChildren<Camera>(true);
        camara.useOcclusionCulling = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(camara);
        escena.GetRootGameObjects().Single(o => o.name == "Directional Light").SetActive(false);
        RenderSettings.skybox = null;
        RenderSettings.fog = false;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.19f, 0.19f, 0.22f);

        var bootstrap = escena.GetRootGameObjects().Single(o => o.name == "LevelBootstrap");
        Object.DestroyImmediate(bootstrap.GetComponent<TutorialInicial>());
        var nivel = new SerializedObject(bootstrap.GetComponent<LevelBootstrap>());
        nivel.FindProperty("levelId").stringValue = "Level_Docencia3";
        nivel.FindProperty("clearRunProgressOnThisLevel").boolValue = false;
        nivel.FindProperty("showLevelBanner").boolValue = false;
        nivel.ApplyModifiedPropertiesWithoutUndo();

        var edificio = new GameObject("Docencia_3").transform;
        Material piso = MaterialPasillo("FloorTile");
        Material muro = MaterialPasillo("WallBay");
        Material columna = MaterialPasillo("PillarRed");
        Material techo = MaterialPasillo("CeilingTile");
        Material encendida = MaterialPasillo("CeilingLampOn");

        for (int tramo = 0; tramo < 10; tramo++)
        {
            float z = 2f * tramo;
            Bloque(edificio, "Piso", new Vector3(0, -0.15f, z), new Vector3(7, 0.3f, 2), piso);
            Bloque(edificio, "Techo", new Vector3(0, 3.25f, z), new Vector3(7, 0.2f, 2), techo);
            Bloque(edificio, "Muro", new Vector3(-3.5f, 1.55f, z), new Vector3(0.2f, 3.2f, 2), muro);
            Bloque(edificio, "Muro", new Vector3(3.5f, 1.55f, z), new Vector3(0.2f, 3.2f, 2), muro);
            if (tramo % 2 == 0)
            {
                Bloque(edificio, "Pilar", new Vector3(-3.25f, 1.55f, z), new Vector3(0.4f, 3.2f, 0.45f), columna);
                Bloque(edificio, "Luminaria", new Vector3(0, 3.09f, z), new Vector3(1.35f, 0.09f, 0.32f), encendida);
                Iluminar(edificio, new Vector3(0, 2.85f, z), new Color(0.75f, 0.85f, 1f), 12f, 7f);
            }
        }
        Bloque(edificio, "Muro_Acceso", new Vector3(0, 1.55f, -1), new Vector3(7, 3.2f, 0.25f), muro);
        Bloque(edificio, "Muro_Fondo", new Vector3(0, 1.55f, 19), new Vector3(7, 3.2f, 0.25f), muro);
        Bloque(edificio, "Anden_Seguro", new Vector3(2.25f, 0.02f, 8), new Vector3(2.2f, 0.04f, 15), columna);
        var placa = Bloque(edificio, "Placa_de_Presion", new Vector3(0, 0.05f, 4.5f),
            new Vector3(1.8f, 0.1f, 1.7f), columna);
        var barrera = new GameObject("Reja_Bloqueada").transform;
        barrera.SetParent(edificio);
        for (int barra = -10; barra <= 10; barra++)
            Bloque(barrera, "Barrote", new Vector3(barra * 0.33f, 1.6f, 15.6f),
                new Vector3(0.13f, 3.2f, 0.18f), columna);
        var colision = barrera.gameObject.AddComponent<BoxCollider>();
        colision.center = new Vector3(0, 1.6f, 15.6f);
        colision.size = new Vector3(7, 3.2f, 0.2f);

        var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(Arte + "Models/Personajes/SM_Monstruo.fbx");
        var vigilante = new GameObject("El_Vigilante");
        vigilante.transform.SetPositionAndRotation(new Vector3(0, 0, 13.4f), Quaternion.Euler(0, 180, 0));
        var visual = (GameObject)PrefabUtility.InstantiatePrefab(modelo, vigilante.transform);
        foreach (Collider collider in visual.GetComponentsInChildren<Collider>())
            collider.enabled = false;
        Iluminar(vigilante.transform, new Vector3(0, 1.5f, 0.9f), new Color(1f, 0.24f, 0.16f), 5f, 3f);
        Transform salida = CrearPortal(edificio, "Salida_Docencia3", new Vector3(2, 1.2f, 18.6f), "Level_03",
            "E — Volver al exterior de la UTEZ", "SALIDA");
        vigilante.AddComponent<VigilanteMirada>().Configurar(placa.transform, barrera.gameObject,
            placa.GetComponent<Renderer>(), encendida, salida);
        EditorSceneManager.SaveScene(escena);

        Scene exterior = EditorSceneManager.OpenScene(Exterior);
        GameObject anterior = exterior.GetRootGameObjects().FirstOrDefault(o => o.name == "Portal_Docencia3");
        if (anterior != null)
            Object.DestroyImmediate(anterior);
        Transform acceso = CrearPortal(null, "Portal_Docencia3", new Vector3(20.42f, 1.24f, 21.6f),
            "Level_Docencia3", "E — Entrar a Docencia 3", "DOCENCIA 3", 90f);
        var gabinete = Object.FindAnyObjectByType<ElectricalPanel>();
        acceso.GetComponent<BuildingPortalDoor>().CerrarAlActivar(gabinete, "El portón ya tiene corriente. Ve a la salida.");
        EditorSceneManager.SaveScene(exterior);
        if (!EditorBuildSettings.globalScenes.Any(s => s.path == Nivel))
            EditorBuildSettings.globalScenes = EditorBuildSettings.globalScenes
                .Append(new EditorBuildSettingsScene(Nivel, true)).ToArray();
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(Nivel);
    }

    static Material MaterialPasillo(string pieza) =>
        AssetDatabase.LoadAssetAtPath<Material>(Arte + $"Terror/Materials/PasilloUTEZ/Mat_UTEZ_{pieza}.mat");

    static GameObject Bloque(Transform padre, string nombre, Vector3 posicion, Vector3 escala, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = posicion;
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    static void Iluminar(Transform padre, Vector3 posicion, Color color, float intensidad, float alcance)
    {
        var luz = new GameObject("Luz").AddComponent<Light>();
        luz.transform.SetParent(padre, false);
        luz.transform.localPosition = posicion;
        luz.type = LightType.Point;
        luz.color = color;
        luz.intensity = intensidad;
        luz.range = alcance;
    }

    static Transform CrearPortal(Transform padre, string nombre, Vector3 posicion, string destino,
        string prompt, string letrero, float giro = 0)
    {
        var portal = new GameObject(nombre).transform;
        portal.SetParent(padre, false);
        portal.localPosition = posicion;
        portal.localRotation = Quaternion.Euler(0, giro, 0);
        Bloque(portal, "Puerta", Vector3.zero, new Vector3(1.8f, 2.4f, 0.18f), MaterialPasillo("PillarRed"));
        portal.gameObject.AddComponent<BuildingPortalDoor>().Configurar(letrero, destino, "", "", prompt);
        var texto = new GameObject("Letrero").AddComponent<TextMesh>();
        texto.transform.SetParent(portal, false);
        texto.transform.localPosition = new Vector3(0, 0.76f, -0.11f);
        texto.text = letrero;
        texto.anchor = TextAnchor.MiddleCenter;
        texto.characterSize = 0.12f;
        texto.fontSize = 50;
        texto.color = new Color(1f, 0.92f, 0.68f);
        Iluminar(portal, new Vector3(0, 1f, -0.65f), new Color(1f, 0.68f, 0.31f), 7f, 5f);
        return portal;
    }
}
