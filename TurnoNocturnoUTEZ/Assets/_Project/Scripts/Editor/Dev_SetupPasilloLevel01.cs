#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Fase 7.4 — Hace que Level_01 se juegue DENTRO del pasillo real de Docencia 4
/// en vez del blockout gris.
///
/// No borra nada: el blockout se DESACTIVA (queda de respaldo) y los objetos de
/// gameplay solo se mueven. Para volver atras, reactiva 'LevelBlockout_Dev' y usa
/// 'Pasillo UTEZ/3 - Borrar pasillo de la escena'.
///
/// Nada de coordenadas a ojo: el extremo del EXIT se MIDE en la escena (el mapeo de
/// ejes Blender->Unity invierte Z, asi que el fondo del pasillo cae en -Z) y todas
/// las posiciones se expresan como "metros desde el extremo tapado".
/// </summary>
public static class Dev_SetupPasilloLevel01
{
    const string RootName     = "Pasillo_UTEZ";
    const string PrefabDir    = "Assets/_Project/Art/Prefabs/PasilloUTEZ";
    const string GameplayName = "Pasillo_Gameplay";
    const string CapName      = "EndCap_Cercano";
    const string TopeName     = "Tope_Cercano";

    const float SemiAncho = 1.70f;   // semiancho libre del pasillo
    const float ZunoPared = 1.45f;   // x para pegar props a la pared

    // Casilleros de Blender (Dev_SetupPropsUTEZ): la espalda queda 0.32 detras del pivote y
    // el muro esta en 1.69. Con 1.45 se metian 6 cm en el muro.
    const float XLocker = 1.37f;
    const float MedioLocker = 0.36f;
    const float Holgura = 0.10f;

    // Los pickups tienen el pivote en el piso desde los modelos nuevos (Dev_SetupPropsUTEZ).
    const float PisoPasillo = 0.04f;   // cara de la loseta
    const float PisoGrada2 = 0.24f;    // loseta de la grada 2 del laboratorio

    // extremo tapado -> EXIT, medido en la escena
    static float _zCap;
    static float _dir;

    /// <summary>Punto del pasillo: d = metros desde el extremo tapado, x = lateral, y = altura.</summary>
    static Vector3 P(float x, float d, float y) => new Vector3(x, y, _zCap + _dir * d);

    [MenuItem("Tools/TurnoNocturno/Pasillo UTEZ/4 - Convertir Level_01 al pasillo (7.4)")]
    public static void Convertir()
    {
        if (Application.isPlaying) { Debug.LogError("[7.4] Sal de Play Mode primero."); return; }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.name.StartsWith("Level_01"))
            Debug.LogWarning($"[7.4] La escena abierta es '{scene.name}', no Level_01. Sigo, pero revisa que sea la que querias.");

        // ---------------------------------------------------------------- pasillo
        var root = GameObject.Find(RootName);
        if (root == null)
        {
            Debug.Log("[7.4] No hay pasillo en la escena: lo construyo primero.");
            Dev_SetupPasilloUTEZ.ConstruirPasillo();
            root = GameObject.Find(RootName);
        }
        if (root == null) { Debug.LogError("[7.4] No pude construir el pasillo. Corre el paso 1 y el 2."); return; }

        // Lo que anadio una corrida anterior tiene que morir ANTES de medir: si no, entra en
        // el bounds y el "extremo abierto" se corre mas lejos en cada re-ejecucion.
        foreach (string sobra in new[] { CapName, TopeName, "Fondos" })
        {
            var t = root.transform.Find(sobra);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        if (!Medir(root.transform)) return;

        TaparFugas(root.transform);
        ToparExtremoCercano(root.transform);
        var gameplay = AsegurarRoot(GameplayName);
        RescatarLockers(gameplay);
        ApagarBlockout();
        ColocarGameplay(gameplay);
        int puertas = CablearPuertas(root.transform);
        AfinarLuces(root.transform);
        HornearNavMesh();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log($"[7.4] Listo. Pasillo jugable en '{scene.name}': extremo tapado en z={_zCap:F2}, " +
                  $"EXIT hacia {(_dir > 0 ? "+Z" : "-Z")}, {puertas} puertas de aula cableadas. Escena guardada.\n" +
                  "OJO: esto deja las puertas CERRADAS. Si ya existen las aulas, corre despues " +
                  "'Aulas UTEZ/3 - Conectar puertas en Level_01' o no se podra entrar a ninguna.");
    }

    // ------------------------------------------------------------------ medicion

    static bool Medir(Transform root)
    {
        var rends = root.GetComponentsInChildren<MeshRenderer>();
        if (rends.Length == 0) { Debug.LogError("[7.4] El pasillo no tiene renderers."); return false; }

        Bounds bb = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) bb.Encapsulate(rends[i].bounds);

        // El letrero EXIT marca el fondo. Se busca la pieza, no se asume el signo.
        Transform marca = Grupo(root, "ExitText") ?? Grupo(root, "ExitSign") ?? Grupo(root, "DoorGlass");
        if (marca == null || marca.childCount == 0)
        {
            Debug.LogError("[7.4] No encuentro el letrero EXIT ni las puertas de cristal: no puedo saber cual extremo es el fondo.");
            return false;
        }

        float zExit = marca.GetChild(0).position.z;
        _zCap = (zExit < bb.center.z) ? bb.max.z : bb.min.z;   // el extremo abierto es el contrario
        _dir  = Mathf.Sign(zExit - _zCap);

        Debug.Log($"[7.4] Medido: EXIT en z={zExit:F2}, extremo abierto en z={_zCap:F2}, largo={bb.size.z:F2} m.");
        return true;
    }

    static Transform Grupo(Transform root, string nombre)
    {
        Transform t = root.Find(nombre);
        return t != null ? t : null;
    }

    // ------------------------------------------------------- 7.4.1 tapar el vacio

    // El extremo cercano daba al vacio y hasta la 7.6 se tapaba reflejando el remate del
    // EXIT con sus puertas de cristal (EndCap_Cercano). Ya no: el vestibulo existe y ese
    // extremo es la BOCA del pasillo, sin puerta. El usuario lo pidio asi -- el pasillo real
    // solo lleva puerta en el otro extremo. Quien cierra la seccion es el 'BK_MuroPasillo'
    // del vestibulo (16 m con un vano de 4.50), que se carga de forma aditiva.
    //
    // Mientras el vestibulo no esta cargado se ve el fondo de la camara por la boca; por eso
    // AfinarLuces la pone en negro casi puro en vez del azul del template. De noche eso lee
    // como "vestibulo a oscuras", no como una fuga.
    //
    // El bucle de limpieza de arriba sigue borrando 'EndCap_Cercano' por si quedo de una
    // corrida vieja; no hace falta tocar nada mas.

    // ------------------------------------------------- tope invisible del extremo

    /// <summary>
    /// Al quitar EndCap_Cercano el pasillo se quedo literalmente abierto: sin su collider
    /// el jugador se cae por la boca mientras el vestibulo no esta cargado. Se pone un muro
    /// invisible justo DETRAS del trigger de la puerta del vestibulo (que acaba en z 17.78),
    /// no delante: el Interactor lanza un rayo desde la camara y se queda con el primer
    /// impacto, asi que un collider por delante mataria el prompt de "Entrar al vestibulo".
    /// Con el vestibulo cargado no molesta: el BK_MuroPasillo ya cierra ahi, y cruzar es por
    /// trigger, no andando.
    /// </summary>
    static void ToparExtremoCercano(Transform root)
    {
        var viejo = root.Find(TopeName);
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);

        var g = new GameObject(TopeName);
        g.transform.SetParent(root, false);
        g.transform.position = new Vector3(0f, 2f, _zCap - _dir * 0.10f);

        var bc = g.AddComponent<BoxCollider>();
        bc.size = new Vector3(5.2f, 4f, 0.2f);

        Debug.Log($"[7.4] Tope invisible en z={g.transform.position.z:F2}: la boca del pasillo ya no " +
                  "tiene puerta, pero tampoco se puede uno caer por ella.");
    }

    // ------------------------------------------------------------ fugas de cielo

    /// <summary>
    /// La pieza EndCap no cierra del todo la seccion del pasillo: entre el marco de las
    /// puertas y el muro queda un hueco por el que se ve el skybox en cuanto miras de lado.
    /// Pasa en los DOS extremos (viene del kit, no del remate nuevo). Arreglarlo bien es
    /// tocar la malla en Blender; mientras tanto se pone un fondo oscuro por fuera de cada
    /// extremo, que ademas es lo que se deberia ver de noche detras de un cristal.
    /// Sin collider: no debe afectar al NavMesh.
    /// </summary>
    static void TaparFugas(Transform root)
    {
        var viejo = root.Find("Fondos");
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);

        var grupo = new GameObject("Fondos").transform;
        grupo.SetParent(root, false);

        Material mat = MaterialFondo();
        float zFondo = _zCap + _dir * 35.5f;

        // Solo en el extremo del EXIT. En el extremo cercano ya NO va: detras esta el
        // vestibulo (Fase 7.6), y la caja se metia dentro de el, tapando la escalera.
        CajaFondo(grupo, "Fondo_Exit", zFondo + _dir * 2.1f, mat);

        var sobra = grupo.Find("Fondo_Cercano");
        if (sobra != null) Object.DestroyImmediate(sobra.gameObject);

        Debug.Log("[7.4] Fondo oscuro tras el extremo del EXIT (tapa la fuga de skybox del EndCap). " +
                  "El extremo cercano lo cierra la escena del vestibulo.");
    }

    static void CajaFondo(Transform padre, string nombre, float z, Material mat)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = nombre;
        g.transform.SetParent(padre, false);
        g.transform.localPosition = new Vector3(0f, 1.5f, z);
        g.transform.localScale = new Vector3(8f, 7f, 3.4f);

        var col = g.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);

        g.GetComponent<MeshRenderer>().sharedMaterial = mat;
        Dev_Estaticos.Marcar(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
    }

    static Material MaterialFondo()
    {
        const string path = "Assets/_Project/Art/Materials/PasilloUTEZ/Mat_UTEZ_Fondo.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;

        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        m = new Material(sh);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.012f, 0.014f, 0.020f));
        if (m.HasProperty("_Color"))     m.SetColor("_Color",     new Color(0.012f, 0.014f, 0.020f));
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0f);
        if (m.HasProperty("_Metallic"))   m.SetFloat("_Metallic", 0f);

        AssetDatabase.CreateAsset(m, path);
        AssetDatabase.SaveAssets();
        return m;
    }

    // ------------------------------------------------------ blockout y lockers

    static GameObject AsegurarRoot(string nombre)
    {
        var go = GameObject.Find(nombre);
        if (go == null) go = new GameObject(nombre);
        return go;
    }

    /// <summary>
    /// Los 5 lockers vivian dentro de 'Room_A_Lab'. Si se apaga el blockout se irian con el
    /// y se romperia la regla de la Fase 4.6 (1 sellado por cada 5 lockers del edificio).
    /// Se sacan del blockout con su BuildingHideZone intacta.
    /// </summary>
    static void RescatarLockers(GameObject gameplay)
    {
        var zonas = Object.FindObjectsByType<BuildingHideZone>(FindObjectsInactive.Include);
        foreach (var z in zonas)
        {
            if (z.transform.parent == null || !EsBlockout(z.transform)) continue;

            // Room_B_Classroom viene apagada en Level_01 (es el aula de L02). Al sacar su zona
            // a un root activo se encenderia sola: hay que conservar el estado que tenia.
            bool estabaViva = z.gameObject.activeInHierarchy;

            z.transform.SetParent(gameplay.transform, worldPositionStays: true);
            z.gameObject.SetActive(estabaViva);

            Debug.Log($"[7.4] '{z.name}' sacada del blockout ({z.GetComponentsInChildren<HideSpot>(true).Length} lockers, " +
                      $"{(estabaViva ? "activa" : "apagada, se queda para L02")}).");
        }
    }

    static bool EsBlockout(Transform t)
    {
        for (Transform p = t; p != null; p = p.parent)
            if (p.name == "LevelBlockout_Dev") return true;
        return false;
    }

    /// <summary>Apaga la geometria gris, pero deja vivo 'LevelBlockout_Dev' porque lleva el NavMeshSurface.</summary>
    static void ApagarBlockout()
    {
        foreach (string n in new[] { "Hallway", "Room_A_Lab", "Room_B_Classroom", "Doors" })
            Apagar(n);

        foreach (string n in new[] { "Ground", "MCP_TestCube", "Interactable_TestPanel", "EnemyNavLinks" })
            Apagar(n);
    }

    static void Apagar(string nombre)
    {
        var go = Buscar(nombre);
        if (go != null && go.activeSelf) { go.SetActive(false); Debug.Log($"[7.4] '{nombre}' desactivado (no borrado)."); }
    }

    static GameObject Buscar(string nombre)
    {
        var scene = SceneManager.GetActiveScene();
        foreach (var r in scene.GetRootGameObjects())
        {
            if (r.name == nombre) return r;
            foreach (var t in r.GetComponentsInChildren<Transform>(true))
                if (t.name == nombre) return t.gameObject;
        }
        return null;
    }

    // --------------------------------------------------- 7.4.3 objetos de gameplay

    static void ColocarGameplay(GameObject gameplay)
    {
        // El jugador arranca pasado el primer pilar (el que lleva puertas queda a su espalda)
        // y camina los 35 m hasta el EXIT.
        // d=3.5 deja el pilar con puerta (z=+16.5) unos 2 m a la espalda, como en la foto de referencia.
        Mover("Player", P(0f, 3.5f, 0f), Quaternion.LookRotation(new Vector3(0f, 0f, _dir)));

        // El punto de guardado (la grabadora sobre su mesita, Dev_SetupPropsUTEZ) va contra el
        // muro -X: en +X a 5.5 m se encimaba con la banca.
        Mover("Checkpoint_PC", P(-1.45f, 4.86f, PisoPasillo), Quaternion.LookRotation(Vector3.right));
        Mover("Pickup_Battery",     P(-1.15f,     9.0f,  PisoPasillo));
        Mover("Pickup_Distractor",  P( 1.15f,    16.0f,  PisoPasillo));
        // La llave vive DENTRO del laboratorio (escena Lab_Computo), no en el pasillo:
        // asi Level_01 recupera el loop del GDD. Coordenada de mundo, no relativa al pasillo.
        // En el piso de la grada 2 (loseta a 0.24), al centro del paso de la fila 2. En
        // x = 5.70 quedaba medio fuera de la nariz de la grada desde el lab de 2026-09-16.
        // (2026-11-21) Ahora en el laboratorio de la PLANTA ALTA (Lab_Computo_P2, el mismo
        // laboratorio 3.50 m más arriba): hay que subir por ella. Ver Dev_PlantaAltaJuego.
        Mover("Pickup_Key_Aula", new Vector3(7.20f, PisoGrada2 + Dev_SetupPlantaAlta.Entrepiso, 8.60f));
        Mover("Pickup_Fuse",        P( 1.20f,    25.0f,  PisoPasillo));
        // un lanzable nuevo por tramo (los crea y los viste 'Props UTEZ/5')
        Mover("Pickup_Lata",         P(-1.00f, 16.56f, PisoPasillo), null, avisar: false);
        Mover("Pickup_Ladrillo",     P( 1.25f, 11.46f, PisoPasillo), null, avisar: false);
        Mover("Pickup_LlaveInglesa", P(-1.25f, 23.36f, PisoPasillo), null, avisar: false);
        Mover("Pickup_Engrane",      P( 1.25f, 27.06f, PisoPasillo), null, avisar: false);
        Mover("Pickup_Piedra",       P(-1.20f, 30.76f, PisoPasillo), null, avisar: false);
        Mover("NoiseEar_Debug",     P( 0f,       12.0f,  1.00f));
        Mover("Enemy_Espectro",     P( 0f,       19.0f,  0.07f));

        // Fin de nivel pegado a las puertas de cristal del EXIT.
        var fin = Buscar("LevelComplete_L01");
        if (fin != null)
        {
            fin.transform.position = P(0f, 34.2f, 1.20f);
            var box = fin.GetComponent<BoxCollider>();
            if (box != null) { box.isTrigger = true; box.center = Vector3.zero; box.size = new Vector3(3.2f, 2.4f, 1.2f); }
        }

        // Patrulla a lo largo del pasillo.
        var wps = Buscar("EnemyWaypoints");
        if (wps != null)
        {
            float[] ds = { 4f, 10f, 16f, 22f, 28f, 33f };
            for (int i = 0; i < wps.transform.childCount && i < ds.Length; i++)
                wps.transform.GetChild(i).position = P(i % 2 == 0 ? 0.6f : -0.6f, ds[i], 0f);
        }

        ColocarLockers(gameplay);
    }

    /// <summary>
    /// Solo reacomoda los casilleros (sin reconstruir nada mas) y vuelve a hornear el NavMesh.
    /// Lo llama tambien 'Props UTEZ/2' al cambiar el modelo del casillero.
    /// </summary>
    [MenuItem("Tools/TurnoNocturno/Pasillo UTEZ/5 - Recolocar lockers de Level_01")]
    public static void RecolocarLockers()
    {
        if (Application.isPlaying) { Debug.LogError("[7.4] Sal de Play Mode primero."); return; }

        var root = GameObject.Find(RootName);
        var gameplay = GameObject.Find(GameplayName);
        if (root == null || gameplay == null)
        {
            Debug.LogError("[7.4] Abre Level_01 ya convertido (falta el pasillo o 'Pasillo_Gameplay').");
            return;
        }
        if (!Medir(root.transform)) return;

        ColocarLockers(gameplay);
        HornearNavMesh();

        Scene scene = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    /// <summary>
    /// Reparte los 5 lockers pegados a la pared. Cada uno busca el hueco libre mas cercano
    /// a su punto (de 25 en 25 cm, hacia los dos lados) sin tocar pilares, vanos de puerta,
    /// bancas, extintores, la terminal, los pickups ni otro locker.
    /// </summary>
    static void ColocarLockers(GameObject gameplay)
    {
        // Solo las zonas vivas: las apagadas son de otros niveles y se quedan donde esten.
        var lockers = gameplay.GetComponentsInChildren<BuildingHideZone>(false)
                              .SelectMany(z => z.GetComponentsInChildren<HideSpot>(true))
                              .ToArray();
        if (lockers.Length == 0) { Debug.LogWarning("[7.4] No hay lockers activos que colocar."); return; }

        var ocupado = Estorbos();
        var informe = new List<string>();

        float[] ds = { 8f, 14f, 20f, 26f, 32f };
        for (int i = 0; i < lockers.Length; i++)
        {
            float x = (i % 2 == 0) ? XLocker : -XLocker;
            float d = i < ds.Length ? ds[i] : 8f + i * 5f;
            float z = HuecoLibre(x, P(x, d, 0f).z, ocupado);
            ocupado.Add(new Estorbo(x, z - MedioLocker, z + MedioLocker));

            lockers[i].transform.SetPositionAndRotation(
                new Vector3(x, PisoPasillo, z),
                Quaternion.LookRotation(new Vector3(-Mathf.Sign(x), 0f, 0f)));   // mirando al centro

            VestirLocker(lockers[i].gameObject);
            informe.Add($"{lockers[i].name} ({x:+0.00;-0.00}, {z:F2})");
        }

        Debug.Log($"[7.4] {lockers.Length} lockers repartidos por el pasillo: {string.Join(", ", informe)}.");
    }

    static float HuecoLibre(float x, float z, List<Estorbo> ocupado)
    {
        float medio = MedioLocker + Holgura;
        for (int k = 0; k <= 24; k++)
        {
            // 0, +0.25, -0.25, +0.50, -0.50 ...
            float c = z + (k + 1) / 2 * 0.25f * (k % 2 == 1 ? 1f : -1f);
            bool choca = ocupado.Any(o => Mathf.Sign(o.x) == Mathf.Sign(x) && c + medio > o.z0 && c - medio < o.z1);
            if (!choca) return c;
        }
        Debug.LogWarning($"[7.4] Sin hueco libre para un locker cerca de z={z:F2}; se queda ahi.");
        return z;
    }

    /// <summary>
    /// Cambia el cubo gris del blockout por el armario horneado del kit de aulas,
    /// sin tocar el HideSpot ni su collider: solo se apaga el visual viejo y se cuelga
    /// el nuevo como hijo.
    /// </summary>
    static void VestirLocker(GameObject locker)
    {
        var previo = locker.transform.Find("Visual_Locker");
        if (previo != null) Object.DestroyImmediate(previo.gameObject);

        // Desde los props de Blender el prefab trae su propio casillero (normal y sellado).
        if (locker.transform.Find("Visual_Normal") != null) return;

        const string ruta = "Assets/_Project/Art/Prefabs/AulasUTEZ/Locker.prefab";
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (pf == null) return;                       // todavia no existe el kit de aulas

        foreach (var r in locker.GetComponentsInChildren<MeshRenderer>(true))
            r.enabled = false;

        var vis = (GameObject)PrefabUtility.InstantiatePrefab(pf, locker.transform);
        vis.name = "Visual_Locker";
        vis.transform.localPosition = Vector3.zero;
        // La pieza mira a +X en mundo; el locker mira a su +Z. -90 en Y las alinea.
        vis.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
        foreach (var c in vis.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(c);               // el collider bueno es el del HideSpot
    }

    /// <summary>Tramo de pared ocupado: lado (signo de x) y de z0 a z1.</summary>
    readonly struct Estorbo
    {
        public readonly float x, z0, z1;
        public Estorbo(float x, float z0, float z1) { this.x = x; this.z0 = z0; this.z1 = z1; }
    }

    static List<Estorbo> Estorbos()
    {
        var lista = new List<Estorbo>();
        var root = GameObject.Find(RootName);
        if (root != null)
        {
            // el pilar sale 14 cm del muro: un locker encima lo atraviesa
            foreach (string pieza in new[] { "Bench", "Extinguisher", "PillarRed" })
            {
                Transform g = root.transform.Find(pieza);
                if (g == null) continue;
                for (int i = 0; i < g.childCount; i++)
                {
                    var rs = g.GetChild(i).GetComponentsInChildren<Renderer>();
                    if (rs.Length == 0) continue;
                    Bounds b = rs[0].bounds;
                    foreach (var r in rs) b.Encapsulate(r.bounds);
                    lista.Add(new Estorbo(b.center.x, b.min.z, b.max.z));
                }
            }
        }

        // vanos de las puertas de aula (1.15 de ancho); la del vestibulo esta al centro
        foreach (var puerta in Object.FindObjectsByType<AulaDoor>(FindObjectsInactive.Exclude))
        {
            Vector3 p = puerta.transform.position;
            if (Mathf.Abs(p.x) > 0.5f) lista.Add(new Estorbo(p.x, p.z - 0.58f, p.z + 0.58f));
        }

        // que no quede nada que recoger (ni la terminal) detras de un locker
        foreach (string n in new[] { "Checkpoint_PC", "Pickup_Battery", "Pickup_Distractor", "Pickup_Fuse",
                                    "Pickup_Lata", "Pickup_Ladrillo", "Pickup_LlaveInglesa", "Pickup_Engrane",
                                    "Pickup_Piedra" })
        {
            var go = Buscar(n);
            if (go == null || Mathf.Abs(go.transform.position.x) < 0.5f) continue;
            Vector3 p = go.transform.position;
            lista.Add(new Estorbo(p.x, p.z - 0.45f, p.z + 0.45f));
        }
        return lista;
    }

    static void Mover(string nombre, Vector3 pos, Quaternion? rot = null, bool avisar = true)
    {
        var go = Buscar(nombre);
        if (go == null)
        {
            if (avisar) Debug.LogWarning($"[7.4] No encontre '{nombre}'.");
            return;
        }

        // El CharacterController se resiste a que le muevan el transform con el componente activo.
        var cc = go.GetComponent<CharacterController>();
        bool tenia = cc != null && cc.enabled;
        if (tenia) cc.enabled = false;

        if (rot.HasValue) go.transform.SetPositionAndRotation(pos, rot.Value);
        else              go.transform.position = pos;

        if (tenia) cc.enabled = true;
    }

    // ------------------------------------------------------- 7.4.5 puertas de aula

    /// <summary>
    /// Las 4 puertas de aula son parte de la malla WallBayDoor (una pieza, un material),
    /// asi que la hoja NO puede girar. Se les pone un trigger con <see cref="AulaDoor"/>:
    /// hoy solo dan prompt y ruido; en la 7.5 cargan la escena del aula.
    /// </summary>
    static int CablearPuertas(Transform root)
    {
        Transform grupo = root.Find("WallBayDoor");
        if (grupo == null) { Debug.LogWarning("[7.4] No hay bahias con puerta."); return 0; }

        // El vano esta a 2.50 m del centro de la bahia a lo largo del pasillo
        // (Blender local y=+2.50 -> Unity local z=-2.50).
        // La altura NO se pone en local: el pivote de la bahia esta a 1.525 m, no en el piso,
        // asi que el centro del vano se fija en coordenadas de mundo.
        const float DesplazamientoZ = -2.50f;
        const float AlturaVano = 1.06f;

        var bahias = new List<Transform>();
        for (int i = 0; i < grupo.childCount; i++) bahias.Add(grupo.GetChild(i));
        bahias = bahias.OrderBy(b => _dir * b.position.z).ThenBy(b => b.position.x).ToList();

        int n = 0;
        foreach (Transform bahia in bahias)
        {
            var viejo = bahia.Find("AulaDoor");
            if (viejo != null) Object.DestroyImmediate(viejo.gameObject);

            var t = new GameObject("AulaDoor").transform;
            t.SetParent(bahia, false);
            t.localPosition = new Vector3(0f, 0f, DesplazamientoZ);
            t.localRotation = Quaternion.identity;

            Vector3 w = t.position;
            w.y = AlturaVano;
            // separarlo del muro hacia el eje del pasillo para que el raycast lo alcance
            w.x += (w.x > 0f ? -1f : 1f) * 0.22f;
            t.position = w;

            var box = t.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = Vector3.zero;
            box.size = new Vector3(0.5f, 2.12f, 1.15f);

            var puerta = t.gameObject.AddComponent<AulaDoor>();
            // Sin escena todavia: quedan cerradas. Las conecta la 7.5
            // (Tools/TurnoNocturno/Aulas UTEZ/3), que sabe que aula toca a cada una.
            puerta.Configurar($"Aula {n + 1}", "", Vector3.zero, salida: false);
            n++;
        }

        Debug.Log($"[7.4] {n} puertas de aula cableadas con AulaDoor (cerradas hasta la 7.5).");
        return n;
    }

    // ------------------------------------------------------------ 7.4.7 iluminacion

    /// <summary>
    /// Primer pase, no definitivo. Las luces venian de Blender con watts que no se traducen
    /// 1:1: a 1.8 de intensidad el pasillo se veia lavado. Se bajan y se oscurece el ambiente
    /// para el tono nocturno. Los tramos oscuros ya estan en la geometria (14 lamparas
    /// apagadas de 48), asi que NO se apagan luces: la lampara emisiva quedaria brillando sin luz.
    /// </summary>
    static void AfinarLuces(Transform root)
    {
        Transform grupo = root.Find("Luces");
        int n = 0;
        if (grupo != null)
        {
            foreach (var l in grupo.GetComponentsInChildren<Light>(true))
            {
                bool luna = l.name.StartsWith("Moon");
                l.intensity = luna ? 1.6f : 0.85f;
                l.range     = luna ? 12f  : 6.0f;
                l.shadows   = LightShadows.None;
                n++;
            }
        }

        // El sol del template alumbraba un interior nocturno.
        var sol = Buscar("Directional Light");
        if (sol != null)
        {
            var dl = sol.GetComponent<Light>();
            if (dl != null) { dl.intensity = 0.05f; dl.color = new Color(0.62f, 0.70f, 1f); dl.shadows = LightShadows.None; }
        }

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.055f, 0.062f, 0.085f);

        // Sin esto, TODA superficie con brillo (vidrio, rejilla del plafon, metal) refleja
        // el skybox por defecto y sale dorada. Ambiente plano no basta: las reflexiones
        // especulares vienen de la sonda por defecto, que es el cielo.
        RenderSettings.skybox = null;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = null;

        // Con skybox nula la camara seguia limpiando con el azul del template, y ese azul
        // se colaba por cualquier hueco (la faja de la escalera, la boca del pasillo). En un
        // juego nocturno el fondo tiene que ser negro: asi un hueco lee como oscuridad.
        var cam = Camera.main ?? Object.FindAnyObjectByType<Camera>();
        if (cam != null)
        {
            cam.clearFlags      = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.012f, 0.014f, 0.018f, 1f);
        }

        Debug.Log($"[7.4] {n} luces afinadas (pase 1: intensidad 0.85 / rango 6). Ambiente a noche. Falta decidir baked vs realtime.");
    }

    // ------------------------------------------------------------- 7.4.6 NavMesh

    internal static void HornearNavMesh()
    {
        var surface = Object.FindAnyObjectByType<NavMeshSurface>();
        if (surface == null) { Debug.LogWarning("[7.4] No hay NavMeshSurface en la escena."); return; }

        // Con RenderMeshes tendria que masticar 1278 losetas. Los colliders del pasillo son
        // 2 cajas + los de cada pieza: mismo resultado, muchisimo mas rapido.
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

        // El techo tambien es una caja: sin esto sale un navmesh flotando sobre el plafon.
        var root = GameObject.Find(RootName);
        if (root != null)
        {
            Transform techo = root.transform.Find("Colisiones/Techo");
            if (techo != null)
            {
                var mod = techo.GetComponent<NavMeshModifier>();
                if (mod == null) mod = techo.gameObject.AddComponent<NavMeshModifier>();
                mod.ignoreFromBuild = true;
            }
        }

        // (2026-11-21) con el vestíbulo y la planta alta abiertos: el monstruo sube por la
        // escalera. Sin esto, cualquier menú que vuelva a hornear borraba la planta alta.
        Dev_PlantaAltaJuego.ConPlantaAltaAbierta(() => surface.BuildNavMesh());
        Debug.Log("[7.4] NavMesh horneado sobre la geometria del pasillo, el vestíbulo y la planta alta (via colliders).");
    }
}
#endif
