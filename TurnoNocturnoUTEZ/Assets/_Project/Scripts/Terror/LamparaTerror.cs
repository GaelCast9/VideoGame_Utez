using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tema de terror (2026-09-19): una lámpara que sigue viva en el pasillo abandonado. La luz y su
/// tubo (la malla emisiva, por MaterialPropertyBlock) parpadean juntos:
///   · Tenue: prendida, amarillenta y débil; de vez en cuando una caída corta,
///   · Parpadea: el tubo fluorescente que falla: ráfagas de prendido y apagado, a veces se
///     queda apagado un rato,
///   · Muriendo: casi siempre apagada; cada tanto el arrancador intenta: dos o tres destellos.
/// Si el monstruo pasa a menos de `radioMonstruo`, cualquier lámpara se vuelve loca (la
/// criatura "chupa" la corriente): avisa que viene antes de verla.
/// La pone la capa de terror (Tools → TurnoNocturno → Tema); en el editor se ve quieta.
/// </summary>
[RequireComponent(typeof(Light))]
public class LamparaTerror : MonoBehaviour
{
    public enum Modo { Tenue, Parpadea, Muriendo }

    public Modo modo = Modo.Tenue;
    [Tooltip("La malla del tubo (emisiva) que se prende y apaga con la luz.")]
    public Renderer tubo;
    [Tooltip("A esta distancia del monstruo la lámpara parpadea sola.")]
    public float radioMonstruo = 7f;
    [Tooltip("Afuera (farolas del nivel 3): no hay pisos; cuenta solo la distancia en planta.")]
    public bool alAireLibre;

    static readonly int EmisionId = Shader.PropertyToID("_EmissionColor");
    static readonly List<Transform> Monstruos = new();
    static float _proximaBusqueda;

    Light _luz;
    float _intensidad;
    Color _emision;
    MaterialPropertyBlock _mpb;
    float _k = 1f;
    float _hasta;        // fin del estado actual
    bool _rafaga;        // en ráfaga de parpadeo
    bool _prendida = true;
    float _cambio;       // próximo cambio dentro de la ráfaga
    float _finRafaga;
    float _semilla;

    /// <summary>Qué tan "prendida" está ahora (0..1): lo usan otros (sonido, susto).</summary>
    public float Nivel => _k;

    void Awake()
    {
        _luz = GetComponent<Light>();
        _intensidad = _luz.intensity;
        _semilla = Random.value * 100f;
        if (tubo != null)
        {
            // (2026-11-21) una farola es poste + globo en un solo renderer: el brillo sale del
            // material que tiene la emisión prendida, no del primero
            Material fuente = null;
            foreach (Material m in tubo.sharedMaterials)
                if (m != null && m.HasProperty(EmisionId) && m.IsKeywordEnabled("_EMISSION")) { fuente = m; break; }
            if (fuente == null) fuente = tubo.sharedMaterial;
            if (fuente != null && fuente.HasProperty(EmisionId))
                _emision = fuente.GetColor(EmisionId);
        }
        _mpb = new MaterialPropertyBlock();
        _hasta = Time.time + Random.Range(0.5f, 4f);
        if (modo == Modo.Muriendo) _prendida = false;
    }

    void OnDisable()
    {
        if (tubo != null) tubo.SetPropertyBlock(null);
        if (_luz != null) _luz.intensity = _intensidad;
    }

    void Update()
    {
        float t = Time.time;
        bool loca = MonstruoCerca();

        switch (modo)
        {
            case Modo.Tenue:
                // zumbido: casi quieta, con una caída corta muy de vez en cuando
                _k = 0.93f + 0.07f * Mathf.PerlinNoise(_semilla, t * 3f);
                if (!loca && t > _hasta)
                {
                    _hasta = t + Random.Range(6f, 18f);
                    _rafaga = true;
                    _cambio = t;
                    _finRafaga = t + Random.Range(0.08f, 0.25f);
                }
                break;
            case Modo.Parpadea:
                if (!_rafaga && t > _hasta)
                {
                    _rafaga = true;
                    _cambio = t;
                    _finRafaga = t + Random.Range(0.3f, 1.6f);
                }
                if (!_rafaga) _k = _prendida ? 0.9f + 0.1f * Mathf.PerlinNoise(_semilla, t * 5f) : 0f;
                break;
            case Modo.Muriendo:
                if (!_rafaga && t > _hasta)
                {
                    _rafaga = true;
                    _cambio = t;
                    _finRafaga = t + Random.Range(0.15f, 0.6f);
                }
                if (!_rafaga) _k = 0f;
                break;
        }

        if (loca && !_rafaga)
        {
            _rafaga = true;
            _cambio = t;
            _finRafaga = t + Random.Range(0.4f, 1.0f);
        }

        if (_rafaga)
        {
            if (t >= _cambio)
            {
                _prendida = !_prendida;
                _cambio = t + (_prendida ? Random.Range(0.02f, 0.12f) : Random.Range(0.03f, 0.18f));
                // el arrancador truena al volver a prender (no en cada destello de la tenue)
                if (_prendida && modo != Modo.Tenue && Random.value < 0.6f)
                    SonidosJuego.Chispazo(transform.position);
            }
            _k = _prendida ? Random.Range(0.55f, 1f) : Random.Range(0f, 0.06f);
            if (t >= _finRafaga)
            {
                _rafaga = false;
                switch (modo)
                {
                    case Modo.Tenue:
                        _prendida = true;
                        break;
                    case Modo.Parpadea:
                        // a veces se queda apagada un rato antes de volver
                        _prendida = Random.value > 0.25f;
                        _hasta = t + (_prendida ? Random.Range(1.5f, 7f) : Random.Range(0.4f, 2.5f));
                        break;
                    case Modo.Muriendo:
                        _prendida = false;
                        _hasta = t + Random.Range(2.5f, 9f);
                        break;
                }
            }
        }

        _luz.intensity = _intensidad * _k;
        _luz.enabled = _k > 0.01f;
        if (tubo != null)
        {
            tubo.GetPropertyBlock(_mpb);
            _mpb.SetColor(EmisionId, _emision * (0.04f + 0.96f * _k));
            tubo.SetPropertyBlock(_mpb);
        }
    }

    bool MonstruoCerca()
    {
        if (Time.time >= _proximaBusqueda)
        {
            _proximaBusqueda = Time.time + 2f;
            Monstruos.Clear();
            foreach (EnemyBrain e in FindObjectsByType<EnemyBrain>(FindObjectsInactive.Exclude))
                Monstruos.Add(e.transform);
        }
        float r2 = radioMonstruo * radioMonstruo;
        Vector3 p = transform.position;
        // (planta alta, 2026-11-21) la lámpara cuelga del plafón de SU piso: el monstruo de arriba
        // le queda a menos de un metro, pero ya no está en ese piso. Piso = altura / 3.50.
        int piso = Mathf.FloorToInt(p.y / 3.5f);
        foreach (Transform m in Monstruos)
        {
            if (m == null) continue;
            Vector3 d = m.position - p;
            if (alAireLibre)
            {
                d.y = 0f;
                if (d.sqrMagnitude < r2) return true;
            }
            else if (Mathf.FloorToInt((m.position.y + 0.5f) / 3.5f) == piso && d.sqrMagnitude < r2)
                return true;
        }
        return false;
    }
}
