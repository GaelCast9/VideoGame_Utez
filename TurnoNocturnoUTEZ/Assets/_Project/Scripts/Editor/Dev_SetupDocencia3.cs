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
        bootstrap.GetComponent<LevelObjectiveHud>().SetLines(TemaUI.NombreNivel("Level_Docencia3"),
            new[] { "Atrae al Vigilante hasta la placa", "Cruza la reja y vuelve al exterior" });
        Object.DestroyImmediate(bootstrap.GetComponent<TutorialInicial>());
        var nivel = new SerializedObject(bootstrap.GetComponent<LevelBootstrap>());
        nivel.FindProperty("levelId").stringValue = "Level_Docencia3";
        nivel.FindProperty("clearRunProgressOnThisLevel").boolValue = false;
        nivel.FindProperty("showLevelBanner").boolValue = false;
        nivel.ApplyModifiedPropertiesWithoutUndo();

        var edificio = new GameObject("Docencia_3").transform;
        Material muro = MaterialPasillo("WallBay");
        Material columna = MaterialPasillo("PillarRed");
        Material encendida = MaterialPasillo("CeilingLampOn");

        Bloque(edificio, "Base del piso", new Vector3(0, -0.17f, 9), new Vector3(7, .30f, 20), MaterialPasillo("FloorGrout"));
        SuperficieModular(edificio, "FloorTile", -0.025f);
        SuperficieModular(edificio, "CeilingTile", 3.22f);
        for (int ala = -1; ala <= 1; ala += 2)
        {
            for (int modulo = 0; modulo < 3; modulo++)
            {
                float z = 2.28f + modulo * 6.48f;
                var pared = Pieza(edificio, "WallBay", new Vector3(ala * 3.47f, 1.55f, z), ala < 0 ? 0 : 180);
                pared.localScale = new Vector3(1, 1.08f, 1.04f);
                Pieza(edificio, "DoorGlass", new Vector3(ala * 3.34f, 1.18f, z + 0.9f), ala * 90);
            }
        }
        Pieza(edificio, "Bench", new Vector3(-2.99f, 0.24f, 6.6f), 90);
        Pieza(edificio, "Bench", new Vector3(-2.99f, 0.24f, 12.5f), 90);
        Pieza(edificio, "Extinguisher", new Vector3(-3.23f, 1.08f, 3.6f), 90);
        for (int tramo = 0; tramo < 10; tramo++)
        {
            float z = 2f * tramo;
            if (tramo % 2 == 0)
            {
                Bloque(edificio, "Pilar", new Vector3(-3.25f, 1.55f, z), new Vector3(0.4f, 3.2f, 0.45f), columna);
                Bloque(edificio, "Luminaria", new Vector3(0, 3.09f, z), new Vector3(1.35f, 0.09f, 0.32f), encendida);
                Iluminar(edificio, new Vector3(0, 2.85f, z), new Color(0.70f, 0.83f, 0.89f), tramo == 4 ? 1.8f : 4.2f, 7f);
            }
        }
        Bloque(edificio, "Muro_Acceso", new Vector3(0, 1.55f, -1), new Vector3(7, 3.2f, 0.25f), muro);
        foreach (int lado in new[] { -1, 1 })
        {
            var limite = new GameObject("Límite lateral").AddComponent<BoxCollider>();
            limite.transform.SetParent(edificio, false);
            limite.center = new Vector3(lado * 3.55f, 1.6f, 9);
            limite.size = new Vector3(0.2f, 3.2f, 20);
        }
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

        var vigilante = new GameObject("El_Vigilante");
        vigilante.transform.SetPositionAndRotation(new Vector3(0, 0, 13.4f), Quaternion.Euler(0, 180, 0));
        Transform visual = Dev_ModeloVigilante.Crear(vigilante.transform);
        Iluminar(vigilante.transform, new Vector3(0, 1.85f, 0.95f), new Color(0.86f, 0.91f, 1f), 1.6f, 3f);
        Transform salida = CrearPortal(edificio, "Salida_Docencia3", new Vector3(2, 1.2f, 18.6f), "Level_03",
            "E — Volver al exterior de la UTEZ", "SALIDA");
        vigilante.AddComponent<VigilanteMirada>().Configurar(placa.transform, barrera.gameObject,
            placa.GetComponent<Renderer>(), encendida, salida, visual);
        // El plano de pausa usa la triangulación del NavMesh del edificio completo.
        var superficie = edificio.gameObject.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
        superficie.collectObjects = Unity.AI.Navigation.CollectObjects.Children;
        superficie.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
        barrera.gameObject.SetActive(false);
        superficie.BuildNavMesh();
        barrera.gameObject.SetActive(true);
        string rutaPlano = Scenes + "NavMesh_Docencia3.asset";
        var datos = AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(rutaPlano);
        if (datos == null)
            AssetDatabase.CreateAsset(superficie.navMeshData, rutaPlano);
        else
        {
            EditorUtility.CopySerialized(superficie.navMeshData, datos);
            superficie.navMeshData = datos;
            EditorUtility.SetDirty(datos);
        }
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

    static Transform Pieza(Transform padre, string nombre, Vector3 posicion, float giro)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Arte + $"Prefabs/PasilloUTEZ/{nombre}.prefab");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        go.transform.SetLocalPositionAndRotation(posicion, Quaternion.Euler(0, giro, 0));
        go.GetComponentInChildren<MeshRenderer>().sharedMaterial = MaterialPasillo(nombre);
        return go.transform;
    }

    // Conserva los UV de cada loseta del kit y dibuja cada superficie como una sola malla.
    static void SuperficieModular(Transform padre, string pieza, float altura)
    {
        var original = AssetDatabase.LoadAssetAtPath<GameObject>(Arte + $"Prefabs/PasilloUTEZ/{pieza}.prefab");
        var filtro = original.GetComponentInChildren<MeshFilter>();
        var copias = new CombineInstance[14 * 40];
        for (int x = 0; x < 14; x++)
        for (int z = 0; z < 40; z++)
        {
            Vector3 centro = new Vector3(-3.25f + x * .5f, altura, -.75f + z * .5f);
            copias[x * 40 + z] = new CombineInstance { mesh = filtro.sharedMesh,
                transform = Matrix4x4.TRS(centro, Quaternion.Euler(0, 90 * ((x * 3 + z + x * z) % 4), 0),
                    Vector3.one) * filtro.transform.localToWorldMatrix };
        }
        string ruta = Arte + $"Models/Docencia3/Superficie_{pieza}.asset";
        var malla = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
        if (malla == null)
        {
            malla = new Mesh { name = pieza, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            AssetDatabase.CreateAsset(malla, ruta);
        }
        malla.CombineMeshes(copias);
        EditorUtility.SetDirty(malla);
        var go = new GameObject(pieza, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(padre, false);
        go.GetComponent<MeshFilter>().sharedMesh = malla;
        go.GetComponent<MeshRenderer>().sharedMaterial = MaterialPasillo(pieza);
    }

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
