using UnityEngine;

/// <summary>
/// Fase 7.3 — El rebote de la linterna sobre las manos (2026-09-18, ronda 5).
///
/// La linterna alumbra hacia adelante y las manos quedan detrás de su foco: en el pasillo
/// oscuro solo les llegaba el ambiente, planas ("de madera"). En la vida real el círculo de luz
/// en la pared regresa y le da de frente a quien la sostiene: más cuanto más cerca está la pared.
///
/// Aquí se busca dónde pega el haz y se le pasa ese punto al shader de la piel
/// (TurnoNocturno/PielFP) como una luz puntual sin sombra que SOLO ven las manos (una luz de la
/// escena ahí haría un manchón en la pared). La intensidad es la de la linterna por lo que
/// devuelve una pared típica; la caída con la distancia la hace el shader. Se apaga con la
/// linterna y baja con ella al esconderse (FlashlightController le baja la intensidad).
/// </summary>
public class ReboteLinterna : MonoBehaviour
{
    [Tooltip("El foco de la linterna. Si falta, la Light de este objeto.")]
    [SerializeField] Light fuente;
    [SerializeField] float alcance = 14f;
    [Tooltip("Qué tanto de la luz de la linterna regresa de la pared (albedo por el tamaño del círculo).")]
    [SerializeField] float fuerza = 0.13f;
    [Tooltip("Qué tan delante de la pared queda el punto (la pared no es un foco: la luz sale de todo el círculo).")]
    [SerializeField] float separacion = 0.25f;
    [SerializeField] LayerMask capas = Physics.DefaultRaycastLayers;

    static readonly int PosId = Shader.PropertyToID("_TN_RebotePos");
    static readonly int ColorId = Shader.PropertyToID("_TN_ReboteColor");
    Vector3 _punto;
    float _intensidad;
    bool _primera = true;

    void Awake()
    {
        if (fuente == null) fuente = GetComponent<Light>();
    }

    void OnDisable()
    {
        Shader.SetGlobalVector(PosId, Vector4.zero);
    }

    void LateUpdate()
    {
        float objetivo = 0f;
        Vector3 punto = _punto;
        if (fuente != null && fuente.enabled && fuente.isActiveAndEnabled && fuente.intensity > 0.001f)
        {
            Transform f = fuente.transform;
            if (Physics.Raycast(f.position, f.forward, out RaycastHit hit, alcance, capas, QueryTriggerInteraction.Ignore))
            {
                punto = hit.point + hit.normal * separacion;
                objetivo = fuente.intensity * fuerza;
            }
        }
        // sin saltos cuando el haz pasa de una pared a otra
        float k = _primera ? 1f : 1f - Mathf.Exp(-Time.deltaTime * 14f);
        _punto = Vector3.Lerp(_punto, punto, k);
        _intensidad = Mathf.Lerp(_intensidad, objetivo, k);
        _primera = false;

        // (como vector: ya va en lineal, igual que el color de las luces de URP)
        Color c = fuente != null ? fuente.color.linear : Color.white;
        Shader.SetGlobalVector(PosId, new Vector4(_punto.x, _punto.y, _punto.z, _intensidad));
        Shader.SetGlobalVector(ColorId, new Vector4(c.r, c.g, c.b, 1f));
    }
}
