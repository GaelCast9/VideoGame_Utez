#if UNITY_EDITOR
using System.IO;
using System.Text;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Arma la campaña con la explanada como lobby (2026-11-28, ver <see cref="Campana"/> y
/// <c>02-tecnico/32-explanada-lobby.md</c>). Se puede correr las veces que haga falta: busca lo que
/// ya existe y lo acomoda.
///
///   Level_03        · puertas del Auditorio, de las Poolrooms y de la Biblioteca en la malla del
///                     este (copias de la puerta de Docencia 3 de Lalo, con su letrero);
///                   · un punto de llegada frente a cada puerta que no lo tenga;
///                   · el tablero de evacuación en el andador, de frente al inicio del nivel;
///                   · sin monstruo: el lobby es zona segura (ver QuitarMonstruo).
///   Auditorio,      · LevelBootstrap con restoreRunItems: el inventario de la campaña entra y sale.
///   Poolrooms
///   Poolrooms       · un NavMesh solo para el plano del mapa (la Araña no lo usa).
///   Materiales      · los 5 que URP reescribía al reimportar (CEDIM y Auditorio).
/// </summary>
public static class Dev_Explanada
{
    const string Escenas = "Assets/_Project/Scenes/";
    const string CarpetaMat = "Assets/_Project/Art/Materials/Campana";

    struct PuertaNueva
    {
        public string nombreObjeto, nombre, escena, letrero, entrar;
        public float z;
    }

    static readonly PuertaNueva[] Nuevas =
    {
        new PuertaNueva { nombreObjeto = "Portal_Auditorio", nombre = "Auditorio", escena = "Level_Auditorio", letrero = "AUDITORIO", entrar = "E — Entrar al Auditorio", z = 46f },
        new PuertaNueva { nombreObjeto = "Portal_Poolrooms", nombre = "Poolrooms", escena = "Level_Poolrooms", letrero = "POOLROOMS", entrar = "E — Bajar a las cisternas (Poolrooms)", z = 56f },
        // (2026-12-02) la Biblioteca. Primero fue z = 66, siguiendo el hueco después de las
        // Poolrooms (46, 56, 66): el NavMesh llegaba, pero salías del edificio a 45 m del tablero
        // y de la puerta de Docencia 3, en la esquina norte y a oscuras, y parecía un error.
        // Ahora va al tramo libre más al sur de la malla: ésta arranca en z = 39 (antes de eso no
        // hay reja, y en 37-38 estorba Gem_Cuerpo), así que 40 es lo más cerca que se puede poner
        // sin tocar la geometría de la explanada. Queda la primera de las tres: 40, 46 y 56.
        new PuertaNueva { nombreObjeto = "Portal_Biblioteca", nombre = "Biblioteca", escena = "Level_Biblioteca", letrero = "BIBLIOTECA", entrar = "E — Entrar a la Biblioteca", z = 40f },
    };

    const float XMalla = 22.82f;   // la malla del este está en x = 23.0 (N3_Malla_Este_*)

    [MenuItem("Tools/TurnoNocturno/Campaña/1 - Armar la explanada (puertas, llegadas y tablero)")]
    public static void Armar()
    {
        if (Application.isPlaying) { Debug.LogWarning("[Explanada] Sal de Play primero."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var log = new StringBuilder("[Explanada] ");

        ArmarLevel03(log);
        CampanaEnEdificio("Level_Auditorio", log);
        CampanaEnEdificio("Level_Poolrooms", log);
        CampanaEnEdificio("Level_Biblioteca", log);
        HornearPlanoPoolrooms(log);
        ArreglarMateriales(log);

        EditorSceneManager.OpenScene(Escenas + "Level_03.unity", OpenSceneMode.Single);
        Debug.Log(log.ToString());
    }

    // ------------------------------------------------------------------ Level_03

    static void ArmarLevel03(StringBuilder log)
    {
        var escena = EditorSceneManager.OpenScene(Escenas + "Level_03.unity", OpenSceneMode.Single);
        BuildingPortalDoor plantilla = null;
        foreach (var d in Object.FindObjectsByType<BuildingPortalDoor>(FindObjectsInactive.Include))
            if (d.EscenaDestino == "Level_Docencia3") plantilla = d;
        if (plantilla == null) { log.Append("FALTA Portal_Docencia3 en Level_03. "); return; }

        var soPlantilla = new SerializedObject(plantilla);
        var gabinete = soPlantilla.FindProperty("cerrarSiTieneCorriente").objectReferenceValue as ElectricalPanel;
        string avisoCorriente = soPlantilla.FindProperty("lockedPrompt").stringValue;

        foreach (PuertaNueva n in Nuevas)
        {
            BuildingPortalDoor puerta = null;
            foreach (var d in Object.FindObjectsByType<BuildingPortalDoor>(FindObjectsInactive.Include))
                if (d.EscenaDestino == n.escena) puerta = d;
            if (puerta == null)
            {
                var go = Object.Instantiate(plantilla.gameObject);
                go.name = n.nombreObjeto;
                puerta = go.GetComponent<BuildingPortalDoor>();
                var so = new SerializedObject(puerta);
                so.FindProperty("controlEvacuacion").objectReferenceValue = null;
                so.FindProperty("requiereEvacuacionDocencia3").boolValue = false;
                so.FindProperty("llegadaDesdeCedim").objectReferenceValue = null;
                so.FindProperty("llegada").objectReferenceValue = null;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            float piso = Piso(new Vector3(XMalla - 0.4f, 0f, n.z));
            puerta.transform.SetPositionAndRotation(new Vector3(XMalla, piso + 1.2f, n.z), plantilla.transform.rotation);
            puerta.Configurar(n.nombre, n.escena, "", avisoCorriente, n.entrar);
            if (gabinete != null) puerta.CerrarAlActivar(gabinete, avisoCorriente);
            foreach (TextMesh t in puerta.GetComponentsInChildren<TextMesh>(true)) t.text = n.letrero;
            EditorUtility.SetDirty(puerta);
            log.Append($"{n.nombreObjeto} en {puerta.transform.position}. ");
        }

        // una llegada frente a cada puerta de edificio que no tenga (la del CEDIM es de Lalo)
        foreach (var d in Object.FindObjectsByType<BuildingPortalDoor>(FindObjectsInactive.Include))
        {
            if (d.Edificio == null) continue;
            var so = new SerializedObject(d);
            if (so.FindProperty("llegadaDesdeCedim").objectReferenceValue != null) continue;

            Transform llegada = d.transform.Find("Llegada");
            if (llegada == null)
            {
                llegada = new GameObject("Llegada").transform;
                llegada.SetParent(d.transform, false);
            }
            Vector3 afuera = -d.transform.forward;
            afuera.y = 0f;
            afuera.Normalize();
            Vector3 p = d.transform.position + afuera * 2.2f;
            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 2.5f, NavMesh.AllAreas)) p = hit.position;
            else log.Append($"AVISO: sin NavMesh frente a {d.name}. ");
            llegada.SetPositionAndRotation(p, Quaternion.LookRotation(afuera, Vector3.up));
            so.FindProperty("llegada").objectReferenceValue = llegada;
            so.ApplyModifiedPropertiesWithoutUndo();
            log.Append($"llegada de {d.name} en {p}. ");
        }

        QuitarMonstruo(log);
        ArmarTablero(log);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
    }

    /// <summary>
    /// (2026-12-03) La explanada es el lobby: es zona segura y no lleva monstruo. El enemigo
    /// (<c>Enemy_Espectro</c>) y su ronda (<c>EnemyWaypoints</c>) venian del Nivel 3 original
    /// (<c>26-nivel3-exterior.md</c>, fase 7.7), cuando el estacionamiento era un nivel completo,
    /// y al volverse lobby el 2026-11-28 se quedaron ahi por olvido. Aqui se quitan, para que
    /// rearmar la campana no los traiga de vuelta.
    /// </summary>
    static void QuitarMonstruo(StringBuilder log)
    {
        int n = 0;
        foreach (var cerebro in Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include))
        {
            if (cerebro == null) continue;
            log.Append($"fuera el monstruo '{cerebro.name}' (el lobby es zona segura). ");
            Object.DestroyImmediate(cerebro.gameObject);
            n++;
        }
        GameObject ronda = GameObject.Find("EnemyWaypoints");
        if (ronda != null) { Object.DestroyImmediate(ronda); log.Append("fuera su ronda. "); n++; }
        if (n == 0) log.Append("sin monstruo en la explanada. ");
    }

    static float Piso(Vector3 p)
    {
        if (Physics.Raycast(new Vector3(p.x, 20f, p.z), Vector3.down, out RaycastHit h, 40f, ~0, QueryTriggerInteraction.Ignore))
            return h.point.y;
        return 0f;
    }

    static void ArmarTablero(StringBuilder log)
    {
        GameObject viejo = GameObject.Find("Tablero_Evacuacion");
        if (viejo != null) Object.DestroyImmediate(viejo);

        // en el andador, 3.6 m delante del inicio del nivel y de frente a él: lo primero que ves al
        // llegar. x = 15 deja libre el andador hasta las puertas (x 14-18 está despejado; en x = 13
        // están el muro de piedra y un árbol). La altura sale del NavMesh: un rayo desde arriba
        // pegaba en la copa del árbol.
        Vector3 inicio = new Vector3(14.6f, 0f, 21.6f);
        PlayerMotor jugador = Object.FindAnyObjectByType<PlayerMotor>();
        if (jugador != null) inicio = jugador.transform.position;
        var pos = new Vector3(15.0f, 0f, 25.2f);
        if (NavMesh.SamplePosition(pos, out NavMeshHit suelo, 1f, NavMesh.AllAreas)) pos.y = suelo.position.y - 0.02f;
        else log.Append("AVISO: el tablero no está sobre el NavMesh. ");
        Vector3 haciaAtras = pos - inicio;
        haciaAtras.y = 0f;
        Quaternion giro = Quaternion.LookRotation(haciaAtras.normalized, Vector3.up);

        Material panel = Mat("Mat_Tablero_Panel", new Color(0.055f, 0.085f, 0.075f), 0.25f, 0f);
        Material poste = Mat("Mat_Tablero_Poste", new Color(0.32f, 0.33f, 0.34f), 0.45f, 0.8f);

        var raiz = new GameObject("Tablero_Evacuacion");
        raiz.transform.SetPositionAndRotation(pos, giro);
        var tablero = raiz.AddComponent<TableroEvacuacion>();

        foreach (float x in new[] { -0.72f, 0.72f })
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.name = "Poste";
            p.transform.SetParent(raiz.transform, false);
            p.transform.localPosition = new Vector3(x, 1.08f, 0.05f);
            p.transform.localScale = new Vector3(0.07f, 2.16f, 0.07f);
            p.GetComponent<MeshRenderer>().sharedMaterial = poste;
        }
        var placa = GameObject.CreatePrimitive(PrimitiveType.Cube);
        placa.name = "Placa";
        placa.transform.SetParent(raiz.transform, false);
        placa.transform.localPosition = new Vector3(0f, 1.5f, 0.05f);
        placa.transform.localScale = new Vector3(1.62f, 1.34f, 0.05f);
        placa.GetComponent<MeshRenderer>().sharedMaterial = panel;

        var textoGo = new GameObject("Texto");
        textoGo.transform.SetParent(raiz.transform, false);
        textoGo.transform.localPosition = new Vector3(0f, 2.1f, 0.015f);
        var texto = textoGo.AddComponent<TextMesh>();
        texto.anchor = TextAnchor.UpperCenter;
        texto.alignment = TextAlignment.Center;
        texto.characterSize = 0.02f;
        texto.fontSize = 64;
        texto.richText = true;
        texto.text = "TABLERO DE EVACUACIÓN";
        Font fuente = TemaUI.FuenteFuerte;
        if (fuente != null)
        {
            texto.font = fuente;
            textoGo.GetComponent<MeshRenderer>().sharedMaterial = fuente.material;
        }
        tablero.Configurar(texto);

        var luzGo = new GameObject("Luz_Tablero");
        luzGo.transform.SetParent(raiz.transform, false);
        luzGo.transform.localPosition = new Vector3(0f, 2.45f, -0.6f);
        var luz = luzGo.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.range = 3.2f;
        luz.intensity = 1.4f;
        luz.color = new Color(1f, 0.86f, 0.62f);
        luz.shadows = LightShadows.None;

        log.Append($"tablero en {pos}. ");
    }

    static Material Mat(string nombre, Color c, float suave, float metal)
    {
        if (!AssetDatabase.IsValidFolder(CarpetaMat))
            AssetDatabase.CreateFolder("Assets/_Project/Art/Materials", "Campana");
        string ruta = CarpetaMat + "/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", suave);
        m.SetFloat("_Metallic", metal);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ------------------------------------------------------------------ edificios

    static void CampanaEnEdificio(string nombre, StringBuilder log)
    {
        // (2026-12-02) un edificio puede estar registrado en Campana pero su escena todavía no
        // existir (la Biblioteca antes de correr su generador): no es un error, se salta
        string ruta = Escenas + nombre + ".unity";
        if (!File.Exists(ruta)) { log.Append($"{nombre}: su escena todavía no existe, se salta. "); return; }
        var escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
        var boot = Object.FindAnyObjectByType<LevelBootstrap>();
        if (boot == null) { log.Append($"FALTA LevelBootstrap en {nombre}. "); return; }
        var so = new SerializedObject(boot);
        so.FindProperty("restoreRunItems").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        log.Append($"{nombre}: el inventario entra y sale. ");
    }

    static void HornearPlanoPoolrooms(StringBuilder log)
    {
        var escena = EditorSceneManager.OpenScene(Escenas + "Level_Poolrooms.unity", OpenSceneMode.Single);
        GameObject go = GameObject.Find("Plano_NavMesh");
        if (go == null) go = new GameObject("Plano_NavMesh");
        var superficie = go.GetComponent<NavMeshSurface>();
        if (superficie == null) superficie = go.AddComponent<NavMeshSurface>();
        superficie.collectObjects = CollectObjects.All;
        superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

        // el techo es una caja: sin esto saldría un plano flotando arriba (igual que en Docencia 4)
        var techos = new System.Collections.Generic.List<GameObject>();
        foreach (var c in Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude))
            if (c.gameObject.name.ToLowerInvariant().Contains("techo") && c.gameObject.activeSelf)
            {
                techos.Add(c.gameObject);
                c.gameObject.SetActive(false);
            }
        try { superficie.BuildNavMesh(); }
        finally { foreach (var t in techos) t.SetActive(true); }

        const string ruta = Escenas + "NavMesh_Poolrooms.asset";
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
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        log.Append($"Poolrooms: NavMesh para el plano ({techos.Count} techos fuera). ");
    }

    // ------------------------------------------------------------------ materiales

    /// <summary>
    /// URP corrige al reimportar: alfa que conserva el especular = SrcBlend One y
    /// _ALPHAPREMULTIPLY_ON; y apaga _EMISSION si el material dice "emisión negra". Los generadores
    /// del CEDIM y del Auditorio ya los crean así; esto arregla los que ya están en el repo.
    /// </summary>
    static void ArreglarMateriales(StringBuilder log)
    {
        string[] transparentes =
        {
            "Assets/_Project/Art/Materials/AuditorioUTEZ/Mat_Aud_Sangre.mat",
            "Assets/_Project/Art/Materials/AuditorioUTEZ/Mat_Aud_Cristal.mat",
        };
        string[] emisivos =
        {
            "Assets/_Project/Art/Materials/AuditorioUTEZ/Mat_Aud_Mision.mat",
            "Assets/_Project/Art/Cedim/Piloto.mat",
            "Assets/_Project/Art/Cedim/Serigrafía.mat",
        };
        int n = 0;
        foreach (string r in transparentes)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(r);
            if (m == null) continue;
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            EditorUtility.SetDirty(m);
            n++;
        }
        foreach (string r in emisivos)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(r);
            if (m == null) continue;
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(m);
            n++;
        }
        AssetDatabase.SaveAssets();
        log.Append($"{n} materiales al día. ");
    }
}
#endif
