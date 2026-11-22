using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Carga y descarga las salas del edificio SEGÚN DÓNDE ESTÉ EL JUGADOR (ronda 10, 2026-09-23).
///
/// Antes cada sala era una escena aditiva que se cargaba al pulsar E en su puerta, y el juego
/// teletransportaba al jugador dentro. Eso tenía dos problemas que el usuario pidió arreglar:
/// desde el pasillo se veía NEGRO por la boca del vestíbulo (la escena no estaba cargada) y
/// había que pulsar E para "entrar" a sitios que en realidad son paso libre.
///
/// Ahora: cuando te acercas a menos de `radioCarga` de la puerta (o de la propia sala), la
/// escena entra en segundo plano; cuando te alejas más de `radioDescarga` y no estás dentro,
/// se descarga. Level_01 (el pasillo) nunca se descarga: es la escena base.
///
/// Las `barreras` son los colliders invisibles que cerraban un paso mientras la sala no
/// existía (el tope del final del pasillo). Se desactivan solos cuando su escena está cargada.
/// </summary>
[DefaultExecutionOrder(-60)]
public class CargadorSalas : MonoBehaviour
{
    [System.Serializable]
    public class Sala
    {
        public string escena;
        [Tooltip("Punto de referencia: la puerta o la boca por la que se entra.")]
        public Vector3 puerta;
        [Tooltip("Caja de la sala, en coordenadas de mundo.")]
        public Vector3 centro;
        public Vector3 tam = Vector3.one;
        public float radioCarga = 11f;
        public float radioDescarga = 20f;
        [Tooltip("Collider que tapa el paso mientras la sala no está cargada (opcional).")]
        public GameObject barrera;

        // Planta alta (2026-11-21): las puertas de arriba están justo 3.50 m sobre las de abajo,
        // así que por distancia se cargaban las dos salas a la vez. La distancia a la puerta solo
        // cuenta si los pies del jugador están en este rango de altura; la caja sigue mandando.
        [Tooltip("Desde qué altura de los pies del jugador cuenta la distancia a la puerta (planta alta: 2).")]
        public float alturaMin = -1000f;
        [Tooltip("Hasta qué altura de los pies cuenta (salas de la planta baja: 3.3).")]
        public float alturaMax = 1000f;

        [System.NonSerialized] public bool pedida;
    }

    public static CargadorSalas Instancia { get; private set; }

    [SerializeField] List<Sala> salas = new();
    [SerializeField] float intervalo = 0.3f;

    readonly Queue<string> _cola = new();
    readonly HashSet<string> _enCurso = new();
    // Cargas síncronas pedidas que todavía no llegan: LoadScene termina en el frame siguiente, y
    // mientras tanto Cargada() dice que no. Sin esto, dos repasos inmediatos en el mismo frame
    // (el de Start y el de SaveSystem al poner al jugador, o dos puertas de la misma sala) la
    // cargaban dos veces (2026-11-21: el vestíbulo salía duplicado al continuar la partida).
    readonly HashSet<string> _llegando = new();
    Transform _jugador;
    float _t;

    public IReadOnlyList<Sala> Salas => salas;

    /// <summary>La usa la herramienta de editor.</summary>
    public void Definir(List<Sala> lista) => salas = lista;

    void Awake()
    {
        Instancia = this;
        // que la carga en segundo plano no se coma el frame
        Application.backgroundLoadingPriority = ThreadPriority.Low;
        SceneManager.sceneLoaded += AlLlegar;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlLlegar;
        if (Instancia == this) Instancia = null;
    }

    void AlLlegar(Scene escena, LoadSceneMode modo) => _llegando.Remove(escena.name);

    void Start()
    {
        StartCoroutine(Bombear());
        Revisar(true);
    }

    /// <summary>
    /// Carga YA (sin esperar al siguiente repaso) lo que rodea al jugador. La llama SaveSystem
    /// al poner al jugador donde guardó (2026-11-21): el repaso de Start ya había pasado con el
    /// jugador en la salida, y si guardó en la planta alta, el piso de arriba llegaba 0.3 s tarde
    /// y caía sobre el plafón de abajo.
    /// </summary>
    public void RevisarYa() => Revisar(true);

    public bool Cargada(string escena)
    {
        if (string.IsNullOrEmpty(escena)) return true;
        Scene s = SceneManager.GetSceneByName(escena);
        return s.IsValid() && s.isLoaded;
    }

    /// <summary>Pide una sala ya (la puerta la llama antes de abrirse).</summary>
    public void Pedir(string escena)
    {
        if (string.IsNullOrEmpty(escena) || Cargada(escena) || _enCurso.Contains(escena) || _llegando.Contains(escena)) return;
        _enCurso.Add(escena);
        _cola.Enqueue(escena);
    }

    IEnumerator Bombear()
    {
        var espera = new WaitForSeconds(0.05f);
        while (true)
        {
            if (_cola.Count == 0) { yield return espera; continue; }
            string escena = _cola.Dequeue();
            if (Cargada(escena)) { _enCurso.Remove(escena); continue; }

            AsyncOperation op = SceneManager.LoadSceneAsync(escena, LoadSceneMode.Additive);
            if (op == null) { _enCurso.Remove(escena); continue; }
            while (!op.isDone) yield return null;
            _enCurso.Remove(escena);
            Barreras();
            yield return espera;      // un respiro entre carga y carga
        }
    }

    void Update()
    {
        _t -= Time.unscaledDeltaTime;
        if (_t > 0f) return;
        _t = intervalo;
        Revisar(false);
    }

    void Revisar(bool inmediato)
    {
        if (_jugador == null)
        {
            var go = GameObject.FindGameObjectWithTag("Player");
            if (go == null) return;
            _jugador = go.transform;
        }
        Vector3 p = _jugador.position;

        foreach (Sala s in salas)
        {
            if (string.IsNullOrEmpty(s.escena)) continue;
            var caja = new Bounds(s.centro, s.tam);
            // La distancia se mide a la PUERTA, no a la sala: el pasillo va pegado a las
            // aulas, así que medir a la caja las cargaba todas a la vez (8 escenas en el
            // pasillo vacío). La caja solo sirve para no descargarte la sala donde estás.
            bool enSuPiso = p.y >= s.alturaMin && p.y <= s.alturaMax;
            float d = enSuPiso ? Vector3.Distance(p, s.puerta) : float.PositiveInfinity;
            bool dentro = caja.Contains(p);

            if (d < s.radioCarga || dentro)
            {
                if (!Cargada(s.escena) && !_enCurso.Contains(s.escena) && !_llegando.Contains(s.escena))
                {
                    if (inmediato)
                    {
                        // al arrancar el nivel se carga de golpe lo que ya está pegado
                        _llegando.Add(s.escena);
                        SceneManager.LoadScene(s.escena, LoadSceneMode.Additive);
                    }
                    else Pedir(s.escena);
                }
            }
            else if (d > s.radioDescarga && !dentro && Cargada(s.escena) && !_enCurso.Contains(s.escena)
                     && !_llegando.Contains(s.escena))
            {
                SceneManager.UnloadSceneAsync(s.escena);
            }
        }
        Barreras();
    }

    /// <summary>El tope invisible solo estorba mientras su sala no está cargada.</summary>
    void Barreras()
    {
        foreach (Sala s in salas)
        {
            if (s.barrera == null) continue;
            bool debeEstorbar = !Cargada(s.escena);
            if (s.barrera.activeSelf != debeEstorbar) s.barrera.SetActive(debeEstorbar);
        }
    }
}
