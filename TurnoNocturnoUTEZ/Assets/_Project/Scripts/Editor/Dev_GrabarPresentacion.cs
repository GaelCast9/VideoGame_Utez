using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// (2026-12-03) Graba el modo presentación (<see cref="Presentacion"/>) a un MP4 con Unity
/// Recorder: 1920 × 1080, 30 cuadros, con el audio del juego. Recorder fija el paso del tiempo,
/// así que el video sale parejo aunque el editor vaya más lento que el juego.
///   Tools → TurnoNocturno → Presentación → Grabar el video
/// El archivo queda en <c>TurnoNocturnoUTEZ/Builds/Video/</c> (la carpeta Builds no va al repo).
/// Tarda lo que dura el video (unos 5 minutos); al terminar sale del Play solo.
/// </summary>
public static class Dev_GrabarPresentacion
{
    const string ClaveGrabar = "tn_presentacion_grabar";
    const string ClaveVer = "tn_presentacion_ver";
    const string ClaveDesde = "tn_presentacion_desde";
    const string ClaveHasta = "tn_presentacion_hasta";
    const string Carpeta = "Builds/Video";
    const string Nombre = "TurnoNocturnoUTEZ_Presentacion";

    static RecorderController s_grabadora;
    static string s_ruta;

    /// <summary>Grabar solo el audio a WAV (para medir el volumen de la mezcla), sin video.</summary>
    public static bool SoloAudio;

    [MenuItem("Tools/TurnoNocturno/Presentación/Grabar el video (1080p, MP4)", false, 10)]
    static void Grabar() => Empezar(true, "");

    [MenuItem("Tools/TurnoNocturno/Presentación/Verla sin grabar", false, 11)]
    static void Ver() => Empezar(false, "");

    /// <summary>Para probar un tramo (ver Presentacion.Tramos): intro, nivel1, explanada, cedim…</summary>
    public static void Empezar(bool grabar, string desde) => Empezar(grabar, desde, "");

    public static void Empezar(bool grabar, string desde, string hasta)
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Presentacion] Detén el Play antes de empezar.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
        SessionState.SetBool(grabar ? ClaveGrabar : ClaveVer, true);
        SessionState.SetString(ClaveDesde, desde ?? "");
        SessionState.SetString(ClaveHasta, hasta ?? "");
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void Enganchar()
    {
        EditorApplication.playModeStateChanged -= AlCambiar;
        EditorApplication.playModeStateChanged += AlCambiar;
    }

    static void AlCambiar(PlayModeStateChange cambio)
    {
        if (cambio == PlayModeStateChange.EnteredPlayMode)
        {
            bool grabar = SessionState.GetBool(ClaveGrabar, false);
            bool ver = SessionState.GetBool(ClaveVer, false);
            string desde = SessionState.GetString(ClaveDesde, "");
            string hasta = SessionState.GetString(ClaveHasta, "");
            SessionState.EraseBool(ClaveGrabar);
            SessionState.EraseBool(ClaveVer);
            SessionState.EraseString(ClaveDesde);
            SessionState.EraseString(ClaveHasta);
            if (!grabar && !ver)
                return;

            Application.runInBackground = true;      // que no se detenga si el editor pierde el foco
            if (grabar)
                EmpezarGrabacion();
            Presentacion.Desde = desde;
            Presentacion.Hasta = hasta;
            Presentacion.Iniciar();
            EditorApplication.update -= Vigilar;
            EditorApplication.update += Vigilar;
        }
        else if (cambio == PlayModeStateChange.ExitingPlayMode)
        {
            EditorApplication.update -= Vigilar;
            TerminarGrabacion();
        }
    }

    static void Vigilar()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorApplication.update -= Vigilar;
            return;
        }
        if (!Presentacion.Terminada)
            return;
        EditorApplication.update -= Vigilar;
        TerminarGrabacion();
        EditorApplication.isPlaying = false;
    }

    static void EmpezarGrabacion()
    {
        Directory.CreateDirectory(Carpeta);
        s_ruta = Path.GetFullPath(Path.Combine(Carpeta, Nombre)).Replace('\\', '/');

        var ajustes = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        if (SoloAudio)
        {
            var audio = ScriptableObject.CreateInstance<AudioRecorderSettings>();
            audio.name = "PresentacionAudio";
            audio.Enabled = true;
            audio.OutputFile = s_ruta + "_audio";
            ajustes.AddRecorderSettings(audio);
        }
        else
        {
            var video = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            video.name = "Presentacion";
            video.Enabled = true;
            video.EncoderSettings = new CoreEncoderSettings
            {
                Codec = CoreEncoderSettings.OutputCodec.MP4,
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High,
            };
            video.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
            video.AudioInputSettings.PreserveAudio = true;
            video.OutputFile = s_ruta;
            ajustes.AddRecorderSettings(video);
        }
        ajustes.SetRecordModeToManual();
        ajustes.FrameRate = 30f;
        ajustes.CapFrameRate = true;

        RecorderOptions.VerboseMode = false;
        s_grabadora = new RecorderController(ajustes);
        s_grabadora.PrepareRecording();
        bool ok = s_grabadora.StartRecording();
        Debug.Log($"[Presentacion] Grabando ({ok}): {s_ruta}.mp4");
    }

    static void TerminarGrabacion()
    {
        if (s_grabadora == null)
            return;
        if (s_grabadora.IsRecording())
        {
            s_grabadora.StopRecording();
            Debug.Log($"[Presentacion] Video listo: {s_ruta}.mp4");
        }
        s_grabadora = null;
    }
}
