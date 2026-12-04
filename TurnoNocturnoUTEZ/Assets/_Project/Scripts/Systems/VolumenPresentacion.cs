using UnityEngine;

/// <summary>
/// (2026-12-03) El volumen del video de presentación (<see cref="Presentacion"/>). El juego está
/// mezclado para jugar con audífonos y a oscuras: el ambiente va bajito para que los sustos
/// peguen. En una bocina de salón eso casi no se oye. Este filtro va en el AudioListener solo
/// durante la presentación: sube la mezcla completa (<see cref="Ganancia"/>) y un limitador
/// suave evita que los rugidos y los golpes saturen. No cambia nada al jugar.
/// </summary>
[RequireComponent(typeof(AudioListener))]
public class VolumenPresentacion : MonoBehaviour
{
    /// <summary>Ganancia en dB que se le da a toda la mezcla.</summary>
    public static float Ganancia = 0f;

    const float Techo = 0.84f;          // -1.5 dBFS: margen para el AAC del video
    const float Suelta = 0.25f;         // s

    float _envolvente;
    int _hz;

    void Awake() => _hz = AudioSettings.outputSampleRate;

    void OnAudioFilterRead(float[] datos, int canales)
    {
        float g = Mathf.Pow(10f, Ganancia / 20f);
        if (g <= 1.0001f && Ganancia <= 0f)
            return;
        float kSuelta = 1f - Mathf.Exp(-1f / (Suelta * _hz));
        for (int i = 0; i < datos.Length; i += canales)
        {
            float pico = 0f;
            for (int c = 0; c < canales; c++)
                pico = Mathf.Max(pico, Mathf.Abs(datos[i + c] * g));
            // ataque instantáneo (ningún golpe pasa del techo) y suelta lenta (no "bombea")
            _envolvente = pico > _envolvente ? pico : _envolvente + (pico - _envolvente) * kSuelta;
            float reduccion = _envolvente > Techo ? Techo / _envolvente : 1f;
            for (int c = 0; c < canales; c++)
                datos[i + c] = Mathf.Clamp(datos[i + c] * g * reduccion, -Techo, Techo);
        }
    }
}
