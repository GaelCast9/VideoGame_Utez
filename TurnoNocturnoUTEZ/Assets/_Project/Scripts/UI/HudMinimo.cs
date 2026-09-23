using UnityEngine;

/// <summary>
/// La interfaz que solo aparece cuando hace falta (2026-09-19). Es el punto 1 de la referencia
/// del usuario: sin HUD, la pantalla es la mano con la linterna y el pasillo; el jugador no
/// "lee" su estado, lo siente (respira agitado, la linterna titubea), y eso lo deja más expuesto.
///   · barra rápida: aparece al cambiar de objeto o recoger algo, y se va,
///   · estamina: mientras se gasta o se recupera,
///   · batería: al prender, apagar o recargar la linterna, y siempre cuando queda poca,
///   · mira: un punto casi invisible, solo si hay algo con qué interactuar o se lleva algo
///     para lanzar.
/// Se cambia en Pausa → Opciones (se guarda en PlayerPrefs). Con el HUD completo todo se ve
/// siempre, como antes.
/// </summary>
public static class HudMinimo
{
    const string Clave = "tn_hud_minimo";
    static int _cache = -1;

    public static bool Activo
    {
        get
        {
            if (_cache < 0) _cache = PlayerPrefs.GetInt(Clave, 1);
            return _cache == 1;
        }
        set
        {
            _cache = value ? 1 : 0;
            PlayerPrefs.SetInt(Clave, _cache);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Opacidad de algo que se muestra desde `desde` (tiempo sin escala) durante
    /// `dura` segundos: entra rápido y se desvanece en 0.6 s.</summary>
    public static float Alfa(float desde, float dura)
    {
        float t = Time.unscaledTime - desde;
        if (t < 0f) return 0f;
        if (t < 0.12f) return t / 0.12f;
        if (t < dura) return 1f;
        return Mathf.Clamp01(1f - (t - dura) / 0.6f);
    }
}
