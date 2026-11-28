using UnityEngine;
using UnityEngine.AI;

/// <summary>Persigue al jugador por el NavMesh mientras permanece fuera de su vista.</summary>
public sealed class VigilanteMirada : MonoBehaviour
{
    [SerializeField] Transform placa;
    [SerializeField] GameObject reja;
    [SerializeField] Renderer cuerpoPlaca;
    [SerializeField] Renderer indicadorPlaca;
    [SerializeField] Material luzActiva;
    [SerializeField] Transform salida;
    [SerializeField] Transform figura;
    [SerializeField] float velocidad = 4.2f;

    [SerializeField] Renderer registro;
    [SerializeField] Renderer indicadorRegistro;
    public bool RegistroActivo { get; private set; }
    public Vector3 PosicionRegistro => registro.bounds.center;
    public void DefinirRegistro(Renderer punto, Renderer luz)
    {
        registro = punto;
        indicadorRegistro = luz;
    }
    public void Registrar()
    {
        RegistroActivo = true;
        indicadorRegistro.sharedMaterial = luzActiva;
    }
    public bool PlacaActivada { get; private set; }
    public Vector3 PosicionPlaca => placa.position;
    public Vector3 PosicionSalida => salida.position;
    NavMeshAgent _agente;
    CharacterController _jugador;
    Camera _camara;
    BancoSonidos _sonidos;
    AudioSource _pisadas;
    readonly RaycastHit[] _impactos = new RaycastHit[24];
    bool _atrapado;
    float _paso;
    PuertaSala _puertaEnMovimiento;
    PlayerHideController _escondite;

    public void Configurar(Transform destino, GameObject bloqueo, Renderer cuerpo, Material material,
        Transform puerta, Transform visual, Renderer luz)
    {
        placa = destino;
        reja = bloqueo;
        cuerpoPlaca = cuerpo;
        indicadorPlaca = luz;
        luzActiva = material;
        salida = puerta;
        figura = visual;
    }

    void Start()
    {
        var motor = FindAnyObjectByType<PlayerMotor>();
        _jugador = motor.GetComponent<CharacterController>();
        _escondite = motor.GetComponent<PlayerHideController>();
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
            if (!RegistroActivo && (registro.bounds.ClosestPoint(pies)-pies).sqrMagnitude < .18f*.18f)
            {
                Registrar();
                SonidosJuego.Confirmar();
            }
            if (RegistroActivo && (cuerpoPlaca.bounds.ClosestPoint(pies) - pies).sqrMagnitude < 0.18f * 0.18f)
            {
                ActivarPlaca();
                SonidosJuego.Confirmar();
            }
        }

        // (2026-11-28) escondido no sabe dónde estás: se queda quieto hasta que salgas
        if (_escondite != null && _escondite.IsHidden)
        {
            Detener();
            return;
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
        if (alJugador.sqrMagnitude <= 0.9f * 0.9f && Mathf.Abs(_jugador.bounds.center.y - torso.y) < 1.4f && LineaDespejada(torso, false))
        {
            Detener();
            _atrapado = true;
            GameOverDirector.TriggerGameOver("El Vigilante te alcanzó. Míralo para detenerlo antes de que se acerque.");
            return;
        }

        if (!_agente.isOnNavMesh)
            return;
        if (_puertaEnMovimiento != null && !_puertaEnMovimiento.AbiertaDelTodo && _puertaEnMovimiento.AbrirPorMonstruo())
        {
            Detener();
            return;
        }
        _puertaEnMovimiento = null;
        _agente.isStopped = false;
        if (!_agente.hasPath && !_agente.pathPending ||
            (_agente.destination - _jugador.transform.position).sqrMagnitude > 0.2f * 0.2f)
            _agente.SetDestination(_jugador.transform.position);
        Vector3 rumbo = _agente.steeringTarget - transform.position;
        rumbo.y = 0;
        if (rumbo.sqrMagnitude > .01f && Physics.Raycast(transform.position + Vector3.up, rumbo.normalized,
            out RaycastHit tope, .9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            var puerta = tope.collider.GetComponentInParent<PuertaSala>();
            if (puerta != null && !puerta.AbiertaDelTodo)
            {
                if (puerta.AbrirPorMonstruo()) _puertaEnMovimiento = puerta;
                Detener();
                return;
            }
        }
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

    bool LineaDespejada(Vector3 punto, bool permiteCristal = true)
    {
        Vector3 rayo = punto - _camara.transform.position;
        int n = Physics.RaycastNonAlloc(_camara.transform.position, rayo.normalized, _impactos, rayo.magnitude,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (n == _impactos.Length) return false;
        for (int i = 0; i < n; i++)
        {
            Collider col = _impactos[i].collider;
            if (col.transform == transform || col.transform.IsChildOf(_jugador.transform)) continue;
            if (!permiteCristal || !col.TryGetComponent<CristalVigilante>(out _)) return false;
        }
        return true;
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
        Registrar();
        PlacaActivada = true;
        indicadorPlaca.sharedMaterial = luzActiva;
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
