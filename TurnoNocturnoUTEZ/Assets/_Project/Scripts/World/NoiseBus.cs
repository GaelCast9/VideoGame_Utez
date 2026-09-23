using System;
using UnityEngine;

/// <summary>
/// Paquete de datos de un ruido en el mundo (pasos, puerta, objeto lanzado…).
/// </summary>
public readonly struct NoiseEvent
{
    public readonly Vector3 Position;
    public readonly float Range;
    public readonly string Tag;
    public readonly GameObject Source;

    public NoiseEvent(Vector3 position, float range, string tag, GameObject source)
    {
        Position = position;
        Range = range;
        Tag = tag;
        Source = source;
    }
}

/// <summary>
/// Bus global de ruido. Cualquiera emite; la IA (y debug) se suscribe.
/// Desacopla Player/World del Enemy sin FindObjectOfType.
/// </summary>
public static class NoiseBus
{
    public static event Action<NoiseEvent> OnNoise;

    public static void Emit(Vector3 position, float range, string tag, GameObject source = null)
    {
        if (range <= 0f)
            return;

        OnNoise?.Invoke(new NoiseEvent(position, range, tag, source));
    }
}
