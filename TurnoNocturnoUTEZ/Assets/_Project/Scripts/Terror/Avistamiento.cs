using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tema de terror (2026-09-19): el momento de VER al monstruo (punto 4 de la referencia del
/// usuario: la criatura quieta al fondo del pasillo, en silueta contra la niebla).
///
/// Cuenta como "verlo" si está en pantalla, nada del edificio lo tapa y además se le ve: la
/// linterna le da, está junto a una lámpara viva o está a menos de 7 m. Si no se le había visto
/// en un rato:
///   · SonidosJuego.Avistamiento(): golpe grave y zumbido de oído; el edificio se calla un
///     momento y el corazón da un salto,
///   · la linterna titubea fuerte (~1.3 s): la mano tiembla, el foco falla.
/// Además, todo el tiempo:
///   · con el monstruo a menos de 12 m (aunque no se le vea) la linterna tiene interferencia,
///     más fuerte cuanto más cerca: avisa que está ahí antes de verlo,
///   · con poca batería (menos del 15 %) la linterna tropieza: con el HUD mínimo es la forma de
///     saberlo sin mirar una barra.
/// Se crea solo al cargar la primera escena (como SonidosJuego).
/// </summary>
public class Avistamiento : MonoBehaviour
{
    static Avistamiento _instancia;

    const float DistanciaVer = 28f;
    const float EntreSustos = 12f;       // no se repite si se le vio hace menos de esto
    const float RadioInterferencia = 12f;

    readonly List<EnemyBrain> _monstruos = new();
    float _proximaBusqueda;
    float _ultimaVezVisto = -100f;
    bool _visto;
    float _susto;                          // 1 al verlo, baja a 0 en 1.3 s
    float _apagonHasta, _proximoApagon;
    float _cambioSusto;
    bool _prendidaSusto = true;

    Camera _camara;
    FlashlightController _linterna;
    Light _foco;

    /// <summary>Si el jugador está viendo al monstruo ahora mismo.</summary>
    public static bool LoVe => _instancia != null && _instancia._visto;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        if (_instancia != null) return;
        var go = new GameObject("Avistamiento");
        DontDestroyOnLoad(go);
        _instancia = go.AddComponent<Avistamiento>();
    }

    void Update()
    {
        if (Time.timeScale < 0.01f)
            return;
        float t = Time.time;
        float dt = Time.deltaTime;

        if (_camara == null || !_camara.isActiveAndEnabled) _camara = Camera.main;
        if (_linterna == null)
        {
            _linterna = FindAnyObjectByType<FlashlightController>();
            _foco = _linterna != null ? _linterna.GetComponentInChildren<Light>(true) : null;
        }
        if (t >= _proximaBusqueda)
        {
            _proximaBusqueda = t + 1.5f;
            _monstruos.Clear();
            _monstruos.AddRange(FindObjectsByType<EnemyBrain>(FindObjectsInactive.Exclude));
        }
        if (_camara == null)
            return;

        // ¿se le ve?, ¿qué tan cerca está?
        float masCerca = float.MaxValue;
        float distanciaVisto = float.MaxValue;
        bool visto = false;
        foreach (EnemyBrain e in _monstruos)
        {
            if (e == null || !e.gameObject.activeInHierarchy) continue;
            Vector3 pecho = e.transform.position + Vector3.up * 1.3f;
            float d = Vector3.Distance(_camara.transform.position, pecho);
            masCerca = Mathf.Min(masCerca, d);
            if (d < DistanciaVer && SeVe(e, pecho, d))
            {
                visto = true;
                distanciaVisto = Mathf.Min(distanciaVisto, d);
            }
        }

        if (visto && !_visto && t - _ultimaVezVisto > EntreSustos)
        {
            float cercania = 1f - Mathf.Clamp01(distanciaVisto / DistanciaVer);
            SonidosJuego.Avistamiento(cercania);
            _susto = 1f;
            _cambioSusto = t;
        }
        if (visto) _ultimaVezVisto = t;
        _visto = visto;

        Titubeo(t, dt, masCerca);
    }

    /// <summary>En pantalla, sin nada del edificio enfrente y con luz para verlo.</summary>
    bool SeVe(EnemyBrain e, Vector3 pecho, float d)
    {
        Vector3 vp = _camara.WorldToViewportPoint(pecho);
        if (vp.z <= 0f || vp.x < 0.06f || vp.x > 0.94f || vp.y < 0.04f || vp.y > 0.96f)
            return false;

        Vector3 o = _camara.transform.position;
        Vector3 hacia = pecho - o;
        int mascara = Physics.DefaultRaycastLayers & ~((1 << 8) | (1 << 9));   // sin el cuerpo ni las manos del jugador
        if (Physics.Raycast(o, hacia / d, out RaycastHit golpe, d - 0.3f, mascara, QueryTriggerInteraction.Ignore)
            && !golpe.transform.IsChildOf(e.transform))
            return false;

        if (d < 7f)
            return true;
        // la linterna le da
        if (_linterna != null && _linterna.IsOn && _foco != null)
        {
            Vector3 desdeFoco = pecho - _foco.transform.position;
            if (desdeFoco.magnitude < _foco.range
                && Vector3.Angle(_foco.transform.forward, desdeFoco) < _foco.spotAngle * 0.5f)
                return true;
        }
        // está junto a una lámpara que sigue viva
        foreach (LamparaTerror l in LamparasCerca())
        {
            if (l != null && l.Nivel > 0.3f && (l.transform.position - pecho).sqrMagnitude < 36f)
                return true;
        }
        return false;
    }

    static LamparaTerror[] _lamparas = new LamparaTerror[0];
    static float _proximaLampara;

    static LamparaTerror[] LamparasCerca()
    {
        if (Time.time >= _proximaLampara)
        {
            _proximaLampara = Time.time + 2f;
            _lamparas = FindObjectsByType<LamparaTerror>(FindObjectsInactive.Exclude);
        }
        return _lamparas;
    }

    /// <summary>La linterna falla: batería baja, interferencia del monstruo y el susto.</summary>
    void Titubeo(float t, float dt, float masCerca)
    {
        if (_linterna == null)
            return;
        float k = 1f;

        // interferencia: más cerca, más fuerte (vaivén y apagones cortos)
        float cerca = 1f - Mathf.Clamp01(masCerca / RadioInterferencia);
        // batería baja: tropiezos sueltos, más seguidos mientras más se acaba
        float bateria = _linterna.CurrentBattery / Mathf.Max(0.01f, _linterna.MaxBattery);
        float baja = bateria < 0.15f ? 1f - bateria / 0.15f : 0f;
        float nervios = Mathf.Max(cerca, baja * 0.8f);
        if (nervios > 0f)
        {
            k *= 1f - nervios * 0.35f * Mathf.PerlinNoise(t * 9f, 0.37f);
            if (t >= _proximoApagon)
            {
                _apagonHasta = t + Random.Range(0.04f, 0.16f + 0.2f * nervios);
                _proximoApagon = t + Random.Range(0.3f, 3.5f) / (0.3f + nervios * 2.5f);
            }
            if (t < _apagonHasta)
                k *= Random.Range(0f, 0.25f);
        }

        // el susto de verlo: prende y apaga rápido ~1.3 s, y vuelve
        if (_susto > 0f)
        {
            if (t >= _cambioSusto)
            {
                _prendidaSusto = !_prendidaSusto;
                _cambioSusto = t + (_prendidaSusto ? Random.Range(0.03f, 0.12f) : Random.Range(0.02f, 0.09f));
            }
            k *= _prendidaSusto ? Random.Range(0.6f, 1f) : Random.Range(0f, 0.15f);
            _susto -= dt / 1.3f;
        }

        _linterna.Titubeo = k;
    }
}
