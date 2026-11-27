using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class Dev_CedimPrototipo
{
    const string Escena = "Assets/_Project/Scenes/Level_Cedim_Prototipo.unity";
    const string Arte = "Assets/_Project/Art/";

    [MenuItem("Tools/TurnoNocturno/CEDIM/Generar prototipo")]
    public static void Construir()
    {
        if (Application.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var escena = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Level_Docencia3.unity");
        string[] conservar = { "Player", "GameOverDirector", "PauseMenu", "GameplayHud" };
        foreach (var objeto in escena.GetRootGameObjects())
            if (!conservar.Contains(objeto.name)) Object.DestroyImmediate(objeto);

        var player = GameObject.Find("Player");
        player.transform.SetPositionAndRotation(new Vector3(0, .05f, 1), Quaternion.identity);
        var camera = player.GetComponentInChildren<Camera>();
        camera.useOcclusionCulling = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(camera);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.17f, .17f, .19f);
        RenderSettings.fog = false;

        var nivel = new GameObject("CEDIM").AddComponent<CedimPrototipo>();
        var raiz = nivel.transform;
        var muro = Material("WallBay");
        var rojo = Material("PillarRed");
        var piso = Material("FloorGrout");
        var negro = Material("DoorGlass");
        var claro = Material("CeilingGrid");
        Cubo(raiz, "Piso", new Vector3(0,-.16f,14), new Vector3(17,.32f,30), piso);
        Cubo(raiz, "Plafón", new Vector3(0,3.25f,14), new Vector3(17,.23f,30), claro);
        Pared(raiz, "Fachada roja", 0, -.65f, 17, .22f, rojo);
        Pared(raiz, "Fondo", 0, 29, 17, .22f, muro);
        Pared(raiz, "Muro oeste", -8.4f, 14, .2f, 30, muro);
        Pared(raiz, "Muro este", 8.4f, 14, .2f, 30, muro);
        Pared(raiz, "Ventanas y aulas", -2.1f, 17.4f, .16f, 23.1f, muro);
        Pared(raiz, "Separación de recepción", -2.1f, 2.1f, .16f, 5.4f, rojo);
        Pared(raiz, "Fondo de laboratorio", -5.2f, 12.2f, 6.2f, .15f, muro);
        Pared(raiz, "División del taller", 2.1f, 16.1f, .16f, 13f, muro);
        Pared(raiz, "Oficina", 2.1f, 3.1f, .16f, 7.3f, rojo);
        Pared(raiz, "Acceso del taller", 5.25f, 7.5f, 6.2f, .18f, muro);
        Cartel(raiz, "CEDIM", new Vector3(0,2.6f,-.47f),180);
        Cartel(raiz, "LABORATORIO", new Vector3(-2,2.35f,5.3f),-90);
        Cartel(raiz, "TALLER DE CORTE", new Vector3(2,2.35f,8.4f),90);

        var aviso = Cubo(raiz, "Escritorio de vigilancia", new Vector3(1.4f,.56f,2.3f),
            new Vector3(.85f,1.12f,1.25f), rojo);
        Estacion(nivel, aviso, CedimEstacion.Tipo.Aviso, "Leer aviso de vigilancia");
        Cubo(raiz, "Sillón", new Vector3(-1.2f,.3f,2.1f),new Vector3(.85f,.6f,1.45f),negro);
        Cartel(raiz, "VIGILANCIA", new Vector3(1.4f,1.42f,2.3f),0);
        var salida = Cubo(raiz, "Salida de servicio", new Vector3(.6f,1.15f,-.48f),new Vector3(1.6f,2.3f,.13f),rojo);
        Estacion(nivel, salida, CedimEstacion.Tipo.Salida, "Salida de servicio");
        Cartel(raiz, "SALIDA DE SERVICIO", new Vector3(.6f,1.9f,-.38f),180);

        for (int i = 0; i < 3; i++)
        {
            float z = 6.9f + i * 1.55f;
            Cubo(raiz, "Mesa de cómputo", new Vector3(-6.8f,.76f,z),new Vector3(1.45f,.12f,.84f),claro);
            var monitor = Cubo(raiz, "Monitor", new Vector3(-7f,1.03f,z),new Vector3(.15f,.42f,.63f),negro);
            if (i == 1) Estacion(nivel, monitor, CedimEstacion.Tipo.Consola, "Transmitir orden al portón");
        }
        var tablero = Cubo(raiz, "Tablero de circuitos", new Vector3(-3.05f,1.2f,6.35f),new Vector3(.7f,.74f,.21f),rojo);
        Estacion(nivel, tablero, CedimEstacion.Tipo.Tablero, "Alternar pasillo y talleres");
        var auxiliar = Cubo(raiz, "Mando remoto del tablero", new Vector3(.95f,1.15f,24.45f),new Vector3(.46f,.55f,.22f),rojo);
        Estacion(nivel, auxiliar, CedimEstacion.Tipo.Tablero, "Alternar pasillo y talleres");
        var interruptor = Cubo(raiz, "Alimentación de consola", new Vector3(7.15f,1.1f,25.4f),new Vector3(.55f,.65f,.22f),rojo);
        Estacion(nivel, interruptor, CedimEstacion.Tipo.Alimentacion, "Rearmar alimentación de la consola");

        for (int i = 0; i < 4; i++)
        {
            float z = 10.7f + i*3.3f;
            Cubo(raiz, "Mesa de corte", new Vector3(6.6f,.78f,z), new Vector3(2.9f,.13f,1.4f),claro);
            Cubo(raiz, "Tela", new Vector3(7f,.86f,z+.23f),new Vector3(1.4f,.035f,.7f),i%2==0?rojo:negro);
            Cubo(raiz, "Máquina de coser", new Vector3(7.6f,1.05f,z-.24f), new Vector3(.47f,.34f,.22f),claro);
        }
        for(int i=0;i<3;i++)
            Figura(raiz, "Maniquí de exposición", new Vector3(i%2==0?-1.55f:1.55f,0,9+i*5f),claro,i==1?rojo:claro);

        var puntos = new[] { new Vector3(.2f,0,8.25f), new Vector3(.2f,0,24.1f),
            new Vector3(4.45f,0,24.1f), new Vector3(4.45f,0,8.25f) };
        Transform[] ruta = puntos.Select((p,i)=>{
            var punto = new GameObject("Punto de ruta "+i).transform;
            punto.SetParent(raiz);
            punto.position=p;
            return punto;
        }).ToArray();
        var operador = Figura(raiz,"El Operador provisional",puntos[0],claro,rojo);
        var lucesPasillo = new[] { Luz(raiz,0,7,3.1f,8), Luz(raiz,0,13,3.1f,8), Luz(raiz,0,19,3.1f,8), Luz(raiz,0,25,3.1f,8) };
        var lucesTaller = new[] { Luz(raiz,5.6f,11,3.6f,8), Luz(raiz,5.6f,18,3.6f,8), Luz(raiz,5.6f,24,3.6f,8) };
        Luz(raiz,0,2,3.3f,6);
        Luz(raiz,-5.8f,8,3.4f,7);
        nivel.Configurar(lucesPasillo,lucesTaller,operador,ruta);
        EditorSceneManager.SaveScene(escena, Escena, true);
        EditorSceneManager.OpenScene(Escena);
    }

    static Material Material(string pieza) => AssetDatabase.LoadAssetAtPath<Material>(
        Arte+"Terror/Materials/PasilloUTEZ/Mat_UTEZ_"+pieza+".mat");

    static void Estacion(CedimPrototipo nivel, GameObject objeto, CedimEstacion.Tipo tipo, string texto)
        => objeto.AddComponent<CedimEstacion>().Configurar(nivel,tipo,texto);

    static void Pared(Transform raiz,string nombre,float x,float z,float ancho,float largo,Material material)
        => Cubo(raiz,nombre,new Vector3(x,1.6f,z),new Vector3(ancho,3.2f,largo),material);

    static GameObject Cubo(Transform raiz,string nombre,Vector3 p,Vector3 medida,Material material)
    {
        var bloque=GameObject.CreatePrimitive(PrimitiveType.Cube);
        bloque.name=nombre;
        bloque.transform.SetParent(raiz,false);
        bloque.transform.localPosition=p;
        bloque.transform.localScale=medida;
        bloque.GetComponent<MeshRenderer>().sharedMaterial=material;
        return bloque;
    }

    static Transform Figura(Transform raiz,string nombre,Vector3 p,Material lona,Material traje)
    {
        var figura=new GameObject(nombre).transform;
        figura.SetParent(raiz,false);
        figura.localPosition=p;
        foreach (int lado in new[]{-1,1})
        {
            Pieza(PrimitiveType.Capsule,new Vector3(lado*.14f,.51f,0),new Vector3(.16f,.5f,.16f),traje);
            Pieza(PrimitiveType.Capsule,new Vector3(lado*.31f,1.18f,.05f),new Vector3(.12f,.38f,.13f),lona);
        }
        Pieza(PrimitiveType.Capsule,new Vector3(0,1.25f,0),new Vector3(.47f,.43f,.28f),traje);
        Pieza(PrimitiveType.Sphere,new Vector3(0,1.84f,.04f),new Vector3(.26f,.36f,.24f),lona);
        return figura;

        void Pieza(PrimitiveType forma,Vector3 posicion,Vector3 medida,Material material)
        {
            var cuerpo=GameObject.CreatePrimitive(forma);
            Object.DestroyImmediate(cuerpo.GetComponent<Collider>());
            cuerpo.transform.SetParent(figura,false);
            cuerpo.transform.localPosition=posicion;
            cuerpo.transform.localScale=medida;
            cuerpo.GetComponent<MeshRenderer>().sharedMaterial=material;
        }
    }

    static void Cartel(Transform raiz,string texto,Vector3 p,float giro)
    {
        var letrero=new GameObject(texto).AddComponent<TextMesh>();
        letrero.transform.SetParent(raiz,false);
        letrero.transform.SetPositionAndRotation(p,Quaternion.Euler(0,giro,0));
        letrero.anchor=TextAnchor.MiddleCenter;
        letrero.characterSize=.06f;
        letrero.fontSize=60;
        letrero.text=texto;
    }

    static Light Luz(Transform raiz,float x,float z,float intensidad,float alcance)
    {
        var luz=new GameObject("Alumbrado").AddComponent<Light>();
        luz.transform.SetParent(raiz,false);
        luz.transform.localPosition=new Vector3(x,2.85f,z);
        luz.color=new Color(.84f,.9f,1);
        luz.range=alcance;
        luz.intensity=intensidad;
        return luz;
    }
}

