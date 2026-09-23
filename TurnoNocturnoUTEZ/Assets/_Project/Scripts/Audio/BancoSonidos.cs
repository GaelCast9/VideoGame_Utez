using UnityEngine;

/// <summary>
/// Fase 7.3 — Todos los sonidos del juego en un solo lugar (2026-09-18, ronda 7).
///
/// Lo llena `Tools/TurnoNocturno/Sonido/1 - Banco y lanzables` con los archivos de
/// Assets/_Project/Audio (los prepara 05-arte/audio/preparar.py desde Kenney y Mixkit; ver
/// 05-arte/audio/CREDITOS.md). Vive en Resources/Audio para que SonidosJuego lo cargue solo.
/// Si falta un clip, ese sonido simplemente no suena.
/// </summary>
[CreateAssetMenu(menuName = "TurnoNocturno/Banco de sonidos", fileName = "BancoSonidos")]
public class BancoSonidos : ScriptableObject
{
    public const string RutaResources = "Audio/BancoSonidos";

    [Header("Jugador")]
    public AudioClip[] pasos;
    public AudioClip[] latido;
    public AudioClip latidoFuerte;
    public AudioClip respiracion;
    public AudioClip[] linterna;
    public AudioClip bateria;
    public AudioClip[] lanzar;
    public AudioClip[] recoger;
    public AudioClip guardar;

    [Header("Casilleros, puertas, portón, panel")]
    public AudioClip casilleroAbre;
    public AudioClip casilleroCierra;
    public AudioClip casilleroPestillo;
    public AudioClip[] puertaAbre;
    public AudioClip[] puertaCierra;
    public AudioClip[] puertaCerrada;
    public AudioClip puertaLlave;
    [Tooltip("El monstruo entra de golpe por una puerta mientras persigue (y un susto lejano).")]
    public AudioClip puertaPortazo;
    public AudioClip portonAbre;
    public AudioClip portonCerrado;
    public AudioClip panelEncendido;
    public AudioClip panelInterruptor;
    public AudioClip panelNegado;
    public AudioClip panelZumbido;
    public AudioClip lamparas;

    [Header("Ambiente")]
    public AudioClip ambienteBase;
    public AudioClip[] ambienteCapas;
    public AudioClip goteo;
    public AudioClip[] sustos;

    [Header("Monstruo")]
    public AudioClip[] monstruoRespira;
    public AudioClip[] monstruoGrune;
    public AudioClip[] monstruoGrito;
    public AudioClip[] monstruoPaso;
    public AudioClip[] monstruoPasoCarne;
    public AudioClip monstruoJadeo;
    public AudioClip monstruoAtrapa;

    [Header("Tensión")]
    public AudioClip golpeSusto;
    public AudioClip inicioPersecucion;
    public AudioClip camaPersecucion;
    public AudioClip finPartida;
    [Tooltip("Campana grave al completar el nivel o escapar.")]
    public AudioClip finNivel;
    [Tooltip("Al ver al monstruo (Avistamiento): golpe grave (sintetizado, nuestro).")]
    public AudioClip avistamientoGolpe;
    [Tooltip("Al ver al monstruo: zumbido de oído (sintetizado, nuestro).")]
    public AudioClip avistamientoZumbido;

    [Header("Interfaz")]
    public AudioClip[] uiClic;
    public AudioClip uiAbrir;
    public AudioClip uiCerrar;
    public AudioClip[] uiCambiar;
    public AudioClip uiTick;
    public AudioClip uiSoltar;
    public AudioClip uiError;
    public AudioClip uiConfirmar;

    [Header("Volúmenes (0-1)")]
    [Range(0f, 1f)] public float volPasos = 0.45f;
    [Range(0f, 1f)] public float volMundo = 0.85f;
    [Range(0f, 1f)] public float volAmbiente = 0.35f;
    [Range(0f, 1f)] public float volSustos = 0.55f;
    [Range(0f, 1f)] public float volMonstruo = 1f;
    [Range(0f, 1f)] public float volTension = 0.7f;
    [Range(0f, 1f)] public float volCuerpo = 0.6f;
    [Range(0f, 1f)] public float volInterfaz = 0.5f;

    static BancoSonidos _cargado;

    public static BancoSonidos Cargar()
    {
        if (_cargado == null)
            _cargado = Resources.Load<BancoSonidos>(RutaResources);
        return _cargado;
    }

    public static AudioClip Azar(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return null;
        return clips[Random.Range(0, clips.Length)];
    }
}
