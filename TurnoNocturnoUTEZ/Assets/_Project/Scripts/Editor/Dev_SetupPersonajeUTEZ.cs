using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Fase 7.3 — Personaje del jugador (2026-09-17; modelo nuevo 2026-09-18).
///
/// Monta lo que sale de Blender:
///   · el cuerpo (Jugador_Cuerpo): SM_Personaje, hecho desde la hoja de referencia del
///     usuario (props/13_personaje.py + 14_personaje_exportar.py), con huesos que mueve
///     CuerpoJugador. Cuelga del Player y solo se ve en la sombra y en los reflejos: la cámara
///     lo deja fuera con la capa "Jugador". (Si falta ese FBX, queda el cuerpo por piezas
///     del primer intento, props/10_personaje.py.)
///   · las manos de primera persona (Jugador_Manos) bajo la cámara, en la capa "ManosFP"
///     para que no salgan dentro del espejo,
///   · una sola mano de primera persona, la DERECHA (ronda 5): empuña la linterna o lleva lo
///     del acceso rápido, y no se ve si no lleva nada;
///     el cuerpo lleva una copia de la linterna en su mano derecha para que se vea en el espejo,
///   · el espejo del vidrio del vestíbulo, que es donde uno se ve.
///
/// Menú: Tools/TurnoNocturno/Personaje/...
/// </summary>
public static class Dev_SetupPersonajeUTEZ
{
    const string ModelDir   = "Assets/_Project/Art/Models/Props";
    const string TexDir     = "Assets/_Project/Art/Textures/Props";
    const string MatDir     = "Assets/_Project/Art/Materials/Personaje";
    const string PrefabDir  = "Assets/_Project/Art/Prefabs/Personaje";
    const string PlayerPath = "Assets/_Project/Prefabs/Player/Player.prefab";

    // el modelo nuevo (con huesos), junto al monstruo
    const string FbxPersonaje = "Assets/_Project/Art/Models/Personajes/SM_Personaje.fbx";
    const string TexPersonaje = "Assets/_Project/Art/Textures/Personajes";
    const string MatPersonaje = "Assets/_Project/Art/Materials/Personajes/Mat_Personaje.mat";
    /// <summary>El eje del puño DERECHO del cuerpo (Blender (-0.267, -0.036, 0.846) -> Unity):
    /// ahí pasa el tubo de la linterna, horizontal hacia adelante (13_personaje.py). Desde la
    /// ronda 5 la linterna va en la derecha, como en la hoja.</summary>
    static readonly Vector3 PunoDer = new(0.267f, 0.846f, 0.036f);

    // La mano de primera persona con huesos (ronda 5: props/15_manos_fp.py + 16): solo la
    // DERECHA, 17 huesos, la mueve ManosPrimeraPersona; la piel, con el shader
    // TurnoNocturno/PielFP. (Si falta, queda la fija del intento anterior, Art/Models/Props/SM_ManoDer.)
    static string ManoFP(string pieza) => pieza == "ManoDer" ? "ManoFP_Der" : "ManoFP_Izq";
    static string FbxManoFP(string pieza) => $"Assets/_Project/Art/Models/Personajes/SM_{ManoFP(pieza)}.fbx";
    const string MatDirPersonajes = "Assets/_Project/Art/Materials/Personajes";

    public const string CapaCuerpo = "Jugador";
    public const string CapaManos  = "ManosFP";

    static readonly string[] Piezas =
    {
        "Cuerpo", "Mochila", "BrazoDer", "BrazoIzq", "PiernaDer", "PiernaIzq", "ManoDer", "ManoIzq",
    };

    // Articulaciones: las mismas medidas con las que se modeló (1.76 m de estatura).
    // Blender +Y (atrás) es -Z en Unity, por eso la mochila va en z negativa.
    static readonly (string pieza, string nodo, Vector3 pos)[] Cuerpo =
    {
        ("Cuerpo",    "Cuerpo",    new Vector3(0f, 0f, 0f)),
        ("Mochila",   "Mochila",   new Vector3(0f, 1.230f, -0.108f)),
        ("BrazoDer",  "BrazoDer",  new Vector3(0.168f, 1.380f, 0f)),
        ("BrazoIzq",  "BrazoIzq",  new Vector3(-0.168f, 1.380f, 0f)),
        ("PiernaDer", "PiernaDer", new Vector3(0.084f, 0.860f, 0f)),
        ("PiernaIzq", "PiernaIzq", new Vector3(-0.084f, 0.860f, 0f)),
    };

    // La mano de primera persona (props/15_manos_fp.py) trae los cilindros que agarra (punto y
    // eje, en metros de Blender: manos_fp_agarre.json) y la dirección de su antebrazo. El modelo
    // viene empuñando la linterna; para un objeto se abren los dedos (AbrirObjeto) y el cilindro
    // es el de una lata. La mano se coloca para que su cilindro caiga JUSTO en lo que sujeta:
    //   linterna: el tubo de Linterna_Vista, 5.5 cm detrás de su origen, a la derecha de la
    //             vista y apuntando al frente, un poco hacia el centro (la referencia del usuario),
    //   objeto: lo del acceso rápido, que se instancia con el centro en (0.19, -0.20, 0.34) de la
    //           cámara y girado (12, -32, 0) (PoseEnMano).
    // El giro "de antes" (ManoDerRot / ManoLinternaRot) solo decide hacia dónde va el antebrazo.
    // Si se cambia la pose en Blender, se copian otra vez los números del .json.
    static readonly Vector3 ObjetoEnManoPos = new(0.19f, -0.20f, 0.34f);
    static readonly Vector3 ObjetoEnManoRot = new(12f, -32f, 0f);
    static readonly Vector3 ManoDerRot = new(0f, -8f, 0f);
    // (el antebrazo baja derecho y sale por abajo de la vista; girado hacia la esquina, la
    //  manga de 34 cm se acababa dentro del cuadro)
    static readonly Vector3 ManoLinternaRot = new(0f, 0f, 0f);
    static readonly (Vector3 punto, Vector3 eje, Vector3 antebrazo) AgarreLinternaDer =
        (B(-0.037f, -0.01708f, 0.06375f), B(0f, -0.96593f, -0.25882f), B(-0.18075f, 0.52217f, -0.83347f));
    static readonly (Vector3 punto, Vector3 eje, Vector3 antebrazo) AgarreObjetoDer =
        (B(-0.05f, -0.0176f, 0.06568f), B(0f, -0.96593f, -0.25882f), B(-0.18075f, 0.52217f, -0.83347f));
    /// <summary>Grados que abre cada articulación para pasar de la linterna a la lata (índice,
    /// medio, anular, meñique y pulgar, de la base a la punta): `abrir_objeto` del .json.</summary>
    static readonly float[] AbrirObjeto =
    {
        16.85f, 14.89f, 12.98f, 17.27f, 15.98f, 14.47f, 17.14f, 15.80f, 13.83f,
        14.97f, 13.97f, 11.94f, 11.12f, 0f, 0f,
    };
    /// <summary>La linterna, en la derecha como en la referencia: el puño a la derecha de la
    /// vista, a la altura de los ojos, y el tubo al frente, girado hacia el centro.</summary>
    static readonly Vector3 LinternaVistaPos = new(0.245f, -0.005f, 0.365f);
    static readonly Vector3 LinternaVistaRot = new(-3f, -18f, 0f);
    /// <summary>La luz sale de la mica y apunta casi al frente (se cruza con el centro de la
    /// vista a unos 3 m): el haz va a donde se mira.</summary>
    static readonly Vector3 LinternaLuzRot = new(0f, -4f, 0f);
    static Vector3 LinternaLuzPos => LinternaVistaPos + Quaternion.Euler(LinternaVistaRot) * new Vector3(0f, 0.01f, 0.14f);
    const float AgarreLinterna = -0.055f;      // el puño, sobre el tubo (antes de la cabeza)

    /// <summary>De metros de Blender (modelo) a Unity: el mismo cambio de ejes del FBX.</summary>
    static Vector3 B(float x, float y, float z) => new(-x, z, -y);

    /// <summary>
    /// Giro y posición de una mano para que su cilindro de agarre caiga en `punto` con su eje
    /// en `eje` (en la cámara); el antebrazo va hacia donde lo mandaría `giroAntes`.
    /// </summary>
    static void ColocarMano((Vector3 punto, Vector3 eje, Vector3 antebrazo) agarre, Vector3 punto, Vector3 eje,
                            Quaternion giroAntes, out Vector3 pos, out Quaternion giro)
    {
        Quaternion modelo = Quaternion.LookRotation(agarre.eje, agarre.antebrazo);
        Quaternion destino = Quaternion.LookRotation(eje, giroAntes * agarre.antebrazo);
        giro = destino * Quaternion.Inverse(modelo);
        pos = punto - giro * agarre.punto;
    }

    // ------------------------------------------------------------------ menús

    [MenuItem("Tools/TurnoNocturno/Personaje/1 - Materiales y prefabs")]
    public static void MaterialesYPrefabs()
    {
        if (Application.isPlaying) { Debug.LogError("[Personaje] Sal de Play Mode primero."); return; }
        Carpeta(MatDir);
        Carpeta(PrefabDir);

        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) { Debug.LogError("[Personaje] No encuentro el shader URP/Lit."); return; }

        var mats = new Dictionary<string, Material>();
        foreach (string pieza in Piezas)
            mats[pieza] = Material(pieza, sh);

        GameObject cuerpo = File.Exists(FbxPersonaje) ? PrefabCuerpoConHuesos(sh) : PrefabCuerpo(mats);
        GameObject manos = PrefabManos(mats);

        AssetDatabase.SaveAssets();
        Debug.Log($"[Personaje] {mats.Count} materiales | {(cuerpo ? "Jugador_Cuerpo" : "sin cuerpo")} " +
                  $"y {(manos ? "Jugador_Manos" : "sin manos")} en {PrefabDir}.");
    }

    [MenuItem("Tools/TurnoNocturno/Personaje/2 - Poner en el Player")]
    public static void PonerEnElPlayer()
    {
        if (Application.isPlaying) { Debug.LogError("[Personaje] Sal de Play Mode primero."); return; }
        int capaCuerpo = Capa(CapaCuerpo);
        int capaManos = Capa(CapaManos);

        var cuerpoPf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Jugador_Cuerpo.prefab");
        var manosPf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Jugador_Manos.prefab");
        if (cuerpoPf == null || manosPf == null)
        {
            Debug.LogError("[Personaje] Faltan los prefabs: corre primero el paso 1.");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPath);
        try
        {
            Transform cam = Buscar(root.transform, "PlayerCamera");
            if (cam == null) { Debug.LogError("[Personaje] El Player no tiene PlayerCamera."); return; }

            // cuerpo: cuelga del Player (a sus pies) y la cámara no lo ve
            Reemplazar(root.transform, "Cuerpo");
            var cuerpo = (GameObject)PrefabUtility.InstantiatePrefab(cuerpoPf, root.transform);
            cuerpo.name = "Cuerpo";
            cuerpo.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            PrefabUtility.UnpackPrefabInstance(cuerpo, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            PonerCapa(cuerpo, capaCuerpo);

            var cj = cuerpo.GetComponent<CuerpoJugador>() ?? cuerpo.AddComponent<CuerpoJugador>();
            var so = new SerializedObject(cj);
            so.FindProperty("camara").objectReferenceValue = cam;
            so.FindProperty("linterna").objectReferenceValue = root.GetComponentInChildren<FlashlightController>(true);
            // la linterna también en la mano del cuerpo, para el espejo: una copia de la de la
            // vista, con el tubo metido en el puño DERECHO y apuntando al frente (al equiparla
            // el brazo se adelanta y la muñeca compensa: sigue al frente, como en la hoja)
            Transform manoDer = Buscar(cuerpo.transform, "Mano.R");
            Transform vistaFP = Buscar(cam, "Linterna_Vista");
            if (manoDer != null && vistaFP != null)
            {
                var copia = Object.Instantiate(vistaFP.gameObject);
                copia.name = "Linterna_Cuerpo";
                Quaternion giro = cuerpo.transform.rotation;
                Vector3 puno = cuerpo.transform.TransformPoint(PunoDer);
                copia.transform.SetPositionAndRotation(puno - giro * Vector3.forward * AgarreLinterna, giro);
                copia.transform.SetParent(manoDer, worldPositionStays: true);
                PonerCapa(copia, capaCuerpo);
                foreach (var r in copia.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                copia.SetActive(false);
                so.FindProperty("linternaEnMano").objectReferenceValue = copia;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            // manos: cuelgan de la cámara, en su propia capa
            Reemplazar(cam, "Manos");
            var manos = (GameObject)PrefabUtility.InstantiatePrefab(manosPf, cam);
            manos.name = "Manos";
            manos.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            PrefabUtility.UnpackPrefabInstance(manos, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            PonerCapa(manos, capaManos);
            SinSombra(manos.transform);   // si no, la mano tapa el haz de su propia linterna

            // lo que va en la mano cuelga de un ancla que copia su movimiento
            // (ManosPrimeraPersona): el objeto del acceso rápido de AnclaMano; la linterna y su
            // luz de AnclaLinterna (así el haz también tiembla con el miedo)
            Transform anclaMano = Ancla(cam, "AnclaMano");
            Transform anclaLinterna = Ancla(cam, "AnclaLinterna");
            var mv = manos.GetComponent<ManosPrimeraPersona>();
            if (mv != null)
            {
                var sm = new SerializedObject(mv);
                sm.FindProperty("anclaMano").objectReferenceValue = anclaMano;
                sm.FindProperty("anclaLinterna").objectReferenceValue = anclaLinterna;
                sm.ApplyModifiedPropertiesWithoutUndo();
            }
            var barra = root.GetComponentInChildren<QuickBar>(true);
            if (barra != null)
            {
                var sq = new SerializedObject(barra);
                sq.FindProperty("handAnchor").objectReferenceValue = anclaMano;
                sq.ApplyModifiedPropertiesWithoutUndo();
            }

            // la linterna va en la mano derecha, a la derecha de la vista (la referencia)
            Transform vista = Buscar(cam, "Linterna_Vista");
            if (vista != null)
            {
                vista.SetParent(anclaLinterna, false);
                vista.localPosition = LinternaVistaPos;
                vista.localEulerAngles = LinternaVistaRot;
                PonerCapa(vista.gameObject, capaManos);
                SinSombra(vista);
            }
            Transform luz = Buscar(cam, "Flashlight");
            if (luz != null)
            {
                luz.SetParent(anclaLinterna, false);
                luz.SetLocalPositionAndRotation(LinternaLuzPos, Quaternion.Euler(LinternaLuzRot));
                // la pared iluminada le regresa luz a las manos (solo a ellas: shader PielFP)
                var rebote = luz.GetComponent<ReboteLinterna>() ?? luz.gameObject.AddComponent<ReboteLinterna>();
                var sr = new SerializedObject(rebote);
                sr.FindProperty("fuente").objectReferenceValue = luz.GetComponent<Light>();
                sr.FindProperty("fuerza").floatValue = 0.13f;
                sr.ApplyModifiedPropertiesWithoutUndo();
            }

            // la cámara del jugador no debe ver su propio cuerpo (le quedaría dentro de la cabeza)
            var c = cam.GetComponent<Camera>();
            if (c != null)
                c.cullingMask &= ~(1 << capaCuerpo);

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPath);
            Debug.Log("[Personaje] Player con cuerpo (capa Jugador), manos (capa ManosFP) " +
                      "y la linterna en la mano derecha.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    [MenuItem("Tools/TurnoNocturno/Personaje/3 - Espejo del vidrio (escena abierta)")]
    public static void EspejoEnEscena()
    {
        if (Application.isPlaying) { Debug.LogError("[Personaje] Sal de Play Mode primero."); return; }
        Scene esc = SceneManager.GetActiveScene();
        int n = Espejos(esc);
        if (n > 0)
        {
            EditorSceneManager.MarkSceneDirty(esc);
            EditorSceneManager.SaveScene(esc);
        }
        Debug.Log($"[Personaje] {esc.name}: {n} espejos puestos.");
    }

    [MenuItem("Tools/TurnoNocturno/Personaje/Todo (1 a 3)")]
    public static void Todo()
    {
        MaterialesYPrefabs();
        PonerEnElPlayer();
        EspejoEnEscena();
    }

    // ------------------------------------------------------------------ materiales

    static Material Material(string pieza, Shader sh)
    {
        string path = $"{MatDir}/Mat_Pj_{pieza}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = sh;

        Tex(mat, "_BaseMap", $"{TexDir}/BK_{pieza}_BaseColor.png");
        if (Tex(mat, "_BumpMap", $"{TexDir}/BK_{pieza}_Normal.png"))
            mat.EnableKeyword("_NORMALMAP");
        if (Tex(mat, "_MetallicGlossMap", $"{TexDir}/BK_{pieza}_MetallicSmoothness.png"))
        {
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_SmoothnessTextureChannel", 0f);
            // la piel de cerca, a pleno brillo, parecía de hule mojado
            mat.SetFloat("_Smoothness", pieza.StartsWith("Mano") ? 0.6f : 1f);
            mat.SetFloat("_Metallic", 1f);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static bool Tex(Material m, string prop, string path)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (t == null) return false;
        m.SetTexture(prop, t);
        return true;
    }

    // ------------------------------------------------------------------ prefabs

    static GameObject PrefabCuerpo(Dictionary<string, Material> mats)
    {
        var root = new GameObject("Jugador_Cuerpo");
        try
        {
            foreach (var (pieza, nodo, pos) in Cuerpo)
            {
                var hueso = new GameObject(nodo);
                hueso.transform.SetParent(root.transform, false);
                hueso.transform.localPosition = pos;
                // la malla ya se modeló con el origen en la articulación: va en cero
                if (!Malla(pieza, hueso.transform, mats))
                    Debug.LogWarning($"[Personaje] Falta SM_{pieza}.fbx");
            }

            root.AddComponent<CuerpoJugador>();
            return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Jugador_Cuerpo.prefab");
        }
        finally { Object.DestroyImmediate(root); }
    }

    /// <summary>
    /// El cuerpo nuevo: el FBX con huesos (desempacado) + CuerpoJugador, que lo mueve.
    /// </summary>
    static GameObject PrefabCuerpoConHuesos(Shader sh)
    {
        // Trampa: si el FBX y las texturas llegaron en la misma pasada en que se tocó el
        // importador, se importaron con las reglas de fábrica (el normal map como textura
        // común en sRGB). Se reimporta la carpeta.
        foreach (string dir in new[] { TexPersonaje, Path.GetDirectoryName(FbxPersonaje).Replace('\\', '/') })
            AssetDatabase.ImportAsset(dir, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPersonaje);
        if (src == null) { Debug.LogError($"[Personaje] Falta {FbxPersonaje}."); return null; }

        // la textura ya trae la luz de la hoja: con brillo alto la cara se veía mojada
        var mat = MaterialHorneado(MatPersonaje, "BK_Personaje", sh, 0.5f);

        var root = new GameObject("Jugador_Cuerpo");
        try
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.transform.SetParent(root.transform, false);
            inst.name = "SM_Personaje";
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.sharedMaterial = mat;
                // el espejo tiene su propia cámara: que los límites sigan a los huesos
                smr.updateWhenOffscreen = true;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            root.AddComponent<CuerpoJugador>();
            return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Jugador_Cuerpo.prefab");
        }
        finally { Object.DestroyImmediate(root); }
    }

    /// <summary>Material de lo horneado en Blender (BK_{tex}_*): color, normal y metal/suavidad.</summary>
    static Material MaterialHorneado(string ruta, string tex, Shader sh, float suavidad)
    {
        Carpeta(Path.GetDirectoryName(ruta).Replace('\\', '/'));
        var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat == null)
        {
            mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, ruta);
        }
        mat.shader = sh;
        Tex(mat, "_BaseMap", $"{TexPersonaje}/{tex}_BaseColor.png");
        if (Tex(mat, "_BumpMap", $"{TexPersonaje}/{tex}_Normal.png"))
            mat.EnableKeyword("_NORMALMAP");
        if (Tex(mat, "_MetallicGlossMap", $"{TexPersonaje}/{tex}_MetallicSmoothness.png"))
        {
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_SmoothnessTextureChannel", 0f);
            mat.SetFloat("_Smoothness", suavidad);
            mat.SetFloat("_Metallic", 1f);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>
    /// La mano de primera persona con huesos: el FBX desempacado (sin tocarle la rotación: ahí
    /// viene el cambio de ejes) y la piel con PielFP.
    /// </summary>
    static bool ManoConHuesos(string pieza, Transform padre, Shader piel)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(FbxManoFP(pieza));
        if (src == null) return false;
        string nombre = ManoFP(pieza);
        // (la suavidad del mapa ya viene baja: piel seca, mate donde hay mugre)
        var mat = MaterialHorneado($"{MatDirPersonajes}/Mat_{nombre}.mat", $"BK_{nombre}", piel, 0.8f);
        if (mat.HasProperty("_Envoltura"))
        {
            // la piel: luz que pasa el borde de la sombra, teñida de la sangre de abajo (sRGB)
            mat.SetFloat("_Envoltura", 0.4f);
            mat.SetColor("_Sangre", new Color(0.95f, 0.65f, 0.54f));
            // un poco más clara y amarilla que lo horneado: la piel curtida de la referencia
            mat.SetColor("_BaseColor", new Color(1.12f, 1.08f, 1.0f));
            mat.SetFloat("_Trasluz", 0.3f);
            mat.SetFloat("_Borde", 0.2f);
        }
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.transform.SetParent(padre, worldPositionStays: false);
        inst.name = "SM_" + nombre;
        foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            smr.sharedMaterial = mat;
            smr.updateWhenOffscreen = true;     // los dedos se mueven: que no se recorte
        }
        return true;
    }

    static GameObject PrefabManos(Dictionary<string, Material> mats)
    {
        Shader piel = Shader.Find("TurnoNocturno/PielFP");
        if (piel == null)
        {
            Debug.LogWarning("[Personaje] Falta el shader TurnoNocturno/PielFP: las manos van con URP/Lit.");
            piel = Shader.Find("Universal Render Pipeline/Lit");
        }
        var root = new GameObject("Jugador_Manos");
        try
        {
            // una sola mano, la derecha, con sus dos colocaciones. La linterna, como en la
            // referencia del usuario: el pulgar hacia la cola (donde va el botón) y la luz saliendo
            // por el lado del meñique; así se ve la palma con los dedos cerrados sobre el tubo, no
            // el dorso (el eje del agarre del modelo apunta al lado del índice: va hacia atrás)
            Quaternion lin = Quaternion.Euler(LinternaVistaRot);
            ColocarMano(AgarreLinternaDer, LinternaVistaPos + lin * Vector3.forward * AgarreLinterna, -(lin * Vector3.forward),
                        Quaternion.Euler(ManoLinternaRot), out Vector3 posLin, out Quaternion rotLin);
            ColocarMano(AgarreObjetoDer, ObjetoEnManoPos, Quaternion.Euler(ObjetoEnManoRot) * Vector3.up,
                        Quaternion.Euler(ManoDerRot), out Vector3 posObj, out Quaternion rotObj);
            var nodo = new GameObject("ManoDer");
            nodo.transform.SetParent(root.transform, false);
            nodo.transform.SetLocalPositionAndRotation(posLin, rotLin);
            if (!ManoConHuesos("ManoDer", nodo.transform, piel) && !Malla("ManoDer", nodo.transform, mats))
                Debug.LogWarning($"[Personaje] Falta SM_{ManoFP("ManoDer")}.fbx (y SM_ManoDer.fbx)");

            // lo que la mueve (las anclas de la linterna y del objeto las pone el paso 2)
            var mv = root.AddComponent<ManosPrimeraPersona>();
            var so = new SerializedObject(mv);
            so.FindProperty("mano").objectReferenceValue = nodo.transform;
            so.FindProperty("posLinterna").vector3Value = posLin;
            so.FindProperty("rotLinterna").quaternionValue = rotLin;
            so.FindProperty("posObjeto").vector3Value = posObj;
            so.FindProperty("rotObjeto").quaternionValue = rotObj;
            var abrir = so.FindProperty("abrirObjeto");
            abrir.arraySize = AbrirObjeto.Length;
            for (int i = 0; i < AbrirObjeto.Length; i++)
                abrir.GetArrayElementAtIndex(i).floatValue = AbrirObjeto[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Jugador_Manos.prefab");
        }
        finally { Object.DestroyImmediate(root); }
    }

    /// <summary>
    /// Igual que en los props: el FBX se desempaca bajo un nodo propio y NO se le toca la
    /// rotación (ahí viene el cambio de ejes de Blender).
    /// </summary>
    static bool Malla(string pieza, Transform padre, Dictionary<string, Material> mats)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelDir}/SM_{pieza}.fbx");
        if (src == null) return false;

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.transform.SetParent(padre, worldPositionStays: false);
        inst.name = "SM_" + pieza;
        if (mats.TryGetValue(pieza, out Material m))
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = m;
        return true;
    }

    // ------------------------------------------------------------------ espejo

    static int Espejos(Scene esc)
    {
        Shader sh = Shader.Find("TurnoNocturno/EspejoPlano");
        if (sh == null) { Debug.LogError("[Personaje] Falta el shader TurnoNocturno/EspejoPlano."); return 0; }

        Transform vidrio = null;
        foreach (GameObject raiz in esc.GetRootGameObjects())
        {
            Transform t = Buscar(raiz.transform, "DoorGlass");
            if (t != null) { vidrio = t; break; }
        }
        if (vidrio == null)
        {
            Debug.LogWarning($"[Personaje] {esc.name}: no hay DoorGlass, no pongo espejo.");
            return 0;
        }

        Bounds b = new();
        bool hay = false;
        foreach (var r in vidrio.GetComponentsInChildren<Renderer>(true))
        {
            if (!hay) { b = r.bounds; hay = true; }
            else b.Encapsulate(r.bounds);
        }
        if (!hay) return 0;

        Material mat = MaterialEspejo(sh);

        // el vestíbulo está en -Z del pasillo: el espejo mira hacia el corredor (+Z)
        foreach (GameObject g in esc.GetRootGameObjects())
            if (g.name == "Espejo_Vidrio") Object.DestroyImmediate(g);

        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Espejo_Vidrio";
        SceneManager.MoveGameObjectToScene(quad, esc);
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        float hacia = b.center.z > 0f ? -1f : 1f;      // hacia dentro del pasillo
        quad.transform.position = new Vector3(b.center.x, b.center.y, b.center.z + 0.012f * hacia);
        // el Quad de Unity mira hacia su -Z, así que se gira para que su cara vea al pasillo
        quad.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0f, -hacia), Vector3.up);
        quad.transform.localScale = new Vector3(b.size.x * 0.96f, b.size.y * 0.96f, 1f);
        quad.GetComponent<Renderer>().sharedMaterial = mat;
        quad.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var espejo = quad.AddComponent<EspejoPlano>();
        var so = new SerializedObject(espejo);
        int capaManos = Capa(CapaManos);
        so.FindProperty("capas").intValue = ~(1 << capaManos);
        so.ApplyModifiedPropertiesWithoutUndo();
        return 1;
    }

    static Material MaterialEspejo(Shader sh)
    {
        const string path = "Assets/_Project/Art/Materials/Props/Mat_Prop_EspejoVidrio.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = sh;
        mat.SetTexture("_BaseMap", Mugre());
        mat.SetColor("_BaseColor", new Color(0.30f, 0.36f, 0.38f, 1f));
        mat.SetFloat("_Fuerza", 0.95f);
        mat.SetFloat("_Distorsion", 0.0035f);
        mat.SetFloat("_Fresnel", 1.6f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>Mugre del vidrio: manchas suaves; el alfa baja el reflejo donde está sucio.</summary>
    static Texture2D Mugre()
    {
        const string path = TexDir + "/Mugre_Vidrio.png";
        var vieja = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (vieja != null) return vieja;

        const int N = 256;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        var rnd = new System.Random(7);
        float ox = (float)rnd.NextDouble() * 100f, oy = (float)rnd.NextDouble() * 100f;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = y / (float)N;
                float m = Mathf.PerlinNoise(ox + u * 5f, oy + v * 5f) * 0.6f
                          + Mathf.PerlinNoise(ox + u * 17f, oy + v * 17f) * 0.3f
                          + Mathf.PerlinNoise(ox + u * 45f, oy + v * 45f) * 0.1f;
                // chorretes verticales: el agua escurre
                float chorro = Mathf.PerlinNoise(ox + u * 30f, oy + v * 2.5f);
                m = Mathf.Lerp(m, m * 0.7f + 0.3f * chorro, 0.35f);
                float claro = Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0.35f, 0.75f, m));
                float alfa = Mathf.Lerp(0.45f, 1f, Mathf.SmoothStep(0.30f, 0.80f, m));
                tex.SetPixel(x, y, new Color(claro, claro, claro * 1.02f, alfa));
            }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ------------------------------------------------------------------ utilidades

    /// <summary>Crea la capa si no existe y devuelve su índice.</summary>
    public static int Capa(string nombre)
    {
        for (int i = 0; i < 32; i++)
            if (LayerMask.LayerToName(i) == nombre) return i;

        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty capas = tm.FindProperty("layers");
        for (int i = 8; i < capas.arraySize; i++)
        {
            SerializedProperty c = capas.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(c.stringValue)) continue;
            c.stringValue = nombre;
            tm.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"[Personaje] Capa '{nombre}' creada en el índice {i}.");
            return i;
        }
        Debug.LogError($"[Personaje] No hay lugar para la capa '{nombre}'.");
        return 0;
    }

    /// <summary>El visor (manos y linterna) no proyecta sombra: la sombra la da el cuerpo.</summary>
    static void SinSombra(Transform raiz)
    {
        foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static void PonerCapa(GameObject go, int capa)
    {
        go.layer = capa;
        foreach (Transform h in go.transform)
            PonerCapa(h.gameObject, capa);
    }

    /// <summary>Un hijo vacío de la cámara, en su origen (lo crea si no está).</summary>
    static Transform Ancla(Transform cam, string nombre)
    {
        Transform a = cam.Find(nombre);
        if (a == null)
        {
            a = new GameObject(nombre).transform;
            a.SetParent(cam, false);
        }
        a.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        a.localScale = Vector3.one;
        return a;
    }

    static void Reemplazar(Transform padre, string nombre)
    {
        Transform viejo = padre.Find(nombre);
        if (viejo != null)
            Object.DestroyImmediate(viejo.gameObject);
    }

    static Transform Buscar(Transform raiz, string nombre)
    {
        if (raiz.name == nombre) return raiz;
        foreach (Transform h in raiz)
        {
            Transform r = Buscar(h, nombre);
            if (r != null) return r;
        }
        return null;
    }

    static void Carpeta(string ruta)
    {
        if (!Directory.Exists(ruta))
        {
            Directory.CreateDirectory(ruta);
            AssetDatabase.Refresh();
        }
    }
}
