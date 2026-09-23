using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Tema de terror (2026-09-19): los ajustes de la niebla volumétrica, como parte del perfil de
/// posproceso (Art/Terror/Volumen_Terror.asset). La dibuja NieblaVolumetrica (renderer feature del
/// PC_Renderer); sin este componente en el volumen, o con densidad 0 (la versión normal), no
/// cuesta nada.
/// La niebla es aire con polvo: se come lo lejano (el fondo del pasillo se pierde) y agarra la luz
/// de las lámparas y de la linterna (el haz se ve, las lámparas tienen halo) con sus sombras: lo
/// que se interpone en el haz lo corta, y al fondo el monstruo queda en silueta contra la niebla
/// iluminada.
/// </summary>
[Serializable, VolumeComponentMenu("TurnoNocturno/Niebla de terror")]
[SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
public sealed class NieblaTerror : VolumeComponent, IPostProcessComponent
{
    [Tooltip("Qué tan espesa (extinción por metro). 0 = sin niebla.")]
    public ClampedFloatParameter densidad = new(0f, 0f, 0.3f);

    [Tooltip("La luz que la niebla toma del ambiente, lejos de cualquier lámpara.")]
    public ColorParameter ambiente = new(new Color(0.010f, 0.012f, 0.012f), true, false, true);

    [Tooltip("Cuánto brilla con las lámparas y la linterna.")]
    public ClampedFloatParameter luz = new(1f, 0f, 8f);

    [Tooltip("Hacia adelante (> 0): brilla más al mirar hacia la luz, como el polvo de verdad.")]
    public ClampedFloatParameter anisotropia = new(0.5f, -0.9f, 0.95f);

    [Tooltip("Más espesa junto al piso: metros en que cae a un tercio.")]
    public ClampedFloatParameter caidaAltura = new(1.4f, 0.1f, 10f);

    [Tooltip("Jirones: qué tanto varía de un lugar a otro.")]
    public ClampedFloatParameter jirones = new(0.6f, 0f, 1f);

    [Tooltip("Qué tan rápido se mueven los jirones.")]
    public ClampedFloatParameter velocidad = new(0.06f, 0f, 1f);

    [Tooltip("Hasta dónde se calcula (m). Más allá, lo que haya ya se perdió en la niebla.")]
    public ClampedFloatParameter distancia = new(40f, 5f, 150f);

    [Tooltip("Pasos por rayo (más = menos grano, más caro).")]
    public ClampedIntParameter pasos = new(28, 8, 64);

    public bool IsActive() => active && densidad.value > 0f;
}
