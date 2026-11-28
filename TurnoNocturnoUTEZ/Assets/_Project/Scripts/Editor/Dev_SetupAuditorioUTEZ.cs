#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Auditorio UTEZ (2026-11-27) — construye el nivel por pasos.
///
/// PASO 1: el cascarón (espacio cerrado y techado).
/// PASO 2: la cancha de basquetbol, centrada.
/// PASO 3: las gradas de un lado, con DOS salidas que parten las gradas en 3 tramos.
/// PASO 4: el corredor techado de afuera (a donde dan las dos salidas).
///
/// Planta (el cuadro del auditorio, y el corredor pegado al oeste):
///
///      ┌──────────┬─────────────────────────────┐
///      │ CORREDOR │        AUDITORIO            │
///      │ 4 × 28 m │  gradas │ cancha │ espacio  │   28 m
///      │ (4.5 m   │  10 fil.│ 15 m   │ de aula  │   de
///      │ de alto) │  y 2    │        │ 10 m     │   largo
///      │          │  salidas│        │          │
///      └──────────┴─────────┴────────┴──────────┘
///        4 m          10 m      15 m      10 m
///
/// Las gradas se leen así, de sur a norte:
///   escaleras · SALIDA · escaleras · SALIDA · escaleras
///   (3 tramos iguales de 7.73 m y 2 huecos de 2.4 m = dos puertas cada uno)
///
/// Medidas (se cambian en las constantes):
///   · Largo 28 m = cancha FIBA       · Ancho 35 m = 10 + 15 + 10
///   · Alto 9 m                        · Muros/piso/techo de 0.3 m
///   · Gradas: 10 filas de 1 m de huella y 0.42 m de peralte
///   · Salidas: 2 huecos de 2.4 m; las 7 filas de abajo se cortan y las 3 de arriba
///     pasan por encima (salida de 2.94 m de alto)
///   · Corredor: 4 m de ancho (como un baño), 28 m de largo y 4.5 m de alto (la mitad)
///     · al sur, un baño; al norte, una oficina; en medio, mesas pegadas al muro
///     · las salidas de la cancha llevan puertas de cristal (abiertas)
///     · el muro oeste del pasillo central es un ventanal con puerta entreabierta
///   · Lado este: auditorio de 22 × 10 m (de puerta a puerta y de la cancha al muro),
///     con pantalla, atril y 2 puertas grandes de cristal pegadas a las esquinas
///     · techado a 4.5 m y con 2 cuartos laterales de 4.3 × 4.2 m
///
/// Cómo se hace: se copia Level_01 (Docencia 4) para heredar jugador, HUD, audio, pausa,
/// guardado y sistemas, y se borra el edificio. Level_01 NO se toca.
///
/// Menú (al final solo hace falta el primero):
///   Tools → TurnoNocturno → Auditorio UTEZ → Reconstruir auditorio (todo)
///   Tools → TurnoNocturno → Auditorio UTEZ → Piezas → Cancha / Gradas / Corredor
///
/// OJO: "Reconstruir" regenera la escena completa desde cero. Lo que se agregue a mano en
/// Level_Auditorio.unity se pierde; lo permanente va en este script.
/// </summary>
public static class Dev_SetupAuditorioUTEZ
{
    const string Scenes  = "Assets/_Project/Scenes/";
    const string Level01 = Scenes + "Level_01.unity";
    const string Nivel   = Scenes + "Level_Auditorio.unity";

    const string Arte   = "Assets/_Project/Art/";
    const string MatDir = Arte + "Materials/AuditorioUTEZ";
    const string TexDir = Arte + "Textures/AulasUTEZ";

    const string RootName  = "Auditorio_UTEZ";
    const string CanchaName = "Cancha_Basquetbol";
    const string NivelId   = "Level_Auditorio";

    // ---------------------------------------------------------------- medidas del edificio
    const float Largo  = 28f;   // cancha de basquetbol FIBA
    const float Ancho  = 35f;   // cancha (15) + 2 espacios de aula (10 + 10)
    const float Alto   = 9f;
    const float Grosor = 0.3f;  // muros, piso y techo

    // ---------------------------------------------------------------- medidas de la cancha
    const float CanchaAncho   = 15f;   // FIBA
    const float CanchaLargo   = 28f;   // FIBA (coincide con el largo del salón)
    const float LineaAncho    = 0.05f;
    const float AroAltura     = 3.05f; // altura oficial del aro
    const float TableroAltura = 3.42f; // centro del tablero

    // ---------------------------------------------------------------- medidas de las gradas
    const int   GradasFilas   = 10;    // filas de arriba a abajo (llenan los 10 m)
    const float GradasHuella  = 1.0f;  // fondo de cada fila (10 × 1.0 = 10 m)
    const float GradasPeralte = 0.42f; // alto de cada escalón
    const float GradasHueco   = 2.4f;  // ancho de las 2 salidas
    const int   GradasTunel   = 7;     // filas de abajo que se cortan (salida de 2.94 m)
    const float GradasTile    = 2.6f;  // metros que mide una repetición de la textura

    // ---------------------------------------------------------------- medidas del corredor
    const float CorredorAncho = 4f;    // como el ancho de un baño
    const float CorredorAlto  = 4.5f;  // la mitad de los 9 m del auditorio
    const float AltoSalida    = 2.4f;  // alto de cada hueco de salida

    // ---------------------------------------------------------------- auditorio pequeño (lado este)
    const float EscenarioFondo = 10f;   // de la cancha al muro (todo el ancho del espacio)
    const float EscenarioAncho = 22f;   // de puerta a puerta (28 m - 2 puertas de 3 m)
    const float EscenarioAlto  = 0.45f;
    const float PuertaGrandeAncho = 3f;
    const float PuertaGrandeAlto  = 3.2f;

    // materiales del auditorio (se crean una vez y se reutilizan)
    class Mats
    {
        public Material piso, muroAncho, muroLargo, techo, lampara;
        public Material cancha, linea, tablero, aro, grada, puerta;
        public Material corPiso, corMuro, corTecho, cristal;
        public Material pantalla;
        public Material sangre;
        public Material mision;
    }

    // ---------------------------------------------------------------- PASO 1
    [MenuItem("Tools/TurnoNocturno/Auditorio UTEZ/Reconstruir auditorio (todo)", priority = 0)]
    public static void ConstruirEspacio()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[AuditorioUTEZ] Sal de Play Mode antes de construir el espacio.");
            return;
        }

        GuardarEscenasAbiertas();

        if (!File.Exists(Level01))
        {
            Debug.LogError($"[AuditorioUTEZ] No existe {Level01}.");
            return;
        }

        // Abrir Level_01 antes de copiar: no se copia una escena abierta en memoria
        if (SceneManager.GetActiveScene().path == Nivel)
            EditorSceneManager.OpenScene(Level01, OpenSceneMode.Single);

        File.Copy(Level01, Nivel, overwrite: true);
        AssetDatabase.ImportAsset(Nivel, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        RegistrarEnBuildSettings(Nivel);

        Scene escena = EditorSceneManager.OpenScene(Nivel, OpenSceneMode.Single);
        LimpiarEscenaBase(escena);

        Mats mats = CrearMateriales();
        GameObject root = ConstruirCascaron(escena, mats);
        ConfigurarLuces(root.transform, mats.lampara);
        ConfigurarJugadorYHud(escena);
        ConstruirCancha(escena, mats);
        ConstruirGradas(escena, mats);
        ConstruirCorredor(escena, mats);
        ConstruirAuditorioPequeno(escena, mats);
        ConstruirProps(escena, mats);
        ConstruirEscondites(escena);
        ConstruirMision(escena, mats);
        ConstruirSuciedadYSangre(escena, mats);
        ConfigurarMonstruo(escena);
        HornearNavMesh(escena);
        DesactivarOclusion();

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        EnfocarVista();

        Debug.Log($"[AuditorioUTEZ] '{NivelId}' construido:\n" +
                  $"  · espacio cerrado {Ancho:0.#} × {Largo:0.#} m de planta, {Alto:0.#} m de alto\n" +
                  $"  · cancha de basquetbol centrada de {CanchaAncho:0.#} × {CanchaLargo:0.#} m\n" +
                  $"  · gradas de {GradasFilas} filas en 3 tramos, con 2 salidas de {GradasHueco:0.#} m\n" +
                  $"  · corredor techado de {CorredorAncho:0.#} × {Largo:0.#} m ({CorredorAlto:0.#} m de alto) al oeste\n" +
                  $"  · baño al sur, oficina al norte, mesas pegadas al muro y ventanal con puerta entreabierta\n" +
                  $"  · lado este: auditorio techado de {EscenarioAncho:0.#} × {EscenarioFondo:0.#} m, pantalla y 2 cuartos laterales\n" +
                  $"  · siguiente paso: qué más va en el espacio del lado este (butacas, escenario…)");
    }

    // ---------------------------------------------------------------- PASO 2
    [MenuItem("Tools/TurnoNocturno/Auditorio UTEZ/Piezas/Cancha", priority = 100)]
    public static void RehacerCancha()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[AuditorioUTEZ] Sal de Play Mode antes de rehacer la cancha.");
            return;
        }

        if (!File.Exists(Nivel))
        {
            Debug.LogError($"[AuditorioUTEZ] No existe {Nivel}. Corre primero el paso 1.");
            return;
        }

        GuardarEscenasAbiertas();

        Scene escena = EditorSceneManager.OpenScene(Nivel, OpenSceneMode.Single);
        Mats mats = CrearMateriales();
        ConstruirCancha(escena, mats);
        HornearNavMesh(escena);
        DesactivarOclusion();

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);

        Debug.Log("[AuditorioUTEZ] Cancha rehecha: piso de madera, líneas FIBA y los 2 aros.");
    }

    // ---------------------------------------------------------------- PASO 3
    [MenuItem("Tools/TurnoNocturno/Auditorio UTEZ/Piezas/Gradas", priority = 101)]
    public static void RehacerGradas()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[AuditorioUTEZ] Sal de Play Mode antes de rehacer las gradas.");
            return;
        }

        if (!File.Exists(Nivel))
        {
            Debug.LogError($"[AuditorioUTEZ] No existe {Nivel}. Corre primero el paso 1.");
            return;
        }

        GuardarEscenasAbiertas();

        Scene escena = EditorSceneManager.OpenScene(Nivel, OpenSceneMode.Single);
        Mats mats = CrearMateriales();
        ConstruirGradas(escena, mats);
        DesactivarOclusion();

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);

        Debug.Log($"[AuditorioUTEZ] Gradas rehechas: {GradasFilas} filas y 2 salidas en medio.");
    }

    [MenuItem("Tools/TurnoNocturno/Auditorio UTEZ/Piezas/Corredor", priority = 102)]
    public static void RehacerCorredor()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[AuditorioUTEZ] Sal de Play Mode antes de rehacer el corredor.");
            return;
        }

        if (!File.Exists(Nivel))
        {
            Debug.LogError($"[AuditorioUTEZ] No existe {Nivel}. Corre primero 'Reconstruir auditorio (todo)'.");
            return;
        }

        GuardarEscenasAbiertas();

        Scene escena = EditorSceneManager.OpenScene(Nivel, OpenSceneMode.Single);
        Mats mats = CrearMateriales();
        ConstruirCorredor(escena, mats);
        HornearNavMesh(escena);
        DesactivarOclusion();

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);

        Debug.Log($"[AuditorioUTEZ] Corredor rehecho: {CorredorAncho:0.#} × {Largo:0.#} m, {CorredorAlto:0.#} m de alto.");
    }

    [MenuItem("Tools/TurnoNocturno/Auditorio UTEZ/Piezas/Auditorio pequeño", priority = 103)]
    public static void RehacerAuditorioPequeno()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[AuditorioUTEZ] Sal de Play Mode antes de rehacer el auditorio pequeño.");
            return;
        }

        if (!File.Exists(Nivel))
        {
            Debug.LogError($"[AuditorioUTEZ] No existe {Nivel}. Corre primero 'Reconstruir auditorio (todo)'.");
            return;
        }

        GuardarEscenasAbiertas();

        Scene escena = EditorSceneManager.OpenScene(Nivel, OpenSceneMode.Single);
        Mats mats = CrearMateriales();
        ConstruirAuditorioPequeno(escena, mats);
        HornearNavMesh(escena);
        DesactivarOclusion();

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);

        Debug.Log("[AuditorioUTEZ] Auditorio pequeño rehecho: escenario, pantalla, sillas y 2 puertas grandes.");
    }

    // ---------------------------------------------------------------- reparar solo lo visual
    [MenuItem("Tools/TurnoNocturno/Auditorio UTEZ/Piezas/Reparar texturas (sin mover nada)", priority = 110)]
    public static void RepararTexturas()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[AuditorioUTEZ] Sal de Play Mode antes de reparar las texturas.");
            return;
        }

        if (!File.Exists(Nivel))
        {
            Debug.LogError($"[AuditorioUTEZ] No existe {Nivel}. Corre primero 'Reconstruir auditorio (todo)'.");
            return;
        }

        GuardarEscenasAbiertas();

        Scene escena = EditorSceneManager.OpenScene(Nivel, OpenSceneMode.Single);
        Mats mats = CrearMateriales();
        int piezas = 0;

        foreach (MeshFilter mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var mr = mf.GetComponent<MeshRenderer>();
            if (mr == null || mr.sharedMaterial == null || mf.sharedMesh == null)
                continue;

            string malla = mf.sharedMesh.name;
            if (malla != "Caja" && malla != "Cube")
                continue;

            Material destino;
            float tile;

            switch (mr.sharedMaterial.name)
            {
                case "Mat_Aud_MuroAncho":
                case "Mat_Aud_MuroLargo":
                case "Mat_Aud_CorMuro":
                    destino = mats.corMuro; tile = 4f; break;

                case "Mat_Aud_Piso":
                case "Mat_Aud_CorPiso":
                    destino = mats.corPiso; tile = 4f; break;

                case "Mat_Aud_Techo":
                case "Mat_Aud_CorTecho":
                    destino = mats.corTecho; tile = 4f; break;

                case "Mat_Aud_CanchaMadera":
                    destino = mats.cancha; tile = 4f; break;

                case "Mat_Aud_Grada":
                    destino = mats.grada; tile = GradasTile; break;

                default:
                    continue;
            }

            Bounds b = mr.bounds;
            Vector3 tam = b.size;
            Vector3 centro = b.center;

            mf.sharedMesh = MallaCaja(tam, tile, centro);
            mf.transform.position = centro;
            mf.transform.localScale = Vector3.one;

            var caja = mf.GetComponent<BoxCollider>();
            if (caja != null)
                caja.size = tam;

            mr.sharedMaterial = destino;
            piezas++;
        }

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);

        Debug.Log($"[AuditorioUTEZ] Texturas uniformadas en {piezas} piezas (posiciones intactas).");
    }

    // ---------------------------------------------------------------- suciedad y sangre
    [MenuItem("Tools/TurnoNocturno/Auditorio UTEZ/Piezas/Suciedad y sangre", priority = 111)]
    public static void RehacerSuciedadYSangre()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[AuditorioUTEZ] Sal de Play Mode antes de aplicar suciedad y sangre.");
            return;
        }

        if (!File.Exists(Nivel))
        {
            Debug.LogError($"[AuditorioUTEZ] No existe {Nivel}. Corre primero 'Reconstruir auditorio (todo)'.");
            return;
        }

        GuardarEscenasAbiertas();

        Scene escena = EditorSceneManager.OpenScene(Nivel, OpenSceneMode.Single);
        Mats mats = CrearMateriales();
        ConstruirSuciedadYSangre(escena, mats);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);

        Debug.Log("[AuditorioUTEZ] Suciedad y sangre aplicadas (materiales y manchas).");
    }

    [MenuItem("Tools/TurnoNocturno/Auditorio UTEZ/Piezas/Escondites", priority = 112)]
    public static void RehacerEscondites()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[AuditorioUTEZ] Sal de Play Mode antes de colocar los escondites.");
            return;
        }

        if (!File.Exists(Nivel))
        {
            Debug.LogError($"[AuditorioUTEZ] No existe {Nivel}. Corre primero 'Reconstruir auditorio (todo)'.");
            return;
        }

        GuardarEscenasAbiertas();

        Scene escena = EditorSceneManager.OpenScene(Nivel, OpenSceneMode.Single);
        ConstruirEscondites(escena);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);

        Debug.Log("[AuditorioUTEZ] Escondites colocados (5 lockers).");
    }

    static void ConstruirSuciedadYSangre(Scene s, Mats mats)
    {
        GameObject root = Buscar(s, RootName);
        if (root == null)
        {
            root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, s);
        }

        Transform anterior = root.transform.Find("Suciedad_Sangre");
        if (anterior != null)
            Object.DestroyImmediate(anterior.gameObject);

        var decals = new GameObject("Suciedad_Sangre").transform;
        decals.SetParent(root.transform, false);

        // Manchas en el piso (y = 0.06 sobre el piso, 0.47 sobre la plataforma)
        (Vector3 pos, float yaw, float size)[] piso =
        {
            (new Vector3(-3.2f, 0.06f, 6.5f), 20f, 2.6f),
            (new Vector3(4.5f, 0.06f, -3.0f), -35f, 2.2f),
            (new Vector3(-1.0f, 0.06f, -8.5f), 70f, 3.0f),
            (new Vector3(2.0f, 0.06f, 0.5f), 45f, 1.6f),
            (new Vector3(-12.0f, 0.06f, -2.0f), 110f, 2.4f),
            (new Vector3(10.8f, 0.47f, 1.5f), 15f, 2.0f),
        };

        foreach (var p in piso)
            Sangre(decals, p.pos, Quaternion.Euler(90f, p.yaw, 0f), p.size, mats.sangre);

        // Manchas en los muros
        (Vector3 pos, float yaw, float size)[] pared =
        {
            (new Vector3(-17.44f, 1.30f, -8.0f), 90f, 1.8f),
            (new Vector3(17.44f, 1.60f, 8.0f), -90f, 2.0f),
            (new Vector3(-17.44f, 1.10f, 2.0f), 90f, 1.4f),
        };

        foreach (var p in pared)
            Sangre(decals, p.pos, Quaternion.Euler(0f, p.yaw, 0f), p.size, mats.sangre);
    }

    static void Sangre(Transform padre, Vector3 pos, Quaternion rot, float tam, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "Mancha_Sangre";
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.position = pos;
        go.transform.rotation = rot;
        go.transform.localScale = new Vector3(tam, tam, 1f);
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    // ---------------------------------------------------------------- props tirados y misión
    static void ConstruirProps(Scene s, Mats mats)
    {
        GameObject root = Buscar(s, RootName);
        if (root == null)
        {
            root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, s);
        }

        Transform anterior = root.transform.Find("Props_Tirados");
        if (anterior != null)
            Object.DestroyImmediate(anterior.gameObject);

        var props = new GameObject("Props_Tirados").transform;
        props.SetParent(root.transform, false);

        (string pieza, Vector3 pos, float yaw)[] lista =
        {
            ("Proj_Lata", new Vector3(-4.5f, 0.05f, 4.0f), 25f),
            ("Proj_Ladrillo", new Vector3(3.0f, 0.05f, 8.0f), -40f),
            ("Proj_Libro", new Vector3(-6.5f, 0.05f, -2.0f), 70f),
            ("Proj_Teclado", new Vector3(5.5f, 0.05f, -8.0f), 10f),
            ("Proj_Taza", new Vector3(-2.0f, 0.05f, -12.0f), 110f),
            ("Proj_Matraz", new Vector3(1.5f, 0.05f, 3.5f), -20f),
            ("Proj_Piedra", new Vector3(6.5f, 0.05f, 0.0f), 45f),
            ("Proj_Engrane", new Vector3(4.0f, 0.05f, -2.5f), 30f),
            ("Proj_Grapadora", new Vector3(-6.0f, 0.05f, 10.5f), -60f),
            ("Proj_LlaveInglesa", new Vector3(11.0f, 0.46f, -2.0f), 15f),
            ("Roto_Taza", new Vector3(15.0f, 0.46f, 3.0f), 80f),
            ("Roto_Matraz", new Vector3(-3.5f, 0.05f, -6.0f), 60f),
            ("Proj_Lata", new Vector3(2.0f, 0.05f, 12.0f), 15f),
            ("Proj_Piedra", new Vector3(-5.0f, 0.05f, -10.0f), 5f),
            ("Proj_Libro", new Vector3(9.5f, 0.46f, 7.0f), -15f),
            ("Proj_Taza", new Vector3(14.0f, 0.46f, -7.0f), 40f),
        };

        foreach (var p in lista)
            ColocarProp(props, p.pieza, p.pos, p.yaw);

        ColocarPrefab(props, "Bote", new Vector3(-20.2f, 0.05f, 5.0f), 20f);
        ColocarPrefab(props, "Cubeta", new Vector3(-20.6f, 0.05f, -4.0f), 0f);
    }

    static void ColocarProp(Transform padre, string pieza, Vector3 destino, float yaw)
    {
        string ruta = "Assets/_Project/Prefabs/Props/" + pieza + ".prefab";
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (pf == null)
        {
            Debug.LogWarning("[AuditorioUTEZ] No existe el prop " + ruta);
            return;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, padre);
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Bounds b = BoundsDe(go);
        go.transform.position += new Vector3(destino.x - b.center.x, destino.y - b.min.y, destino.z - b.center.z);
    }

    static void ConstruirEscondites(Scene s)
    {
        GameObject root = Buscar(s, RootName);
        if (root == null)
        {
            root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, s);
        }

        Transform anterior = root.transform.Find("Escondites");
        if (anterior != null)
            Object.DestroyImmediate(anterior.gameObject);

        var escondites = new GameObject("Escondites").transform;
        escondites.SetParent(root.transform, false);

        // Paredes del salón, corredor y los dos cuartos del auditorio
        ColocarEscondite(escondites, new Vector3(-3.0f, 0.05f, 13.55f), 180f);
        ColocarEscondite(escondites, new Vector3(4.0f, 0.05f, -13.55f), 0f);
        ColocarEscondite(escondites, new Vector3(-21.35f, 0.05f, -10.0f), 90f);
        ColocarEscondite(escondites, new Vector3(14.2f, 0.46f, -6.85f), 180f);
        ColocarEscondite(escondites, new Vector3(14.2f, 0.46f, 6.85f), 0f);
    }

    static void ColocarEscondite(Transform padre, Vector3 destino, float yaw)
    {
        string ruta = "Assets/_Project/Prefabs/Interactables/Locker_HideSpot.prefab";
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (pf == null)
        {
            Debug.LogWarning("[AuditorioUTEZ] No existe " + ruta);
            return;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, padre);
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Bounds b = BoundsDe(go);
        go.transform.position += new Vector3(destino.x - b.center.x, destino.y - b.min.y, destino.z - b.center.z);
    }

    static void ConstruirMision(Scene s, Mats mats)
    {
        GameObject root = Buscar(s, RootName);
        if (root == null)
        {
            root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, s);
        }

        Transform anterior = root.transform.Find("Mision_Auditorio");
        if (anterior != null)
            Object.DestroyImmediate(anterior.gameObject);

        var misionRoot = new GameObject("Mision_Auditorio").transform;
        misionRoot.SetParent(root.transform, false);

        // Salida: se activa al completar las 3 piezas
        var salida = new GameObject("Salida_Auditorio");
        salida.transform.SetParent(misionRoot, false);
        salida.transform.position = new Vector3(-20.6f, 1.2f, 0f);

        var col = salida.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.center = Vector3.zero;
        col.size = new Vector3(2.4f, 2.4f, 2.0f);

        var completo = salida.AddComponent<LevelCompleteTrigger>();
        var so = new SerializedObject(completo);
        so.FindProperty("requiredItemId").stringValue = "";
        so.FindProperty("nextSceneName").stringValue = "";
        so.FindProperty("completeTitle").stringValue = "AUDITORIO COMPLETADO";
        so.FindProperty("blockedMessage").stringValue = "";
        so.ApplyModifiedPropertiesWithoutUndo();
        salida.SetActive(false);

        GameObject bloqueo = Buscar(s, "Ventanal_Bloqueo");

        Vector3[] posiciones =
        {
            new Vector3(-6.2f, 0.24f, 6.5f),
            new Vector3(5.2f, 0.24f, -9.0f),
            new Vector3(15.6f, 0.65f, -8.5f),
        };
        string[] nombres = { "herramienta", "fusible", "llave" };

        for (int i = 0; i < posiciones.Length; i++)
        {
            var go = new GameObject("Pieza_Mision_" + (i + 1));
            go.transform.SetParent(misionRoot, false);
            go.transform.position = posiciones[i];
            go.transform.rotation = Quaternion.Euler(0f, i * 73f, 0f);

            var box = go.AddComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = new Vector3(0.5f, 0.4f, 0.5f);

            var vis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            vis.name = "Visual";
            vis.transform.SetParent(go.transform, false);
            vis.transform.localPosition = Vector3.zero;
            vis.transform.localScale = new Vector3(0.45f, 0.35f, 0.45f);
            Object.DestroyImmediate(vis.GetComponent<Collider>());
            vis.GetComponent<MeshRenderer>().sharedMaterial = mats.mision;

            var luzGo = new GameObject("Luz_Pieza");
            luzGo.transform.SetParent(go.transform, false);
            luzGo.transform.localPosition = new Vector3(0f, 0.4f, 0f);

            var luz = luzGo.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = new Color(0.55f, 1f, 0.75f);
            luz.intensity = 0.50f;
            luz.range = 2.2f;
            luz.shadows = LightShadows.None;

            var mision = go.AddComponent<MisionAuditorio>();
            mision.Configurar(nombres[i],
                bloqueo != null ? new[] { bloqueo } : new GameObject[0],
                new[] { salida });
        }
    }

    static void ConfigurarMonstruo(Scene s)
    {
        GameObject enemigo = Buscar(s, "Enemy_Espectro");
        if (enemigo == null)
            return;

        enemigo.SetActive(true);
        enemigo.transform.position = new Vector3(0f, 0.07f, 10f);
        enemigo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

        GameObject waypoints = Buscar(s, "EnemyWaypoints");
        if (waypoints == null)
            return;

        waypoints.SetActive(true);
        Vector3[] ruta =
        {
            new Vector3(0f, 0f, 10f),
            new Vector3(4f, 0f, 5f),
            new Vector3(-4f, 0f, 0f),
            new Vector3(4f, 0f, -6f),
            new Vector3(-4f, 0f, -11f),
        };

        int i = 0;
        foreach (Transform t in waypoints.transform)
        {
            if (t.name.StartsWith("WP_P2"))
            {
                t.gameObject.SetActive(false);
                continue;
            }

            if (i < ruta.Length)
            {
                t.position = ruta[i];
                i++;
            }
        }
    }

    // ---------------------------------------------------------------- limpieza de Level_01
    static void LimpiarEscenaBase(Scene s)
    {
        string[] destruir =
        {
            "Pasillo_UTEZ", "PlantaAlta_Gameplay", "Puertas", "CargadorSalas", "Reflejos",
            "Espejo_Vidrio", "Terror", "Apagon", "TutorialInicial", "ElectricalPanel_Substation",
            "ExitGate_Porton", "ExitWinTrigger", "JammedLocker_Spawner_OBSOLETE", RootName,
            // Restos de Docencia 4 que quedaban en medio del salón
            "Pasillo_Gameplay", "Pickup_Battery", "Pickup_Distractor",
            "LevelComplete_L01", "SealedLockerDirector",
        };
        foreach (GameObject r in s.GetRootGameObjects().ToList())
            if (destruir.Contains(r.name))
                Object.DestroyImmediate(r);

        string[] apagar =
        {
            "LevelBlockout_Dev", "Ground", "Enemy_Espectro", "EnemyWaypoints", "EnemyNavLinks",
            "Pickup_Key_Aula", "NoiseEar_Debug",
        };
        foreach (string n in apagar)
        {
            GameObject go = Buscar(s, n);
            if (go != null) go.SetActive(false);
        }
    }

    // ---------------------------------------------------------------- materiales
    static Mats CrearMateriales()
    {
        AsegurarCarpeta(MatDir);

        var mats = new Mats
        {
            // Cascarón: reutiliza las texturas que ya usa Docencia 4
            piso      = MatTextura("Mat_Aud_Piso", "BK_Floor", 0.35f, Ancho / 4f, Largo / 4f),
            muroAncho = MatTextura("Mat_Aud_MuroAncho", "BK_Wall", 0.18f, Ancho / 4f, Alto / 4f),
            muroLargo = MatTextura("Mat_Aud_MuroLargo", "BK_Wall", 0.18f, Largo / 4f, Alto / 4f),
            techo     = MatTextura("Mat_Aud_Techo", "BK_Ceil", 0.22f, Ancho / 4f, Largo / 4f),

            // Cancha: madera procedural + líneas crema
            cancha = MatCanchaMadera(),
            linea  = MatSolido("Mat_Aud_Linea", new Color(0.93f, 0.91f, 0.84f), 0.30f),
            tablero = MatSolido("Mat_Aud_Tablero", new Color(0.94f, 0.94f, 0.92f), 0.40f),
            aro = MatSolido("Mat_Aud_Aro", new Color(0.86f, 0.28f, 0.06f), 0.45f, true),

            // Gradas: la misma textura que las gradas de las aulas (BK_Grada).
            // El tiling lo pone la malla por cara (1 m de huella = 1/2.6 de textura).
            grada = MatTextura("Mat_Aud_Grada", "BK_Grada", 0.30f, 1f, 1f),
            puerta = MatSolido("Mat_Aud_PuertaSalida", new Color(0.20f, 0.19f, 0.17f), 0.35f),

            // Corredor: mismas texturas, pero con el tiling en la malla (CajaTex)
            corPiso = MatTextura("Mat_Aud_CorPiso", "BK_Floor", 0.30f, 1f, 1f),
            corMuro = MatTextura("Mat_Aud_CorMuro", "BK_Wall", 0.18f, 1f, 1f),
            corTecho = MatTextura("Mat_Aud_CorTecho", "BK_Ceil", 0.22f, 1f, 1f),

            // Cristal de las puertas de las salidas
            cristal = MatCristal(),

            // Pantalla del auditorio pequeño
            pantalla = MatSolido("Mat_Aud_Pantalla", new Color(0.05f, 0.05f, 0.06f), 0.15f),

            // Manchas de sangre (textura que ya existe del monstruo)
            sangre = MatSangre(),

            // Pieza de la misión (verde apagado, no deslumbra)
            mision = MatMision(),
        };

        // La lámpara que ya existe en las aulas (si no está, una blanca mate)
        mats.lampara = AssetDatabase.LoadAssetAtPath<Material>(Arte + "Materials/AulasUTEZ/Mat_Aula_LampOn.mat");
        if (mats.lampara == null)
            mats.lampara = MatTextura("Mat_Aud_Lampara", "BK_Ceil", 0.5f, 1f, 1f);

        return mats;
    }

    static Material MatTextura(string nombre, string texBase, float smooth, float tilingX, float tilingY)
    {
        Material m = MaterialNuevo(nombre);

        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", 0f);
        m.enableInstancing = true;

        var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{texBase}_BaseColor.png");
        if (baseTex != null)
        {
            m.SetTexture("_BaseMap", baseTex);
            m.SetTextureScale("_BaseMap", new Vector2(tilingX, tilingY));
        }

        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{texBase}_Normal.png");
        if (normal != null)
        {
            m.SetTexture("_BumpMap", normal);
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_BumpScale", 1f);
        }

        AplicarDeterioro(m, 0.55f, Semilla(nombre));
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MatCanchaMadera()
    {
        Material m = MaterialNuevo("Mat_Aud_CanchaMadera");
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0.52f);
        m.SetFloat("_Metallic", 0f);
        m.enableInstancing = true;

        Texture2D madera = TexturaMadera();
        if (madera != null)
        {
            // La textura representa 4 × 4 m; el UV del mundo la repite (CajaTex)
            m.SetTexture("_BaseMap", madera);
            m.SetTextureScale("_BaseMap", new Vector2(1f, 1f));
        }

        AplicarDeterioro(m, 0.30f, 11f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MatSolido(string nombre, Color color, float smooth, bool unlit = false)
    {
        Material m = MaterialNuevo(nombre, unlit);
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", 0f);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Cristal transparente para las puertas de las salidas.</summary>
    static Material MatCristal()
    {
        Material m = MaterialNuevo("Mat_Aud_Cristal");
        m.SetColor("_BaseColor", new Color(0.62f, 0.82f, 0.86f, 0.24f));
        m.SetFloat("_Metallic", 0.05f);
        m.SetFloat("_Smoothness", 0.92f);
        m.SetFloat("_Surface", 1f);                                   // transparente
        m.SetFloat("_Blend", 0f);
        // (2026-11-28) como lo deja URP al validar (alfa que conserva el especular)
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MatSangre()
    {
        Material m = MaterialNuevo("Mat_Aud_Sangre");
        m.SetColor("_BaseColor", new Color(0.38f, 0.02f, 0.015f, 1f));
        m.SetFloat("_Smoothness", 0.30f);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);   // (2026-11-28) ver MatCristal
        m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Arte + "Textures/Personajes/Mancha_Sangre.png"));
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Material apagado de las piezas de la misión (verde con poca emisión).</summary>
    static Material MatMision()
    {
        Material m = MaterialNuevo("Mat_Aud_Mision");
        m.SetColor("_BaseColor", new Color(0.06f, 0.10f, 0.07f));
        m.SetFloat("_Smoothness", 0.40f);
        m.SetFloat("_Metallic", 0.15f);
        m.SetColor("_EmissionColor", new Color(0.10f, 0.55f, 0.25f) * 0.55f);
        m.EnableKeyword("_EMISSION");
        // (2026-11-28) sin esto la marca "emisión negra" hace que URP apague _EMISSION al reimportar
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Pone el shader de deterioro del juego (mugre, pintura caída, humedad, óxido).</summary>
    static void AplicarDeterioro(Material m, float mugre, float semilla)
    {
        Shader sh = Shader.Find("TurnoNocturno/Deterioro");
        if (sh == null)
        {
            Debug.LogWarning("[AuditorioUTEZ] Falta el shader TurnoNocturno/Deterioro.");
            return;
        }

        m.shader = sh;
        m.SetTexture("_DescascaradoTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Arte + "Terror/Textures/T_Terror_Descascarado.png"));
        m.SetTexture("_MugreTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Arte + "Terror/Textures/T_Terror_Mugre.png"));
        m.SetFloat("_Escala", 4f);
        m.SetFloat("_Local", 0f);
        m.SetFloat("_Semilla", semilla);
        m.SetFloat("_Envejecido", 0.55f);
        m.SetFloat("_Pelado", mugre > 0.4f ? 0.18f : 0.08f);
        m.SetFloat("_PeladoAbajo", 0.50f);
        m.SetColor("_ColorSustrato", new Color(0.47f, 0.46f, 0.43f));
        m.SetFloat("_Grietas", 0.35f);
        m.SetFloat("_Relieve", 1f);
        m.SetFloat("_Mugre", mugre);
        m.SetColor("_ColorMugre", new Color(0.60f, 0.52f, 0.42f));
        m.SetFloat("_Escurrido", 0.25f);
        m.SetFloat("_Agua", 0.30f);
        m.SetColor("_ColorAgua", new Color(0.72f, 0.58f, 0.38f));
        m.SetFloat("_Humedad", 0.45f);
        m.SetFloat("_Polvo", 0.30f);
        m.SetColor("_ColorPolvo", new Color(0.52f, 0.50f, 0.46f));
        m.SetFloat("_Oxido", 0.15f);
        m.SetColor("_ColorOxido", new Color(0.42f, 0.20f, 0.08f));
        m.SetFloat("_Protege", 1f);
        m.SetFloat("_EmisionSucia", 0.35f);
        EditorUtility.SetDirty(m);
    }

    static float Semilla(string texto)
    {
        int h = 17;
        foreach (char c in texto)
            h = h * 31 + c;
        return Mathf.Abs(h % 97);
    }

    static Material MaterialNuevo(string nombre, bool unlit = false)
    {
        string path = $"{MatDir}/{nombre}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Shader shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            m = new Material(shader) { name = nombre };
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }

    // ---------------------------------------------------------------- textura de madera
    static Texture2D TexturaMadera()
    {
        string dir = Arte + "Textures/AuditorioUTEZ";
        AsegurarCarpeta(dir);
        string path = dir + "/T_Aud_CanchaMadera.png";

        var existente = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existente != null)
            return existente;

        const int lado = 512;
        var tex = new Texture2D(lado, lado, TextureFormat.RGBA32, true);
        var px = new Color[lado * lado];

        Color baseCol = new Color(0.68f, 0.49f, 0.29f);
        const int tablas = 16;                 // 16 tablas por tile de 4 m → ~25 cm cada una
        int altoTabla = lado / tablas;
        var rnd = new System.Random(7);

        for (int y = 0; y < lado; y++)
        {
            int tabla = y / altoTabla;
            float tono = 0.90f + 0.14f * (float)rnd.NextDouble();   // cada tabla un poco distinta
            bool junta = (y % altoTabla) == 0;

            for (int x = 0; x < lado; x++)
            {
                float veta = Mathf.PerlinNoise(x * 0.010f, y * 0.30f) * 0.16f
                           + Mathf.PerlinNoise(x * 0.060f, y * 0.90f) * 0.05f;
                float c = tono * (0.86f + veta);
                if (junta) c *= 0.45f;          // línea oscura entre tablas
                Color col = baseCol * c;
                col.a = 1f;
                px[y * lado + x] = col;
            }
        }

        tex.SetPixels(px);
        tex.Apply(true);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        if (AssetImporter.GetAtPath(path) is TextureImporter imp)
        {
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.maxTextureSize = 1024;
            imp.anisoLevel = 8;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ---------------------------------------------------------------- el cascarón
    static GameObject ConstruirCascaron(Scene s, Mats mats)
    {
        var root = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(root, s);

        var contenedor = new GameObject("Cascaron").transform;
        contenedor.SetParent(root.transform, false);

        float mitadLargo = Largo * 0.5f;
        float mitadAncho = Ancho * 0.5f;

        // Piso (la cara de arriba queda exactamente en y = 0)
        CajaTex(contenedor, "Piso",
            new Vector3(0f, -Grosor * 0.5f, 0f),
            new Vector3(Ancho, Grosor, Largo), mats.corPiso, 4f);

        // Techo (la cara de abajo queda en y = Alto)
        CajaTex(contenedor, "Techo",
            new Vector3(0f, Alto + Grosor * 0.5f, 0f),
            new Vector3(Ancho, Grosor, Largo), mats.corTecho, 4f);

        // Muros: los extremos son de 35 m y los laterales de 28 m
        CajaTex(contenedor, "Muro_Sur",
            new Vector3(0f, Alto * 0.5f, -mitadLargo - Grosor * 0.5f),
            new Vector3(Ancho + Grosor * 2f, Alto, Grosor), mats.corMuro, 4f);

        CajaTex(contenedor, "Muro_Norte",
            new Vector3(0f, Alto * 0.5f, mitadLargo + Grosor * 0.5f),
            new Vector3(Ancho + Grosor * 2f, Alto, Grosor), mats.corMuro, 4f);

        // El muro oeste lleva los 2 huecos de las salidas (se alinean con las gradas)
        MuroOesteConSalidas(contenedor, mats);

        CajaTex(contenedor, "Muro_Este",
            new Vector3(mitadAncho + Grosor * 0.5f, Alto * 0.5f, 0f),
            new Vector3(Grosor, Alto, Largo), mats.corMuro, 4f);

        return root;
    }

    /// <summary>Muro oeste partido: 3 tramos de muro y un dintel sobre cada salida.</summary>
    static void MuroOesteConSalidas(Transform padre, Mats mats)
    {
        float x = -Ancho * 0.5f - Grosor * 0.5f;
        TramosGradas(out (float a, float b)[] tramos, out float[] centros);

        for (int i = 0; i < tramos.Length; i++)
        {
            var (a, b) = tramos[i];
            CajaTex(padre, $"Muro_Oeste_{i + 1}",
                new Vector3(x, Alto * 0.5f, (a + b) * 0.5f),
                new Vector3(Grosor, Alto, b - a), mats.corMuro, 4f);
        }

        foreach (float z in centros)
        {
            CajaTex(padre, "Muro_Oeste_Dintel",
                new Vector3(x, (AltoSalida + Alto) * 0.5f, z),
                new Vector3(Grosor, Alto - AltoSalida, GradasHueco), mats.corMuro, 4f);
        }
    }

    // ---------------------------------------------------------------- la cancha
    static void ConstruirCancha(Scene s, Mats mats)
    {
        GameObject root = Buscar(s, RootName);
        if (root == null)
        {
            Debug.LogWarning($"[AuditorioUTEZ] No encuentro '{RootName}'. La cancha se crea igual, sin padre.");
            root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, s);
        }

        Transform anterior = root.transform.Find(CanchaName);
        if (anterior != null)
            Object.DestroyImmediate(anterior.gameObject);

        var cancha = new GameObject(CanchaName).transform;
        cancha.SetParent(root.transform, false);

        // Piso de la cancha: 4 cm por encima del piso del salón, para que se lea como duela
        CajaTex(cancha, "Piso_Cancha",
            new Vector3(0f, 0.02f, 0f),
            new Vector3(CanchaAncho, 0.04f, CanchaLargo), mats.cancha, 4f);

        // Líneas: una sola malla (mucho más barato que 200 cubos)
        var lineas = new GameObject("Lineas_Cancha");
        lineas.transform.SetParent(cancha, false);
        lineas.transform.localPosition = new Vector3(0f, 0.045f, 0f);

        var filtro = lineas.AddComponent<MeshFilter>();
        var render = lineas.AddComponent<MeshRenderer>();
        render.sharedMaterial = mats.linea;
        render.shadowCastingMode = ShadowCastingMode.Off;
        render.receiveShadows = false;
        filtro.sharedMesh = MallaLineasCancha();

        // Los dos tableros con aro
        ConstruirAro(cancha, -1f, mats);
        ConstruirAro(cancha, +1f, mats);
    }

    /// <summary>Líneas de la cancha FIBA en una sola malla (plano XZ, y = 0).</summary>
    static Mesh MallaLineasCancha()
    {
        var v = new List<Vector3>();
        var t = new List<int>();

        float ml = CanchaLargo * 0.5f;   // 14
        float ma = CanchaAncho * 0.5f;   // 7.5
        float l = LineaAncho;

        // Las líneas de fondo quedan 2.5 cm adentro para no meterse en la pared
        float mlFondo = ml - l * 0.5f;

        // Perímetro
        Seg(v, t, new Vector2(-ma, -mlFondo), new Vector2(ma, -mlFondo), l);
        Seg(v, t, new Vector2(ma, -mlFondo), new Vector2(ma, mlFondo), l);
        Seg(v, t, new Vector2(ma, mlFondo), new Vector2(-ma, mlFondo), l);
        Seg(v, t, new Vector2(-ma, mlFondo), new Vector2(-ma, -mlFondo), l);

        // Medio campo y círculo central
        Seg(v, t, new Vector2(-ma, 0f), new Vector2(ma, 0f), l);
        Circulo(v, t, Vector2.zero, 1.8f, 48, l);

        // Las dos mitades (s = -1 sur, s = +1 norte)
        foreach (float s in new[] { -1f, 1f })
        {
            float baseZ = s * mlFondo;            // línea de fondo (2.5 cm adentro)
            float aroZ = s * 12.425f;             // centro del aro (1.575 m desde la fondo)
            float tiroZ = s * 8.2f;               // línea de tiro libre (5.8 m desde la fondo)

            // Zona (key): 4.9 m de ancho y 5.8 m de fondo
            Seg(v, t, new Vector2(-2.45f, baseZ), new Vector2(-2.45f, tiroZ), l);
            Seg(v, t, new Vector2(2.45f, baseZ), new Vector2(2.45f, tiroZ), l);
            Seg(v, t, new Vector2(-2.45f, tiroZ), new Vector2(2.45f, tiroZ), l);

            // Círculo de tiro libre (1.8 m)
            Circulo(v, t, new Vector2(0f, tiroZ), 1.8f, 40, l);

            // Semicírculo de falta (1.25 m), del lado de la cancha
            float desde = s < 0 ? -90f : 90f;
            float hasta = s < 0 ? 90f : 270f;
            Arco(v, t, new Vector2(0f, aroZ), 1.25f, desde, hasta, 20, l);

            // Triple: 6.75 m de radio y los tramos rectos a 0.9 m de la banda
            Arco(v, t, new Vector2(0f, aroZ), 6.75f,
                s < 0 ? -77.92f : 102.08f,
                s < 0 ? 77.92f : 257.92f, 56, l);

            float esquinaZ = s * 11.01f;
            Seg(v, t, new Vector2(-6.6f, baseZ), new Vector2(-6.6f, esquinaZ), l);
            Seg(v, t, new Vector2(6.6f, baseZ), new Vector2(6.6f, esquinaZ), l);
        }

        var malla = new Mesh { name = "Lineas_Cancha" };
        malla.SetVertices(v);
        malla.SetTriangles(t, 0);
        malla.normals = Enumerable.Repeat(Vector3.up, v.Count).ToArray();
        malla.RecalculateBounds();
        return malla;
    }

    static void Seg(List<Vector3> v, List<int> t, Vector2 a, Vector2 b, float ancho)
    {
        Vector2 d = (b - a).normalized;
        Vector2 n = new Vector2(-d.y, d.x) * (ancho * 0.5f);

        int i = v.Count;
        v.Add(new Vector3(a.x - n.x, 0f, a.y - n.y));
        v.Add(new Vector3(a.x + n.x, 0f, a.y + n.y));
        v.Add(new Vector3(b.x + n.x, 0f, b.y + n.y));
        v.Add(new Vector3(b.x - n.x, 0f, b.y - n.y));

        // Doble cara: así se ve desde arriba y desde abajo, sin pelear con el culling
        t.Add(i); t.Add(i + 1); t.Add(i + 2);
        t.Add(i); t.Add(i + 2); t.Add(i + 3);
        t.Add(i); t.Add(i + 2); t.Add(i + 1);
        t.Add(i); t.Add(i + 3); t.Add(i + 2);
    }

    static void Arco(List<Vector3> v, List<int> t, Vector2 centro, float radio,
        float desdeGrados, float hastaGrados, int segmentos, float ancho)
    {
        for (int i = 0; i < segmentos; i++)
        {
            float a0 = Mathf.Lerp(desdeGrados, hastaGrados, i / (float)segmentos) * Mathf.Deg2Rad;
            float a1 = Mathf.Lerp(desdeGrados, hastaGrados, (i + 1) / (float)segmentos) * Mathf.Deg2Rad;

            Vector2 p0 = centro + new Vector2(Mathf.Sin(a0), Mathf.Cos(a0)) * radio;
            Vector2 p1 = centro + new Vector2(Mathf.Sin(a1), Mathf.Cos(a1)) * radio;
            Seg(v, t, p0, p1, ancho);
        }
    }

    static void Circulo(List<Vector3> v, List<int> t, Vector2 centro, float radio, int segmentos, float ancho)
        => Arco(v, t, centro, radio, 0f, 360f, segmentos, ancho);

    static void ConstruirAro(Transform cancha, float lado, Mats mats)
    {
        float zFondo = lado * 14f;          // línea de fondo (pared)
        float zTablero = lado * 12.8f;      // 1.2 m adentro
        float zAro = lado * 12.425f;        // 1.575 m adentro

        // Tablero (1.8 × 1.05), montado en la pared para no invadir la cancha
        Caja(cancha, "Tablero",
            new Vector3(0f, TableroAltura, zTablero),
            new Vector3(1.8f, 1.05f, 0.06f), mats.tablero);

        // Brazo que lo sostiene desde la pared
        Caja(cancha, "Soporte_Tablero",
            new Vector3(0f, TableroAltura + 0.52f, (zFondo + zTablero) * 0.5f),
            new Vector3(0.14f, 0.12f, Mathf.Abs(zFondo - zTablero)), mats.tablero);

        // Unión del tablero con el aro
        Caja(cancha, "Union_Aro",
            new Vector3(0f, AroAltura, (zTablero + zAro) * 0.5f),
            new Vector3(0.12f, 0.05f, Mathf.Abs(zTablero - zAro)), mats.aro);

        // Aro: circunferencia de 0.45 m de diámetro con LineRenderer
        var aro = new GameObject("Aro");
        aro.transform.SetParent(cancha, false);
        aro.transform.localPosition = new Vector3(0f, AroAltura, zAro);

        var linea = aro.AddComponent<LineRenderer>();
        linea.useWorldSpace = false;
        linea.loop = true;
        linea.widthMultiplier = 0.045f;
        linea.positionCount = 32;
        linea.sharedMaterial = mats.aro;
        linea.shadowCastingMode = ShadowCastingMode.Off;
        linea.receiveShadows = false;

        for (int i = 0; i < 32; i++)
        {
            float a = i / 32f * Mathf.PI * 2f;
            linea.SetPosition(i, new Vector3(Mathf.Sin(a) * 0.225f, 0f, Mathf.Cos(a) * 0.225f));
        }
    }

    // ---------------------------------------------------------------- las gradas
    /// <summary>Reparte los 28 m en 3 tramos iguales separados por 2 huecos de salida.</summary>
    static void TramosGradas(out (float a, float b)[] tramos, out float[] centros)
    {
        float tramo = (Largo - 2f * GradasHueco) / 3f;   // 7.73
        tramos = new (float a, float b)[3];
        centros = new float[2];

        float z = -Largo * 0.5f;
        for (int i = 0; i < 3; i++)
        {
            tramos[i] = (z, z + tramo);
            z += tramo;
            if (i < 2)
            {
                centros[i] = z + GradasHueco * 0.5f;
                z += GradasHueco;
            }
        }
    }

    static void ConstruirGradas(Scene s, Mats mats)
    {
        GameObject root = Buscar(s, RootName);
        if (root == null)
        {
            root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, s);
        }

        Transform anterior = root.transform.Find("Gradas");
        if (anterior != null)
            Object.DestroyImmediate(anterior.gameObject);

        var gradas = new GameObject("Gradas").transform;
        gradas.SetParent(root.transform, false);

        float bordeCancha = -CanchaAncho * 0.5f;   // arrancan donde termina la cancha
        TramosGradas(out (float a, float b)[] tramos, out float[] centros);

        for (int i = 0; i < GradasFilas; i++)
        {
            float x1 = bordeCancha - i * GradasHuella;
            float x0 = x1 - GradasHuella;
            float cx = (x0 + x1) * 0.5f;
            float alto = (i + 1) * GradasPeralte;

            // escaleras · SALIDA · escaleras · SALIDA · escaleras
            for (int k = 0; k < tramos.Length; k++)
            {
                var (a, b) = tramos[k];
                CajaTex(gradas, $"Fila_{i + 1:00}_Tramo{k + 1}",
                    new Vector3(cx, alto * 0.5f, (a + b) * 0.5f),
                    new Vector3(GradasHuella, alto, b - a), mats.grada);
            }

            // Las filas de arriba pasan POR ENCIMA de las 2 salidas
            if (i >= GradasTunel)
            {
                float baseTunel = GradasTunel * GradasPeralte;
                for (int k = 0; k < centros.Length; k++)
                {
                    CajaTex(gradas, $"Fila_{i + 1:00}_Puente{k + 1}",
                        new Vector3(cx, (baseTunel + alto) * 0.5f, centros[k]),
                        new Vector3(GradasHuella, alto - baseTunel, GradasHueco), mats.grada);
                }
            }
        }

        MarcarSalidas(gradas, mats, centros);
    }

    /// <summary>Marcos y rótulos de las 2 salidas (los huecos van en el muro oeste).</summary>
    static void MarcarSalidas(Transform gradas, Mats mats, float[] centros)
    {
        float xMuro = -Ancho * 0.5f;   // cara interior del muro oeste

        for (int k = 0; k < centros.Length; k++)
        {
            float z = centros[k];

            // Marco pegado a la cara interior del muro
            CajaTex(gradas, $"Salida_{k + 1}_Dintel",
                new Vector3(xMuro + 0.04f, 2.34f, z),
                new Vector3(0.10f, 0.12f, GradasHueco + 0.16f), mats.linea, 1.2f);

            CajaTex(gradas, $"Salida_{k + 1}_JambaSur",
                new Vector3(xMuro + 0.04f, AltoSalida * 0.5f, z - GradasHueco * 0.5f - 0.04f),
                new Vector3(0.10f, AltoSalida, 0.08f), mats.linea, 1.2f);

            CajaTex(gradas, $"Salida_{k + 1}_JambaNorte",
                new Vector3(xMuro + 0.04f, AltoSalida * 0.5f, z + GradasHueco * 0.5f + 0.04f),
                new Vector3(0.10f, AltoSalida, 0.08f), mats.linea, 1.2f);

            // Rótulo dentro del hueco, mirando a la cancha
            var rotulo = new GameObject($"Rotulo_Salida_{k + 1}").AddComponent<TextMesh>();
            rotulo.transform.SetParent(gradas, false);
            rotulo.transform.position = new Vector3(xMuro + 0.10f, 1.85f, z);
            rotulo.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            rotulo.text = "SALIDA";
            rotulo.anchor = TextAnchor.MiddleCenter;
            rotulo.alignment = TextAlignment.Center;
            rotulo.characterSize = 0.07f;
            rotulo.fontSize = 64;
            rotulo.color = new Color(0.55f, 1f, 0.62f);
        }
    }

    // ---------------------------------------------------------------- el corredor de afuera
    static void ConstruirCorredor(Scene s, Mats mats)
    {
        GameObject root = Buscar(s, RootName);
        if (root == null)
        {
            root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, s);
        }

        Transform anterior = root.transform.Find("Corredor_Exterior");
        if (anterior != null)
            Object.DestroyImmediate(anterior.gameObject);

        var cor = new GameObject("Corredor_Exterior").transform;
        cor.SetParent(root.transform, false);

        float xEste = -Ancho * 0.5f - Grosor;        // cara exterior del muro oeste (-17.8)
        float xOeste = xEste - CorredorAncho;        // -21.8
        float cx = (xEste + xOeste) * 0.5f;
        float mitad = Largo * 0.5f;

        // Piso, techo y los 3 muros (el cuarto lado es el muro oeste del auditorio).
        // El piso se mete 0.3 m bajo el muro para que no quede un escalón en las salidas.
        float xPisoEste = -Ancho * 0.5f;                        // -17.5 (cara interior)
        CajaTex(cor, "Piso",
            new Vector3((xOeste + xPisoEste) * 0.5f, -Grosor * 0.5f, 0f),
            new Vector3(CorredorAncho + Grosor, Grosor, Largo), mats.corPiso, 4f);

        CajaTex(cor, "Techo",
            new Vector3(cx, CorredorAlto + Grosor * 0.5f, 0f),
            new Vector3(CorredorAncho, Grosor, Largo), mats.corTecho, 4f);

        // Muro oeste: sólido en el baño y la oficina, de cristal en el pasillo central
        TramosGradas(out (float a, float b)[] tramos, out _);
        float zSur = tramos[0].b;
        float zNorte = tramos[2].a;

        CajaTex(cor, "Muro_Oeste_Sur",
            new Vector3(xOeste - Grosor * 0.5f, CorredorAlto * 0.5f, (zSur - mitad) * 0.5f),
            new Vector3(Grosor, CorredorAlto, zSur + mitad), mats.corMuro, 4f);

        CajaTex(cor, "Muro_Oeste_Norte",
            new Vector3(xOeste - Grosor * 0.5f, CorredorAlto * 0.5f, (zNorte + mitad) * 0.5f),
            new Vector3(Grosor, CorredorAlto, mitad - zNorte), mats.corMuro, 4f);

        Ventanal(cor, zSur, zNorte, mats);

        CajaTex(cor, "Muro_Sur",
            new Vector3(cx, CorredorAlto * 0.5f, -mitad - Grosor * 0.5f),
            new Vector3(CorredorAncho, CorredorAlto, Grosor), mats.corMuro, 4f);

        CajaTex(cor, "Muro_Norte",
            new Vector3(cx, CorredorAlto * 0.5f, mitad + Grosor * 0.5f),
            new Vector3(CorredorAncho, CorredorAlto, Grosor), mats.corMuro, 4f);

        // Cuatro lámparas a lo largo del corredor
        for (int k = 0; k < 4; k++)
        {
            var go = new GameObject($"Lampara_{k + 1}");
            go.transform.SetParent(cor, false);
            go.transform.position = new Vector3(cx, CorredorAlto - 0.55f, -10.5f + k * 7f);

            var luz = go.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = new Color(1f, 0.93f, 0.80f);
            luz.intensity = 2.0f;
            luz.range = 10f;
            luz.shadows = LightShadows.Soft;
        }

        ConstruirInteriorCorredor(cor, mats);
    }

    // ---------------------------------------------------------------- auditorio pequeño (lado este)
    static void ConstruirAuditorioPequeno(Scene s, Mats mats)
    {
        GameObject root = Buscar(s, RootName);
        if (root == null)
        {
            root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, s);
        }

        Transform anterior = root.transform.Find("Auditorio_Pequeno");
        if (anterior != null)
            Object.DestroyImmediate(anterior.gameObject);

        var aud = new GameObject("Auditorio_Pequeno").transform;
        aud.SetParent(root.transform, false);

        float xMuroEste = Ancho * 0.5f;          // 17.5
        float xOesteEsc = CanchaAncho * 0.5f;    // 7.5 (borde de la cancha)

        // ----- el auditorio ocupa TODO el espacio entre las 2 puertas -----
        // Escalón de entrada (0.22) y plataforma (0.45), de la cancha al muro
        CajaTex(aud, "Escalon_Escenario",
            new Vector3(xOesteEsc + 0.30f, 0.11f, 0f),
            new Vector3(0.60f, 0.22f, EscenarioAncho), mats.cancha, 4f);

        CajaTex(aud, "Escenario",
            new Vector3((xOesteEsc + 0.60f + xMuroEste) * 0.5f, EscenarioAlto * 0.5f, 0f),
            new Vector3(EscenarioFondo - 0.60f, EscenarioAlto, EscenarioAncho), mats.cancha, 4f);

        // Pantalla sobre el escenario
        CajaTex(aud, "Pantalla",
            new Vector3(xMuroEste - 0.08f, 2.55f, 0f),
            new Vector3(0.06f, 2.20f, 6.00f), mats.pantalla, 2f);

        CajaTex(aud, "Pantalla_MarcoSup",
            new Vector3(xMuroEste - 0.10f, 3.68f, 0f),
            new Vector3(0.10f, 0.10f, 6.20f), mats.linea, 1f);

        CajaTex(aud, "Pantalla_MarcoInf",
            new Vector3(xMuroEste - 0.10f, 1.42f, 0f),
            new Vector3(0.10f, 0.10f, 6.20f), mats.linea, 1f);

        // Atril: reutiliza el mostrador de las aulas
        ColocarPrefab(aud, "Mostrador", new Vector3(xMuroEste - 1.05f, EscenarioAlto, 0f), 180f);

        // ----- 2 puertas grandes de cristal, pegadas a las esquinas del muro este -----
        for (int k = 0; k < 2; k++)
        {
            float signo = k == 0 ? -1f : 1f;
            float z = signo * (Largo * 0.5f - PuertaGrandeAncho * 0.5f);   // ±12.5

            CajaTex(aud, $"PuertaGrande_Cristal_{k + 1}",
                new Vector3(xMuroEste - 0.05f, PuertaGrandeAlto * 0.5f, z),
                new Vector3(0.03f, PuertaGrandeAlto - 0.14f, PuertaGrandeAncho - 0.14f), mats.cristal, 1.5f);

            CajaTex(aud, $"PuertaGrande_Dintel_{k + 1}",
                new Vector3(xMuroEste - 0.07f, PuertaGrandeAlto + 0.09f, z),
                new Vector3(0.16f, 0.18f, PuertaGrandeAncho + 0.30f), mats.linea, 1.2f);

            CajaTex(aud, $"PuertaGrande_JambaA_{k + 1}",
                new Vector3(xMuroEste - 0.07f, PuertaGrandeAlto * 0.5f, z - PuertaGrandeAncho * 0.5f - 0.07f),
                new Vector3(0.16f, PuertaGrandeAlto, 0.14f), mats.linea, 1.2f);

            CajaTex(aud, $"PuertaGrande_JambaB_{k + 1}",
                new Vector3(xMuroEste - 0.07f, PuertaGrandeAlto * 0.5f, z + PuertaGrandeAncho * 0.5f + 0.07f),
                new Vector3(0.16f, PuertaGrandeAlto, 0.14f), mats.linea, 1.2f);

            // Montante central: se lee como puerta doble
            CajaTex(aud, $"PuertaGrande_Montante_{k + 1}",
                new Vector3(xMuroEste - 0.07f, PuertaGrandeAlto * 0.5f, z),
                new Vector3(0.16f, PuertaGrandeAlto, 0.08f), mats.linea, 1.2f);
        }

        // ----- techo del auditorio (como una cueva) y columnas -----
        float xOesteAud = xOesteEsc;                  // 7.5
        float xEsteAud = xMuroEste;                   // 17.5
        float zSur = -EscenarioAncho * 0.5f;          // -11
        float zNorte = EscenarioAncho * 0.5f;         // 11
        float altoTecho = 4.5f;

        CajaTex(aud, "Techo_Auditorio",
            new Vector3((xOesteAud + xEsteAud) * 0.5f, altoTecho, 0f),
            new Vector3(xEsteAud - xOesteAud, 0.20f, zNorte - zSur), mats.corTecho, 4f);

        foreach (float z in new[] { -8f, -2.7f, 2.7f, 8f })
            CajaTex(aud, "Columna",
                new Vector3(xOesteAud + 0.90f, (EscenarioAlto + altoTecho - 0.1f) * 0.5f, z),
                new Vector3(0.30f, altoTecho - 0.1f - EscenarioAlto, 0.30f), mats.corMuro, 4f);

        // ----- 2 cuartos en los laterales, dentro de la plataforma -----
        CuartoAuditorio(aud, -1f, mats);
        CuartoAuditorio(aud, 1f, mats);

        // Luces dentro del auditorio techado
        foreach (float z in new[] { -2.5f, 2.5f })
        {
            var go = new GameObject("Luz_Auditorio");
            go.transform.SetParent(aud, false);
            go.transform.position = new Vector3((xOesteEsc + xMuroEste) * 0.5f, 3.9f, z);

            var luz = go.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = new Color(1f, 0.95f, 0.86f);
            luz.intensity = 2.2f;
            luz.range = 10f;
            luz.shadows = LightShadows.Soft;
        }
    }

    /// <summary>Cuartito lateral del auditorio (4.3 × 4.2 m), con puerta al área central.</summary>
    static void CuartoAuditorio(Transform padre, float signo, Mats mats)
    {
        float xEste = Ancho * 0.5f;                 // 17.5 (muro del salón)
        float xOeste = xEste - 4.3f;                // 13.2
        float zEntrada = signo * 6.4f;              // lado del auditorio
        float zFondo = signo * 10.6f;               // lado de la esquina
        float yBase = EscenarioAlto;                // 0.45 (plataforma)
        const float alto = 2.6f;
        const float grosor = 0.15f;
        const float altoPuerta = 2.1f;
        const float anchoPuerta = 1.1f;

        float z0 = Mathf.Min(zEntrada, zFondo);
        float z1 = Mathf.Max(zEntrada, zFondo);
        float zMedio = (z0 + z1) * 0.5f;
        float zCentro = (zEntrada + zFondo) * 0.5f;

        // Pared oeste, con hueco de puerta al centro
        float aFin = zMedio - anchoPuerta * 0.5f;
        float bIni = zMedio + anchoPuerta * 0.5f;

        CajaTex(padre, "Cuarto_Oeste_A",
            new Vector3(xOeste, yBase + alto * 0.5f, (z0 + aFin) * 0.5f),
            new Vector3(grosor, alto, aFin - z0), mats.corMuro, 4f);

        CajaTex(padre, "Cuarto_Oeste_B",
            new Vector3(xOeste, yBase + alto * 0.5f, (bIni + z1) * 0.5f),
            new Vector3(grosor, alto, z1 - bIni), mats.corMuro, 4f);

        CajaTex(padre, "Cuarto_Dintel",
            new Vector3(xOeste, yBase + (altoPuerta + alto) * 0.5f, zMedio),
            new Vector3(grosor, alto - altoPuerta, anchoPuerta), mats.corMuro, 4f);

        // Paredes de entrada y de fondo
        CajaTex(padre, "Cuarto_Entrada",
            new Vector3((xOeste + xEste) * 0.5f, yBase + alto * 0.5f, zEntrada),
            new Vector3(xEste - xOeste, alto, grosor), mats.corMuro, 4f);

        CajaTex(padre, "Cuarto_Fondo",
            new Vector3((xOeste + xEste) * 0.5f, yBase + alto * 0.5f, zFondo),
            new Vector3(xEste - xOeste, alto, grosor), mats.corMuro, 4f);

        // Techo del cuarto
        CajaTex(padre, "Cuarto_Techo",
            new Vector3((xOeste + xEste) * 0.5f, yBase + alto + 0.10f, zCentro),
            new Vector3(xEste - xOeste + 0.20f, 0.20f, Mathf.Abs(zFondo - zEntrada) + 0.20f), mats.corTecho, 4f);

        // ----- mini oficina -----
        float xEscritorio = xEste - 0.75f;
        GameObject mesa = ColocarPrefab(padre, "Mesa", new Vector3(xEscritorio, yBase, zCentro), -90f);
        float altoMesa = mesa != null ? BoundsDe(mesa).max.y : yBase + 0.75f;

        ColocarPrefab(padre, "PC", new Vector3(xEscritorio, altoMesa, zCentro), -90f);
        ColocarPrefab(padre, "SillaOficina", new Vector3(xEscritorio - 1.20f, yBase, zCentro), 90f);
        ColocarPrefab(padre, "Estante", new Vector3(xOeste + 1.20f, yBase, zFondo - signo * 0.45f), signo < 0 ? 0f : 180f);
        ColocarPrefab(padre, "Bote", new Vector3(xOeste + 0.90f, yBase, zEntrada - signo * 0.80f), 0f);

        // Pizarrón en la pared de la entrada, mirando al cuarto
        ColocarPrefab(padre, "Pizarron",
            new Vector3((xOeste + xEste) * 0.5f, yBase + 0.90f, zEntrada + (zFondo - zEntrada) * 0.10f),
            signo < 0 ? 180f : 0f);

        // Lámpara visible (el punto de luz ya está abajo)
        CajaTex(padre, "Lampara_Cuarto",
            new Vector3((xOeste + xEste) * 0.5f, yBase + alto - 0.10f, zCentro),
            new Vector3(0.60f, 0.08f, 0.60f), mats.lampara, 1f);

        // Luz del cuarto
        var go = new GameObject("Luz_Cuarto");
        go.transform.SetParent(padre, false);
        go.transform.position = new Vector3((xOeste + xEste) * 0.5f, yBase + alto - 0.35f, zCentro);

        var luz = go.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = new Color(1f, 0.94f, 0.82f);
        luz.intensity = 1.5f;
        luz.range = 5.5f;
        luz.shadows = LightShadows.Soft;
    }

    /// <summary>Baño al sur, oficina al norte y mesas pegadas al muro; cristal en las 2 salidas.</summary>
    static void ConstruirInteriorCorredor(Transform cor, Mats mats)
    {
        TramosGradas(out (float a, float b)[] tramos, out float[] centros);

        // Tabiques: el baño queda al sur de la primera salida y la oficina al norte de la segunda
        Tabique(cor, tramos[0].b, mats);
        Tabique(cor, tramos[2].a, mats);

        // Puertas de cristal en las salidas, abiertas hacia el corredor
        foreach (float z in centros)
            PuertaCristal(cor, z, mats);

        float xEste = -Ancho * 0.5f - Grosor;        // -17.8
        float xOeste = xEste - CorredorAncho;        // -21.8

        // ---------------- baño (sur) ----------------
        ColocarPrefab(cor, "Inodoro", new Vector3(xOeste + 0.45f, 0f, -12.6f), 90f);
        ColocarPrefab(cor, "Lavabo", new Vector3(xOeste + 0.45f, 0f, -10.9f), 90f);
        ColocarPrefab(cor, "Espejo", new Vector3(xOeste + 0.10f, 1.35f, -10.9f), 90f);
        ColocarPrefab(cor, "Bote", new Vector3(xOeste + 0.55f, 0f, -9.7f), 0f);
        ColocarPrefab(cor, "Secador", new Vector3(xOeste + 0.12f, 1.25f, -11.9f), 90f);

        // ---------------- oficina (norte) ----------------
        GameObject mesa = ColocarPrefab(cor, "Mesa", new Vector3(xOeste + 0.65f, 0f, 11.4f), 90f);
        if (mesa != null)
        {
            float altoMesa = BoundsDe(mesa).max.y;
            ColocarPrefab(cor, "PC", new Vector3(xOeste + 0.65f, altoMesa, 11.4f), 90f);
        }
        ColocarPrefab(cor, "SillaOficina", new Vector3(xOeste + 1.55f, 0f, 11.4f), -90f);
        ColocarPrefab(cor, "Estante", new Vector3(xOeste + 0.30f, 0f, 8.9f), 90f);

        // ---------------- mesas pegadas al muro del auditorio, horizontales y sin sillas ----------------
        for (int k = 0; k < 2; k++)
        {
            float z = k == 0 ? -2.4f : 2.4f;
            ColocarPrefabPegado(cor, "Mesa", new Vector3(xEste - 0.45f, 0f, z));
        }
    }

    /// <summary>Tabique del corredor con un hueco de puerta de 1.2 m.</summary>
    static void Tabique(Transform padre, float z, Mats mats)
    {
        float xEste = -Ancho * 0.5f - Grosor;   // -17.8
        float xOeste = xEste - CorredorAncho;   // -21.8
        float cx = (xEste + xOeste) * 0.5f;

        const float anchoPuerta = 1.2f;
        const float altoPuerta = 2.1f;

        float bOeste = cx - anchoPuerta * 0.5f;
        float aEste = cx + anchoPuerta * 0.5f;

        CajaTex(padre, "Tabique_Oeste",
            new Vector3((xOeste + bOeste) * 0.5f, CorredorAlto * 0.5f, z),
            new Vector3(bOeste - xOeste, CorredorAlto, 0.2f), mats.corMuro, 4f);

        CajaTex(padre, "Tabique_Este",
            new Vector3((aEste + xEste) * 0.5f, CorredorAlto * 0.5f, z),
            new Vector3(xEste - aEste, CorredorAlto, 0.2f), mats.corMuro, 4f);

        CajaTex(padre, "Tabique_Dintel",
            new Vector3(cx, (altoPuerta + CorredorAlto) * 0.5f, z),
            new Vector3(anchoPuerta, CorredorAlto - altoPuerta, 0.2f), mats.corMuro, 4f);
    }

    /// <summary>Par de hojas de cristal abiertas en un hueco de salida.</summary>
    static void PuertaCristal(Transform padre, float z, Mats mats)
    {
        float xMuro = -Ancho * 0.5f - Grosor;   // -17.8
        const float anchoHoja = 1.12f;
        const float altoHoja = 2.30f;
        const float y0 = 0.04f;

        for (int k = 0; k < 2; k++)
        {
            float zHoja = z + (k == 0 ? -GradasHueco * 0.5f : GradasHueco * 0.5f);
            float cx = xMuro - anchoHoja * 0.5f;
            float cy = y0 + altoHoja * 0.5f;

            CajaTex(padre, $"Cristal_{k + 1}",
                new Vector3(cx, cy, zHoja),
                new Vector3(anchoHoja - 0.12f, altoHoja - 0.14f, 0.02f), mats.cristal, 1.5f);

            CajaTex(padre, $"Marco_Sup_{k + 1}",
                new Vector3(cx, y0 + altoHoja - 0.03f, zHoja),
                new Vector3(anchoHoja, 0.06f, 0.06f), mats.linea, 1f);

            CajaTex(padre, $"Marco_Inf_{k + 1}",
                new Vector3(cx, y0 + 0.03f, zHoja),
                new Vector3(anchoHoja, 0.06f, 0.06f), mats.linea, 1f);

            CajaTex(padre, $"Marco_Bisagra_{k + 1}",
                new Vector3(xMuro - 0.03f, cy, zHoja),
                new Vector3(0.06f, altoHoja, 0.06f), mats.linea, 1f);

            CajaTex(padre, $"Marco_Libre_{k + 1}",
                new Vector3(xMuro - anchoHoja + 0.03f, cy, zHoja),
                new Vector3(0.06f, altoHoja, 0.06f), mats.linea, 1f);

            CajaTex(padre, $"Manija_{k + 1}",
                new Vector3(xMuro - anchoHoja + 0.16f, 1.05f, zHoja + 0.05f),
                new Vector3(0.025f, 0.26f, 0.025f), mats.puerta, 0.5f);
        }
    }

    /// <summary>Instancia un prefab de las aulas y lo apoya en el piso, centrado en el destino.</summary>
    static GameObject ColocarPrefab(Transform padre, string pieza, Vector3 destino, float yaw)
    {
        string ruta = $"{Arte}Prefabs/AulasUTEZ/{pieza}.prefab";
        GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (pf == null)
        {
            Debug.LogWarning($"[AuditorioUTEZ] No existe el prefab {ruta}");
            return null;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, padre);
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Bounds b = BoundsDe(go);
        go.transform.position += new Vector3(
            destino.x - b.center.x,
            destino.y - b.min.y,
            destino.z - b.center.z);

        return go;
    }

    static Bounds BoundsDe(GameObject go)
    {
        var renders = go.GetComponentsInChildren<Renderer>();
        if (renders.Length > 0)
        {
            Bounds b = renders[0].bounds;
            for (int i = 1; i < renders.Length; i++)
                b.Encapsulate(renders[i].bounds);
            return b;
        }

        var colliders = go.GetComponentsInChildren<Collider>();
        if (colliders.Length > 0)
        {
            Bounds b = colliders[0].bounds;
            for (int i = 1; i < colliders.Length; i++)
                b.Encapsulate(colliders[i].bounds);
            return b;
        }

        return new Bounds(go.transform.position, Vector3.zero);
    }

    /// <summary>Ventanal de cristal del pasillo central, con puerta doble entreabierta.</summary>
    static void Ventanal(Transform padre, float zA, float zB, Mats mats)
    {
        float x = -Ancho * 0.5f - Grosor - CorredorAncho;   // -21.8
        float largo = zB - zA;
        float medio = (zA + zB) * 0.5f;

        // Zócalo y remate
        CajaTex(padre, "Ventanal_Zocalo", new Vector3(x - 0.03f, 0.10f, medio),
            new Vector3(0.12f, 0.20f, largo), mats.linea, 1.2f);

        CajaTex(padre, "Ventanal_Remate", new Vector3(x - 0.03f, CorredorAlto - 0.10f, medio),
            new Vector3(0.12f, 0.20f, largo), mats.linea, 1.2f);

        const int bahias = 5;
        float ancho = largo / bahias;
        int bahiaPuerta = bahias / 2;   // 2

        for (int i = 0; i < bahias; i++)
        {
            float z0 = zA + i * ancho;
            float z1 = z0 + ancho;
            float zc = (z0 + z1) * 0.5f;

            if (i == bahiaPuerta)
            {
                PuertaDobleCristal(padre, x, zc, ancho, mats);

                // La salida del corredor queda entreabierta, sin paso (afuera todavía no hay nada)
                var bloqueo = new GameObject("Ventanal_Bloqueo");
                bloqueo.transform.SetParent(padre, false);
                bloqueo.transform.position = new Vector3(x, 1.35f, zc);
                var bc = bloqueo.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.25f, 2.7f, ancho);
            }
            else
            {
                CajaTex(padre, $"Ventanal_{i + 1}",
                    new Vector3(x, CorredorAlto * 0.5f, zc),
                    new Vector3(0.02f, CorredorAlto - 0.40f, ancho - 0.14f), mats.cristal, 1.5f);
            }

            if (i < bahias - 1)
                CajaTex(padre, $"Montante_{i + 1}",
                    new Vector3(x - 0.02f, CorredorAlto * 0.5f, z1),
                    new Vector3(0.10f, CorredorAlto, 0.08f), mats.linea, 1.2f);
        }
    }

    /// <summary>Dos hojas de cristal entreabiertas (35°) en la bahía central del ventanal.</summary>
    static void PuertaDobleCristal(Transform padre, float x, float zCentro, float ancho, Mats mats)
    {
        float anchoHoja = ancho * 0.5f - 0.06f;
        const float altoHoja = 2.60f;
        const float y0 = 0.15f;

        for (int k = 0; k < 2; k++)
        {
            float signo = k == 0 ? -1f : 1f;

            var pivote = new GameObject($"Puerta_Corredor_{k + 1}").transform;
            pivote.SetParent(padre, false);
            pivote.position = new Vector3(x, 0f, zCentro + signo * ancho * 0.5f);
            pivote.rotation = Quaternion.Euler(0f, -signo * 35f, 0f);

            float dir = -signo;                  // la hoja se abre hacia el centro de la bahía
            float zLocal = dir * anchoHoja * 0.5f;

            CajaTexLocal(pivote, "Cristal",
                new Vector3(0f, y0 + altoHoja * 0.5f, zLocal),
                new Vector3(0.02f, altoHoja - 0.12f, anchoHoja - 0.10f), mats.cristal, 1.5f);

            CajaTexLocal(pivote, "Marco_Sup", new Vector3(0f, y0 + altoHoja - 0.03f, zLocal),
                new Vector3(0.06f, 0.06f, anchoHoja), mats.linea, 1f);

            CajaTexLocal(pivote, "Marco_Inf", new Vector3(0f, y0 + 0.03f, zLocal),
                new Vector3(0.06f, 0.06f, anchoHoja), mats.linea, 1f);

            CajaTexLocal(pivote, "Marco_Bisagra", new Vector3(0f, y0 + altoHoja * 0.5f, 0f),
                new Vector3(0.06f, altoHoja, 0.06f), mats.linea, 1f);

            CajaTexLocal(pivote, "Marco_Libre", new Vector3(0f, y0 + altoHoja * 0.5f, dir * anchoHoja),
                new Vector3(0.06f, altoHoja, 0.06f), mats.linea, 1f);

            CajaTexLocal(pivote, "Manija", new Vector3(0.05f, 1.15f, dir * (anchoHoja - 0.14f)),
                new Vector3(0.03f, 0.26f, 0.03f), mats.puerta, 0.5f);
        }
    }

    static void CajaTexLocal(Transform padre, string nombre, Vector3 localPos, Vector3 tamano, Material material, float tile = GradasTile)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;

        var filtro = go.AddComponent<MeshFilter>();
        var render = go.AddComponent<MeshRenderer>();
        render.sharedMaterial = material;

        var caja = go.AddComponent<BoxCollider>();
        caja.size = tamano;

        filtro.sharedMesh = MallaCaja(tamano, tile, Vector3.zero);
    }

    /// <summary>Apoya un prefab contra el muro y lo gira para que su lado largo quede pegado.</summary>
    static void ColocarPrefabPegado(Transform padre, string pieza, Vector3 destino)
    {
        GameObject go = ColocarPrefab(padre, pieza, destino, 0f);
        if (go == null)
            return;

        Bounds b = BoundsDe(go);
        if (b.size.x > b.size.z)
        {
            go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            b = BoundsDe(go);
            go.transform.position += new Vector3(
                destino.x - b.center.x,
                destino.y - b.min.y,
                destino.z - b.center.z);
        }
    }

    /// <summary>Caja con la textura repetida cada <paramref name="tile"/> metros en todas sus caras.</summary>
    static void CajaTex(Transform padre, string nombre, Vector3 centro, Vector3 tamano, Material material, float tile = GradasTile)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.position = centro;

        var filtro = go.AddComponent<MeshFilter>();
        var render = go.AddComponent<MeshRenderer>();
        render.sharedMaterial = material;

        var caja = go.AddComponent<BoxCollider>();
        caja.size = tamano;

        filtro.sharedMesh = MallaCaja(tamano, tile, centro);
    }

    /// <summary>Caja con UVs en coordenadas del mundo: la textura continúa entre piezas.</summary>
    static Mesh MallaCaja(Vector3 t, float tile, Vector3 origen)
    {
        float x = t.x * 0.5f, y = t.y * 0.5f, z = t.z * 0.5f;
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        var uv = new List<Vector2>();
        var tri = new List<int>();

        void Cara(Vector3 normal, Vector3 a, Vector3 b, Vector3 c, Vector3 d, int ejeU, int ejeV)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            n.Add(normal); n.Add(normal); n.Add(normal); n.Add(normal);

            foreach (Vector3 p in new[] { a, b, c, d })
            {
                Vector3 w = origen + p;
                float uu = (ejeU == 0 ? w.x : ejeU == 1 ? w.y : w.z) / tile;
                float vv = (ejeV == 0 ? w.x : ejeV == 1 ? w.y : w.z) / tile;
                uv.Add(new Vector2(uu, vv));
            }

            // Doble cara: si alguna normal queda al revés, la caja se ve igual desde adentro
            tri.Add(i); tri.Add(i + 1); tri.Add(i + 2);
            tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
            tri.Add(i); tri.Add(i + 2); tri.Add(i + 1);
            tri.Add(i); tri.Add(i + 3); tri.Add(i + 2);
        }

        // U y V sobre ejes del mundo (0 = X, 1 = Y, 2 = Z)
        Cara(Vector3.right, new Vector3(x, -y, -z), new Vector3(x, -y, z), new Vector3(x, y, z), new Vector3(x, y, -z), 2, 1);
        Cara(Vector3.left, new Vector3(-x, -y, z), new Vector3(-x, -y, -z), new Vector3(-x, y, -z), new Vector3(-x, y, z), 2, 1);
        Cara(Vector3.up, new Vector3(-x, y, -z), new Vector3(x, y, -z), new Vector3(x, y, z), new Vector3(-x, y, z), 0, 2);
        Cara(Vector3.down, new Vector3(-x, -y, z), new Vector3(x, -y, z), new Vector3(x, -y, -z), new Vector3(-x, -y, -z), 0, 2);
        Cara(Vector3.forward, new Vector3(x, -y, z), new Vector3(-x, -y, z), new Vector3(-x, y, z), new Vector3(x, y, z), 0, 1);
        Cara(Vector3.back, new Vector3(-x, -y, -z), new Vector3(x, -y, -z), new Vector3(x, y, -z), new Vector3(-x, y, -z), 0, 1);

        var malla = new Mesh { name = "Caja" };
        malla.SetVertices(v);
        malla.SetNormals(n);
        malla.SetUVs(0, uv);
        malla.SetTriangles(tri, 0);
        malla.RecalculateBounds();
        return malla;
    }

    // ---------------------------------------------------------------- luces
    static void ConfigurarLuces(Transform root, Material matLampara)
    {
        // Un auditorio cerrado no recibe sol: se apaga la direccional y se ilumina por dentro
        foreach (Light luz in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (luz.type == LightType.Directional)
                luz.gameObject.SetActive(false);

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.035f, 0.04f, 0.05f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.030f;
        RenderSettings.fogColor = new Color(0.010f, 0.012f, 0.015f);

        var lamparas = new GameObject("Lamparas").transform;
        lamparas.SetParent(root, false);

        float[] zetas = { -Largo * 0.33f, 0f };
        float altura = Alto - 1.2f;
        int n = 0;

        foreach (float z in zetas)
        foreach (float x in new[] { -Ancho * 0.25f, Ancho * 0.25f })
        {
            n++;
            var go = new GameObject($"Lampara_{n:00}");
            go.transform.SetParent(lamparas, false);
            go.transform.position = new Vector3(x, altura, z);

            var cuerpo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cuerpo.name = "Cuerpo";
            cuerpo.transform.SetParent(go.transform, false);
            cuerpo.transform.localPosition = Vector3.zero;
            cuerpo.transform.localScale = new Vector3(0.7f, 0.12f, 0.7f);
            Object.DestroyImmediate(cuerpo.GetComponent<Collider>());
            if (matLampara != null)
                cuerpo.GetComponent<MeshRenderer>().sharedMaterial = matLampara;

            var luz = go.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = new Color(1f, 0.95f, 0.86f);
            luz.intensity = 2.2f;
            luz.range = 16f;
            luz.shadows = LightShadows.Soft;
            luz.shadowStrength = 0.85f;
        }
    }

    // ---------------------------------------------------------------- jugador y HUD
    static void ConfigurarJugadorYHud(Scene s)
    {
        // Entrada en el extremo sur, mirando hacia el fondo (norte, +Z)
        GameObject jugador = Buscar(s, "Player");
        if (jugador != null)
            jugador.transform.SetPositionAndRotation(
                new Vector3(0f, 0.12f, -Largo * 0.5f + 2f), Quaternion.identity);

        GameObject checkpoint = Buscar(s, "Checkpoint_PC");
        if (checkpoint != null)
            checkpoint.transform.SetPositionAndRotation(
                new Vector3(-4f, 0.1f, -Largo * 0.5f + 1.5f), Quaternion.Euler(0f, 90f, 0f));

        var bootstrap = Object.FindAnyObjectByType<LevelBootstrap>(FindObjectsInactive.Include);
        if (bootstrap != null)
        {
            var so = new SerializedObject(bootstrap);
            so.FindProperty("levelId").stringValue = NivelId;
            so.FindProperty("clearRunProgressOnThisLevel").boolValue = false;
            so.FindProperty("startDifficulty").enumValueIndex =
                System.Array.IndexOf(so.FindProperty("startDifficulty").enumNames, "Medium");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        var hud = Object.FindAnyObjectByType<LevelObjectiveHud>(FindObjectsInactive.Include);
        if (hud != null)
        {
            hud.SetLines("Auditorio UTEZ — espacio en obra", new[]
            {
                $"1. Recorre el espacio cerrado ({Ancho:0.#} × {Largo:0.#} m, {Alto:0.#} m de alto)",
                $"2. La cancha de basquetbol está al centro ({CanchaAncho:0.#} × {CanchaLargo:0.#} m)",
                $"3. Gradas al oeste: 3 tramos y 2 salidas al corredor de afuera",
            });
        }
    }

    /// <summary>
    /// Apaga el occlusion culling: la escena se copió de Level_01 y traía datos horneados que
    /// ya no corresponden (hacían desaparecer cosas al mover la cámara).
    /// </summary>
    static void DesactivarOclusion()
    {
        StaticOcclusionCulling.Clear();

        foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            cam.useOcclusionCulling = false;
    }

    // ---------------------------------------------------------------- NavMesh
    static void HornearNavMesh(Scene s)
    {
        // El NavMesh de Docencia 4 ya no sirve (el edificio se borró): se quita y se hornea
        // uno nuevo del cascarón y otro del corredor, para que el mapa (M) muestre la planta.
        foreach (NavMeshSurface vieja in Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(vieja);

        GameObject cascaron = Buscar(s, "Cascaron");
        if (cascaron != null)
        {
            var surface = cascaron.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.BuildNavMesh();
        }

        GameObject corredor = Buscar(s, "Corredor_Exterior");
        if (corredor != null)
        {
            var surface = corredor.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.BuildNavMesh();
        }
    }

    // ---------------------------------------------------------------- utilidades
    static void Caja(Transform padre, string nombre, Vector3 centro, Vector3 tamano, Material material, bool conCollider = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.position = centro;
        go.transform.localScale = tamano;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!conCollider)
            Object.DestroyImmediate(go.GetComponent<Collider>());
    }

    static void GuardarEscenasAbiertas()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty)
                EditorSceneManager.SaveScene(SceneManager.GetSceneAt(i));
    }

    static void EnfocarVista()
    {
        if (SceneView.lastActiveSceneView == null)
            return;

        SceneView.lastActiveSceneView.LookAt(
            new Vector3(0f, 1.8f, -Largo * 0.5f + 2f),
            Quaternion.Euler(4f, 0f, 0f),
            22f);
        SceneView.lastActiveSceneView.Repaint();
    }

    static void RegistrarEnBuildSettings(string scenePath)
    {
        var escenas = EditorBuildSettings.scenes.ToList();
        if (!escenas.Any(sc => sc.path == scenePath))
        {
            escenas.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = escenas.ToArray();
        }
    }

    static GameObject Buscar(Scene s, string nombre)
    {
        foreach (GameObject r in s.GetRootGameObjects())
        {
            if (r.name == nombre) return r;
            foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
                if (t.name == nombre) return t.gameObject;
        }
        return null;
    }

    static void AsegurarCarpeta(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        AsegurarCarpeta(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
#endif
