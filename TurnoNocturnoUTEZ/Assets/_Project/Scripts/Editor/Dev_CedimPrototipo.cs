using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using Object = UnityEngine.Object;

public sealed class Dev_CedimPrototipo
{
    const string Escena = "Assets/_Project/Scenes/Level_Cedim_Prototipo.unity";
    const string Arte = "Assets/_Project/Art/";
    const string Carpeta = CedimModelos.Carpeta;
    const float H = 3.8f;
    Transform raiz, grupo, techo;
    CedimPrototipo nivel;
    AudioSource interfonoCorte;
    CedimModelos formas;
    Material lona, metal, laton, tela, granate, papel, hilo, carbon, piloto, rotulo, verde, rojo;
    readonly List<Light>[] focos = Enumerable.Range(0,6).Select(_=>new List<Light>()).ToArray();
    readonly List<Renderer>[] pilotos = Enumerable.Range(0,6).Select(_=>new List<Renderer>()).ToArray();
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    [MenuItem("Tools/TurnoNocturno/CEDIM/Generar prototipo")]
    public static void Construir()
    {
        if (Application.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        new Dev_CedimPrototipo().Generar();
    }
    void Generar()
    {
        var escena=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Level_Docencia3.unity");
        string[] conservar={"Player","GameOverDirector","PauseMenu","GameplayHud"};
        foreach(var go in escena.GetRootGameObjects()) if(!conservar.Contains(go.name)) Object.DestroyImmediate(go);
        var player=GameObject.Find("Player");
        player.transform.SetPositionAndRotation(V(19,.06f,-17.4f),Quaternion.Euler(0,25,0));
        var camera=player.GetComponentInChildren<Camera>(); camera.useOcclusionCulling=false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(camera);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.29f,.32f,.35f);
        RenderSettings.ambientEquatorColor=new Color(.23f,.24f,.235f);
        RenderSettings.ambientGroundColor=new Color(.13f,.12f,.13f);
        RenderSettings.fog=true; RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogDensity=.012f; RenderSettings.fogColor=new Color(.115f,.155f,.175f);
        nivel=new GameObject("CEDIM · La última transmisión").AddComponent<CedimPrototipo>(); raiz=nivel.transform;
        techo=Grupo("Plafón"); Materiales();
        grupo=Grupo("Envolvente"); Suelo(-21,26,-12,12); Suelo(10,26,-19,-12);
        MuroX(-21,26,12); MuroX(-21,10,-12); MuroX(10,17.8f,-12); MuroX(21.7f,26,-12);
        MuroZ(26,-19,12); MuroZ(10,-19,-12);
        MuroZ(-21,-12,-1.2f); MuroZ(-21,1.2f,12);
        foreach(float x in new[]{-7f,7f,21f}) MuroZ(x,4.5f,12);
        foreach(float x in new[]{-7f,7f,17.8f,21.7f}) MuroZ(x,-12,-4.5f);
        RojoAcceso();
        for(int i=0;i<3;i++)
        {
            Sala(i,1); Sala(i,-1);
            float x=-14+14*i; grupo=Grupo("Galería "+(i+1));
            for(int j=-1;j<=1;j++)
            {
                float px=x+j*4.4f;
                Luminaria(px,0,2*i);
                if(j!=0) Box("Pórtico / nervadura",V(px,H-.13f,0),V(.11f,.22f,9.1f),metal);
            }
            Maniqui(x-1.7f,3.7f,i%2==0);
            Pref("PasilloUTEZ/Bench",V(x-2.05f,0,-3.92f),V(1.65f,.75f,.61f));
            Tablero(x,4.5f,1,2*i);
            Tablero(x,-4.5f,-1,2*i+1);
            // Duplicado al otro lado de la puerta para cortar la corriente desde el pasillo.
            Tablero(x+1.2f,-4.5f,1,2*i+1);
        }
        grupo=Grupo("Servicios este");
        FrenteServicio(21,26,4.5f,"SANITARIOS",1);
        FrenteServicio(21.7f,26,-4.5f,"OFICINA",-1);
        Pref("AulasUTEZ/Inodoro",V(24,0,10.6f),V(.7f,.9f,.9f));
        Pref("AulasUTEZ/Lavabo",V(25.4f,.7f,7.2f),V(.6f,.34f,1.3f),90);
        Pref("AulasUTEZ/Mesa",V(24,0,-9.8f),V(2,.8f,.9f));
        Pref("AulasUTEZ/SillaOficina",V(24,0,-10.9f),V(.7f,1,.7f));
        Luminaria(24,8,-1); Luminaria(24,-8,-1); Luminaria(19.7f,-8,-1);
        Recepcion(); Salida();
        grupo=Grupo("Encuentro");
        var op=new GameObject("El Operador").AddComponent<CedimOperador>(); op.transform.SetParent(grupo,false);
        op.transform.SetPositionAndRotation(V(19,0,2),Quaternion.Euler(0,180,0));
        Transform Parte(string n,float x,float y,float z)=>formas.Pieza(n,op.transform,V(x,y,z)).transform;
        var torso=Parte("Busto",0,1.22f,0);
        var bi=Parte("BrazoL",-.45f,2.13f,0); var bd=Parte("BrazoR",.42f,2.12f,.04f);
        var pi=Parte("PiernaL",-.159f,1.19f,0); var pd=Parte("PiernaR",.16f,1.19f,.02f);
        bi.SetParent(torso,true); bd.SetParent(torso,true);
        torso.localRotation=Quaternion.Euler(13,-8,-7);
        bi.localRotation=Quaternion.Euler(-22,-7,-11);
        bd.localRotation=Quaternion.Euler(8,7,12);
        var audio=op.gameObject.AddComponent<AudioSource>(); audio.playOnAwake=false; audio.spatialBlend=1; audio.maxDistance=27;
        op.Configurar(torso,bi,bd,pi,pd,audio,new[]{Sonido("Impacto_Metal_2"),Sonido("Impacto_Grapadora_1")});
        var red=new CedimPrototipo.Circuito[6];
        for(int i=0;i<6;i++) red[i]=new CedimPrototipo.Circuito{activo=i!=5,luces=focos[i].ToArray(),pilotos=pilotos[i].ToArray()};
        nivel.Configurar(red,op,Sonido("Impacto_Grapadora_2"),interfonoCorte);
        GuardarRotulos();
        ConfigurarInterfaz(nivel);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(escena,Escena,true);
        InstalarAcceso();
        EditorSceneManager.OpenScene(Escena);
        // Permite reintentar con el director común, que carga por buildIndex.
        if(!EditorBuildSettings.scenes.Any(s=>s.path==Escena))
            EditorBuildSettings.scenes=EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(Escena,true)).ToArray();
    }
    const string Exterior = "Assets/_Project/Scenes/Level_03.unity";

    public static void InstalarAcceso()
    {
        var escena = EditorSceneManager.OpenScene(Exterior);
        if (!GameObject.Find("Portal_Cedim"))
        {
            var portal = Dev_SetupDocencia3.CrearPortal(null, "Portal_Cedim", V(17.85f, 1.27f, 28f),
                "Level_Cedim_Prototipo", "E — Entrar al CEDIM", "CEDIM", 90f);
            var llegada = new GameObject("Regreso desde CEDIM").transform;
            llegada.SetParent(portal);
            llegada.SetPositionAndRotation(V(16.1f, .14f, 28f), Quaternion.Euler(0, 185, 0));
            portal.GetComponent<BuildingPortalDoor>().ConfigurarAccesoCedim(llegada);
        }
        Object.FindAnyObjectByType<ElectricalPanel>().ConfigurarOrdenCedim();
        Object.FindAnyObjectByType<LevelObjectiveHud>().SetLines(TemaUI.NombreNivel("Level_03"), new[] {
            "Evacúa Docencia 3 y envía la orden de apertura desde el CEDIM.",
            "Inserta el fusible en el gabinete eléctrico de la esquina noreste.",
            "Cruza el portón cuando termine de abrir."
        });
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
    }

    public static void ConfigurarCampana(CedimPrototipo cedim)
    {
        if (!cedim.TryGetComponent(out LevelBootstrap bootstrap))
            bootstrap = cedim.gameObject.AddComponent<LevelBootstrap>();

        var datos = new SerializedObject(bootstrap);
        datos.FindProperty("levelId").stringValue = "Level_Cedim_Prototipo";
        datos.FindProperty("objectiveHud").objectReferenceValue = cedim.GetComponent<LevelObjectiveHud>();
        var catalogo = AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Project/ScriptableObjects/Items" });
        var items = datos.FindProperty("itemCatalog");
        items.arraySize = catalogo.Length;
        for (int i = 0; i < catalogo.Length; i++)
            items.GetArrayElementAtIndex(i).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(catalogo[i]));
        datos.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void ConfigurarInterfaz(CedimPrototipo cedim)
    {
        T Componente<T>() where T : Component =>
            cedim.TryGetComponent(out T existente) ? existente : cedim.gameObject.AddComponent<T>();

        Componente<GuiaNivel>();
        Componente<LevelObjectiveHud>().SetLines(TemaUI.NombreNivel("Level_Cedim_Prototipo"),
            new[] { "Recupera la alimentación y transmite la orden de apertura del portón.",
                    "El Operador sólo se desplaza por los tramos energizados." });

        MapaNivel.Etiqueta Sala(string nombre, float x, float z) =>
            new MapaNivel.Etiqueta { texto = nombre, pos = new Vector3(x, 0, z) };
        Componente<MapaNivel>().ConfigurarSalas(new[] {
            Sala("01 Corte",-14,9), Sala("03 Patronaje",0,9), Sala("05 Cómputo",14,9),
            Sala("02 Confección",-14,-8), Sala("04 Textiles",0,-8), Sala("06 Acabados",13,-8),
            Sala("Vigilancia",16,-16), Sala("Baño",24,8), Sala("Oficina",24,-8)
        });

        ConfigurarCampana(cedim);

        var superficie = Componente<NavMeshSurface>();
        superficie.collectObjects = CollectObjects.Children;
        superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        var plafon = cedim.transform.Find("Plafón").gameObject;
        bool visible = plafon.activeSelf;
        plafon.SetActive(false);
        try { superficie.BuildNavMesh(); }
        finally { plafon.SetActive(visible); }

        // El plano común lee esta superficie al abrir el nivel. Mantener el GUID
        // permite volver a hornearla desde el generador.
        const string ruta = "Assets/_Project/Scenes/NavMesh_Cedim.asset";
        var datos = superficie.navMeshData;
        var guardados = AssetDatabase.LoadAssetAtPath<NavMeshData>(ruta);
        if (guardados == null) AssetDatabase.CreateAsset(datos, ruta);
        else
        {
            superficie.RemoveData();
            EditorUtility.CopySerialized(datos, guardados);
            EditorUtility.SetDirty(guardados);
            superficie.navMeshData = guardados;
            superficie.AddData();
            Object.DestroyImmediate(datos);
        }
    }

    static AudioClip Sonido(string nombre)=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/"+nombre+".wav");
    Transform Grupo(string nombre)
    {
        var t=new GameObject(nombre).transform; t.SetParent(raiz,false); return t;
    }
    void Materiales()
    {
        lona=Mat("Canamazo",Color.white,"Lona"); tela=Mat("Sarga azul",Color.white,"Sarga"); granate=Mat("Sarga vino",Color.white,"Granate");
        papel=Mat("Patrón de corte",Color.white,"Patron"); metal=Mat("Acero pavonado",new Color(.27f,.30f,.31f),brillo:.45f,met:.74f);
        laton=Mat("Latón",new Color(.64f,.43f,.19f),brillo:.56f,met:.7f); hilo=Mat("Hilván",new Color(.85f,.64f,.31f));
        carbon=Mat("Caucho",new Color(.10f,.12f,.13f)); rotulo=Mat("Azul petróleo",new Color(.065f,.18f,.19f));
        verde=Mat("Evacuación",new Color(.10f,.38f,.23f)); rojo=Mat("Laca bermellón",new Color(.64f,.14f,.095f));
        piloto=Mat("Piloto",Color.white); piloto.EnableKeyword("_EMISSION"); piloto.SetColor("_EmissionColor",Color.white*.65f);
        piloto.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive; // (2026-11-28) si no, URP apaga _EMISSION al reimportar
        formas=new CedimModelos(new[]{lona,metal,laton,granate,hilo,carbon});
    }
    Material Mat(string nombre,Color c,string textura=null,float brillo=.24f,float met=0)
    {
        string path=Carpeta+nombre+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){ m=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,path); }
        m.SetColor("_BaseColor",c); m.SetFloat("_Metallic",met); m.SetFloat("_Smoothness",brillo);
        if(textura!=null)m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Carpeta+textura+".png"));
        EditorUtility.SetDirty(m); return m;
    }
    GameObject Box(string n,Vector3 p,Vector3 size,Material m,bool solido=true)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=n; go.transform.SetParent(grupo,false);
        go.transform.position=p; go.transform.localScale=size; go.GetComponent<Renderer>().sharedMaterial=m;
        if(!solido) Object.DestroyImmediate(go.GetComponent<Collider>()); return go;
    }
    GameObject Pref(string pieza,Vector3 baseCentro,Vector3 medidas,float yaw=0)
    {
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Arte+"Prefabs/"+pieza+".prefab");
        var go=(GameObject)PrefabUtility.InstantiatePrefab(asset,grupo);
        Bounds b=Limites(go);
        Vector3 s=medidas;
        if(Mathf.Abs(Mathf.Sin(yaw*Mathf.Deg2Rad))>.9f) s=V(s.z,s.y,s.x);
        go.transform.localScale=V(s.x/b.size.x,s.y/b.size.y,s.z/b.size.z);
        go.transform.rotation=Quaternion.Euler(0,yaw,0);
        b=Limites(go);
        go.transform.position+=baseCentro-V(b.center.x,b.min.y,b.center.z);
        PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform); return go;
    }
    static Bounds Limites(GameObject go)
    {
        var rr=go.GetComponentsInChildren<Renderer>(); var b=rr[0].bounds;
        foreach(var r in rr)b.Encapsulate(r.bounds); return b;
    }
    void Suelo(float x0,float x1,float z0,float z1)
    {
        var anterior=grupo;
        for(float x=x0;x<x1;x+=4) for(float z=z0;z<z1;z+=4)
        {
            float w=Mathf.Min(4,x1-x), d=Mathf.Min(4,z1-z);
            grupo=anterior; Pref("AulasUTEZ/Floor",V(x+w/2,-.08f,z+d/2),V(w,.08f,d));
            grupo=techo; Pref("AulasUTEZ/Ceil",V(x+w/2,H,z+d/2),V(w,.075f,d));
        }
        grupo=anterior;
        Box("Base estructural",V((x0+x1)/2,-.17f,(z0+z1)/2),V(x1-x0,.22f,z1-z0),carbon);
    }
    void MuroX(float a,float b,float z)
    {
        for(float x=a;x<b-.01f;x+=4)
        {
            float w=Mathf.Min(4,b-x);
            Pref("AulasUTEZ/Wall",V(x+w/2,0,z),V(w,H,.18f),90);
        }
    }
    void MuroZ(float x,float a,float b)
    {
        for(float z=a;z<b-.01f;z+=4)
        {
            float d=Mathf.Min(4,b-z);
            Pref("AulasUTEZ/Wall",V(x,0,z+d/2),V(.18f,H,d));
        }
    }
    void Placa(string texto,float x,float y,float z,float yaw,float ancho,Material fondo,float tam=.046f)
    {
        var placa=Box(texto,V(x,y,z),V(ancho,.42f,.06f),fondo,false); placa.transform.rotation=Quaternion.Euler(0,yaw,0);
        Texto(texto,placa.transform.position-placa.transform.forward*.036f,yaw,tam,ancho*.92f);
    }
    [System.Serializable] class Grafia { public string texto; public float x,y,ancho,alto; }
    [System.Serializable] class Atlas { public Grafia[] entradas; }
    Atlas atlas;
    readonly List<Vector3> letras = new();
    readonly List<Vector2> coordenadas = new();
    readonly List<int> indices = new();
    void Texto(string texto,Vector3 centro,float giro,float escala,float maxAncho=3.6f)
    {
        atlas ??= JsonUtility.FromJson<Atlas>(AssetDatabase.LoadAssetAtPath<TextAsset>(Carpeta+"Rotulos.json").text);
        var g=atlas.entradas.First(e=>e.texto==texto);
        float h=escala*5.2f, w=h*g.ancho/g.alto;
        if(w>maxAncho) {h*=maxAncho/w;w=maxAncho;}
        var q=Quaternion.Euler(0,giro,0);int n=letras.Count;
        foreach(var v in new[]{V(-w,-h,0),V(-w,h,0),V(w,h,0),V(w,-h,0)})
            letras.Add(centro+q*(v*.5f));
        float l=g.x/2048, r=(g.x+g.ancho)/2048,t=1-g.y/1024,b=1-(g.y+g.alto)/1024;
        coordenadas.AddRange(new[]{new Vector2(l,b),new Vector2(l,t),new Vector2(r,t),new Vector2(r,b)});
        indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
    }
    void GuardarRotulos()
    {
        var m=Mat("Serigrafía",Color.white,"Rotulos");
        m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.34f);m.EnableKeyword("_ALPHATEST_ON");
        m.renderQueue=2450;m.SetOverrideTag("RenderType","TransparentCutout");
        m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(.31f,.31f,.26f));
        m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive; // (2026-11-28) ver Piloto
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Carpeta+"Senaletica.asset");
        if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,Carpeta+"Senaletica.asset");}
        mesh.Clear();mesh.SetVertices(letras);mesh.SetUVs(0,coordenadas);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        var go=new GameObject("Serigrafía de las placas",typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(raiz,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=m;
    }
    void FrenteServicio(float a,float b,float z,string n,int lado)
    {
        float c=(a+b)/2; MuroX(a,c-.93f,z); MuroX(c+.93f,b,z);
        Box("Dintel",V(c,3.36f,z),V(1.86f,.88f,.19f),metal);
        Placa(n,c,3.03f,z-lado*.15f,lado==1?0:180,1.85f,rotulo,.035f);
    }
    void Sala(int i,int lado)
    {
        float a=-21+i*14, b=lado==-1 && i==2?17.8f:a+14, c=(a+b)/2, z=4.5f*lado;
        string[] norte={"01  CORTE","03  PATRONAJE","05  CÓMPUTO"};
        string[] sur={"02  CONFECCIÓN","04  TEXTILES","06  ACABADOS"};
        string nombre=(lado==1?norte:sur)[i]; grupo=Grupo(nombre);
        MuroX(a,a+.85f,z); MuroX(b-.85f,b,z);
        float iz=a+3.35f, de=b-3.35f;
        Pref("AulasUTEZ/WallWin",V(c,0,z),V(de-iz,H,.20f),lado==1?90:-90);
        foreach(float puerta in new[]{a+2.1f,b-2.1f})
        {
            Box("Dintel",V(puerta,3.39f,z),V(2.52f,.82f,.25f),metal);
            for(int j=-1;j<=1;j+=2) Box("Jamba",V(puerta+j*1.22f,1.5f,z),V(.11f,3,.26f),metal);
            Placa(nombre,puerta,3.24f,z-lado*.18f,lado==1?0:180,2.44f,rotulo,.035f);
            MarcaCircuito(2*i+1,puerta,2.94f,z-lado*.18f,lado==1?0:180);
        }
        Luminaria(c-2.5f,lado*8,2*i+1); Luminaria(c+3,lado*9,2*i+1);
        Pref("AulasUTEZ/Clima",V(c,2.75f,lado*11.6f),V(1.65f,.40f,.39f));
        if(lado==1 && i==2)
        {
            for(int fila=0;fila<2;fila++) for(int j=0;j<3;j++)
            {
                float x=c-3.7f+j*3, zz=7.2f+fila*3.2f;
                Pref("AulasUTEZ/Mesa",V(x,0,zz),V(2.0f,.78f,.85f));
                Pref("AulasUTEZ/PC",V(x,.02f,zz),V(1,1.3f,.66f));
                Pref("AulasUTEZ/SillaOficina",V(x,0,zz+.86f),V(.62f,.97f,.62f));
            }
            Terminal(CedimEstacion.Tipo.Consola,"Transmitir orden",18.7f,11.55f,1,"05   ENLACE CAMPUS");
        }
        else
        {
            AmueblarTaller(i,lado,c);
            Pref("AulasUTEZ/Estante",V(c-2,0,lado*11.4f),V(2.45f,2.15f,.60f));
            Maniqui(c+3.1f,lado*11.3f,i%2==0);
            if(i==0 && lado==1) Terminal(CedimEstacion.Tipo.Alimentacion,"Rearmar línea de transmisión",-18.8f,11.55f,1,"01   REARME GENERAL");
        }
    }
    void AmueblarTaller(int sector,int lado,float x)
    {
        float z=lado*8.4f;
        if (sector==0 && lado==1)
        {
            Pref("AulasUTEZ/Mesa",V(x,0,z),V(6.25f,.87f,1.75f));
            Box("Patrón de cuerpo extendido",V(x-.3f,.887f,z),V(3.86f,.024f,1.43f),papel,false);
            Box("Regla de patronista",V(x, .913f,z-.55f),V(2.95f,.024f,.055f),laton,false);
            Rollo(x+2.30f,1.04f,z,.14f,1.6f,tela);
            Box("Tablero de trazos",V(x,1.95f,11.84f),V(3.55f,1.27f,.075f),carbon,false);
            Box("Delantero y espalda",V(x-.52f,1.95f,11.79f),V(2.17f,1.12f,.025f),papel,false);
            for(int i=0;i<3;i++)
                Box("Muestra de temporada",V(x+.84f+i*.25f,1.95f,11.785f),V(.2f,.57f,.035f),i==0?granate:i==1?tela:lona,false);
        }
        else if (sector==0)
        {
            for(int fila=-1;fila<=1;fila+=2)
            {
                float mesaZ=z+fila*1.08f;
                Pref("AulasUTEZ/Mesa",V(x,0,mesaZ),V(5.2f,.87f,1.12f));
                for(int puesto=-1;puesto<=1;puesto+=2)
                {
                    float px=x+puesto*1.36f;
                    Maquina(px,mesaZ,fila==1?180:0);
                    Pref("AulasUTEZ/SillaOficina",V(px,0,mesaZ+fila*.89f),V(.61f,.88f,.61f),fila==1?180:0);
                }
            }
        }
        else if (sector==2)
        {
            Pref("AulasUTEZ/Mesa",V(x-1.7f,0,z),V(2.85f,.87f,1.15f));
            Maquina(x-2.4f,z);
            Box("Retal para el bajo",V(x-1.03f,.90f,z),V(.92f,.05f,.75f),granate,false);
            Maniqui(x+.78f,z-.2f,true);
            Maniqui(x+2.48f,z-.85f,false);
            Perchero(x+.3f,-10.7f);
        }
        else if (lado==1)
        {
            Pref("AulasUTEZ/Mesa",V(x,0,z),V(4.7f,.87f,1.55f));
            Box("Patrón de manga",V(x-1.15f,.89f,z),V(1.55f,.025f,1.22f),papel,false);
            Box("Plantilla de falda",V(x+1.0f,.89f,z),V(1.75f,.025f,1.28f),papel,false);
            Box("Patrones en el muro",V(x+2,1.7f,11.84f),V(2.5f,1.5f,.04f),papel,false);
        }
        else
        {
            Pref("AulasUTEZ/Mesa",V(x,0,z),V(4.4f,.87f,1.4f));
            for(int i=0;i<4;i++)
                Rollo(x-1.47f+i*.95f,1.08f,z,.19f,1.26f,i%2==0?granate:tela);
        }
    }
    void Perchero(float x,float z)
    {
        for(int lado=-1;lado<=1;lado+=2)
        {
            float extremo=x+lado*1.56f;
            Box("Patín del perchero",V(extremo,.075f,z),V(.12f,.11f,.76f),carbon);
            Box("Montante",V(extremo,1.06f,z),V(.06f,2f,.06f),metal);
        }
        Box("Barra de pruebas",V(x,2.06f,z),V(3.26f,.05f,.05f),metal);
        for(int i=0;i<4;i++)
        {
            var prenda=formas.Pieza("Prenda en percha",grupo,V(x-1.14f+i*.74f,2.06f,z));
            prenda.transform.rotation=Quaternion.Euler(0,22+i*9,0);
            if(i%2==0)
            {
                var r=prenda.GetComponent<Renderer>();
                var paleta=r.sharedMaterials;paleta[3]=tela;r.sharedMaterials=paleta;
            }
        }
    }
    void Rollo(float x,float y,float z,float radio,float largo,Material tejido)
    {
        var rollo=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rollo.name="Rollo de tejido"; rollo.transform.SetParent(grupo,false);
        rollo.transform.SetPositionAndRotation(V(x,y,z),Quaternion.Euler(90,0,0));
        rollo.transform.localScale=V(2*radio,largo/2,2*radio);
        rollo.GetComponent<Renderer>().sharedMaterial=tejido; Object.DestroyImmediate(rollo.GetComponent<Collider>());
    }
    void Maquina(float x,float z,float giro=0)
    {
        var anterior=grupo;
        grupo=new GameObject("Máquina de coser").transform;
        grupo.SetParent(anterior,false); grupo.position=V(x,0,z);
        Box("Bancada esmaltada",V(x,.92f,z),V(.73f,.085f,.30f),carbon,false);
        Box("Columna",V(x+.21f,1.10f,z),V(.19f,.34f,.22f),lona,false);
        Box("Brazo de costura",V(x,1.27f,z),V(.60f,.15f,.20f),lona,false);
        Box("Pasador del carrete",V(x+.13f,1.4f,z),V(.023f,.15f,.023f),metal,false);
        Box("Bobina de hilo",V(x+.13f,1.39f,z),V(.08f,.11f,.08f),granate,false);
        Box("Prensatelas",V(x-.23f,1.16f,z),V(.09f,.17f,.11f),metal,false);
        Box("Aguja",V(x-.23f,1.016f,z),V(.016f,.13f,.016f),laton,false);
        var volante=GameObject.CreatePrimitive(PrimitiveType.Cylinder); volante.name="Volante";
        volante.transform.SetParent(grupo,false); volante.transform.SetPositionAndRotation(V(x+.34f,1.23f,z),Quaternion.Euler(0,0,90));
        volante.transform.localScale=V(.19f,.038f,.19f); volante.GetComponent<Renderer>().sharedMaterial=metal;
        Object.DestroyImmediate(volante.GetComponent<Collider>());
        grupo.rotation=Quaternion.Euler(0,giro,0); grupo=anterior;
    }
    void Maniqui(float x,float z,bool vestido)
    {
        var go=formas.Pieza(vestido?"Vestido":"Busto de muestra",grupo,V(x,0,z));
        var col=go.AddComponent<CapsuleCollider>(); col.center=Vector3.up*.9f; col.height=1.8f; col.radius=.29f;
    }
    void Luminaria(float x,float z,int id)
    {
        var fijo=grupo; grupo=techo;
        Pref("AulasUTEZ/LampOff",V(x,H-.11f,z),V(1.7f,.10f,.48f));
        var lente=Box("Difusor",V(x,H-.128f,z),V(1.43f,.027f,.31f),piloto,false);
        grupo=fijo; var l=new GameObject("Luz de trabajo").AddComponent<Light>(); l.transform.SetParent(grupo,false);
        l.transform.position=V(x,3.45f,z); l.range=9; l.intensity=3.5f;
        l.color=id<0?new Color(1,.81f,.62f):id%2==0?new Color(.76f,.89f,1):new Color(1,.84f,.65f);
        if(id>=0)
        {
            focos[id].Add(l);pilotos[id].Add(lente.GetComponent<Renderer>());
            float giro=id%2==0?90:0;
            MarcaCircuito(id,x,H-.33f,z,giro);
            MarcaCircuito(id,x,H-.33f,z,giro+180,false);
        }
    }
    static string Codigo(int id) => (id%2==0?"● ":"▲ ")+(char)('A'+id/2);
    void MarcaCircuito(int id,float x,float y,float z,float giro,bool conSoporte=true)
    {
        Vector3 centro=V(x,y,z);
        var q=Quaternion.Euler(0,giro,0);
        if(conSoporte) Box("Distintivo "+Codigo(id),centro,V(.58f,.24f,.052f),rotulo,false).transform.rotation=q;
        Texto(Codigo(id),centro-q*Vector3.forward*.031f,giro,.031f,.51f);
    }
    void Tablero(float x,float z,int lado,int id)
    {
        float yaw=lado==1?0:180; float frente=z-lado*.34f;
        var go=Box("Seccionador "+id,V(x,1.35f,frente),V(.66f,.83f,.19f),metal);
        string nombre=(id%2==0?"GALERÍA ":"TALLERES ")+(char)('A'+id/2);
        Estacion(go,CedimEstacion.Tipo.Tablero,"Conmutar "+nombre,id);
        var led=Box("Testigo "+nombre,V(x-.16f,1.50f,frente-lado*.11f),V(.11f,.11f,.035f),piloto,false);
        pilotos[id].Add(led.GetComponent<Renderer>());
        Box("Palanca",V(x+.095f,1.26f,frente-lado*.14f),V(.095f,.24f,.09f),rojo,false);
        Placa(nombre,x,1.94f,frente,yaw,1.55f,rotulo,.032f);
        MarcaCircuito(id,x+.56f,1.48f,frente-lado*.12f,yaw);
    }
    void Terminal(CedimEstacion.Tipo tipo,string accion,float x,float z,int lado,string cartel)
    {
        var go=Box(accion,V(x,1.25f,z),V(1.23f,.81f,.27f),metal); Estacion(go,tipo,accion);
        Box("Pantalla de estado",V(x,1.36f,z-lado*.15f),V(.86f,.35f,.025f),rotulo,false);
        Texto(tipo==CedimEstacion.Tipo.Consola?"TX  /  05":"LÍNEA  01",V(x,1.35f,z-lado*.18f),lado==1?0:180,.033f);
        if(tipo==CedimEstacion.Tipo.Alimentacion)
        {
            var altavoz=Box("Interfono de los talleres",V(x-.42f,1.03f,z-lado*.16f),V(.24f,.16f,.05f),carbon,false);
            for(int i=0;i<4;i++) Box("Rejilla",V(x-.42f,.977f+.035f*i,z-lado*.195f),V(.19f,.012f,.018f),metal,false);
            interfonoCorte=altavoz.AddComponent<AudioSource>(); interfonoCorte.playOnAwake=false;
            interfonoCorte.spatialBlend=1; interfonoCorte.rolloffMode=AudioRolloffMode.Linear;
            interfonoCorte.minDistance=1; interfonoCorte.maxDistance=8;
            altavoz.AddComponent<AudioLowPassFilter>().cutoffFrequency=1650;
        }
        Box("Selector",V(x+.22f,1.025f,z-lado*.16f),V(.13f,.085f,.06f),rojo,false);
        Placa(cartel,x,2.12f,z,lado==1?0:180,2.9f,rotulo,.035f);
    }
    void RojoAcceso()
    {
        MuroX(10,16,-19); MuroX(22,26,-19);
        foreach(float x in new[]{15.9f,22.1f}) Box("Pilar lacado",V(x,1.88f,-19),V(.64f,3.76f,.53f),rojo);
        Box("Marquesina bermellón",V(19,3.28f,-19),V(6.7f,1.02f,.62f),rojo);
        Pref("AulasUTEZ/Cancel",V(19,0,-19),V(5.7f,2.77f,.17f),90);
        Box("Acceso acristalado",V(19,1.4f,-19.16f),V(5.7f,2.8f,.07f),metal);
        Texto("CEDIM",V(19,3.28f,-19.34f),0,.095f);
        Texto("CEDIM   /   DISEÑO Y MODA",V(19,3.28f,-18.66f),180,.060f);
    }
    void Recepcion()
    {
        grupo=Grupo("Recepción"); Luminaria(14,-15,-1); Luminaria(22,-15,-1);
        Pref("AulasUTEZ/Mostrador",V(22.6f,0,-14.7f),V(3.20f,1.09f,1.02f));
        Pref("AulasUTEZ/SillaOficina",V(23,0,-13.5f),V(.73f,1,.72f));
        foreach(float x in new[]{12.2f,15.0f})
        {
            Box("Asiento tapizado",V(x,.36f,-16),V(2.28f,.48f,.79f),tela);
            Box("Respaldo",V(x,.80f,-15.65f),V(2.28f,.56f,.22f),tela);
            foreach(float fin in new[]{-1f,1f})
                Box("Brazo de sillón",V(x+fin*1.12f,.63f,-16),V(.17f,.35f,.90f),carbon);
        }
        var parte=Box("Parte de vigilancia",V(22.2f,1.31f,-14.97f),V(1.05f,.45f,.12f),rotulo);
        Texto("PARTE DE GUARDIA",V(22.2f,1.34f,-15.04f),0,.029f);
        Estacion(parte,CedimEstacion.Tipo.Aviso,"Leer parte de guardia");
        Placa("VIGILANCIA",23.7f,2.3f,-12.13f,0,2.8f,rotulo,.05f);
        Placa("GALERÍA   →",19.8f,2.78f,-12.07f,0,2.4f,verde,.039f);
        var panel=Box("Directorio",V(16.6f,1.7f,-12.16f),V(2.6f,1.69f,.07f),Mat("Directorio",Color.white,"Plano"));
    }
    void Salida()
    {
        grupo=Grupo("Salida oeste");
        var puerta=Box("Puerta antipánico",V(-20.95f,1.39f,0),V(.18f,2.78f,2.42f),verde);
        Estacion(puerta,CedimEstacion.Tipo.Salida,"Abrir salida oeste");
        Box("Barra antipánico",V(-20.80f,1.07f,0),V(.12f,.09f,1.73f),laton,false);
        Placa("SALIDA   /   OESTE",-20.76f,2.52f,0,-90,2.3f,verde,.041f);
        Luminaria(-19,0,-1);
    }
    void Estacion(GameObject go,CedimEstacion.Tipo tipo,string accion,int id=0)
        =>go.AddComponent<CedimEstacion>().Configurar(nivel,tipo,accion,id);
}
