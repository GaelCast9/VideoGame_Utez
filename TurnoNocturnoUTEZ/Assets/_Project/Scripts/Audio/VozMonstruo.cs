using UnityEngine;

/// <summary>
/// Fase 7.3 — Lo que se oye del monstruo (2026-09-18, ronda 7). Lo pone SonidosJuego en cada
/// EnemyBrain al empezar el nivel.
///
///   · respira todo el tiempo (una respiración tras otra, con pausas), en 3D: se le oye
///     acercarse antes de verlo,
///   · gruñe de vez en cuando mientras ronda o busca,
///   · al empezar a perseguirte grita; al investigar un ruido jadea; al atraparte ruge,
///   · pasos: cada vez que una pata se planta (CriaturaProcedural.Pisada), un golpe pesado en
///     ese punto; las manos pisan más suave, como carne.
/// </summary>
public class VozMonstruo : MonoBehaviour
{
    EnemyBrain _cerebro;
    CriaturaProcedural _cuerpo;
    BancoSonidos _banco;
    AudioSource _voz;
    AudioSource[] _pasos;
    int _siguientePaso;
    float _proximaRespiracion, _proximoGrunido;

    public void Iniciar(EnemyBrain cerebro, BancoSonidos banco)
    {
        _cerebro = cerebro;
        _banco = banco;
        _cuerpo = cerebro.GetComponentInChildren<CriaturaProcedural>(true);

        // la voz sale de la cabeza (a 1.6 m); se oye lejos: en un pasillo vacío eso es lo que da miedo
        var cabeza = new GameObject("Voz");
        cabeza.transform.SetParent(transform, false);
        cabeza.transform.localPosition = new Vector3(0f, 1.6f, 0.3f);
        _voz = Fuente(cabeza, 2.5f, 32f);
        _pasos = new AudioSource[4];
        for (int i = 0; i < _pasos.Length; i++)
        {
            var go = new GameObject("Paso" + i);
            go.transform.SetParent(transform, false);
            _pasos[i] = Fuente(go, 1.5f, 24f);
        }

        _cerebro.CambioEstado += AlCambiar;
        if (_cuerpo != null) _cuerpo.Pisada += AlPisar;
        _proximaRespiracion = Time.time + Random.Range(0.5f, 2f);
        _proximoGrunido = Time.time + Random.Range(5f, 10f);
    }

    void OnDestroy()
    {
        if (_cerebro != null) _cerebro.CambioEstado -= AlCambiar;
        if (_cuerpo != null) _cuerpo.Pisada -= AlPisar;
    }

    internal static AudioSource Fuente(GameObject go, float min, float max)
    {
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 1f;
        Sonido.Caida(s, min, max);   // del otro lado del edificio no se le oye
        s.dopplerLevel = 0f;
        return s;
    }

    bool Persigue => _cerebro != null && _cerebro.CurrentState == EnemyBrain.State.Chase;

    void Update()
    {
        if (_banco == null || _cerebro == null || !_cerebro.isActiveAndEnabled) return;
        float t = Time.time;
        float vol = _banco.volMonstruo;

        // respiración: una tras otra; persiguiendo, más fuerte y sin pausa
        if (t >= _proximaRespiracion && !_voz.isPlaying)
        {
            AudioClip r = BancoSonidos.Azar(_banco.monstruoRespira);
            if (r != null)
            {
                _voz.pitch = Random.Range(0.9f, 1.05f);
                _voz.PlayOneShot(r, vol * (Persigue ? 0.95f : 0.6f));
                _proximaRespiracion = t + r.length / _voz.pitch + (Persigue ? 0.1f : Random.Range(0.8f, 2.8f));
            }
        }

        // gruñidos sueltos mientras ronda o busca
        if (t >= _proximoGrunido && !Persigue)
        {
            _proximoGrunido = t + Random.Range(7f, 16f);
            AudioClip g = BancoSonidos.Azar(_banco.monstruoGrune);
            if (g != null)
            {
                _voz.pitch = Random.Range(0.85f, 1.0f);
                _voz.PlayOneShot(g, vol * 0.85f);
                _proximaRespiracion = Mathf.Max(_proximaRespiracion, t + g.length + 0.5f);
            }
        }
    }

    void AlCambiar(EnemyBrain.State estado)
    {
        if (_banco == null) return;
        float vol = _banco.volMonstruo;
        switch (estado)
        {
            case EnemyBrain.State.Chase:
                AudioClip grito = BancoSonidos.Azar(_banco.monstruoGrito);
                if (grito == null) break;
                _voz.Stop();
                _voz.pitch = Random.Range(0.92f, 1.02f);
                _voz.PlayOneShot(grito, vol);
                _proximaRespiracion = Time.time + 2.2f;
                break;
            case EnemyBrain.State.Investigate:
                if (_banco.monstruoJadeo != null)
                {
                    _voz.pitch = 1f;
                    _voz.PlayOneShot(_banco.monstruoJadeo, vol * 0.8f);
                }
                break;
            case EnemyBrain.State.Catch:
                _voz.Stop();
                _voz.pitch = 0.95f;
                if (_banco.monstruoAtrapa != null) _voz.PlayOneShot(_banco.monstruoAtrapa, vol);
                break;
        }
    }

    void AlPisar(Vector3 punto, bool mano)
    {
        if (_banco == null) return;
        AudioClip c = mano ? BancoSonidos.Azar(_banco.monstruoPasoCarne) : BancoSonidos.Azar(_banco.monstruoPaso);
        if (c == null) return;
        AudioSource s = _pasos[_siguientePaso];
        _siguientePaso = (_siguientePaso + 1) % _pasos.Length;
        s.transform.position = punto;
        s.pitch = Random.Range(0.85f, 1.05f);
        s.PlayOneShot(c, _banco.volMonstruo * (mano ? 0.45f : 0.75f) * (Persigue ? 1.25f : 1f));
    }
}
