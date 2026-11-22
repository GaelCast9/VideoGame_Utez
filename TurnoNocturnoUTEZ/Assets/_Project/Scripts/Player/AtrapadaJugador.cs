using System.Collections;
using UnityEngine;

/// <summary>
/// La atrapada (2026-11-22, recta final paso 5). Antes, al atraparte salía la pantalla de GAME
/// OVER en el mismo cuadro: no se veía qué había pasado. Ahora hay un segundo de verdad:
///   · el jugador deja de mandar (y si estaba escondido, lo sacan del escondite),
///   · la cámara gira hacia la cabeza del monstruo en un cuarto de segundo,
///   · el monstruo se yergue y se lanza con los brazos por delante (CriaturaProcedural, estado
///     Catch); la imagen tiembla cada vez más y se cierra (el campo de visión se encoge),
///   · y entonces llega la pantalla de derrota, que congela el tiempo con la cámara así.
/// El rugido ya lo pone SonidosJuego al entrar el estado Catch.
/// </summary>
public class AtrapadaJugador : MonoBehaviour
{
    public static bool Activa { get; private set; }

    const float Duracion = 1.05f;

    EnemyBrain _monstruo;
    System.Action _alFinal;

    /// <summary>Empieza la secuencia sobre la cámara principal y llama alFinal al terminar.</summary>
    public static void Iniciar(EnemyBrain monstruo, System.Action alFinal)
    {
        Camera cam = Camera.main;
        if (cam == null || monstruo == null || Activa)
        {
            alFinal?.Invoke();
            return;
        }
        var a = cam.gameObject.AddComponent<AtrapadaJugador>();
        a._monstruo = monstruo;
        a._alFinal = alFinal;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() => Activa = false;     // el proyecto no recarga el dominio al dar Play

    IEnumerator Start()
    {
        Activa = true;

        // si estaba en un casillero, lo sacan (antes de quitarle el control: salir lo devuelve)
        var escondite = FindAnyObjectByType<PlayerHideController>();
        if (escondite != null && escondite.IsHidden) escondite.ExitHide();
        var motor = FindAnyObjectByType<PlayerMotor>();
        if (motor != null) motor.enabled = false;
        var mirada = FindAnyObjectByType<PlayerLook>();
        if (mirada != null) mirada.enabled = false;

        var criatura = _monstruo.GetComponentInChildren<CriaturaProcedural>();
        Camera cam = GetComponent<Camera>();
        float fov0 = cam.fieldOfView;
        Quaternion r0 = transform.rotation;
        float t = 0f;
        while (t < Duracion)
        {
            t += Time.unscaledDeltaTime;
            Vector3 cabeza = criatura != null && criatura.Cabeza != null
                ? criatura.Cabeza.position
                : _monstruo.transform.position + Vector3.up * 1.2f;
            Vector3 hacia = cabeza - transform.position;
            Quaternion mirar = hacia.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(hacia) : r0;
            Quaternion q = Quaternion.Slerp(r0, mirar, Mathf.SmoothStep(0f, 1f, t / 0.28f));

            // temblor que crece cuando se lanza (0.3 s) y el golpe al final
            float golpe = Mathf.Clamp01((t - 0.3f) / 0.25f);
            float temblor = 0.5f + 4.5f * golpe;
            q *= Quaternion.Euler((Mathf.PerlinNoise(t * 26f, 0.3f) - 0.5f) * temblor,
                                  (Mathf.PerlinNoise(1.7f, t * 26f) - 0.5f) * temblor,
                                  (Mathf.PerlinNoise(t * 19f, 7.1f) - 0.5f) * temblor * 1.6f);
            transform.rotation = q;
            cam.fieldOfView = Mathf.Lerp(fov0, fov0 - 14f, golpe);
            yield return null;
        }

        Activa = false;
        _alFinal?.Invoke();
        Destroy(this);
    }

    void OnDestroy()
    {
        Activa = false;
    }
}
