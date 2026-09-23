using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sonidos de una sola vez en 3D. El proyecto no tenía audio: esto es lo mínimo para no
/// repetir la misma configuración en cada script (caída con la distancia, 1.5 a 25 m, sin
/// doppler y con el tono movido un poco para que dos golpes iguales no se oigan clonados).
///
/// Los WAV salen de Kenney y Mixkit (`Documentacion juego/05-arte/audio/preparar.py`; los
/// primeros se sintetizaban con `sintetizar.py`).
/// </summary>
public static class Sonido
{
    public static AudioSource Reproducir(AudioClip clip, Vector3 punto, float volumen = 1f,
                                         float minDist = 1.5f, float maxDist = 25f,
                                         float tonoMin = 0.93f, float tonoMax = 1.07f)
    {
        if (clip == null)
            return null;

        var go = new GameObject("Sonido_" + clip.name);
        go.transform.position = punto;
        var src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.volume = Mathf.Clamp01(volumen);
        src.pitch = Random.Range(tonoMin, tonoMax);
        src.spatialBlend = 1f;
        Caida(src, minDist, maxDist);
        src.dopplerLevel = 0f;
        src.Play();
        Object.Destroy(go, clip.length / Mathf.Max(0.1f, src.pitch) + 0.15f);
        return src;
    }

    public static AudioClip Azar(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0)
            return null;

        AudioClip clip = clips[Random.Range(0, clips.Length)];
        return clip;
    }

    /// <summary>
    /// Caída con la distancia como la logarítmica de Unity (completo hasta min metros; al
    /// doble de distancia, la mitad…) pero que sí llega a cero en max. La de Unity, pasando
    /// max, se queda en min/max: la respiración del monstruo o el zumbido de un panel se oían
    /// bajito desde cualquier punto del edificio.
    /// </summary>
    public static void Caida(AudioSource s, float min, float max)
    {
        s.minDistance = min;
        s.maxDistance = max;
        s.rolloffMode = AudioRolloffMode.Custom;
        s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Curva(min / max));
    }

    static readonly Dictionary<int, AnimationCurve> Curvas = new();

    /// <summary>La curva va en distancia / max (0 a 1); r = min / max. Tramos rectos entre
    /// 16 puntos (más juntos cerca, donde cae rápido): sin rebotes arriba de 1.</summary>
    static AnimationCurve Curva(float r)
    {
        r = Mathf.Clamp(r, 0.01f, 0.9f);
        int clave = Mathf.RoundToInt(r * 1000f);
        if (Curvas.TryGetValue(clave, out AnimationCurve c))
            return c;

        const int N = 15;
        var x = new float[N + 1];
        var y = new float[N + 1];
        x[0] = 0f;
        y[0] = 1f;
        for (int k = 1; k <= N; k++)
        {
            x[k] = r * Mathf.Pow(1f / r, (k - 1) / (float)(N - 1));
            float desvanece = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, x[k]));
            y[k] = Mathf.Min(1f, r / x[k]) * desvanece;
        }

        var keys = new Keyframe[N + 1];
        for (int i = 0; i <= N; i++)
        {
            float entra = i > 0 ? (y[i] - y[i - 1]) / (x[i] - x[i - 1]) : 0f;
            float sale = i < N ? (y[i + 1] - y[i]) / (x[i + 1] - x[i]) : entra;
            keys[i] = new Keyframe(x[i], y[i], entra, sale);
        }
        c = new AnimationCurve(keys);
        Curvas[clave] = c;
        return c;
    }
}
