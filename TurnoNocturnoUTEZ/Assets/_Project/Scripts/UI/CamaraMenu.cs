using UnityEngine;

/// <summary>
/// Fondo del menú principal (2026-11-22): la cámara "respira" en el pasillo de Docencia 4. Avanza
/// y retrocede muy despacio y se balancea apenas, como alguien parado a la entrada del pasillo
/// sin decidirse a entrar. Usa el tiempo sin escala (el menú puede venir de una pausa).
/// </summary>
public class CamaraMenu : MonoBehaviour
{
    [Tooltip("Metros que avanza y retrocede a lo largo de su vista.")]
    public float recorrido = 1.6f;
    [Tooltip("Segundos de ida y vuelta.")]
    public float periodo = 46f;
    [Tooltip("Grados de balanceo (la mitad en vertical).")]
    public float balanceo = 1.4f;

    Vector3 _base;
    Quaternion _rotacion;

    void Awake()
    {
        _base = transform.position;
        _rotacion = transform.rotation;
    }

    void Update()
    {
        float t = Time.unscaledTime;
        float k = Mathf.Sin(t * 2f * Mathf.PI / Mathf.Max(1f, periodo));
        Vector3 mano = new Vector3(Mathf.PerlinNoise(t * 0.31f, 0.7f) - 0.5f, (Mathf.PerlinNoise(2.3f, t * 0.27f) - 0.5f) * 0.6f, 0f) * 0.07f;
        transform.position = _base + _rotacion * (Vector3.forward * (k * recorrido) + mano);
        transform.rotation = _rotacion * Quaternion.Euler(
            (Mathf.PerlinNoise(t * 0.19f, 5.1f) - 0.5f) * balanceo,
            (Mathf.PerlinNoise(9.4f, t * 0.16f) - 0.5f) * balanceo * 2f, 0f);
    }
}
