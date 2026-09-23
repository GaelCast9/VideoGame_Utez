using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Fase 7.3 — Sonidos del juego (2026-09-18, ronda 7).
///
/// Los archivos los deja en Assets/_Project/Audio/{Jugador,Mundo,Ambiente,Monstruo,Tension,UI,
/// Impactos} el script 05-arte/audio/preparar.py (de los paquetes de Kenney y los WAV de
/// Mixkit; créditos y licencias en 05-arte/audio/CREDITOS.md). Este menú:
///   1. los reimporta con sus reglas (Dev_AudioImporter),
///   2. arma Resources/Audio/BancoSonidos.asset (lo carga SonidosJuego al empezar),
///   3. les pone a los lanzables el golpe de su material (Kenney; antes, sintetizados),
///   4. le pone a la grabadora del punto de guardado su botón de cinta.
///
/// Menú: Tools/TurnoNocturno/Sonido/1 - Banco y lanzables
/// </summary>
public static class Dev_SetupSonidos
{
    const string Audio = "Assets/_Project/Audio";
    const string Banco = "Assets/_Project/Resources/Audio/BancoSonidos.asset";
    const string Lanzables = "Assets/_Project/Prefabs/Props";

    /// <summary>Lanzable -> material de su golpe (Audio/Impactos/&lt;material&gt;_N).</summary>
    static readonly Dictionary<string, string> GolpePorLanzable = new()
    {
        { "Libro", "Libro" }, { "Matraz", "Vidrio" }, { "Grapadora", "MetalLigero" },
        { "Teclado", "Plastico" }, { "Taza", "Ceramica" }, { "Lata", "Lata" },
        { "Ladrillo", "Ladrillo" }, { "LlaveInglesa", "Metal" }, { "Engrane", "Metal" },
        { "Piedra", "Piedra" },
    };

    [MenuItem("Tools/TurnoNocturno/Sonido/1 - Banco y lanzables")]
    public static void Armar()
    {
        if (Application.isPlaying) { Debug.LogError("[Sonido] Sal de Play Mode primero."); return; }
        if (!Directory.Exists(Audio + "/Jugador"))
        {
            Debug.LogError("[Sonido] Faltan los sonidos: corre 05-arte/audio/preparar.py (ver su LEEME).");
            return;
        }
        foreach (string g in new[] { "Jugador", "Mundo", "Ambiente", "Monstruo", "Tension", "UI", "Impactos" })
            if (Directory.Exists($"{Audio}/{g}"))
                AssetDatabase.ImportAsset($"{Audio}/{g}", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);

        // --- el banco
        Directory.CreateDirectory(Path.GetDirectoryName(Banco));
        var b = AssetDatabase.LoadAssetAtPath<BancoSonidos>(Banco);
        if (b == null)
        {
            b = ScriptableObject.CreateInstance<BancoSonidos>();
            AssetDatabase.CreateAsset(b, Banco);
        }
        b.pasos = Varios("Jugador/Paso_Loseta_");
        b.latido = Varios("Jugador/Latido_");
        b.latidoFuerte = Uno("Jugador/Latido_Fuerte");
        b.respiracion = Uno("Jugador/Respiracion_Agitada");
        b.linterna = Varios("Jugador/Linterna_Clic_");
        b.bateria = Uno("Jugador/Bateria_Clic");
        b.lanzar = Varios("Jugador/Lanzar_");
        b.recoger = Varios("Jugador/Recoger_");
        b.guardar = Uno("Jugador/Guardar");

        b.casilleroAbre = Uno("Mundo/Casillero_Abre");
        b.casilleroCierra = Uno("Mundo/Casillero_Cierra");
        b.casilleroPestillo = Uno("Mundo/Casillero_Pestillo");
        b.puertaAbre = Varios("Mundo/Puerta_Abre_");
        b.puertaCierra = Varios("Mundo/Puerta_Cierra_");
        b.puertaCerrada = Varios("Mundo/Puerta_Cerrada_");
        b.puertaLlave = Uno("Mundo/Puerta_Llave");
        b.puertaPortazo = Uno("Mundo/Puerta_Portazo");
        b.portonAbre = Uno("Mundo/Porton_Abre");
        b.portonCerrado = Uno("Mundo/Porton_Cerrado");
        b.panelEncendido = Uno("Mundo/Panel_Encendido");
        b.panelInterruptor = Uno("Mundo/Panel_Interruptor");
        b.panelNegado = Uno("Mundo/Panel_Negado");
        b.panelZumbido = Uno("Mundo/Panel_Zumbido");
        b.lamparas = Uno("Mundo/Lamparas_Zumbido");

        b.ambienteBase = Uno("Ambiente/Ambiente_Terror");
        b.ambienteCapas = new[] { Uno("Ambiente/Viento_Interior"), Uno("Ambiente/Aullido_Interior"), Uno("Ambiente/Ambiente_Tumba") };
        b.goteo = Uno("Ambiente/Goteo");
        var sustos = new List<AudioClip>
        {
            Uno("Ambiente/Susto_Crujido"), Uno("Ambiente/Susto_Golpes"), Uno("Ambiente/Susto_Herramienta"),
            Uno("Ambiente/Susto_Llaves"), Uno("Mundo/Puerta_Portazo"),
        };
        sustos.AddRange(Varios("Ambiente/Susto_Rechinido_"));
        sustos.RemoveAll(c => c == null);
        b.sustos = sustos.ToArray();

        b.monstruoRespira = Varios("Monstruo/Respira_");
        b.monstruoGrune = Varios("Monstruo/Grune_");
        b.monstruoGrito = Varios("Monstruo/Grito_");
        b.monstruoPaso = new[] { Uno("Monstruo/Paso_1"), Uno("Monstruo/Paso_2") };
        b.monstruoPasoCarne = Varios("Monstruo/Paso_Carne_");
        b.monstruoJadeo = Uno("Monstruo/Jadeo");
        b.monstruoAtrapa = Uno("Monstruo/Atrapa");

        b.golpeSusto = Uno("Tension/Golpe_Susto");
        b.inicioPersecucion = Uno("Tension/Inicio_Persecucion");
        b.camaPersecucion = Uno("Tension/Cama_Persecucion");
        b.finPartida = Uno("Tension/Fin_Partida");
        b.finNivel = Uno("Tension/Fin_Nivel");
        b.avistamientoGolpe = Uno("Tension/Avistamiento_Golpe");
        b.avistamientoZumbido = Uno("Tension/Avistamiento_Zumbido");

        b.uiClic = Varios("UI/Clic_");
        b.uiAbrir = Uno("UI/Abrir");
        b.uiCerrar = Uno("UI/Cerrar");
        b.uiCambiar = Varios("UI/Cambiar_");
        b.uiTick = Uno("UI/Tick");
        b.uiSoltar = Uno("UI/Soltar");
        b.uiError = Uno("UI/Error");
        b.uiConfirmar = Uno("UI/Confirmar");
        EditorUtility.SetDirty(b);

        // --- los golpes de los lanzables
        int n = 0;
        foreach (var par in GolpePorLanzable)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{Lanzables}/Proj_{par.Key}.prefab");
            if (pf != null && Golpes(pf, Varios($"Impactos/{par.Value}_"))) n++;
        }
        // el proyectil viejo (la esfera naranja del sandbox) suena a piedra
        var viejo = AssetDatabase.LoadAssetAtPath<GameObject>($"{Lanzables}/DistractorProjectile.prefab");
        if (viejo != null && Golpes(viejo, Varios("Impactos/Piedra_"))) n++;

        AssetDatabase.SaveAssets();
        Debug.Log($"[Sonido] Banco con {Contar(b)} sonidos en {Banco}; {n} lanzables con su golpe.");

        // --- la grabadora: el botón de cinta al empezar a grabar (las grabadoras viven en
        // cada nivel, no en un prefab)
        Grabadoras(Uno("Mundo/Grabadora_Boton"));
    }

    static readonly string[] Niveles =
    {
        "Assets/_Project/Scenes/Level_01.unity", "Assets/_Project/Scenes/Level_02.unity",
        "Assets/_Project/Scenes/Level_03.unity",
    };

    static void Grabadoras(AudioClip boton)
    {
        if (boton == null) return;
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
            {
                Debug.LogWarning("[Sonido] Hay escenas sin guardar: la grabadora no se tocó (guarda y vuelve a correr el menú).");
                return;
            }
        string activa = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        foreach (string nivel in Niveles)
        {
            if (!File.Exists(nivel)) continue;
            var s = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(nivel, UnityEditor.SceneManagement.OpenSceneMode.Single);
            int k = 0;
            foreach (var r in s.GetRootGameObjects())
                foreach (var t in r.GetComponentsInChildren<CheckpointTerminal>(true))
                {
                    var so = new SerializedObject(t);
                    so.FindProperty("inicio").objectReferenceValue = boton;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    k++;
                }
            if (k > 0)
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(s);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(s);
            }
            Debug.Log($"[Sonido] {Path.GetFileNameWithoutExtension(nivel)}: {k} grabadoras con el botón de cinta.");
        }
        if (!string.IsNullOrEmpty(activa) && File.Exists(activa))
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(activa, UnityEditor.SceneManagement.OpenSceneMode.Single);
    }

    static AudioClip Uno(string nombre)
    {
        foreach (string ext in new[] { ".wav", ".ogg" })
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Audio}/{nombre}{ext}");
            if (c != null) return c;
        }
        return null;
    }

    /// <summary>Los que se llaman prefijo1, prefijo2… (en orden).</summary>
    static AudioClip[] Varios(string prefijo)
    {
        var lista = new List<AudioClip>();
        for (int i = 1; i <= 12; i++)
        {
            var c = Uno(prefijo + i);
            if (c != null) lista.Add(c);
        }
        return lista.ToArray();
    }

    static bool Golpes(GameObject prefab, AudioClip[] clips)
    {
        var dp = prefab.GetComponent<DistractorProjectile>();
        if (dp == null || clips.Length == 0) return false;
        var so = new SerializedObject(dp);
        var arr = so.FindProperty("impactClips");
        arr.arraySize = clips.Length;
        for (int i = 0; i < clips.Length; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(prefab);
        return true;
    }

    static int Contar(BancoSonidos b)
    {
        int n = 0;
        foreach (var f in typeof(BancoSonidos).GetFields())
        {
            if (f.FieldType == typeof(AudioClip) && f.GetValue(b) as AudioClip != null) n++;
            else if (f.FieldType == typeof(AudioClip[]) && f.GetValue(b) is AudioClip[] arr)
                foreach (var c in arr) if (c != null) n++;
        }
        return n;
    }
}
