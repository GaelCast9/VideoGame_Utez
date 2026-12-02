#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// Biblioteca UTEZ (2026-12-02) — el 5.º edificio de la campaña. Ver
/// 02-tecnico/38-nivel-biblioteca.md y la auditoría 37.
///
/// El monstruo es el <see cref="Velador"/>: <b>le atrae la luz</b>. Con la linterna apagada no te
/// encuentra; encendida y con línea de vista, va directo por ti. La misión son las
/// <see cref="LamparaEmergencia"/> del archivo: cada una que enciendes se queda prendida y el
/// Velador ronda esas salas, así que el camino de vuelta no es el de ida.
///
/// Planta (34 × 26 m, 4 m de alto). El pasillo central y los dos laterales son los corredores
/// por donde se mueve el Velador; las filas de estanterías cortan la línea de vista:
///
///        x=-17                   x=0                    x=17
///   z=13  ┌───────────────────────────────────────────────┐
///         │  lám.01        ARCHIVO         lám.03         │   lám.02 al fondo (0, 12)
///   z=6   │ ┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄ │
///         │     ███████   │pasillo│   ███████             │   3 filas de estanterías
///         │     ███████   │central│   ███████             │   (z = -1, 1.5 y 4)
///   z=-1  │     ███████   │       │   ███████             │
///         │ ┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄ │
///   z=-8  │        SALA DE LECTURA (mesas)                │
///         │ ┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄┄ │
///   z=-13 └──[puerta de servicio]────VESTÍBULO────────────┘   el jugador entra aquí
///
/// Cómo se hace, igual que los otros cuatro edificios: se copia Level_01 (Docencia 4) para
/// heredar jugador, HUD, audio, pausa, guardado y sistemas, y se borra el edificio.
/// <b>Level_01 NO se toca.</b>
///
/// Menú:
///   Tools → TurnoNocturno → Biblioteca → 1 - Construir el nivel (todo)
///   Tools → TurnoNocturno → Biblioteca → 2 - Conectar la puerta en la explanada
///
/// OJO: el paso 1 regenera la escena desde cero. Lo que se agregue a mano en
/// Level_Biblioteca.unity se pierde; lo permanente va en este script.
/// </summary>
public static class Dev_SetupBiblioteca
{
    const string Escenas = "Assets/_Project/Scenes/";
    const string Level01 = Escenas + "Level_01.unity";
    const string Nivel = Escenas + "Level_Biblioteca.unity";
    const string NivelId = "Level_Biblioteca";
    const string RootName = "Biblioteca_UTEZ";
    const string MatDir = "Assets/_Project/Art/Materials/Biblioteca";
    const string LockerPrefab = "Assets/_Project/Prefabs/Interactables/Locker_HideSpot.prefab";
    const string MonstruoPrefab = "Assets/_Project/Art/Prefabs/Personajes/Monstruo.prefab";

    // planta
    const float Ancho = 34f;      // x de -17 a 17
    const float Largo = 26f;      // z de -13 a 13
    const float Alto = 4f;
    const float Grosor = 0.3f;

    // zonas (en z)
    const float ZVestibulo = -8f;     // del muro sur (-13) a aquí
    const float ZArchivo = 6f;        // de aquí al muro norte (13)
    static readonly float[] FilasEstanteria = { -1f, 1.5f, 4f };
    const float MedioPasillo = 3.5f;  // el pasillo central va de -3.5 a 3.5
    const float LateralLibre = 6f;    // los corredores laterales miden esto

    class Mats
    {
        public Material piso, muro, techo, estante, libros, mesa, lampara, tubo, reja, puerta;
    }

    // ---------------------------------------------------------------- PASO 1
    [MenuItem("Tools/TurnoNocturno/Biblioteca/1 - Construir el nivel (todo)", priority = 0)]
    public static void Construir()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[Biblioteca] Sal de Play Mode antes de construir el nivel.");
            return;
        }

        if (!File.Exists(Level01))
        {
            Debug.LogError($"[Biblioteca] No existe {Level01}: no hay de dónde copiar la base.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        // no se puede copiar encima de una escena abierta en memoria
        if (SceneManager.GetActiveScene().path == Nivel)
            EditorSceneManager.OpenScene(Level01, OpenSceneMode.Single);

        File.Copy(Level01, Nivel, overwrite: true);
        AssetDatabase.ImportAsset(Nivel, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        RegistrarEnBuildSettings(Nivel);

        Scene escena = EditorSceneManager.OpenScene(Nivel, OpenSceneMode.Single);
        LimpiarEscenaBase(escena);

        Mats mats = CrearMateriales();
        Transform root = ConstruirCascaron(escena, mats);
        ConstruirEstanterias(root, mats);
        ConstruirSalaDeLectura(root, mats);
        GameObject reja = ConstruirVestibuloYSalida(root, mats);
        ConstruirArchivo(root, mats, reja);
        ConstruirEscondites(root);
        ColocarVelador(escena, root);
        ConfigurarJugadorYHud(escena);
        HornearNavMesh(escena);
        DesactivarOclusion();

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        EnfocarVista();

        Debug.Log($"[Biblioteca] '{NivelId}' construido:\n" +
                  $"  · {Ancho:0.#} × {Largo:0.#} m de planta, {Alto:0.#} m de alto\n" +
                  $"  · {FilasEstanteria.Length} filas de estanterías (pasillo central de {MedioPasillo * 2f:0.#} m y dos laterales de {LateralLibre:0.#} m)\n" +
                  "  · archivo al norte con 3 lámparas de emergencia (la misión)\n" +
                  "  · puerta de servicio al suroeste, con reja que abre al encender las 3\n" +
                  "  · 5 casilleros y el Velador rondando\n" +
                  "  · SIGUIENTE: Tools → TurnoNocturno → Biblioteca → 2 (la puerta en la explanada)");
    }

    // ---------------------------------------------------------------- PASO 2
    [MenuItem("Tools/TurnoNocturno/Biblioteca/2 - Conectar la puerta en la explanada", priority = 1)]
    public static void ConectarPuerta()
    {
        if (!File.Exists(Nivel))
        {
            Debug.LogError("[Biblioteca] Corre primero el paso 1: la escena del nivel no existe.");
            return;
        }

        // Dev_Explanada ya sabe clonar la puerta de Docencia 3 con su letrero, su luz y el
        // cierre por corriente del gabinete, y le crea el punto de llegada sobre el NavMesh.
        Dev_Explanada.Armar();
        Debug.Log("[Biblioteca] Revisa la consola de Dev_Explanada: si dice " +
                  "\"AVISO: sin NavMesh frente a Portal_Biblioteca\", ajusta su z en Dev_Explanada.Nuevas.");
    }

    // ---------------------------------------------------------------- limpiar la base
    static void LimpiarEscenaBase(Scene s)
    {
        // la misma lista que usa el Auditorio para borrar Docencia 4 de la copia
        string[] destruir =
        {
            "Pasillo_UTEZ", "PlantaAlta_Gameplay", "Puertas", "CargadorSalas", "Reflejos",
            "Espejo_Vidrio", "Terror", "Apagon", "TutorialInicial", "ElectricalPanel_Substation",
            "ExitGate_Porton", "ExitWinTrigger", "JammedLocker_Spawner_OBSOLETE", RootName,
            "Pasillo_Gameplay", "Pickup_Battery", "Pickup_Distractor",
            "LevelComplete_L01", "SealedLockerDirector",
            // el Espectro y su perfil no van aquí: el monstruo de este nivel es el Velador
            "Enemy_Espectro", "EnemyWaypoints", "EnemyNavLinks", "DifficultyDirector",
            "Pickup_Key_Aula", "NoiseEar_Debug",
        };
        foreach (GameObject r in s.GetRootGameObjects().ToList())
            if (destruir.Contains(r.name))
                Object.DestroyImmediate(r);

        foreach (string n in new[] { "LevelBlockout_Dev", "Ground" })
        {
            GameObject go = Buscar(s, n);
            if (go != null) go.SetActive(false);
        }

        // el NavMesh horneado de Docencia 4 ya no corresponde
        foreach (NavMeshSurface vieja in Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include))
            Object.DestroyImmediate(vieja);

        GameObject boot = Buscar(s, "LevelBootstrap");
        if (boot != null)
        {
            var tutorial = boot.GetComponent<TutorialInicial>();
            if (tutorial != null) Object.DestroyImmediate(tutorial);
        }
    }

    // ---------------------------------------------------------------- materiales
    static Mats CrearMateriales()
    {
        AsegurarCarpeta(MatDir);
        return new Mats
        {
            piso     = Solido("Mat_Bib_Piso", new Color(0.21f, 0.20f, 0.18f), 0.22f),
            muro     = Solido("Mat_Bib_Muro", new Color(0.30f, 0.29f, 0.26f), 0.12f),
            techo    = Solido("Mat_Bib_Techo", new Color(0.16f, 0.16f, 0.15f), 0.10f),
            estante  = Solido("Mat_Bib_Estante", new Color(0.26f, 0.19f, 0.13f), 0.25f),
            libros   = Solido("Mat_Bib_Libros", new Color(0.36f, 0.26f, 0.21f), 0.14f),
            mesa     = Solido("Mat_Bib_Mesa", new Color(0.33f, 0.25f, 0.17f), 0.30f),
            lampara  = Solido("Mat_Bib_Lampara", new Color(0.38f, 0.40f, 0.41f), 0.45f, 0.7f),
            tubo     = Emisivo("Mat_Bib_Tubo", new Color(0.88f, 0.90f, 0.82f), new Color(2.4f, 2.5f, 2.1f)),
            reja     = Solido("Mat_Bib_Reja", new Color(0.33f, 0.14f, 0.11f), 0.40f, 0.6f),
            puerta   = Solido("Mat_Bib_Puerta", new Color(0.19f, 0.18f, 0.16f), 0.35f),
        };
    }

    static Material Solido(string nombre, Color color, float suave, float metal = 0f)
    {
        string ruta = MatDir + "/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", suave);
        m.SetFloat("_Metallic", metal);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Emisivo(string nombre, Color baseColor, Color emision)
    {
        Material m = Solido(nombre, baseColor, 0.5f);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        m.SetColor("_EmissionColor", emision);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------------------------------------------------------------- cascarón
    static Transform ConstruirCascaron(Scene s, Mats mats)
    {
        var root = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(root, s);
        root.transform.position = Vector3.zero;

        var casco = new GameObject("Cascaron").transform;
        casco.SetParent(root.transform, false);

        float hx = Ancho * 0.5f, hz = Largo * 0.5f;

        Caja(casco, "Piso", new Vector3(0f, -Grosor * 0.5f, 0f), new Vector3(Ancho, Grosor, Largo), mats.piso);
        // el techo se desactiva al hornear el NavMesh (si no, el mapa sale flotando)
        Caja(casco, "Techo", new Vector3(0f, Alto + Grosor * 0.5f, 0f), new Vector3(Ancho, Grosor, Largo), mats.techo);

        Caja(casco, "Muro_Norte", new Vector3(0f, Alto * 0.5f, hz + Grosor * 0.5f), new Vector3(Ancho + Grosor * 2f, Alto, Grosor), mats.muro);
        Caja(casco, "Muro_Oeste", new Vector3(-hx - Grosor * 0.5f, Alto * 0.5f, 0f), new Vector3(Grosor, Alto, Largo), mats.muro);
        Caja(casco, "Muro_Este", new Vector3(hx + Grosor * 0.5f, Alto * 0.5f, 0f), new Vector3(Grosor, Alto, Largo), mats.muro);
        // el muro sur es macizo: la puerta de servicio es un panel pegado a él (igual que los
        // portales de Docencia 3), no un hueco. BuildingPortalDoor carga la escena con E.
        Caja(casco, "Muro_Sur", new Vector3(0f, Alto * 0.5f, -hz - Grosor * 0.5f), new Vector3(Ancho + Grosor * 2f, Alto, Grosor), mats.muro);

        // luz de sala, muy tenue: la biblioteca se juega con la linterna, pero a oscuras totales
        // no se puede ni caminar
        var luces = new GameObject("Luces_Tenues").transform;
        luces.SetParent(root.transform, false);
        foreach (float z in new[] { -10f, -4f, 2f, 9f })
        foreach (float x in new[] { -11f, 0f, 11f })
            LuzTenue(luces, new Vector3(x, Alto - 0.4f, z));

        return root.transform;
    }

    static void LuzTenue(Transform padre, Vector3 pos)
    {
        var go = new GameObject("Luz_Tenue");
        go.transform.SetParent(padre, false);
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(0.62f, 0.68f, 0.78f);
        l.intensity = 0.32f;
        l.range = 9f;
        l.shadows = LightShadows.None;
    }

    // ---------------------------------------------------------------- estanterías
    static void ConstruirEstanterias(Transform root, Mats mats)
    {
        var padre = new GameObject("Estanterias").transform;
        padre.SetParent(root, false);

        float hx = Ancho * 0.5f;
        float izqA = -hx + LateralLibre;          // -11
        float izqB = -MedioPasillo;               // -3.5
        float derA = MedioPasillo;                // 3.5
        float derB = hx - LateralLibre;           // 11

        int n = 0;
        foreach (float z in FilasEstanteria)
        {
            foreach (var (a, b) in new[] { (izqA, izqB), (derA, derB) })
            {
                n++;
                float centro = (a + b) * 0.5f;
                float largo = b - a;
                Caja(padre, $"Estante_{n:00}", new Vector3(centro, 1.1f, z), new Vector3(largo, 2.2f, 0.7f), mats.estante);
                // los lomos: dos planchas delgadas a los lados, sin collider (solo se ven)
                foreach (float lado in new[] { -1f, 1f })
                    Caja(padre, $"Libros_{n:00}", new Vector3(centro, 1.2f, z + lado * 0.37f),
                        new Vector3(largo - 0.3f, 1.7f, 0.06f), mats.libros, conCollider: false);
            }
        }
    }

    // ---------------------------------------------------------------- sala de lectura
    static void ConstruirSalaDeLectura(Transform root, Mats mats)
    {
        var padre = new GameObject("Sala_Lectura").transform;
        padre.SetParent(root, false);

        int n = 0;
        foreach (float z in new[] { -6.5f, -3.5f })
        foreach (float x in new[] { -9f, 0f, 9f })
        {
            n++;
            Caja(padre, $"Mesa_{n:00}", new Vector3(x, 0.38f, z), new Vector3(3.2f, 0.76f, 1.3f), mats.mesa);
            foreach (float lado in new[] { -1.1f, 1.1f })
                Caja(padre, $"Silla_{n:00}", new Vector3(x + lado, 0.22f, z), new Vector3(0.45f, 0.44f, 0.45f), mats.mesa);
        }
    }

    // ---------------------------------------------------------------- vestíbulo y salida
    /// <summary>Devuelve la reja que tapa la puerta de servicio (se quita al encender las lámparas).</summary>
    static GameObject ConstruirVestibuloYSalida(Transform root, Mats mats)
    {
        var padre = new GameObject("Vestibulo").transform;
        padre.SetParent(root, false);

        Caja(padre, "Mostrador", new Vector3(8f, 0.55f, -10.5f), new Vector3(6.5f, 1.1f, 1.2f), mats.mesa);

        // la puerta de servicio: vuelve a la explanada. Mira hacia adentro del edificio (+Z),
        // así el jugador la usa desde el vestíbulo.
        var portal = new GameObject("Salida_Servicio").transform;
        portal.SetParent(padre, false);
        portal.localPosition = new Vector3(-2f, 1.2f, -Largo * 0.5f + 0.1f);
        portal.localRotation = Quaternion.identity;
        Caja(portal, "Puerta", Vector3.zero, new Vector3(2.4f, 2.4f, 0.18f), mats.puerta);

        var letrero = new GameObject("Letrero").AddComponent<TextMesh>();
        letrero.transform.SetParent(portal, false);
        letrero.transform.localPosition = new Vector3(0f, 1.45f, 0.12f);
        letrero.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        letrero.text = "SERVICIO";
        letrero.anchor = TextAnchor.MiddleCenter;
        letrero.alignment = TextAlignment.Center;
        letrero.characterSize = 0.12f;
        letrero.fontSize = 50;
        letrero.color = new Color(1f, 0.92f, 0.68f);
        Font fuente = TemaUI.FuenteFuerte;
        if (fuente != null)
        {
            letrero.font = fuente;
            letrero.GetComponent<MeshRenderer>().sharedMaterial = fuente.material;
        }

        var puerta = portal.gameObject.AddComponent<BuildingPortalDoor>();
        puerta.Configurar("Explanada", Campana.EscenaExplanada, "",
            "E — La reja está cerrada", "E — Salir a la explanada");

        var luzGo = new GameObject("Luz");
        luzGo.transform.SetParent(portal, false);
        luzGo.transform.localPosition = new Vector3(0f, 1.1f, 0.9f);
        var luz = luzGo.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = new Color(0.75f, 0.89f, 0.82f);
        luz.intensity = 2.4f;
        luz.range = 5f;
        luz.shadows = LightShadows.None;

        // La reja tapa el paso hasta que las 3 lámparas están encendidas. Va como HIJA del portal
        // a propósito: el Interactor hace GetComponentInParent<IInteractable>() sobre lo que golpea
        // el rayo, así que mirando la reja se lee el aviso de la puerta ("El archivo sigue a
        // oscuras: enciende las lámparas..."). Colgada de otro padre, el jugador se quedaría sin
        // ninguna explicación. La puerta ADEMÁS pregunta Campana.SalidaLista, así que el edificio
        // no se puede dar por evacuado antes de tiempo.
        var reja = GameObject.CreatePrimitive(PrimitiveType.Cube);
        reja.name = "Reja_Servicio";
        reja.transform.SetParent(portal, false);
        reja.transform.localPosition = new Vector3(0f, 0.1f, 0.5f);
        reja.transform.localScale = new Vector3(2.8f, 2.6f, 0.12f);
        reja.GetComponent<MeshRenderer>().sharedMaterial = mats.reja;
        return reja;
    }

    // ---------------------------------------------------------------- archivo y lámparas
    static void ConstruirArchivo(Transform root, Mats mats, GameObject reja)
    {
        var padre = new GameObject("Archivo").transform;
        padre.SetParent(root, false);

        // armarios del archivo: más cosas que cortan la luz al fondo
        int n = 0;
        foreach (float x in new[] { -14f, -7f, 7f, 14f })
        {
            n++;
            Caja(padre, $"Armario_{n:00}", new Vector3(x, 1.05f, ZArchivo + 2.2f), new Vector3(3.4f, 2.1f, 0.8f), mats.estante);
        }

        (string nombre, Vector3 pos)[] lamparas =
        {
            ("lámpara del ala oeste", new Vector3(-12f, 0f, 10f)),
            ("lámpara del fondo", new Vector3(0f, 0f, 12f)),
            ("lámpara del ala este", new Vector3(12f, 0f, 10f)),
        };

        var activar = new GameObject[0];
        var desbloquear = reja != null ? new[] { reja } : new GameObject[0];

        for (int i = 0; i < lamparas.Length; i++)
            CrearLampara(padre, $"Lampara_Emergencia_{i + 1:00}", lamparas[i].nombre, lamparas[i].pos,
                mats, desbloquear, activar);

        Debug.Log($"[Biblioteca] {lamparas.Length} lámparas de emergencia en el archivo.");
    }

    static void CrearLampara(Transform padre, string nombreObjeto, string nombre, Vector3 suelo,
        Mats mats, GameObject[] desbloquear, GameObject[] activar)
    {
        var root = new GameObject(nombreObjeto).transform;
        root.SetParent(padre, false);
        root.localPosition = suelo;

        Caja(root, "Base", new Vector3(0f, 0.05f, 0f), new Vector3(0.55f, 0.1f, 0.55f), mats.lampara);
        Caja(root, "Poste", new Vector3(0f, 0.7f, 0f), new Vector3(0.09f, 1.2f, 0.09f), mats.lampara, conCollider: false);
        GameObject cabeza = Caja(root, "Cabeza", new Vector3(0f, 1.38f, 0f), new Vector3(0.6f, 0.32f, 0.26f), mats.tubo);

        var luzGo = new GameObject("Luz");
        luzGo.transform.SetParent(root, false);
        luzGo.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        var luz = luzGo.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = new Color(1f, 0.96f, 0.88f);
        luz.intensity = 2.6f;
        luz.range = 11f;
        luz.shadows = LightShadows.Soft;
        luz.enabled = false;        // la enciende LamparaEmergencia

        var comp = root.gameObject.AddComponent<LamparaEmergencia>();
        comp.Configurar(nombre, luz, new[] { cabeza.GetComponent<Renderer>() }, desbloquear, activar);
    }

    // ---------------------------------------------------------------- escondites
    static void ConstruirEscondites(Transform root)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(LockerPrefab);
        if (pf == null)
        {
            Debug.LogWarning($"[Biblioteca] No existe {LockerPrefab}: el nivel queda sin casilleros.");
            return;
        }

        var padre = new GameObject("Escondites").transform;
        padre.SetParent(root, false);
        // una zona por edificio: así SealedLockerDirector (si alguien lo agrega) reparte por aquí.
        // Este nivel no lo lleva a propósito: al Velador le da igual el casillero, le atrae la luz.
        padre.gameObject.AddComponent<BuildingHideZone>();

        (Vector3 pos, float yaw)[] sitios =
        {
            (new Vector3(-15.8f, 0f, -4f), 90f),
            (new Vector3(15.8f, 0f, -4f), -90f),
            (new Vector3(-15.8f, 0f, 6f), 90f),
            (new Vector3(15.8f, 0f, 6f), -90f),
            (new Vector3(-6f, 0f, -11.5f), 0f),
        };

        foreach (var (pos, yaw) in sitios)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, padre);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Bounds b = BoundsDe(go);
            go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
        }
    }

    // ---------------------------------------------------------------- el Velador
    static void ColocarVelador(Scene s, Transform root)
    {
        GameObject anterior = Buscar(s, "El_Velador");
        if (anterior != null) Object.DestroyImmediate(anterior);

        var velador = new GameObject("El_Velador");
        SceneManager.MoveGameObjectToScene(velador, s);
        velador.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, 9f), Quaternion.Euler(0f, 180f, 0f));

        // la ronda: el pasillo central y los dos laterales, que es por donde se puede caminar
        var rondas = new GameObject("Rondas_Velador").transform;
        rondas.SetParent(root, false);
        Vector3[] puntos =
        {
            new Vector3(0f, 0f, -10.5f),
            new Vector3(-14f, 0f, -8f),
            new Vector3(-14f, 0f, 2f),
            new Vector3(-13f, 0f, 10f),
            new Vector3(0f, 0f, 11.5f),
            new Vector3(13f, 0f, 10f),
            new Vector3(14f, 0f, 2f),
            new Vector3(14f, 0f, -8f),
            new Vector3(0f, 0f, 1.5f),
        };
        var transforms = new Transform[puntos.Length];
        for (int i = 0; i < puntos.Length; i++)
        {
            var wp = new GameObject($"WP_{i + 1:00}").transform;
            wp.SetParent(rondas, false);
            wp.localPosition = puntos[i];
            transforms[i] = wp;
        }

        var ojo = new GameObject("Ojo").transform;
        ojo.SetParent(velador.transform, false);
        ojo.localPosition = new Vector3(0f, 1.55f, 0.1f);

        var agente = velador.AddComponent<NavMeshAgent>();
        agente.radius = 0.38f;
        agente.height = 2f;
        agente.baseOffset = 0f;
        agente.acceleration = 16f;
        agente.angularSpeed = 480f;
        agente.stoppingDistance = 0.4f;
        agente.autoBraking = false;

        var cuerpo = velador.AddComponent<CapsuleCollider>();
        cuerpo.center = Vector3.up * 1.05f;
        cuerpo.height = 2.1f;
        cuerpo.radius = agente.radius;

        // el modelo: el mismo Monstruo.prefab del Espectro. CriaturaProcedural se anima sola con
        // lo que se mueve el transform y aguanta `cerebro` vacío (no es un EnemyBrain).
        Transform figura = null;
        var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(MonstruoPrefab);
        if (modelo != null)
        {
            var vis = (GameObject)PrefabUtility.InstantiatePrefab(modelo, velador.transform);
            vis.name = "Visual_Velador";
            vis.transform.SetLocalPositionAndRotation(new Vector3(0f, -agente.baseOffset, 0f), Quaternion.identity);
            figura = vis.transform;
        }
        else
            Debug.LogWarning($"[Biblioteca] No existe {MonstruoPrefab}: el Velador queda invisible. " +
                             "Corre Tools → TurnoNocturno → Monstruo → 1.");

        var comp = velador.AddComponent<Velador>();
        comp.Configurar(transforms, ojo, figura);
    }

    // ---------------------------------------------------------------- jugador y HUD
    static void ConfigurarJugadorYHud(Scene s)
    {
        GameObject jugador = Buscar(s, "Player");
        if (jugador != null)
            jugador.transform.SetPositionAndRotation(new Vector3(3f, 0.12f, -11.2f), Quaternion.identity);

        GameObject checkpoint = Buscar(s, "Checkpoint_PC");
        if (checkpoint != null)
            checkpoint.transform.SetPositionAndRotation(new Vector3(6f, 0.1f, -12f), Quaternion.Euler(0f, 180f, 0f));

        var boot = Object.FindAnyObjectByType<LevelBootstrap>(FindObjectsInactive.Include);
        if (boot != null)
        {
            var so = new SerializedObject(boot);
            so.FindProperty("levelId").stringValue = NivelId;
            so.FindProperty("clearRunProgressOnThisLevel").boolValue = false;
            so.FindProperty("restoreRunItems").boolValue = true;
            // el Velador no es un EnemyBrain: el perfil de dificultad no le aplica, pero el nivel
            // se queda en Easy para no tocar nada si algún día entra otro enemigo
            SerializedProperty dif = so.FindProperty("startDifficulty");
            dif.enumValueIndex = System.Array.IndexOf(dif.enumNames, "Easy");
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        else
            Debug.LogWarning("[Biblioteca] La copia no trae LevelBootstrap: el nivel no va a arrancar bien.");

        var hud = Object.FindAnyObjectByType<LevelObjectiveHud>(FindObjectsInactive.Include);
        if (hud != null)
            hud.SetLines(TemaUI.NombreNivel(NivelId), new[]
            {
                "1. Enciende las 3 lámparas de emergencia del archivo",
                "2. Con la linterna encendida, el Velador va directo por ti: apágala (F)",
                "3. Sal por la puerta de servicio del vestíbulo",
            });
    }

    // ---------------------------------------------------------------- NavMesh
    static void HornearNavMesh(Scene s)
    {
        GameObject root = Buscar(s, RootName);
        if (root == null)
            return;

        // el techo y la reja son cajas: horneando con ellas puestas, el plano del mapa saldría
        // flotando y la salida quedaría sin NavMesh
        var fuera = new List<GameObject>();
        foreach (string n in new[] { "Techo", "Reja_Servicio" })
        {
            Transform t = BuscarEnHijos(root.transform, n);
            if (t != null && t.gameObject.activeSelf)
            {
                fuera.Add(t.gameObject);
                t.gameObject.SetActive(false);
            }
        }

        var superficie = root.AddComponent<NavMeshSurface>();
        superficie.collectObjects = CollectObjects.Children;
        superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        try { superficie.BuildNavMesh(); }
        finally { foreach (GameObject g in fuera) g.SetActive(true); }
    }

    /// <summary>
    /// La escena se copió de Level_01 y traía occlusion culling horneado que ya no corresponde
    /// (hacía desaparecer cosas al mover la cámara). Mismo problema que tuvo el Auditorio.
    /// </summary>
    static void DesactivarOclusion()
    {
        StaticOcclusionCulling.Clear();
        foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            cam.useOcclusionCulling = false;
    }

    // ---------------------------------------------------------------- utilidades
    static GameObject Caja(Transform padre, string nombre, Vector3 posLocal, Vector3 escala,
        Material material, bool conCollider = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = posLocal;
        go.transform.localScale = escala;
        if (material != null)
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!conCollider)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
        }
        return go;
    }

    static Bounds BoundsDe(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0)
            return new Bounds(go.transform.position, Vector3.one);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    static GameObject Buscar(Scene s, string nombre)
    {
        foreach (GameObject r in s.GetRootGameObjects())
        {
            if (r.name == nombre) return r;
            Transform t = BuscarEnHijos(r.transform, nombre);
            if (t != null) return t.gameObject;
        }
        return null;
    }

    static Transform BuscarEnHijos(Transform padre, string nombre)
    {
        foreach (Transform t in padre.GetComponentsInChildren<Transform>(true))
            if (t.name == nombre) return t;
        return null;
    }

    static void AsegurarCarpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta))
            return;
        string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
        AsegurarCarpeta(padre);
        AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
    }

    static void RegistrarEnBuildSettings(string ruta)
    {
        List<EditorBuildSettingsScene> escenas = EditorBuildSettings.scenes.ToList();
        if (escenas.Any(sc => sc.path == ruta))
            return;
        escenas.Add(new EditorBuildSettingsScene(ruta, true));
        EditorBuildSettings.scenes = escenas.ToArray();
        Debug.Log($"[Biblioteca] {ruta} agregada a Build Settings.");
    }

    static void EnfocarVista()
    {
        if (SceneView.lastActiveSceneView == null)
            return;
        SceneView.lastActiveSceneView.LookAt(new Vector3(0f, 1.8f, -11f), Quaternion.Euler(6f, 0f, 0f), 26f);
        SceneView.lastActiveSceneView.Repaint();
    }
}
#endif
