using UnityEditor;
using UnityEngine;

/// <summary>
/// Fase 7.3 — Reglas de importación de los sonidos (2026-09-18, ronda 7).
///
/// Para Assets/_Project/Audio/{Jugador,Mundo,Ambiente,Monstruo,Tension,UI,Impactos}
/// (los de 05-arte/audio/preparar.py; la carpeta SFX vieja la maneja Props UTEZ/9):
///   · lo largo (ambientes, zumbidos, la música de persecución) se lee del disco mientras suena
///     (Streaming, Vorbis): si no, 80 s de ambiente se quedan descomprimidos en memoria,
///   · lo corto se descomprime al cargar: sin retraso entre la tecla y el sonido,
///   · lo que suena en un lugar (monstruo, puertas, golpes, sustos) en mono: el 3D de Unity
///     solo ubica bien lo mono.
/// </summary>
public class Dev_AudioImporter : AssetPostprocessor
{
    const string Raiz = "Assets/_Project/Audio/";
    static readonly string[] Grupos = { "Jugador", "Mundo", "Ambiente", "Monstruo", "Tension", "UI", "Impactos" };
    // en estéreo a propósito: suenan "adentro de la cabeza" o por todos lados
    static readonly string[] Estereo =
    {
        "Ambiente/Ambiente_", "Ambiente/Viento_", "Ambiente/Aullido_", "Tension/", "Jugador/Respiracion", "Jugador/Latido", "UI/",
    };
    static readonly string[] Largos =
    {
        "Ambiente/Ambiente_", "Ambiente/Viento_", "Ambiente/Aullido_", "Tension/Cama_", "Tension/Inicio_",
        "Mundo/Panel_Zumbido", "Mundo/Lamparas_Zumbido", "Ambiente/Goteo",
    };

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith(Raiz)) return;
        string rel = assetPath.Substring(Raiz.Length);
        bool nuestro = false;
        foreach (string g in Grupos)
            if (rel.StartsWith(g + "/")) { nuestro = true; break; }
        if (!nuestro) return;

        var ai = (AudioImporter)assetImporter;
        bool largo = Empieza(rel, Largos);
        var ajustes = ai.defaultSampleSettings;
        ajustes.loadType = largo ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        ajustes.compressionFormat = AudioCompressionFormat.Vorbis;
        ajustes.quality = largo ? 0.55f : 0.75f;
        ajustes.preloadAudioData = !largo;
        ajustes.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        ai.defaultSampleSettings = ajustes;
        ai.forceToMono = !Empieza(rel, Estereo);
        ai.loadInBackground = largo;
    }

    static bool Empieza(string rel, string[] lista)
    {
        foreach (string p in lista)
            if (rel.StartsWith(p)) return true;
        return false;
    }
}
