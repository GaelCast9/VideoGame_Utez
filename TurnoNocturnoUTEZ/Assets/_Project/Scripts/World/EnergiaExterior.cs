using System.Collections;
using UnityEngine;

/// <summary>
/// Nivel 3 (2026-11-21): el estacionamiento está sin corriente. Al poner el fusible en el
/// gabinete (<see cref="ElectricalPanel.OnPowerRestored"/>):
///   · las farolas del estacionamiento prenden una por una, parpadeando como lámparas de
///     vapor que arrancan, y luego quedan con su <see cref="LamparaTerror"/> (tenue, y se
///     vuelven locas si pasa el monstruo),
///   · la baliza ámbar del portón gira mientras el portón abre.
/// Lo arma <c>Tools → TurnoNocturno → Nivel 3</c>; aquí no se busca nada por nombre.
/// </summary>
public class EnergiaExterior : MonoBehaviour
{
    [Tooltip("Luces de las farolas del estacionamiento (apagadas hasta que hay corriente).")]
    public Light[] farolas;
    [Tooltip("La malla de cada farola (su globo brilla con la luz).")]
    public Renderer[] globos;
    public Light baliza;
    public Renderer balizaMalla;
    [ColorUsage(false, true)] public Color emisionBaliza = new(4f, 1.6f, 0.1f);
    [Tooltip("Vueltas por segundo del haz de la baliza.")]
    public float giroBaliza = 0.9f;
    [Tooltip("LED del gabinete: rojo que parpadea sin corriente, verde fijo con ella.")]
    public Light testigo;
    public Color testigoConCorriente = new(0.15f, 1f, 0.25f);

    static readonly int EmisionId = Shader.PropertyToID("_EmissionColor");
    MaterialPropertyBlock _mpb;
    bool _hayCorriente;
    float _intensidadBaliza;

    void Awake()
    {
        _mpb = new MaterialPropertyBlock();
        if (baliza != null)
        {
            _intensidadBaliza = baliza.intensity;
            baliza.enabled = false;
        }
        for (int i = 0; i < farolas.Length; i++)
            Prender(i, 0f);
        Brillo(balizaMalla, Color.black);
    }

    void OnEnable() => ElectricalPanel.OnPowerRestored += HayCorriente;
    void OnDisable() => ElectricalPanel.OnPowerRestored -= HayCorriente;

    void HayCorriente()
    {
        if (_hayCorriente) return;
        _hayCorriente = true;
        for (int i = 0; i < farolas.Length; i++)
            StartCoroutine(Arrancar(i, 0.25f + i * 0.45f + Random.Range(0f, 0.3f)));
        if (baliza != null) baliza.enabled = true;
        if (testigo != null)
        {
            testigo.enabled = true;
            testigo.color = testigoConCorriente;
            testigo.intensity *= 0.6f;
        }
    }

    IEnumerator Arrancar(int i, float espera)
    {
        yield return new WaitForSeconds(espera);
        int destellos = Random.Range(3, 6);
        for (int k = 0; k < destellos; k++)
        {
            Prender(i, Random.Range(0.4f, 1f));
            yield return new WaitForSeconds(Random.Range(0.04f, 0.12f));
            Prender(i, 0f);
            yield return new WaitForSeconds(Random.Range(0.08f, 0.35f));
        }
        Prender(i, 1f);
        // desde aquí la lleva LamparaTerror (ya leyó su intensidad y su brillo en Awake)
        LamparaTerror lt = farolas[i] != null ? farolas[i].GetComponent<LamparaTerror>() : null;
        if (lt != null) lt.enabled = true;
    }

    void Prender(int i, float k)
    {
        Light l = farolas[i];
        if (l == null) return;
        LamparaTerror lt = l.GetComponent<LamparaTerror>();
        if (lt != null && lt.enabled) return;
        // apagada solo se deshabilita: LamparaTerror lee la intensidad en su Awake, y el orden de
        // los Awake entre objetos no está garantizado
        if (!_intensidades.ContainsKey(l)) _intensidades[l] = l.intensity;
        l.enabled = k > 0.01f;
        if (k > 0.01f) l.intensity = _intensidades[l] * k;
        Renderer r = i < globos.Length ? globos[i] : null;
        if (r == null) return;
        if (k <= 0.01f) Brillo(r, Color.black);
        else if (k < 0.99f) Brillo(r, EmisionDe(r) * k);
        else r.SetPropertyBlock(null);          // el material ya trae su brillo
    }

    readonly System.Collections.Generic.Dictionary<Light, float> _intensidades = new();

    static Color EmisionDe(Renderer r)
    {
        foreach (Material m in r.sharedMaterials)
            if (m != null && m.HasProperty(EmisionId) && m.IsKeywordEnabled("_EMISSION"))
                return m.GetColor(EmisionId);
        return Color.black;
    }

    void Brillo(Renderer r, Color c)
    {
        if (r == null) return;
        r.GetPropertyBlock(_mpb);
        _mpb.SetColor(EmisionId, c);
        r.SetPropertyBlock(_mpb);
    }

    void Update()
    {
        if (!_hayCorriente)
        {
            // destello corto cada 1.2 s: llama la atención sin alumbrar
            if (testigo != null) testigo.enabled = Mathf.Repeat(Time.time, 1.2f) < 0.18f;
            return;
        }
        if (baliza == null) return;
        // el haz gira: un foco que da vueltas sobre el poste, y el domo late con él
        baliza.transform.Rotate(0f, 360f * giroBaliza * Time.deltaTime, 0f, Space.World);
        float pulso = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * giroBaliza));
        baliza.intensity = _intensidadBaliza * pulso;
        Brillo(balizaMalla, emisionBaliza * pulso);
    }
}
