using UnityEngine;
using UnityEngine.AI;

/// <summary>Persigue al jugador por el NavMesh mientras permanece fuera de su vista.</summary>
public sealed class VigilanteMirada : MonoBehaviour
{
    [SerializeField] Transform placa;
    [SerializeField] GameObject reja;
    [SerializeField] Renderer indicador;
    [SerializeField] Material luzActiva;
    [SerializeField] Transform salida;
    [SerializeField] Transform figura;
    [SerializeField] float velocidad = 4.2f;

    public bool PlacaActivada { get; private set; }
    public Vector3 PosicionPlaca => placa.position;
    public Vector3 PosicionSalida => salida.position;
    NavMeshAgent _agente;
    CharacterController _jugador;
    Camera _camara;
    BancoSonidos _sonidos;
    AudioSource _pisadas;
    bool _atrapado;
    float _paso;

    public void Configurar(Transform destino, GameObject bloqueo, Renderer luz, Material material,
        Transform puerta, Transform visual)
    {
        placa = destino;
        reja = bloqueo;
        indicador = luz;
        luzActiva = material;
        salida = puerta;
        figura = visual;
    }

    void Start()
    {
        var motor = FindAnyObjectByType<PlayerMotor>();
        _jugador = motor.GetComponent<CharacterController>();
        _camara = motor.GetComponentInChildren<Camera>();
        _agente = gameObject.AddComponent<NavMeshAgent>();
        _agente.speed = velocidad;
        _agente.acceleration = 18f;
        _agente.radius = 0.36f;
        _agente.angularSpeed = 540f;
        _agente.stoppingDistance = 0.45f;

        var cuerpo = gameObject.AddComponent<CapsuleCollider>();
        cuerpo.center = Vector3.up * 1.2f;
        cuerpo.height = 2.4f;
        cuerpo.radius = _agente.radius;
        _sonidos = BancoSonidos.Cargar();
        _pisadas = VozMonstruo.Fuente(gameObject, 1.5f, 24f);
    }

    void LateUpdate()
    {
        if (_atrapado || Time.deltaTime <= 0f || Prologo.Abierto || MapaNivel.Abierto || InventarioUI.IsOpen)
        {
            Detener();
            return;
        }

        if (!PlacaActivada)
        {
            Vector3 pies = _jugador.bounds.center;
            pies.y = _jugador.bounds.min.y;
            if ((indicador.bounds.ClosestPoint(pies) - pies).sqrMagnitude < 0.18f * 0.18f)
            {
                ActivarPlaca();
                SonidosJuego.Confirmar();
            }
        }

        Vector3 torso = transform.position + Vector3.up * 1.35f;
        if (Visible(torso) || Visible(transform.position + Vector3.up * 2.28f) ||
            Visible(transform.position + Vector3.up * 0.35f) ||
            Visible(torso + transform.right * 0.38f) || Visible(torso - transform.right * 0.38f))
        {
            Detener();
            return;
        }

        Vector3 alJugador = _jugador.bounds.center - transform.position;
        alJugador.y = 0f;
        if (alJugador.sqrMagnitude <= 0.9f * 0.9f && LineaDespejada(torso))
        {
            Detener();
            _atrapado = true;
            GameOverDirector.TriggerGameOver("El Vigilante te alcanzó. Míralo para detenerlo antes de que se acerque.");
            return;
        }

        if (!_agente.isOnNavMesh)
            return;
        _agente.isStopped = false;
        if (!_agente.hasPath && !_agente.pathPending ||
            (_agente.destination - _jugador.transform.position).sqrMagnitude > 0.2f * 0.2f)
            _agente.SetDestination(_jugador.transform.position);
        int pasoAnterior = Mathf.FloorToInt(_paso / Mathf.PI);
        _paso += _agente.velocity.magnitude * 4f * Time.deltaTime;
        if (_sonidos != null && Mathf.FloorToInt(_paso / Mathf.PI) != pasoAnterior)
        {
            var clip = BancoSonidos.Azar(_sonidos.monstruoPaso);
            if (clip != null)
                _pisadas.PlayOneShot(clip, _sonidos.volMonstruo);
        }
        figura.localPosition = Vector3.up * (0.045f * Mathf.Abs(Mathf.Sin(_paso)));
        figura.localRotation = Quaternion.Euler(0, 0, 3f * Mathf.Sin(_paso));
    }

    bool Visible(Vector3 punto)
    {
        Vector3 vista = _camara.WorldToViewportPoint(punto);
        return vista.z > _camara.nearClipPlane && vista.x >= 0 && vista.x <= 1 &&
            vista.y >= 0 && vista.y <= 1 && LineaDespejada(punto);
    }

    bool LineaDespejada(Vector3 punto)
    {
        return !Physics.Linecast(_camara.transform.position, punto, out RaycastHit hit,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.transform == transform;
    }

    void Detener()
    {
        if (_agente.isOnNavMesh && !_agente.isStopped)
        {
            _agente.isStopped = true;
            _agente.velocity = Vector3.zero;
        }
    }

    public void ActivarPlaca()
    {
        PlacaActivada = true;
        indicador.sharedMaterial = luzActiva;
        reja.SetActive(false);
    }

    public void RestaurarPosicion(Vector3 posicion)
    {
        if (_agente == null)
            transform.position = posicion;
        else
            _agente.Warp(posicion);
    }
}
