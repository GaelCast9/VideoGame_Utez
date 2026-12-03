#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// Biblioteca UTEZ — el 5.º edificio de la campaña. Ver 02-tecnico/38-nivel-biblioteca.md y la
/// auditoría 37.
///
/// El monstruo es el <see cref="Velador"/>: <b>le atrae la luz</b>. Con la linterna apagada no te
/// encuentra; encendida y con línea de vista, va directo por ti. La misión son las
/// <see cref="LamparaEmergencia"/>: cada una que enciendes se queda prendida y el Velador ronda
/// esas zonas, así que el camino de vuelta no es el de ida.
///
/// (2026-12-02, 3.ª planta) Biblioteca grande de un solo piso, 60 × 44 m, con la altura del
/// módulo del campus (3.05 m, la de <c>AulasUTEZ/Wall</c>). Construida con el kit que ya existe
/// —losetas, muros, ventanas, estantes, mostrador, mobiliario de aulas— en vez de cajas con
/// colores inventados, que era lo que hacía que todo se viera café. La luz de luna entra por las
/// ventanas del perímetro y por las claraboyas de la nave central: eso es lo único que se ve sin
/// linterna.
///
///        x=-30               x=-6  x=0  x=6                     x=30
///  z=22   ┌──────────┬────────┬────────┬─────────────────────────┐
///         │ ARCHIVO  │ Trab.A │ Trab.B │ Cub │                   │
///         │ lám.01   │        │        │ 1-4 │   SALA DE         │
///  z=14   ├──────────┴────────┴────────┴─────┤   CÓMPUTO         │
///         │        L E C T U R A             │   lám.03          │
///  z=6    ├───┬──────────────────────────────┴───────────────────┤
///         │ H │  ░░ ░░ ░░ ░░ ░░ ░░ │nave│ ░░ ░░ ░░ ░░ ░░ ░░      │
///         │ E │                    │ cen│                        │
///         │ M │ ─ ─ ─ cruce z = -5 .. -2 ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─   │
///         │lám│  ░░ ░░ ░░ ░░ ░░ ░░ │tral│ ░░ ░░ ░░ ░░ ░░ ░░      │
///         │02 │        A C E R V O (12 hileras N–S)              │
///  z=-14  ├───┴──────────────────────────────────────────────────┤
///         │ casill. │  RECEPCIÓN  │      SALITA (sofás)          │
///  z=-22  └──[servicio x=-8]──────────────[el jugador entra x=8]──┘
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

    // el kit del campus: lo mismo que usan las aulas, el pasillo y el CEDIM
    const string Aulas = "Assets/_Project/Art/Prefabs/AulasUTEZ/";
    const string Pasillo = "Assets/_Project/Art/Prefabs/PasilloUTEZ/";
    const string PfMuro = Aulas + "Wall.prefab";              // 0.14 × 3.05 × 2.00
    const string PfMuroVentana = Aulas + "WallWin.prefab";    // 0.15 × 3.05 × 2.00
    const string PfMuroVino = Aulas + "WallVino.prefab";
    const string PfPilar = Aulas + "PilarVino.prefab";        // 0.52 × 3.10 × 0.52
    const string PfClaraboya = Aulas + "Claraboya.prefab";    // 1.10 × 0.53 × 1.10
    const string PfEstante = Aulas + "Estante.prefab";        // 0.40 × 1.80 × 0.90
    const string PfMostrador = Aulas + "Mostrador.prefab";    // 1.92 × 1.09 × 0.70
    const string PfLockerDeco = Aulas + "Locker.prefab";
    const string PfLampOff = Aulas + "LampOff.prefab";
    const string PfMesa = Aulas + "Mesa.prefab";
    const string PfPC = Aulas + "PC.prefab";
    const string PfEquipo = Aulas + "Equipo.prefab";
    const string PfSillaOf = Aulas + "SillaOficina.prefab";
    const string PfSillaPal = Aulas + "SillaPaleta.prefab";
    const string PfMampara = Aulas + "MamparaMesa.prefab";
    const string PfBanca = Pasillo + "Bench.prefab";
    const string PfExitSign = Pasillo + "ExitSign.prefab";
    const string PfExtintor = Pasillo + "Extinguisher.prefab";
    const string PfTeclado = "Assets/_Project/Art/Prefabs/Props/Teclado.prefab";
    const string PfLibro = "Assets/_Project/Art/Prefabs/Props/Libro.prefab";
    const string PfPapeles = "Assets/_Project/Art/Prefabs/Props/Papeles.prefab";
    const string PfTaza = "Assets/_Project/Art/Prefabs/Props/Taza.prefab";
    const string PfTazaRota = "Assets/_Project/Art/Prefabs/Props/TazaRota.prefab";

    // materiales reales del campus, de los que se sacan las copias con repetición
    const string MatLoseta = "Assets/_Project/Art/Materials/PasilloUTEZ/Mat_UTEZ_FloorTile.mat";
    const string MatPlafon = "Assets/_Project/Art/Materials/PasilloUTEZ/Mat_UTEZ_CeilingTile.mat";
    const string MatMuroAula = "Assets/_Project/Art/Materials/AulasUTEZ/Mat_Aula_Wall.mat";

    /// <summary>El posproceso del nivel. Vive junto a Volumen_Terror y Volumen_Exterior.</summary>
    const string PerfilRuta = "Assets/_Project/Art/Terror/Volumen_Biblioteca.asset";

    // ---------------------------------------------------------------- la planta
    const float Ancho = 60f;      // x de -30 a 30
    const float Largo = 44f;      // z de -22 a 22
    /// <summary>La del módulo del campus (AulasUTEZ/Wall mide 3.05). No cambiar a la ligera.</summary>
    const float Alto = 3.05f;
    const float Grosor = 0.3f;
    const float Modulo = 2f;      // lo que mide un panel de muro

    const float HX = Ancho * 0.5f;   //  30
    const float HZ = Largo * 0.5f;   //  22

    // las cuatro bandas, en z
    const float ZVestibulo = -14f;
    const float ZLectura = 6f;
    const float ZSalas = 14f;

    // el acervo
    const float XHemeroteca = -24f;
    const float MedioNave = 5f;
    const float PasoHilera = 3.1f;
    const float FondoEstante = 0.9f;
    const int HilerasPorBloque = 6;

    const float ZCruceA = -5f;
    const float ZCruceB = -2f;

    class Mats
    {
        public Material piso, muro, techo, libros, lampara, tubo, reja, puerta, tela;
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

        if (SceneManager.GetActiveScene().path == Nivel)
            EditorSceneManager.OpenScene(Level01, OpenSceneMode.Single);

        File.Copy(Level01, Nivel, overwrite: true);
        AssetDatabase.ImportAsset(Nivel, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        RegistrarEnBuildSettings(Nivel);

        Scene escena = EditorSceneManager.OpenScene(Nivel, OpenSceneMode.Single);
        LimpiarEscenaBase(escena);

        Mats mats = CrearMateriales();
        Transform root = ConstruirCascaron(escena, mats);
        ConstruirMurosInteriores(root, mats);
        ConstruirAcervo(root, mats);
        ConstruirHemeroteca(root, mats);
        ConstruirLectura(root, mats);
        ConstruirSalasNorte(root, mats);
        ConstruirComputo(root, mats);
        GameObject reja = ConstruirVestibuloYSalida(root, mats);
        ConstruirLamparas(root, mats, reja);
        ConstruirEscondites(root);
        LlenarEstantes(root);
        ConstruirDesorden(root, mats);
        AjustarLuzGlobal(escena);
        AjustarPostproceso(escena);
        ColocarVeladores(escena, root);
        ConfigurarJugadorYHud(escena);
        HornearNavMesh(escena);
        ComprobarRondas();
        ComprobarDestinos();
        DesactivarOclusion();

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        EnfocarVista();

        Debug.Log($"[Biblioteca] '{NivelId}' construido:\n" +
                  $"  · {Ancho:0.#} × {Largo:0.#} m de planta, {Alto:0.##} m de alto (el módulo del campus)\n" +
                  "  · hecho con el kit real: losetas, muros y ventanas de AulasUTEZ, estantes,\n" +
                  "    mostrador, pilares, mobiliario de aulas y props del pasillo\n" +
                  $"  · acervo: {HilerasPorBloque * 2} hileras N–S de Estante.prefab, paso de {PasoHilera:0.0} m\n" +
                  "  · luz de luna por las ventanas del perímetro y las claraboyas de la nave\n" +
                  "  · 3 lámparas de emergencia: archivo (NO), hemeroteca (O) y cómputo (NE)\n" +
                  "  · 9 casilleros, 4 de ellos dentro de las salas cerradas\n" +
                  "  · los estantes llenos de libros (Dev_LibrosAsset)\n" +
                  "  · desorden: carritos de devolución, sillas fuera de sitio y libros por el piso\n" +
                  "  · letrero de BIBLIOTECA en la recepción y letreros de zona\n" +
                  $"  · {Veladores.Length} Veladores, uno por zona\n" +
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

        Dev_Explanada.Armar();
        Debug.Log("[Biblioteca] Revisa la consola de Dev_Explanada: si dice " +
                  "\"AVISO: sin NavMesh frente a Portal_Biblioteca\", ajusta su z en Dev_Explanada.Nuevas.");
    }

    // ---------------------------------------------------------------- limpiar la base
    static void LimpiarEscenaBase(Scene s)
    {
        string[] destruir =
        {
            "Pasillo_UTEZ", "PlantaAlta_Gameplay", "Puertas", "CargadorSalas", "Reflejos",
            "Espejo_Vidrio", "Terror", "Apagon", "TutorialInicial", "ElectricalPanel_Substation",
            "ExitGate_Porton", "ExitWinTrigger", "JammedLocker_Spawner_OBSOLETE", RootName,
            "Pasillo_Gameplay", "Pickup_Battery", "Pickup_Distractor",
            "LevelComplete_L01", "SealedLockerDirector",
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
    /// <summary>
    /// Los del suelo, el techo y los muros son COPIAS de los materiales reales del campus con la
    /// repetición ajustada al tamaño de la sala (si no, la loseta sale estirada). Los demás son
    /// los cuatro que no tienen equivalente en el kit.
    /// </summary>
    static Mats CrearMateriales()
    {
        AsegurarCarpeta(MatDir);
        return new Mats
        {
            // una loseta cada 0.5 m, como en el pasillo
            piso   = Copia("Mat_Bib_Piso", MatLoseta, new Vector2(Ancho / 0.5f, Largo / 0.5f)),
            techo  = Copia("Mat_Bib_Techo", MatPlafon, new Vector2(Ancho / 0.6f, Largo / 0.6f)),
            muro   = Copia("Mat_Bib_Muro", MatMuroAula, new Vector2(1f, 1f)),

            libros  = Solido("Mat_Bib_Libros", new Color(0.34f, 0.27f, 0.24f), 0.14f),
            lampara = Solido("Mat_Bib_Lampara", new Color(0.38f, 0.40f, 0.41f), 0.45f, 0.7f),
            tubo    = Emisivo("Mat_Bib_Tubo", new Color(0.88f, 0.90f, 0.82f), new Color(2.4f, 2.5f, 2.1f)),
            reja    = Solido("Mat_Bib_Reja", new Color(0.33f, 0.14f, 0.11f), 0.40f, 0.6f),
            puerta  = Solido("Mat_Bib_Puerta", new Color(0.19f, 0.18f, 0.16f), 0.35f),
            tela    = Solido("Mat_Bib_Tela", new Color(0.20f, 0.21f, 0.25f), 0.08f),
        };
    }

    /// <summary>Copia un material del campus al nivel y le pone la repetición que toca.</summary>
    static Material Copia(string nombre, string origen, Vector2 repeticion)
    {
        var src = AssetDatabase.LoadAssetAtPath<Material>(origen);
        if (src == null)
        {
            Debug.LogWarning($"[Biblioteca] No existe {origen}: se usa un color plano.");
            return Solido(nombre, new Color(0.25f, 0.24f, 0.22f), 0.2f);
        }

        string ruta = MatDir + "/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(src);
            AssetDatabase.CreateAsset(m, ruta);
        }
        else
            m.CopyPropertiesFromMaterial(src);

        m.mainTextureScale = repeticion;
        if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", repeticion);
        EditorUtility.SetDirty(m);
        return m;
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
        m.shader = Shader.Find("Universal Render Pipeline/Lit");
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

        // suelo y techo: una sola caja cada uno, pero con el material real del campus y la
        // repetición ajustada. Embaldosar 60 × 44 con el prefab de loseta serían ~10 000 objetos.
        Caja(casco, "Piso", new Vector3(0f, -Grosor * 0.5f, 0f), new Vector3(Ancho, Grosor, Largo), mats.piso);
        Caja(casco, "Techo", new Vector3(0f, Alto + Grosor * 0.5f, 0f), new Vector3(Ancho, Grosor, Largo), mats.techo);

        // el perímetro, con los paneles de muro del kit. Las ventanas van donde dan a la calle y
        // sirven para algo: el vestíbulo, el acervo del este, la hemeroteca y las salas del norte.
        var muros = new GameObject("Muros_Perimetro").transform;
        muros.SetParent(root.transform, false);
        var luna = new GameObject("Luz_Luna").transform;
        luna.SetParent(root.transform, false);

        // Dónde entra la luna. La lista es a mano y corta a propósito: cada entrada es un foco
        // realtime, y pasarse de ~15 dispara el aviso de URP por el atlas de sombras (y el coste).
        // El panel con ventana se pone en el módulo más cercano a cada una.
        (Vector3 pos, float yaw)[] lunas =
        {
            (new Vector3(-17f, 0f, -HZ), 0f),    // vestíbulo, lado de la recepción
            (new Vector3(5f, 0f, -HZ), 0f),      // vestíbulo, por donde entra el jugador
            (new Vector3(19f, 0f, -HZ), 0f),     // vestíbulo, la salita
            (new Vector3(HX, 0f, -11f), -90f),   // acervo este
            (new Vector3(HX, 0f, -1f), -90f),    // acervo este, a la altura del cruce
            (new Vector3(HX, 0f, 13f), -90f),    // sala de cómputo
            (new Vector3(HX, 0f, 20f), -90f),    // sala de cómputo, el fondo (la lám.03)
            (new Vector3(-HX, 0f, -7f), 90f),    // hemeroteca
            (new Vector3(-HX, 0f, 3f), 90f),     // hemeroteca, el extremo norte
            (new Vector3(-HX, 0f, 18f), 90f),    // archivo (la lám.01)
            (new Vector3(-13f, 0f, HZ), 180f),   // sala de trabajo A
            (new Vector3(-3f, 0f, HZ), 180f),    // sala de trabajo B
        };

        var conVentana = new HashSet<string>();
        foreach (var (p, _) in lunas)
            conVentana.Add(ModuloClave(p));

        // sur (z = -22) y norte (z = 22): paneles a lo largo de x
        for (float x = -HX + Modulo * 0.5f; x < HX; x += Modulo)
        {
            foreach (float z in new[] { -HZ, HZ })
            {
                bool ventana = conVentana.Contains(ModuloClave(new Vector3(x, 0f, z)));
                Panel(muros, ventana ? PfMuroVentana : PfMuro, new Vector3(x, 0f, z), 90f);
            }
        }
        // oeste (x = -30) y este (x = 30): paneles a lo largo de z
        for (float z = -HZ + Modulo * 0.5f; z < HZ; z += Modulo)
        {
            foreach (float x in new[] { -HX, HX })
            {
                bool ventana = conVentana.Contains(ModuloClave(new Vector3(x, 0f, z)));
                Panel(muros, ventana ? PfMuroVentana : PfMuro, new Vector3(x, 0f, z), 0f);
            }
        }

        int ventanas = 0;
        foreach (var (p, yaw) in lunas)
        {
            ventanas++;
            // el foco va por dentro, a 2 m del muro: no se confía en que la luz atraviese el
            // cristal del prefab (si proyecta sombra, no pasaría nada)
            Vector3 dentro = p + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, 2f);
            HazDeLuna(luna, new Vector3(dentro.x, Alto - 0.45f, dentro.z), yaw,
                1.6f, 13f, 72f, sombras: ventanas % 4 == 0);
        }

        // las claraboyas de la nave central: los charcos de luna que hacen legible el eje sin
        // linterna, mientras los pasillos del acervo siguen negros
        var tragaluces = new GameObject("Claraboyas").transform;
        tragaluces.SetParent(root.transform, false);
        foreach (float z in new[] { -11f, -6.5f, -2f, 2.5f })
        {
            Prefab(tragaluces, PfClaraboya, new Vector3(0f, Alto - 0.55f, z), new Vector3(2.6f, 0.5f, 2.6f));
            HazDeLuna(tragaluces, new Vector3(0f, Alto - 0.3f, z), 90f, 2.1f, 9f, 62f,
                sombras: Mathf.Approximately(z, -6.5f));
        }

        ConstruirLucesTenues(root.transform);
        Debug.Log($"[Biblioteca] Perímetro con paneles del kit y {ventanas} haces de luna por ventana.");
        return root.transform;
    }

    /// <summary>Un panel de muro del kit, apoyado en el suelo y centrado en <paramref name="pos"/>.</summary>
    static void Panel(Transform padre, string ruta, Vector3 pos, float yaw)
    {
        Prefab(padre, ruta, new Vector3(pos.x, 0f, pos.z), new Vector3(0.14f, Alto, Modulo), yaw);
    }

    /// <summary>
    /// Identifica el panel del perímetro que le toca a una posición, para saber cuáles llevan
    /// ventana. Los paneles van centrados a medio módulo: -29, -27, … en el eje libre.
    /// </summary>
    static string ModuloClave(Vector3 p)
    {
        float x = Mathf.Abs(Mathf.Abs(p.x) - HX) < 0.01f ? Mathf.Sign(p.x) * HX : AlModulo(p.x);
        float z = Mathf.Abs(Mathf.Abs(p.z) - HZ) < 0.01f ? Mathf.Sign(p.z) * HZ : AlModulo(p.z);
        return $"{x:0.0}|{z:0.0}";
    }

    static float AlModulo(float v) => Mathf.Floor(v / Modulo) * Modulo + Modulo * 0.5f;

    static void HazDeLuna(Transform padre, Vector3 pos, float yaw, float intensidad, float alcance,
        float angulo, bool sombras)
    {
        var go = new GameObject("Luna");
        go.transform.SetParent(padre, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(55f, yaw, 0f);
        var l = go.AddComponent<Light>();
        l.type = LightType.Spot;
        l.color = new Color(0.58f, 0.70f, 1f);
        l.intensity = intensidad;
        l.range = alcance;
        l.spotAngle = angulo;
        l.innerSpotAngle = angulo * 0.45f;
        // solo unas pocas proyectan sombra: URP avisa en cuanto se juntan demasiadas
        l.shadows = sombras ? LightShadows.Soft : LightShadows.None;
    }

    /// <summary>
    /// La luz de emergencia de la sala, muy tenue y SOLO sobre los ejes de circulación. El
    /// acervo, la hemeroteca y las salas cerradas no llevan ninguna: ahí es donde hay que
    /// encender la linterna, y encenderla es lo que trae al Velador.
    /// </summary>
    static void ConstruirLucesTenues(Transform root)
    {
        var luces = new GameObject("Luces_Tenues").transform;
        luces.SetParent(root, false);
        Vector3[] sitios =
        {
            new Vector3(-6f, 0f, -18f),
            new Vector3(10f, 0f, -18f),
            new Vector3(0f, 0f, -16f),
            new Vector3(0f, 0f, 0f),
            new Vector3(-12f, 0f, 10f),
            new Vector3(0f, 0f, 10f),
        };
        foreach (Vector3 p in sitios)
        {
            var go = new GameObject("Luz_Tenue");
            go.transform.SetParent(luces, false);
            go.transform.position = new Vector3(p.x, Alto - 0.35f, p.z);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.62f, 0.68f, 0.78f);
            l.intensity = 0.1f;
            l.range = 5f;
            l.shadows = LightShadows.None;
        }
    }

    static void AjustarLuzGlobal(Scene s)
    {
        int n = 0;
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
        {
            if (l.type != LightType.Directional) continue;
            // apagada: en un interior de noche no pinta nada, y era lo que dibujaba la silueta de
            // cada estante desde la puerta. La luna entra por las ventanas, no por aquí.
            l.enabled = false;
            l.intensity = 0f;
            l.shadows = LightShadows.None;
            n++;
        }

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.030f, 0.036f, 0.052f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.020f, 0.026f, 0.040f);
        RenderSettings.fogDensity = 0.028f;

        int conSombra = 0, total = 0;
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
        {
            if (!l.enabled) continue;
            total++;
            if (l.shadows != LightShadows.None) conSombra++;
        }

        Debug.Log($"[Biblioteca] Luz: {n} direccional(es) apagada(s), ambiente azulado muy bajo, " +
                  $"niebla exp² a 0.028. Luces encendidas: {total}, con sombra: {conSombra}.");
    }

    /// <summary>
    /// El motivo por el que el nivel se veía de día: la escena hereda de Level_01 el
    /// <c>Global Volume</c> con <c>SampleSceneProfile</c>, el perfil de la plantilla de Unity,
    /// cuyo Tonemapping levanta los negros. <see cref="LimpiarEscenaBase"/> borra la raíz
    /// "Terror" (la capa de <c>Dev_TemaTerror</c>), así que el nivel se quedaba sin grade propio.
    /// Este perfil es el de la casa pero en oscuro. Es el primer sitio donde tocar si hay que
    /// afinar el brillo general, antes que las luces.
    /// </summary>
    static void AjustarPostproceso(Scene s)
    {
        var perfil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PerfilRuta);
        if (perfil == null)
        {
            perfil = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(perfil, PerfilRuta);
        }

        foreach (VolumeComponent c in perfil.components.ToList())
        {
            perfil.components.Remove(c);
            Object.DestroyImmediate(c, true);
        }

        var tm = perfil.Add<Tonemapping>(true);
        tm.mode.overrideState = true;
        tm.mode.value = TonemappingMode.Neutral;

        var ca = perfil.Add<ColorAdjustments>(true);
        ca.postExposure.overrideState = true;
        // (3.ª planta) -1.4 dejaba el nivel ilegible hasta con la linterna. Con la luna entrando
        // por las ventanas hace falta menos mano dura aquí.
        ca.postExposure.value = -0.45f;
        ca.contrast.overrideState = true;
        ca.contrast.value = 26f;
        ca.saturation.overrideState = true;
        ca.saturation.value = -22f;
        ca.colorFilter.overrideState = true;
        ca.colorFilter.value = new Color(0.88f, 0.94f, 1f);

        var vg = perfil.Add<Vignette>(true);
        vg.intensity.overrideState = true;
        vg.intensity.value = 0.45f;
        vg.smoothness.overrideState = true;
        vg.smoothness.value = 0.45f;

        var bl = perfil.Add<Bloom>(true);
        bl.threshold.overrideState = true;
        bl.threshold.value = 0.95f;
        bl.intensity.overrideState = true;
        bl.intensity.value = 0.7f;

        var fg = perfil.Add<FilmGrain>(true);
        fg.intensity.overrideState = true;
        fg.intensity.value = 0.28f;
        fg.response.overrideState = true;
        fg.response.value = 0.75f;

        EditorUtility.SetDirty(perfil);
        AssetDatabase.SaveAssetIfDirty(perfil);

        int n = 0;
        foreach (Volume v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include))
        {
            if (!v.isGlobal) continue;
            v.sharedProfile = perfil;
            v.priority = 1f;
            n++;
        }

        if (n == 0)
            Debug.LogWarning("[Biblioteca] No hay ningún Volume global en la escena: el nivel se " +
                             "va a ver con el perfil por defecto del proyecto y saldrá claro.");
        else
            Debug.Log($"[Biblioteca] Posproceso: {n} Volume global con Volumen_Biblioteca " +
                      "(exposición -0.45 EV, contraste 26, viñeta 0.45).");
    }

    // ---------------------------------------------------------------- muros interiores
    static void ConstruirMurosInteriores(Transform root, Mats mats)
    {
        var padre = new GameObject("Muros_Interiores").transform;
        padre.SetParent(root, false);

        MuroX(padre, ZVestibulo, (-HX, -20f), (-17f, -3f), (3f, 17f), (20f, HX));
        MuroX(padre, ZSalas, (-HX, -26f), (-22f, -16f), (-13f, -7f), (-4f, 0.8f), (2.2f, 3.8f), (5.2f, 6f));

        MuroZ(padre, -20f, (ZSalas, HZ));
        MuroZ(padre, -10f, (ZSalas, HZ));
        MuroZ(padre, 0f, (ZSalas, HZ));
        MuroZ(padre, 3f, (ZSalas, HZ));
        MuroX(padre, 18f, (0f, 0.8f), (2.2f, 3.8f), (5.2f, 6f));

        MuroX(padre, ZLectura, (6f, 10f), (14f, HX));
        MuroZ(padre, 6f, (ZLectura, 8f), (11f, 16f), (19f, HZ));

        MuroZ(padre, XHemeroteca, (ZVestibulo, -10f), (-6f, 1f), (4f, ZLectura));

        // los pilares de la nave: estructura de verdad y algo más que corta la vista
        var pilares = new GameObject("Pilares").transform;
        pilares.SetParent(root, false);
        foreach (float z in new[] { -13f, -8.5f, -4f, 0.5f, 5f })
        foreach (float x in new[] { -5.6f, 5.6f })
            Prefab(pilares, PfPilar, new Vector3(x, 0f, z), new Vector3(0.52f, Alto, 0.52f));
    }

    /// <summary>Muro de paneles del kit paralelo al eje X. Cada tramo es (desde, hasta) en x.</summary>
    static void MuroX(Transform padre, float z, params (float a, float b)[] tramos)
    {
        foreach (var (a, b) in tramos)
            Tramo(padre, a, b, (c, largo) => Prefab(padre, PfMuro, new Vector3(c, 0f, z),
                new Vector3(0.14f, Alto, largo), 90f));
    }

    /// <summary>Muro de paneles del kit paralelo al eje Z. Cada tramo es (desde, hasta) en z.</summary>
    static void MuroZ(Transform padre, float x, params (float a, float b)[] tramos)
    {
        foreach (var (a, b) in tramos)
            Tramo(padre, a, b, (c, largo) => Prefab(padre, PfMuro, new Vector3(x, 0f, c),
                new Vector3(0.14f, Alto, largo), 0f));
    }

    /// <summary>Parte un tramo en paneles de 2 m y deja el sobrante como un panel más corto.</summary>
    static void Tramo(Transform padre, float a, float b, System.Action<float, float> poner)
    {
        float largoTotal = b - a;
        if (largoTotal <= 0.01f) return;
        int enteros = Mathf.FloorToInt(largoTotal / Modulo);
        for (int i = 0; i < enteros; i++)
            poner(a + Modulo * (i + 0.5f), Modulo);
        float resto = largoTotal - enteros * Modulo;
        if (resto > 0.05f)
            poner(b - resto * 0.5f, resto);
    }

    // ---------------------------------------------------------------- acervo
    /// <summary>
    /// 12 hileras norte–sur de <c>Estante.prefab</c>, 6 por bloque, con la nave central en medio.
    /// Los pasillos corren a lo largo de z: metido en uno ves hasta el fondo, pero no ves nada a
    /// los lados. Cada hilera está partida por el cruce para que haya por dónde salir.
    /// </summary>
    static void ConstruirAcervo(Transform root, Mats mats)
    {
        var padre = new GameObject("Acervo").transform;
        padre.SetParent(root, false);

        float zSurA = ZVestibulo + 1f;
        float zSurB = ZCruceA;
        float zNorA = ZCruceB;
        float zNorB = ZLectura - 1f;

        int n = 0;
        for (int bloque = 0; bloque < 2; bloque++)
        {
            float signo = bloque == 0 ? -1f : 1f;
            float x0 = signo * (MedioNave + FondoEstante * 0.5f + 0.6f);

            for (int i = 0; i < HilerasPorBloque; i++)
            {
                float x = x0 + signo * i * PasoHilera;
                n++;
                Hilera(padre, n, 'a', x, zSurA, zSurB);
                Hilera(padre, n, 'b', x, zNorA, zNorB);
            }
        }
        Debug.Log($"[Biblioteca] Acervo: {n * 2} tramos de hilera con Estante.prefab.");
    }

    /// <summary>Una hilera son varios Estante.prefab pegados (cada uno mide 0.9 de ancho).</summary>
    static void Hilera(Transform padre, int n, char tramo, float x, float za, float zb)
    {
        const float AnchoEstante = 0.9f;
        int cuantos = Mathf.Max(1, Mathf.RoundToInt((zb - za) / AnchoEstante));
        float paso = (zb - za) / cuantos;

        var hilera = new GameObject($"Hilera_{n:00}{tramo}").transform;
        hilera.SetParent(padre, false);

        for (int i = 0; i < cuantos; i++)
        {
            float z = za + paso * (i + 0.5f);
            // el estante mide 0.40 de fondo; se ensancha a FondoEstante para que corte de verdad
            Prefab(hilera, PfEstante, new Vector3(x, 0f, z),
                new Vector3(FondoEstante, 1.95f, paso), i % 2 == 0 ? 0f : 180f);
        }
    }

    // ---------------------------------------------------------------- hemeroteca
    static void ConstruirHemeroteca(Transform root, Mats mats)
    {
        var padre = new GameObject("Hemeroteca").transform;
        padre.SetParent(root, false);

        float x = (-HX + XHemeroteca) * 0.5f;

        // estantería baja pegada al muro oeste: no corta la vista, pero sí el paso
        foreach (float z in new[] { -11.5f, -10.6f, -9.7f, -4.5f, -3.6f, 2.5f, 3.4f })
            Prefab(padre, PfEstante, new Vector3(-HX + 1f, 0f, z), new Vector3(1.4f, 1.3f, 0.9f));

        foreach (float z in new[] { -8f, 0f })
        {
            Prefab(padre, PfMesa, new Vector3(x + 1f, 0f, z), new Vector3(1.8f, 0.78f, 0.8f));
            Prefab(padre, PfSillaOf, new Vector3(x + 1f, 0f, z - 1.1f), new Vector3(0.6f, 0.96f, 0.6f));
            Prefab(padre, PfLibro, new Vector3(x + 1f, 0.79f, z), new Vector3(0.26f, 0.05f, 0.2f), 20f);
        }
    }

    // ---------------------------------------------------------------- lectura
    static void ConstruirLectura(Transform root, Mats mats)
    {
        var padre = new GameObject("Lectura").transform;
        padre.SetParent(root, false);

        foreach (float z in new[] { 8.5f, 11.5f })
        foreach (float x in new[] { -24f, -15f, -6f })
        {
            Prefab(padre, PfMesa, new Vector3(x, 0f, z), new Vector3(4f, 0.78f, 1.4f));
            Prefab(padre, PfLampOff, new Vector3(x - 1.4f, 0.79f, z), new Vector3(0.5f, 0.1f, 0.26f));
            Prefab(padre, PfLibro, new Vector3(x + 0.9f, 0.79f, z + 0.2f), new Vector3(0.26f, 0.05f, 0.2f), 12f);
            foreach (float lado in new[] { -1.15f, 1.15f })
            foreach (float d in new[] { -1f, 1f })
                Prefab(padre, PfSillaPal, new Vector3(x + d, 0f, z + lado),
                    new Vector3(0.44f, 0.88f, 0.42f), lado < 0f ? 0f : 180f);
        }
    }

    // ---------------------------------------------------------------- salas del norte
    static void ConstruirSalasNorte(Transform root, Mats mats)
    {
        var padre = new GameObject("Salas_Norte").transform;
        padre.SetParent(root, false);

        // archivo: estantería compacta, el rincón más lejano del nivel
        foreach (float z in new[] { 16f, 18.5f, 21f })
        for (int i = 0; i < 9; i++)
            Prefab(padre, PfEstante, new Vector3(-29f + i * 0.95f, 0f, z),
                new Vector3(0.95f, 1.95f, 0.5f));

        // salas de trabajo A y B: mesa y seis sillas, para silencio
        foreach (var (nombre, cx) in new[] { ("A", -15f), ("B", -5f) })
        {
            Prefab(padre, PfMesa, new Vector3(cx, 0f, 18.5f), new Vector3(3.2f, 0.78f, 1.6f));
            foreach (float lado in new[] { -1.3f, 1.3f })
            foreach (float d in new[] { -1.1f, 0f, 1.1f })
                Prefab(padre, PfSillaOf, new Vector3(cx + d, 0f, 18.5f + lado),
                    new Vector3(0.6f, 0.96f, 0.6f), lado < 0f ? 0f : 180f);
        }

        // cubículos 1-4: escritorio y silla, una sola salida cada uno
        int c = 0;
        foreach (float z in new[] { 16f, 20f })
        foreach (float x in new[] { 1.5f, 4.5f })
        {
            c++;
            Prefab(padre, PfMesa, new Vector3(x, 0f, z + 1f), new Vector3(2f, 0.78f, 0.7f));
            Prefab(padre, PfEquipo, new Vector3(x, 0.78f, z + 1.05f), new Vector3(0.66f, 0.34f, 0.38f), 180f);
            Prefab(padre, PfSillaOf, new Vector3(x, 0f, z), new Vector3(0.6f, 0.96f, 0.6f), 180f);
        }
    }

    // ---------------------------------------------------------------- sala de cómputo
    /// <summary>
    /// Con el mobiliario de AulasUTEZ, igual que el laboratorio del CEDIM: mesa corrida, el
    /// equipo encima, teclado y silla de oficina. Las mamparas entre puestos cortan la vista a
    /// ras de mesa.
    /// </summary>
    static void ConstruirComputo(Transform root, Mats mats)
    {
        var padre = new GameObject("Computo").transform;
        padre.SetParent(root, false);

        foreach (float z in new[] { 9f, 12.5f, 16f, 19.5f })
        for (int i = 0; i < 6; i++)
        {
            float x = 9f + i * 3.4f;
            Prefab(padre, PfMesa, new Vector3(x, 0f, z), new Vector3(3.2f, 0.78f, 0.9f));
            Prefab(padre, PfPC, new Vector3(x, 0.78f, z + 0.12f), new Vector3(0.95f, 0.72f, 0.5f), 180f);
            Prefab(padre, PfTeclado, new Vector3(x, 0.79f, z - 0.25f), new Vector3(0.44f, 0.04f, 0.18f), 180f);
            Prefab(padre, PfSillaOf, new Vector3(x, 0f, z - 1.05f), new Vector3(0.62f, 0.97f, 0.62f), 180f);
            if (i < 5)
                Prefab(padre, PfMampara, new Vector3(x + 1.7f, 0.78f, z), new Vector3(0.05f, 0.5f, 0.85f));
        }

        // el mostrador del encargado, junto al acceso sur
        Prefab(padre, PfMostrador, new Vector3(8.6f, 0f, 7.6f), new Vector3(0.7f, 1.09f, 2.4f));
        Prefab(padre, PfSillaOf, new Vector3(9.9f, 0f, 7.6f), new Vector3(0.62f, 0.97f, 0.62f), -90f);
        Prefab(padre, PfExtintor, new Vector3(29.3f, 0.9f, 10f), new Vector3(0.25f, 0.6f, 0.25f), -90f);
    }

    // ---------------------------------------------------------------- vestíbulo y salida
    /// <summary>Devuelve la reja que tapa la puerta de servicio (se quita al encender las lámparas).</summary>
    static GameObject ConstruirVestibuloYSalida(Transform root, Mats mats)
    {
        var padre = new GameObject("Vestibulo").transform;
        padre.SetParent(root, false);

        // recepción: mostradores del kit en L
        for (int i = 0; i < 5; i++)
            Prefab(padre, PfMostrador, new Vector3(-12f + i * 1.92f, 0f, -16.5f), new Vector3(1.92f, 1.09f, 0.7f));
        for (int i = 0; i < 2; i++)
            Prefab(padre, PfMostrador, new Vector3(-12.9f, 0f, -17.8f - i * 1.92f), new Vector3(0.7f, 1.09f, 1.92f));
        Prefab(padre, PfEquipo, new Vector3(-10.5f, 1.1f, -16.5f), new Vector3(0.7f, 0.36f, 0.4f), 180f);

        // los casilleros decorativos del vestíbulo (los de esconderse van en Escondites)
        for (int i = 0; i < 6; i++)
            Prefab(padre, PfLockerDeco, new Vector3(-28.5f, 0f, -20.5f + i * 0.95f),
                new Vector3(0.9f, 1.8f, 0.95f), 90f);

        // la salita: bancas del pasillo y una mesa baja
        foreach (var (pos, yaw) in new[]
                 {
                     (new Vector3(10f, 0f, -20f), 0f),
                     (new Vector3(10f, 0f, -15.5f), 180f),
                     (new Vector3(16.5f, 0f, -17.8f), 90f),
                 })
            Prefab(padre, PfBanca, pos, new Vector3(4.2f, 0.46f, 0.5f), yaw);
        Prefab(padre, PfMesa, new Vector3(10f, 0f, -17.8f), new Vector3(2.4f, 0.5f, 1.2f));
        Prefab(padre, PfLibro, new Vector3(10.3f, 0.51f, -17.6f), new Vector3(0.26f, 0.05f, 0.2f), 35f);

        // la puerta de servicio: vuelve a la explanada. Mira hacia adentro del edificio (+Z),
        // así el jugador la usa desde el vestíbulo.
        var portal = new GameObject("Salida_Servicio").transform;
        portal.SetParent(padre, false);
        portal.localPosition = new Vector3(-8f, 1.2f, -HZ + 0.1f);
        portal.localRotation = Quaternion.identity;
        Caja(portal, "Puerta", Vector3.zero, new Vector3(2.4f, 2.4f, 0.18f), mats.puerta);
        Prefab(portal, PfExitSign, new Vector3(-8f, 2.5f, -HZ + 0.6f), new Vector3(1.05f, 0.4f, 0.06f));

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
        luz.intensity = 1.1f;
        luz.range = 3.4f;
        luz.shadows = LightShadows.None;

        // La reja tapa el paso hasta que las 3 lámparas están encendidas. Va como HIJA del portal
        // a propósito: el Interactor hace GetComponentInParent<IInteractable>() sobre lo que golpea
        // el rayo, así que mirando la reja se lee el aviso de la puerta. La puerta ADEMÁS pregunta
        // Campana.SalidaLista, así que el edificio no se puede dar por evacuado antes de tiempo.
        var reja = GameObject.CreatePrimitive(PrimitiveType.Cube);
        reja.name = "Reja_Servicio";
        reja.transform.SetParent(portal, false);
        reja.transform.localPosition = new Vector3(0f, 0.1f, 0.5f);
        reja.transform.localScale = new Vector3(2.8f, 2.6f, 0.12f);
        reja.GetComponent<MeshRenderer>().sharedMaterial = mats.reja;
        return reja;
    }

    // ---------------------------------------------------------------- las 3 lámparas
    static void ConstruirLamparas(Transform root, Mats mats, GameObject reja)
    {
        var padre = new GameObject("Lamparas_Emergencia").transform;
        padre.SetParent(root, false);

        (string nombre, Vector3 pos)[] lamparas =
        {
            ("lámpara del archivo", new Vector3(-22f, 0f, 19.5f)),
            ("lámpara de la hemeroteca", new Vector3(-27f, 0f, -1f)),
            ("lámpara de la sala de cómputo", new Vector3(27f, 0f, 20f)),
        };

        var activar = new GameObject[0];
        var desbloquear = reja != null ? new[] { reja } : new GameObject[0];

        for (int i = 0; i < lamparas.Length; i++)
            CrearLampara(padre, $"Lampara_Emergencia_{i + 1:00}", lamparas[i].nombre, lamparas[i].pos,
                mats, desbloquear, activar);

        Debug.Log($"[Biblioteca] {lamparas.Length} lámparas de emergencia: archivo (NO), " +
                  "hemeroteca (O) y sala de cómputo (NE).");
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
        luz.intensity = 2.8f;
        luz.range = 13f;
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
        padre.gameObject.AddComponent<BuildingHideZone>();

        // 9, y cuatro de ellos DENTRO de las salas cerradas: sin eso, entrar por la lámpara del
        // archivo o la de cómputo con el Velador cerca no tiene salida.
        (Vector3 pos, float yaw)[] sitios =
        {
            (new Vector3(-26f, 0f, -18f), 90f),      // vestíbulo, muro oeste
            (new Vector3(28.5f, 0f, -8f), -90f),     // acervo este, muro
            (new Vector3(-28f, 0f, -6f), 90f),       // hemeroteca
            (new Vector3(-28.5f, 0f, 10f), 90f),     // lectura, muro oeste
            (new Vector3(-24.5f, 0f, 15f), 0f),      // archivo            (sala cerrada)
            (new Vector3(-12.5f, 0f, 20.5f), 180f),  // sala de trabajo A  (sala cerrada)
            (new Vector3(-2.5f, 0f, 20.5f), 180f),   // sala de trabajo B  (sala cerrada)
            (new Vector3(28.5f, 0f, 18f), -90f),     // sala de cómputo    (sala cerrada)
            (new Vector3(28.5f, 0f, 8.5f), -90f),    // sala de cómputo, junto al acceso sur
        };

        foreach (var (pos, yaw) in sitios)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, padre);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Bounds b = BoundsDe(go);
            go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
        }

        Debug.Log($"[Biblioteca] {sitios.Length} casilleros, 4 de ellos dentro de salas cerradas.");
    }

    // ---------------------------------------------------------------- los Veladores
    /// <summary>
    /// Un Velador y su zona. Con uno solo (2026-12-02) el nivel de 60 × 44 se sentía vacío: te lo
    /// cruzabas cada minuto y medio. Ahora son tres, cada uno rondando lo suyo, así que siempre hay
    /// alguien cerca sin que ninguno tenga que recorrer el edificio entero.
    ///
    /// Que sean tres NO multiplica por tres la dificultad: <see cref="Velador"/> reparte el papel
    /// de perseguidor, y solo uno se lanza a la vez (ver "los tres a la vez" en ese script). Los
    /// otros dos van hacia la luz a velocidad de ronda y te cierran la salida.
    /// </summary>
    struct ZonaVelador
    {
        public string nombre;
        public Vector3 inicio;
        public Vector3 centro;
        public float radio;
        /// <summary>Hasta dónde le llega la linterna del jugador, en metros.</summary>
        public float alcance;
        /// <summary>Segundos quieto al empezar el nivel. Escalonados para que no arranquen a la vez.</summary>
        public float espera;
        public Vector3[] ronda;
    }

    /// <summary>
    /// Las tres zonas. Los puntos van por el centro de los pasillos del acervo
    /// (x = ±7.6, ±10.7, ±13.8, ±16.9, ±20.0, ±23.1), por la nave central (x = −5…5) y por el
    /// cruce (z = −5…−2). <see cref="ComprobarRondas"/> avisa en la consola si alguno queda fuera
    /// del NavMesh.
    /// </summary>
    static readonly ZonaVelador[] Veladores =
    {
        new ZonaVelador
        {
            // el de siempre: el acervo, la hemeroteca y la nave. El más peligroso y el que más
            // alcance tiene, porque es la zona por la que hay que pasar para todo.
            nombre = "El_Velador",
            inicio = new Vector3(0f, 0.05f, -8f),
            centro = new Vector3(0f, 0f, -4f),
            radio = 32f,
            alcance = 24f,
            espera = 9f,
            ronda = new[]
            {
                new Vector3(0f, 0f, -12f),    new Vector3(-7.6f, 0f, -10f),
                new Vector3(-13.8f, 0f, -11f), new Vector3(-20f, 0f, -10f),
                new Vector3(-27f, 0f, -6f),   new Vector3(-27f, 0f, 0f),
                new Vector3(-13.8f, 0f, -3.5f), new Vector3(0f, 0f, -3.5f),
                new Vector3(13.8f, 0f, -3.5f), new Vector3(23.1f, 0f, -8f),
                new Vector3(16.9f, 0f, -11f), new Vector3(7.6f, 0f, -10f),
                new Vector3(0f, 0f, -8f),     new Vector3(-10.7f, 0f, 3f),
                new Vector3(0f, 0f, 2f),      new Vector3(10.7f, 0f, 3f),
                new Vector3(20f, 0f, 2f),
            },
        },
        new ZonaVelador
        {
            // el ala norte: lectura, las salas de trabajo, los cubículos y el archivo (lámpara 01)
            nombre = "El_Velador_Norte",
            inicio = new Vector3(-12f, 0.05f, 10f),
            centro = new Vector3(-13f, 0f, 13f),
            radio = 20f,
            alcance = 18f,
            espera = 15f,
            ronda = new[]
            {
                new Vector3(-24f, 0f, 8.5f),  new Vector3(-15f, 0f, 10f),
                new Vector3(-6f, 0f, 8.5f),   new Vector3(2f, 0f, 10f),
                new Vector3(-10f, 0f, 12.5f), new Vector3(-25f, 0f, 12.5f),
                new Vector3(-26f, 0f, 18f),   new Vector3(-15f, 0f, 12.5f),
            },
        },
        new ZonaVelador
        {
            // el este: la sala de cómputo (lámpara 03), la nave este y la boca del vestíbulo.
            // Es el que te encuentra al entrar al nivel, pero arranca 20 s tarde.
            nombre = "El_Velador_Este",
            inicio = new Vector3(20f, 0.05f, 9f),
            centro = new Vector3(17f, 0f, 2f),
            radio = 24f,
            alcance = 18f,
            espera = 20f,
            ronda = new[]
            {
                new Vector3(12f, 0f, 11f),   new Vector3(20f, 0f, 9f),
                new Vector3(26f, 0f, 14f),   new Vector3(20f, 0f, 19f),
                new Vector3(10f, 0f, 18f),   new Vector3(27f, 0f, 2f),
                new Vector3(23.1f, 0f, -6f), new Vector3(16.9f, 0f, -11f),
                new Vector3(16f, 0f, -17f),  new Vector3(10f, 0f, -19f),
            },
        },
    };

    static void ColocarVeladores(Scene s, Transform root)
    {
        foreach (ZonaVelador z in Veladores)
        {
            GameObject anterior = Buscar(s, z.nombre);
            if (anterior != null) Object.DestroyImmediate(anterior);
        }
        GameObject rondasViejas = Buscar(s, "Rondas_Velador");
        if (rondasViejas != null) Object.DestroyImmediate(rondasViejas);

        var rondas = new GameObject("Rondas_Velador").transform;
        rondas.SetParent(root, false);

        int n = 0;
        foreach (ZonaVelador z in Veladores)
            ColocarUnVelador(s, rondas, z, n++);

        Debug.Log($"[Biblioteca] {Veladores.Length} Veladores colocados. Solo uno persigue a la vez: " +
                  "los otros van hacia la luz a velocidad de ronda (ver Velador.cs).");
    }

    static void ColocarUnVelador(Scene s, Transform rondas, ZonaVelador z, int indice)
    {
        var velador = new GameObject(z.nombre);
        SceneManager.MoveGameObjectToScene(velador, s);
        velador.transform.SetPositionAndRotation(z.inicio, Quaternion.Euler(0f, 180f, 0f));

        var grupo = new GameObject("Ronda_" + z.nombre).transform;
        grupo.SetParent(rondas, false);

        var transforms = new Transform[z.ronda.Length];
        for (int i = 0; i < z.ronda.Length; i++)
        {
            var wp = new GameObject($"WP_{i + 1:00}").transform;
            wp.SetParent(grupo, false);
            wp.localPosition = z.ronda[i];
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
        // prioridades distintas: si dos se cruzan en un pasillo, uno cede y no se quedan trabados
        agente.avoidancePriority = 50 + indice;

        var cuerpo = velador.AddComponent<CapsuleCollider>();
        cuerpo.center = Vector3.up * 1.05f;
        cuerpo.height = 2.1f;
        cuerpo.radius = agente.radius;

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
            Debug.LogWarning($"[Biblioteca] No existe {MonstruoPrefab}: {z.nombre} queda invisible. " +
                             "Corre Tools → TurnoNocturno → Monstruo → 1.");

        var comp = velador.AddComponent<Velador>();
        comp.Configurar(transforms, ojo, figura, z.centro, z.radio, z.alcance, z.espera);
    }

    /// <summary>
    /// Después de hornear: ¿cada punto de ronda cae sobre el NavMesh y se llega a él desde donde
    /// arranca su monstruo? Un punto suelto no rompe nada (el Velador pasa al siguiente), pero si
    /// fallan varios es que la zona quedó incomunicada y ese monstruo no se va a mover de su sitio.
    /// </summary>
    static void ComprobarRondas()
    {
        foreach (Velador v in Object.FindObjectsByType<Velador>(FindObjectsInactive.Include))
        {
            ZonaVelador? zona = null;
            foreach (ZonaVelador z in Veladores)
                if (z.nombre == v.name) zona = z;
            if (zona == null) continue;

            Vector3 desde = v.transform.position;
            if (NavMesh.SamplePosition(desde, out NavMeshHit casa, 4f, NavMesh.AllAreas))
                desde = casa.position;
            else
                Debug.LogError($"[Biblioteca] {v.name} arranca fuera del NavMesh ({v.transform.position}): " +
                               "no se va a mover. Cambia su 'inicio' en Veladores.");

            int bien = 0;
            var camino = new NavMeshPath();
            foreach (Vector3 p in zona.Value.ronda)
            {
                if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
                {
                    Debug.LogWarning($"[Biblioteca] {v.name}: el punto de ronda {p} no cae en el NavMesh " +
                                     "(¿dentro de un estante o de una sala cerrada?).");
                    continue;
                }
                if (NavMesh.CalculatePath(desde, hit.position, NavMesh.AllAreas, camino)
                    && camino.status == NavMeshPathStatus.PathComplete)
                    bien++;
                else
                    Debug.LogWarning($"[Biblioteca] {v.name}: no hay camino hasta {p}.");
            }
            Debug.Log($"[Biblioteca] {v.name}: {bien}/{zona.Value.ronda.Length} puntos de ronda alcanzables.");
        }
    }

    // ---------------------------------------------------------------- los libros
    /// <summary>
    /// Llena de libros las tablas de todos los <c>Estante.prefab</c> del nivel. El asset lo genera
    /// <see cref="Dev_LibrosAsset"/> (Tools → TurnoNocturno → Props → 1); si todavía no existe,
    /// esto avisa y sigue, y el nivel queda como antes.
    ///
    /// <list type="bullet">
    ///   <item><b>Una malla por cara de estante</b> (la rejilla: sus cuatro tablas de golpe) en vez
    ///     de un objeto por tabla: 4 veces menos objetos y un solo collider.</item>
    ///   <item><b>La cara pegada a un muro o a otro estante no se llena:</b> no se ve, y serían
    ///     cientos de objetos de más. Se mira con un rayo de 40 cm hacia afuera.</item>
    ///   <item><b>Uno de cada seis se queda vacío</b> y la variante se escoge por la posición, así
    ///     que el acervo no se ve calcado y la elección no cambia si se vuelve a generar.</item>
    /// </list>
    ///
    /// <b>Esto es gameplay, no decoración.</b> El Estante es una rejilla abierta de cuatro postes y
    /// cuatro tablas: un rayo del Velador a la altura del pecho se colaba entre tabla y tabla, así
    /// que "las hileras cortan la línea de vista" era verdad a medias. El collider de los libros
    /// tapa el hueco y ahora sí.
    /// </summary>
    static void LlenarEstantes(Transform root)
    {
        var rejilla = AssetDatabase.LoadAssetAtPath<GameObject>(Dev_LibrosAsset.PrefabRejilla);
        var hilera = AssetDatabase.LoadAssetAtPath<GameObject>(Dev_LibrosAsset.PrefabHilera);
        if (rejilla == null || hilera == null)
        {
            Debug.LogWarning("[Biblioteca] Faltan los prefabs de libros: los estantes se quedan vacíos. " +
                             "Corre Tools → TurnoNocturno → Props → 1 - Generar el asset de libros.");
            return;
        }

        var padre = new GameObject("Libros").transform;
        padre.SetParent(root, false);

        // los colliders se acaban de crear: sin esto los rayos miran posiciones viejas
        Physics.SyncTransforms();

        var estantes = new List<Transform>();
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("Estante") && t.GetComponentInChildren<Renderer>() != null)
                estantes.Add(t);

        int caras = 0, vacias = 0, pegadas = 0;
        foreach (Transform est in estantes)
        {
            Bounds b = BoundsDe(est.gameObject);
            if (b.size.y < 0.5f || b.size.z < 0.25f)
                continue;

            bool esAlto = Mathf.Abs(b.size.y - Dev_LibrosAsset.AltoEstante) < 0.05f;

            for (int lado = 0; lado < 2; lado++)
            {
                float signo = lado == 0 ? 1f : -1f;
                Vector3 fuera = new(signo, 0f, 0f);
                Vector3 desde = new(b.center.x + signo * (b.size.x * 0.5f + 0.03f), b.min.y + b.size.y * 0.5f, b.center.z);

                // ¿hay un muro o el estante de al lado a menos de 40 cm? entonces esa cara no se ve
                if (Physics.Raycast(desde, fuera, 0.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    pegadas++;
                    continue;
                }

                int semilla = Mathf.Abs(Mathf.RoundToInt(b.center.x * 7.3f + b.center.z * 13.1f + b.min.y * 3.7f) + lado * 31);
                if (semilla % 6 == 0)
                {
                    vacias++;
                    continue;     // un estante vacío de cada seis
                }

                if (esAlto)
                    PonerLibros(padre, rejilla, Dev_LibrosAsset.Variante(true, semilla),
                        new Vector3(b.center.x + signo * (b.size.x * 0.5f - 0.12f), b.min.y, b.center.z),
                        signo, new Vector3(b.size.z, 1f, 1f));
                else
                    foreach (var (y, alto) in TablasDe(b))
                    {
                        if (alto < 0.12f) continue;
                        PonerLibros(padre, hilera, Dev_LibrosAsset.Variante(false, semilla + Mathf.RoundToInt(y * 10f)),
                            new Vector3(b.center.x + signo * (b.size.x * 0.5f - 0.12f), y, b.center.z),
                            signo, new Vector3(b.size.z, Mathf.Clamp(alto / 0.30f, 0.45f, 1f), 1f));
                    }
                caras++;
            }
        }

        Debug.Log($"[Biblioteca] Libros: {caras} caras de estante llenas de {estantes.Count} estantes " +
                  $"({pegadas} caras contra un muro u otro estante, {vacias} dejadas vacías a propósito).");
    }

    /// <summary>Las tablas de un estante ya colocado: a qué altura está cada una y cuánto hueco deja.</summary>
    static IEnumerable<(float y, float alto)> TablasDe(Bounds b)
    {
        float[] tablas = Dev_LibrosAsset.Tablas;
        for (int i = 0; i < tablas.Length; i++)
        {
            float y = b.min.y + tablas[i] * b.size.y;
            float techo = i + 1 < tablas.Length ? b.min.y + tablas[i + 1] * b.size.y : b.max.y;
            yield return (y, techo - y - 0.03f);
        }
    }

    static void PonerLibros(Transform padre, GameObject prefab, Mesh malla, Vector3 pos, float signo, Vector3 escala)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        // la hilera corre a lo largo de x del prefab y el lomo mira a +z: girada 90° queda a lo
        // largo del ancho del estante (z del mundo) con el lomo hacia el pasillo
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, signo > 0f ? 90f : 270f, 0f));
        go.transform.localScale = escala;
        if (malla != null)
        {
            var mf = go.GetComponent<MeshFilter>();
            if (mf != null) mf.sharedMesh = malla;
        }
    }

    // ---------------------------------------------------------------- desorden y letreros
    /// <summary>
    /// Lo que hace que una biblioteca parezca abandonada a media noche y no un render: carritos de
    /// devolución a medio vaciar, sillas fuera de sitio y volcadas, libros y papeles por el piso, y
    /// una taza rota. Y los letreros, que en un edificio de 60 × 44 m a oscuras son lo único que te
    /// dice dónde estás.
    ///
    /// <b>Qué lleva collider y qué no, que aquí es lo delicado:</b>
    /// <list type="bullet">
    ///   <item><b>Los carritos SÍ</b> (uno solo, en la raíz): son estorbos de verdad, así que van
    ///     siempre en sitio ancho —la nave, el vestíbulo, lectura— y nunca en un pasillo del
    ///     acervo, que mide 2.2 m y se cerraría. <see cref="ComprobarDestinos"/> avisa si alguno
    ///     dejó algo incomunicado.</item>
    ///   <item><b>Lo del suelo NO</b> (libros, papeles, tazas): sin collider no carvan el NavMesh,
    ///     no te frenan al caminar y no se cuelan en el rayo de visión del Velador. Son pintura.</item>
    /// </list>
    ///
    /// Todo sale de un <c>System.Random</c> con semilla fija: volver a generar el nivel da
    /// exactamente el mismo desorden, que si no, cada build se ve distinta.
    /// </summary>
    static void ConstruirDesorden(Transform root, Mats mats)
    {
        var padre = new GameObject("Desorden").transform;
        padre.SetParent(root, false);
        var rnd = new System.Random(20261203);
        float Entre(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        Letreros(padre);

        // ---- carritos de devolución, siempre en sitio ancho
        foreach (var (pos, yaw, llenos) in new[]
                 {
                     (new Vector3(1.8f, 0f, -9.5f), 18f, 2),    // nave central
                     (new Vector3(-2.2f, 0f, 2.5f), -65f, 1),   // nave, junto al cruce norte
                     (new Vector3(-19f, 0f, 10.4f), 100f, 2),   // lectura
                     (new Vector3(6.5f, 0f, -16.2f), -25f, 0),  // vestíbulo, vacío
                     (new Vector3(-26.5f, 0f, -6.5f), 8f, 1),   // hemeroteca
                 })
            Carrito(padre, mats, pos, yaw, llenos);

        // ---- sillas fuera de sitio: unas giradas y otras volcadas
        foreach (var (pos, yaw, volcada) in new[]
                 {
                     (new Vector3(-22.5f, 0f, 9.6f), 35f, false),
                     (new Vector3(-13.2f, 0f, 10.2f), -70f, true),
                     (new Vector3(-5.2f, 0f, 12.6f), 120f, false),
                     (new Vector3(-16.8f, 0f, 12.8f), -20f, false),
                     (new Vector3(0.8f, 0f, 9.2f), 160f, true),
                     (new Vector3(-27.5f, 0f, -1.6f), 55f, false),
                 })
        {
            GameObject silla = Prefab(padre, PfSillaPal, pos, new Vector3(0.44f, 0.88f, 0.42f), yaw);
            if (volcada) Volcar(silla, yaw);
        }
        foreach (var (pos, yaw, volcada) in new[]
                 {
                     (new Vector3(3.2f, 0f, -17.2f), -40f, false),
                     (new Vector3(12.8f, 0f, 8.4f), 75f, true),
                     (new Vector3(22f, 0f, 12.2f), -15f, false),
                     (new Vector3(-9.5f, 0f, -16.8f), 145f, false),
                 })
        {
            GameObject silla = Prefab(padre, PfSillaOf, pos, new Vector3(0.6f, 0.96f, 0.6f), yaw);
            if (volcada) Volcar(silla, yaw);
        }

        // ---- libros por el piso: sueltos en los pasillos del acervo y montones en las salas
        var pasillos = new List<float>();
        for (int i = 0; i < HilerasPorBloque; i++)
        {
            float x = MedioNave + FondoEstante * 0.5f + 0.6f + i * PasoHilera + PasoHilera * 0.5f;
            pasillos.Add(x);
            pasillos.Add(-x);
        }

        int sueltos = 0;
        foreach (float x in pasillos)
        {
            int cuantos = rnd.Next(1, 4);
            for (int i = 0; i < cuantos; i++)
            {
                float z = Entre(-13f, 5f);
                if (z > ZCruceA && z < ZCruceB) z += 3f;    // el cruce se deja despejado
                LibroTirado(padre, new Vector3(x + Entre(-0.5f, 0.5f), 0f, z), Entre(0f, 360f), Entre(0f, 12f));
                sueltos++;
            }
        }
        foreach (Vector3 centro in new[]
                 {
                     new Vector3(0f, 0f, -11f), new Vector3(-1.5f, 0f, 1.2f), new Vector3(-17f, 0f, 9.4f),
                     new Vector3(-26f, 0f, -9f), new Vector3(9f, 0f, -18.6f), new Vector3(20f, 0f, 10.5f),
                     new Vector3(-28f, 0f, 17.5f), new Vector3(2.5f, 0f, 16.5f),
                 })
        {
            int cuantos = rnd.Next(3, 6);
            float y = 0f;
            for (int i = 0; i < cuantos; i++)
            {
                // un montón mal apilado: cada libro un poco corrido y girado sobre el anterior
                LibroTirado(padre, centro + new Vector3(Entre(-0.08f, 0.08f), y, Entre(-0.08f, 0.08f)),
                    Entre(0f, 360f), 0f);
                y += 0.052f;
                sueltos++;
            }
            for (int i = 0; i < 2; i++)
                LibroTirado(padre, centro + new Vector3(Entre(-0.9f, 0.9f), 0f, Entre(-0.9f, 0.9f)),
                    Entre(0f, 360f), Entre(0f, 15f));
            sueltos += 2;
        }

        // ---- papeles y las dos tazas
        int papeles = 0;
        foreach (Vector3 p in new[]
                 {
                     new Vector3(-10.5f, 0f, -15.6f), new Vector3(-13.6f, 0f, -18.4f),
                     new Vector3(0.9f, 0f, -12.4f),  new Vector3(-6.2f, 0f, 3.4f),
                     new Vector3(-20.4f, 0f, 11.2f), new Vector3(-24.6f, 0f, 17.8f),
                     new Vector3(11.5f, 0f, 9.6f),   new Vector3(24.2f, 0f, 17.2f),
                     new Vector3(16.4f, 0f, -19.2f),
                 })
        {
            if (SinCollider(Prefab(padre, PfPapeles, p, new Vector3(0.34f, 0.02f, 0.28f), Entre(0f, 360f))))
                papeles++;
        }
        SinCollider(Prefab(padre, PfTaza, new Vector3(-11.2f, 1.1f, -16.5f), new Vector3(0.11f, 0.1f, 0.09f), 40f));
        SinCollider(Prefab(padre, PfTazaRota, new Vector3(-9.8f, 0f, -18.2f), new Vector3(0.13f, 0.07f, 0.11f), -70f));

        Debug.Log($"[Biblioteca] Desorden: 5 carritos, 10 sillas fuera de sitio (3 volcadas), " +
                  $"{sueltos} libros por el piso y {papeles} papeles. Lo del suelo va SIN collider: " +
                  "ni carva el NavMesh ni tapa la vista del Velador.");
    }

    /// <summary>
    /// Un carrito de devoluciones: dos tablas, cuatro postes y cuatro ruedas, con un solo collider
    /// en la raíz. Las piezas se hacen con <see cref="Caja"/> y no con el kit porque no hay carrito
    /// en el kit del campus, y un cubo con las medidas buenas se lee perfecto a esta luz.
    /// </summary>
    static void Carrito(Transform padre, Mats mats, Vector3 pos, float yaw, int tablasConLibros)
    {
        var carro = new GameObject("Carrito_Devoluciones").transform;
        carro.SetParent(padre, false);
        carro.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

        const float Largo = 0.92f, Fondo = 0.46f;
        float[] alturas = { 0.36f, 0.76f };

        foreach (float y in alturas)
            Caja(carro, "Tabla", new Vector3(0f, y, 0f), new Vector3(Largo, 0.035f, Fondo), mats.libros, false);
        foreach (float sx in new[] { -1f, 1f })
        foreach (float sz in new[] { -1f, 1f })
        {
            Caja(carro, "Poste", new Vector3(sx * (Largo * 0.5f - 0.03f), 0.42f, sz * (Fondo * 0.5f - 0.03f)),
                new Vector3(0.035f, 0.84f, 0.035f), mats.lampara, false);
            Caja(carro, "Rueda", new Vector3(sx * (Largo * 0.5f - 0.08f), 0.045f, sz * (Fondo * 0.5f - 0.06f)),
                new Vector3(0.09f, 0.09f, 0.045f), mats.puerta, false);
        }
        // el asa
        Caja(carro, "Asa", new Vector3(0f, 0.98f, -Fondo * 0.5f + 0.03f),
            new Vector3(Largo - 0.06f, 0.035f, 0.035f), mats.lampara, false);

        var caja = carro.gameObject.AddComponent<BoxCollider>();
        caja.center = new Vector3(0f, 0.5f, 0f);
        caja.size = new Vector3(Largo, 1f, Fondo);

        // los libros que lleva encima, con el mismo asset de los estantes
        var hilera = AssetDatabase.LoadAssetAtPath<GameObject>(Dev_LibrosAsset.PrefabHilera);
        if (hilera == null) return;
        for (int i = 0; i < Mathf.Min(tablasConLibros, alturas.Length); i++)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(hilera, carro);
            var mf = go.GetComponent<MeshFilter>();
            if (mf != null) mf.sharedMesh = Dev_LibrosAsset.Variante(false, 3 - i);
            go.transform.SetLocalPositionAndRotation(
                new Vector3(0f, alturas[i] + 0.018f, 0f), Quaternion.Euler(0f, i == 0 ? 0f : 180f, 0f));
            go.transform.localScale = new Vector3(Largo - 0.12f, 1f, 1f);
            SinCollider(go);
        }
    }

    /// <summary>Un libro en el piso, girado y un poco caído de canto. Sin collider: es pintura.</summary>
    static void LibroTirado(Transform padre, Vector3 pos, float yaw, float inclina)
    {
        GameObject go = Prefab(padre, PfLibro, pos, new Vector3(0.26f, 0.05f, 0.2f), yaw);
        if (go == null) return;
        if (inclina > 0.01f)
            go.transform.rotation = Quaternion.Euler(0f, yaw, inclina);
        SinCollider(go);
    }

    /// <summary>Tumba un mueble de lado y lo vuelve a apoyar en el piso.</summary>
    static void Volcar(GameObject go, float yaw)
    {
        if (go == null) return;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 90f);
        Bounds b = BoundsDe(go);
        go.transform.position += Vector3.up * (go.transform.position.y - b.min.y);
    }

    /// <summary>Le quita los colliders a un prop decorativo. Devuelve true si el prop existe.</summary>
    static bool SinCollider(GameObject go)
    {
        if (go == null) return false;
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(c);
        return true;
    }

    /// <summary>
    /// El letrero grande de la recepción y los de zona. A oscuras y sin minimapa abierto, son lo
    /// único que te dice si el pasillo en el que estás es el acervo o la hemeroteca. Usan la fuente
    /// fuerte del tema (<see cref="TemaUI.FuenteFuerte"/>), igual que el letrero de SERVICIO.
    /// </summary>
    static void Letreros(Transform padre)
    {
        // El TextMesh se lee de frente desde su −z local: un letrero que se lee caminando hacia el
        // norte va con yaw 0, y uno que se lee caminando hacia el sur con yaw 180. Al revés sale
        // en espejo (así salió la primera vez).
        //
        // Todos van puestos para quien LLEGA: el grande, para quien entra por el vestíbulo; los
        // de zona, para quien cruza el acervo buscando las lámparas.

        Letrero(padre, "BIBLIOTECA", new Vector3(0f, 2.55f, ZVestibulo - 0.12f), 0f, 0.26f,
            new Color(0.96f, 0.88f, 0.62f));

        foreach (var (texto, pos, yaw) in new[]
                 {
                     ("HEMEROTECA", new Vector3(XHemeroteca - 3.9f, 2.3f, -6f), 270f),
                     ("LECTURA", new Vector3(-15f, 2.3f, ZLectura - 0.12f), 0f),
                     ("SALA DE CÓMPUTO", new Vector3(12f, 2.3f, ZLectura - 0.12f), 0f),
                     ("ARCHIVO", new Vector3(-25f, 2.3f, ZSalas - 0.12f), 0f),
                 })
            Letrero(padre, texto, pos, yaw, 0.11f, new Color(0.78f, 0.82f, 0.86f));
    }

    static void Letrero(Transform padre, string texto, Vector3 pos, float yaw, float tam, Color color)
    {
        var letrero = new GameObject("Letrero_" + texto.Replace(' ', '_')).AddComponent<TextMesh>();
        letrero.transform.SetParent(padre, false);
        letrero.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        letrero.text = texto;
        letrero.anchor = TextAnchor.MiddleCenter;
        letrero.alignment = TextAlignment.Center;
        letrero.characterSize = tam;
        letrero.fontSize = 50;
        letrero.color = color;
        Font fuente = TemaUI.FuenteFuerte;
        if (fuente != null)
        {
            letrero.font = fuente;
            letrero.GetComponent<MeshRenderer>().sharedMaterial = fuente.material;
        }
    }

    /// <summary>
    /// Después de hornear: desde donde arranca el jugador, ¿se llega andando a las 3 lámparas, a la
    /// salida y a los 9 casilleros? Es la comprobación que faltaba en el paso 1, y ahora importa
    /// más: los carritos del desorden son estorbos de verdad y un NavMesh es fácil de estrangular.
    /// </summary>
    static void ComprobarDestinos()
    {
        GameObject jugador = GameObject.FindGameObjectWithTag("Player");
        Vector3 desde = jugador != null ? jugador.transform.position : Vector3.zero;
        if (!NavMesh.SamplePosition(desde, out NavMeshHit casa, 3f, NavMesh.AllAreas))
        {
            Debug.LogError("[Biblioteca] El jugador arranca fuera del NavMesh.");
            return;
        }
        desde = casa.position;

        var destinos = new List<(string, Vector3)>();
        foreach (var l in Object.FindObjectsByType<LamparaEmergencia>(FindObjectsInactive.Include))
            destinos.Add(("lámpara " + l.name, l.transform.position));
        GameObject salida = GameObject.Find("Salida_Servicio");
        if (salida != null) destinos.Add(("la salida", salida.transform.position));
        int n = 0;
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (t.name.StartsWith("Locker_HideSpot"))
                destinos.Add(("casillero " + ++n, t.position));

        var camino = new NavMeshPath();
        int bien = 0;
        foreach (var (nombre, p) in destinos)
        {
            if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                Debug.LogWarning($"[Biblioteca] {nombre} queda fuera del NavMesh ({p}).");
                continue;
            }
            if (NavMesh.CalculatePath(desde, hit.position, NavMesh.AllAreas, camino)
                && camino.status == NavMeshPathStatus.PathComplete)
                bien++;
            else
                Debug.LogError($"[Biblioteca] NO se llega a {nombre} desde el inicio. " +
                               "¿Un carrito del desorden cerrando un paso?");
        }
        Debug.Log($"[Biblioteca] {bien}/{destinos.Count} destinos alcanzables desde el inicio " +
                  "(las 3 lámparas, la salida y los casilleros).");
    }

    // ---------------------------------------------------------------- jugador y HUD
    static void ConfigurarJugadorYHud(Scene s)
    {
        GameObject jugador = Buscar(s, "Player");
        if (jugador != null)
            jugador.transform.SetPositionAndRotation(new Vector3(8f, 0.12f, -20f), Quaternion.identity);

        GameObject checkpoint = Buscar(s, "Checkpoint_PC");
        if (checkpoint != null)
            checkpoint.transform.SetPositionAndRotation(new Vector3(13f, 0.1f, -20.5f), Quaternion.Euler(0f, 180f, 0f));

        AjustarLinterna();

        var boot = Object.FindAnyObjectByType<LevelBootstrap>(FindObjectsInactive.Include);
        if (boot != null)
        {
            var so = new SerializedObject(boot);
            so.FindProperty("levelId").stringValue = NivelId;
            so.FindProperty("clearRunProgressOnThisLevel").boolValue = false;
            so.FindProperty("restoreRunItems").boolValue = true;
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
                "1. Enciende las 3 lámparas de emergencia: archivo, hemeroteca y sala de cómputo",
                "2. Con la linterna encendida, el Velador va directo por ti: apágala (F)",
                "3. Sal por la puerta de servicio del vestíbulo",
            });
    }

    /// <summary>
    /// La biblioteca es mucho más grande que un aula y está más oscura, así que la linterna de
    /// serie (2.2 de intensidad, 18 m, cono de 55°) se quedaba corta.
    ///
    /// <b>Esto SOLO toca la instancia de esta escena</b>, con SerializedObject sobre el
    /// FlashlightController del Player que vive en Level_Biblioteca. Los demás niveles tienen su
    /// propia copia del Player y no se enteran: no se modifica ningún prefab ni el script.
    /// </summary>
    static void AjustarLinterna()
    {
        var linterna = Object.FindAnyObjectByType<FlashlightController>(FindObjectsInactive.Include);
        if (linterna == null)
        {
            Debug.LogWarning("[Biblioteca] No encontré el FlashlightController: la linterna se " +
                             "queda con los valores de serie y el nivel va a estar muy oscuro.");
            return;
        }

        var so = new SerializedObject(linterna);
        so.FindProperty("onIntensity").floatValue = 5.5f;   // de serie: 2.2
        so.FindProperty("range").floatValue = 30f;          // de serie: 18
        so.FindProperty("spotAngle").floatValue = 74f;      // de serie: 55
        so.ApplyModifiedPropertiesWithoutUndo();

        Debug.Log("[Biblioteca] Linterna de ESTA escena: intensidad 5.5, alcance 30 m, cono 74° " +
                  "(de serie 2.2 / 18 / 55). Es una modificación de la instancia: los otros " +
                  "niveles no cambian.");
    }

    // ---------------------------------------------------------------- NavMesh
    static void HornearNavMesh(Scene s)
    {
        GameObject root = Buscar(s, RootName);
        if (root == null)
            return;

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

        var datos = superficie.navMeshData;
        if (datos == null)
            Debug.LogError("[Biblioteca] El NavMesh no se horneó: el Velador no se va a mover.");
        else
            Debug.Log($"[Biblioteca] NavMesh horneado, caja de {datos.sourceBounds.size.x:0.#} × " +
                      $"{datos.sourceBounds.size.z:0.#} m.");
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

    /// <summary>
    /// Coloca uno de los prefabs del kit, escalado a <paramref name="tam"/> y apoyado en el suelo
    /// de <paramref name="pos"/>. Mismo criterio que usa el CEDIM: el tamaño que se pide son las
    /// medidas finales en metros, no un factor de escala.
    ///
    /// <paramref name="tam"/> va en los ejes DEL PREFAB, no en los del mundo: se mide sin rotar y
    /// se rota después. Medir ya rotado era un error —con yaw 90 los ejes x y z se intercambian y
    /// el panel salía estirado a lo largo y aplastado a lo ancho—, y así fue como los muros
    /// interiores taparon los huecos de las puertas y dejaron el vestíbulo incomunicado.
    /// </summary>
    static GameObject Prefab(Transform padre, string ruta, Vector3 pos, Vector3 tam, float yaw = 0f)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (pf == null)
        {
            Debug.LogWarning($"[Biblioteca] No existe {ruta}: ese elemento no se coloca.");
            return null;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, padre);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        Bounds b = BoundsDe(go);
        Vector3 e = go.transform.localScale;
        if (b.size.x > 0.001f) e.x *= tam.x / b.size.x;
        if (b.size.y > 0.001f) e.y *= tam.y / b.size.y;
        if (b.size.z > 0.001f) e.z *= tam.z / b.size.z;
        go.transform.localScale = e;

        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        b = BoundsDe(go);
        go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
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
        SceneView.lastActiveSceneView.LookAt(new Vector3(0f, 2f, -18f), Quaternion.Euler(8f, 0f, 0f), 34f);
        SceneView.lastActiveSceneView.Repaint();
    }
}
#endif
