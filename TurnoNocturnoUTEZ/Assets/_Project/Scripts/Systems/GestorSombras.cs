using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Rendimiento (2026-09-23). El edificio tiene ~35 lámparas por planta y el tema de terror le
/// daba sombras suaves a TODAS las que quedan vivas. Una luz de punto con sombras cuesta SEIS
/// mapas de sombra por frame: con 7 lámparas el atlas de 2048 ya no daba y URP bajaba la
/// resolución a la cuarta parte (el aviso "Reduced additional punctual light shadows...").
///
/// Este gestor deja que solo las <see cref="maxSombras"/> lámparas MÁS CERCANAS a la cámara
/// proyecten sombra; las demás siguen alumbrando igual, sin sombra. Las que quedan lejísimos
/// se apagan del todo (solo las del tema de terror: son objetos sueltos que únicamente llevan
/// la luz, así que se puede desactivar el objeto entero).
///
/// OJO: <see cref="LamparaTerror"/> escribe `luz.enabled` en CADA frame para el parpadeo. Por eso
/// las lejanas se apagan desactivando el GameObject, no la luz: si no, se vuelven a prender solas.
///
/// La lista se rehace solo cuando se carga o descarga una escena, no cada frame.
/// </summary>
[DefaultExecutionOrder(-50)]
public class GestorSombras : MonoBehaviour
{
    [Tooltip("Cuántas lámparas pueden proyectar sombra a la vez (la linterna no cuenta).")]
    [SerializeField] int maxSombras = 2;

    [Tooltip("Más lejos de esto se desactiva la lámpara entera (solo las del tema de terror).")]
    [SerializeField] float distanciaApagado = 28f;

    [Tooltip("Más lejos de esto no hay sombras aunque sobre cupo.")]
    [SerializeField] float distanciaSombra = 16f;

    [Tooltip("Cada cuánto se revisa (s). No hace falta cada frame.")]
    [SerializeField] float intervalo = 0.25f;

    readonly List<Light> _luces = new();
    readonly List<LamparaTerror> _parpadeo = new();
    readonly List<int> _orden = new();
    float _t;
    bool _sucio = true;

    public int MaxSombras { get => maxSombras; set { maxSombras = Mathf.Max(0, value); _t = 0f; } }

    void OnEnable()
    {
        SceneManager.sceneLoaded += AlCargar;
        SceneManager.sceneUnloaded += AlDescargar;
        _sucio = true;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= AlCargar;
        SceneManager.sceneUnloaded -= AlDescargar;
    }

    void AlCargar(Scene s, LoadSceneMode m) => _sucio = true;
    void AlDescargar(Scene s) => _sucio = true;

    /// <summary>Que vuelva a mirar qué luces hay (lo llama el cargador de salas).</summary>
    public void Revisar() => _sucio = true;

    void Recolectar()
    {
        _sucio = false;
        _luces.Clear();
        _parpadeo.Clear();
        // Include: algunas están desactivadas por este mismo gestor y tienen que volver.
        var todas = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Light l in todas)
        {
            if (l == null || l.type != LightType.Point) continue;
            _luces.Add(l);
            _parpadeo.Add(l.GetComponent<LamparaTerror>());
        }
    }

    void Update()
    {
        _t -= Time.unscaledDeltaTime;
        if (_t > 0f) return;
        _t = intervalo;

        if (_sucio) Recolectar();

        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 p = cam.transform.position;

        _orden.Clear();
        for (int i = 0; i < _luces.Count; i++)
        {
            if (_luces[i] == null) { _sucio = true; continue; }
            _orden.Add(i);
        }

        float apagado2 = distanciaApagado * distanciaApagado;
        float sombra2 = distanciaSombra * distanciaSombra;

        // las N más cercanas, por selección directa (son pocas y no aloja memoria)
        int cupo = Mathf.Min(maxSombras, _orden.Count);
        for (int k = 0; k < cupo; k++)
        {
            int mejor = k;
            float d2Mejor = float.MaxValue;
            for (int j = k; j < _orden.Count; j++)
            {
                float d2 = (_luces[_orden[j]].transform.position - p).sqrMagnitude;
                if (d2 < d2Mejor) { d2Mejor = d2; mejor = j; }
            }
            (_orden[k], _orden[mejor]) = (_orden[mejor], _orden[k]);
        }

        for (int j = 0; j < _orden.Count; j++)
        {
            int i = _orden[j];
            Light l = _luces[i];
            float d2 = (l.transform.position - p).sqrMagnitude;

            // 1. sombras: solo las del cupo y cerca
            LightShadows quiere = (j < cupo && d2 < sombra2) ? LightShadows.Soft : LightShadows.None;
            if (l.shadows != quiere) l.shadows = quiere;

            // 2. apagado total: solo las lámparas del tema de terror (objeto suelto)
            if (_parpadeo[i] == null) continue;
            bool cerca = d2 <= apagado2;
            if (l.gameObject.activeSelf != cerca) l.gameObject.SetActive(cerca);
        }
    }
}
