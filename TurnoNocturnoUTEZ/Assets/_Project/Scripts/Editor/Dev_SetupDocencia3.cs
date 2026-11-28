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
        // Se conserva el edificio original, incluidas las salas aditivas y el NavMesh de ambas plantas.
        string[] quitar = { "Enemy_Espectro", "EnemyWaypoints", "LevelComplete_L01", "TutorialInicial",
            "SealedLockerDirector", "DifficultyDirector", "Pickup_Key_Aula", "Exit_WinTrigger",
            "ExitGate_Porton", "ElectricalPanel_Substation", "JammedLocker_Spawner_OBSOLETE" };
        foreach (var raiz in escena.GetRootGameObjects().Where(o => quitar.Contains(o.name)))
            Object.DestroyImmediate(raiz);
        var bootstrap = GameObject.Find("LevelBootstrap");
        Object.DestroyImmediate(bootstrap.GetComponent<TutorialInicial>());
        bootstrap.GetComponent<LevelObjectiveHud>().SetLines(TemaUI.NombreNivel("Level_Docencia3"),
            new[] { "Registra tu paso en el aula 101", "Activa el control de evacuación en el laboratorio superior", "Evacúa por una salida habilitada" });
        var nivel = new SerializedObject(bootstrap.GetComponent<LevelBootstrap>());
        nivel.FindProperty("levelId").stringValue = "Level_Docencia3";
        nivel.FindProperty("clearRunProgressOnThisLevel").boolValue = false;
        nivel.FindProperty("restoreRunItems").boolValue = true;
        nivel.ApplyModifiedPropertiesWithoutUndo();

        var edificio = new GameObject("Evacuacion_Docencia_3").transform;
        var placa = CrearPlaca(edificio, "Control de evacuación", new Vector3(5f, 3.54f, 12.5f));
        Iluminar(edificio, new Vector3(5f, 5.9f, 12.5f), new Color(.35f,.73f,1f), 3f, 4f);
        var bloqueo = new GameObject("Testigos de cierre");
        bloqueo.transform.SetParent(edificio);
        Transform salida = CrearPortal(edificio, "Salida_lateral", new Vector3(0,1.2f,-17.55f),
            "Level_03", "E — Volver al estacionamiento", "SALIDA LATERAL", 180f);
        Transform atajo = CrearPortal(edificio, "Salida_de_servicio", new Vector3(1.47f,4.72f,-9f),
            "Level_03", "E — Salida de servicio al estacionamiento", "ESCALERA DE EMERGENCIA", 90f);
        var registro = CrearPlaca(edificio, "Registro de brigada 101", new Vector3(-6f, .04f, -7.8f));
        Rotulo(edificio, new Vector3(-1.58f,2.12f,-1.63f),-90,"Registro");
        Rotulo(edificio, new Vector3(1.58f,5.70f,15.65f),90,"Control");
        Rotulo(edificio, new Vector3(1.58f,2.1f,-1.6f),90,"Refugio");
        Rotulo(edificio, new Vector3(-1.58f,5.6f,-1.6f),-90,"Emergencia");
        Iluminar(edificio,new Vector3(-6f,2.7f,-7.8f),new Color(.72f,.83f,1f),2f,3f);
        var enemigo = new GameObject("El_Vigilante");
        enemigo.transform.SetPositionAndRotation(new Vector3(0, .07f, -8f), Quaternion.identity);
        var vigilante = enemigo.AddComponent<VigilanteMirada>();
        vigilante.Configurar(placa.transform, bloqueo, placa.GetComponent<Renderer>(), MaterialIndicadorActivo(),
            salida, Dev_ModeloVigilante.Crear(enemigo.transform), placa.transform.Find("Indicador").GetComponent<Renderer>());
        vigilante.DefinirRegistro(registro.GetComponent<Renderer>(), registro.transform.Find("Indicador").GetComponent<Renderer>());
        foreach (var puerta in new[] { salida, atajo })
        {
            puerta.GetComponent<BuildingPortalDoor>().RequerirEvacuacion(vigilante);
            var aviso = Bloque(bloqueo.transform, "Cierre", puerta.TransformPoint(new Vector3(0,.4f,-.13f)),
                new Vector3(.6f,.08f,.05f), MaterialPasillo("PillarRed"));
            aviso.transform.rotation = puerta.rotation;
        }
        CrearMirilla(GameObject.Find("Puerta_Aula_101"));
        CrearMirilla(GameObject.Find("Puerta_Lab_Computo_P2"));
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

    static void Rotulo(Transform padre, Vector3 posicion, float giro, string leyenda)
    {
        var rotulo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        rotulo.name = leyenda;
        Object.DestroyImmediate(rotulo.GetComponent<Collider>());
        rotulo.transform.SetParent(padre, false);
        rotulo.transform.localPosition = posicion;
        rotulo.transform.localRotation = Quaternion.Euler(0,giro,0);
        rotulo.transform.localScale = new Vector3(1.15f,.36f,1);
        string ruta = Arte + "Materials/Docencia3/Mat_D3_" + leyenda + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(material,ruta);
        }
        material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(
            Arte+"Textures/Docencia3/D3_"+leyenda+".png"));
        material.SetColor("_BaseColor",new Color(.82f,.85f,.8f));
        EditorUtility.SetDirty(material);
        rotulo.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    static void CrearMirilla(GameObject puerta)
    {
        var hoja = puerta.GetComponentInChildren<MeshRenderer>();
        var caja = hoja.bounds;
        var marco = hoja.sharedMaterial;
        hoja.enabled = false;
        foreach (var col in puerta.GetComponentsInChildren<Collider>())
            col.enabled = false;
        // Las piezas se construyen en coordenadas del edificio y después giran con la bisagra.
        float ancho = caja.size.z;
        void Pieza(string nombre, float y, float alto, float z, float fondo, Material material)
        {
            var go = Bloque(null, nombre, new Vector3(caja.center.x, caja.min.y+y, caja.center.z+z),
                new Vector3(.055f,alto,fondo), material);
            go.transform.SetParent(puerta.transform, true);
            if (nombre == "Cristal") go.AddComponent<CristalVigilante>();
        }
        Pieza("Zócalo", .47f,.94f,0,ancho,marco);
        Pieza("Dintel", (caja.size.y+1.9f)/2,caja.size.y-1.9f,0,ancho,marco);
        foreach (int lado in new[]{-1,1})
            Pieza("Marco",1.42f,.96f,lado*(ancho-.08f)/2,.08f,marco);
        var vidrio = AssetDatabase.LoadAssetAtPath<Material>(Arte+"Materials/Docencia3/Mat_Mirilla.mat");
        if (vidrio == null)
        {
            vidrio = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            vidrio.SetFloat("_Surface",1);
            vidrio.SetFloat("_SrcBlend",5);
            vidrio.SetFloat("_DstBlend",10);
            vidrio.SetFloat("_ZWrite",0);
            vidrio.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            vidrio.SetColor("_BaseColor",new Color(.5f,.8f,.85f,.16f));
            vidrio.renderQueue=3000;
            AssetDatabase.CreateAsset(vidrio, Arte+"Materials/Docencia3/Mat_Mirilla.mat");
        }
        Pieza("Cristal",1.42f,.96f,0,ancho-.16f,vidrio);
    }

    static Material MaterialIndicadorActivo()
    {
        const string ruta = Arte + "Materials/Docencia3/Mat_Placa_Indicador.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (material != null)
            return material;

        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", new Color(.68f, .85f, .72f));
        material.SetColor("_EmissionColor", new Color(.38f, 1.35f, .75f));
        material.EnableKeyword("_EMISSION");
        AssetDatabase.CreateAsset(material, ruta);
        return material;
    }

    static GameObject CrearPlaca(Transform padre, string nombre, Vector3 suelo)
    {
        var basePlaca = Bloque(padre, nombre, suelo + Vector3.up * .055f,
            new Vector3(.84f, .11f, .84f), MaterialPasillo("PillarRed"));
        var superficie = Bloque(padre, "Superficie de presión", suelo + Vector3.up * .115f,
            new Vector3(.68f, .027f, .68f), MaterialPasillo("FloorGrout"));
        var indicador = Bloque(padre, "Indicador", suelo + new Vector3(0, .134f, -.23f),
            new Vector3(.32f, .012f, .048f), MaterialPasillo("PillarRed"));
        foreach (var detalle in new[] { superficie, indicador })
        {
            Object.DestroyImmediate(detalle.GetComponent<Collider>());
            detalle.transform.SetParent(basePlaca.transform, true);
        }
        return basePlaca;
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

    internal static Transform CrearPortal(Transform padre, string nombre, Vector3 posicion, string destino,
        string prompt, string letrero, float giro = 0)
    {
        var portal = new GameObject(nombre).transform;
        portal.SetParent(padre, false);
        portal.localPosition = posicion;
        portal.localRotation = Quaternion.Euler(0, giro, 0);
        Bloque(portal, "Puerta", Vector3.zero, new Vector3(1.8f, 2.4f, 0.18f), MaterialPasillo("PillarRed"));
        portal.gameObject.AddComponent<BuildingPortalDoor>().Configurar(letrero, destino, "", "", prompt);
        if (destino == "Level_03")
        {
            Rotulo(portal, new Vector3(0,.58f,-.115f),0,nombre=="Salida_lateral"?"Lateral":"Escalera");
            Iluminar(portal,new Vector3(0,1f,-.65f),new Color(.75f,.89f,.82f),3f,4f);
            return portal;
        }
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
