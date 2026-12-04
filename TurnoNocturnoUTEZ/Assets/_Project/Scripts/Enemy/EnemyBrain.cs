using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// FSM del Espectro: Wander → Investigate (ruido) → Chase → Search (escondites) → Catch.
/// Respeta PlayerHideController.IsHidden (no ve al jugador oculto; Search revisa lockers).
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyBrain : MonoBehaviour
{
    public enum State
    {
        Wander,
        Investigate,
        Chase,
        Search,
        Catch
    }

    [Header("References")]
    [SerializeField] Transform player;
    [SerializeField] Transform[] waypoints;

    [Header("Vision")]
    [SerializeField] float viewDistance = 12f;
    [SerializeField] float viewAngle = 70f;
    [SerializeField] LayerMask visionMask = ~0;
    [SerializeField] Transform eye;

    [Header("Hearing")]
    [SerializeField] float hearMultiplier = 1f;

    [Header("Movement")]
    [SerializeField] float wanderSpeed = 1.55f;
    [SerializeField] float investigateSpeed = 2.15f;
    [SerializeField] float chaseSpeed = 2.85f;
    [SerializeField] float searchSpeed = 2.0f;
    [SerializeField] float waypointReach = 0.6f;
    [SerializeField] float investigateWait = 2.6f;
    [SerializeField] float catchDistance = 1.15f;
    [Tooltip("Segundos al inicio congelado (sin patrullar, oír ni ver).")]
    [SerializeField] float activationDelay = 12f;

    [Header("Search (4.6)")]
    [SerializeField] float searchRadius = 14f;
    [SerializeField] int maxSearchSpots = 3;
    [SerializeField] float searchDwellTime = 1.8f;

    [Header("Doors")]
    [SerializeField] float doorCheckRadius = 1.7f;
    [SerializeField] float doorCheckForward = 1.15f;

    [Header("Debug")]
    [SerializeField] bool drawGizmos = true;

    NavMeshAgent _agent;
    State _state = State.Wander;
    int _waypointIndex;
    Vector3 _investigatePoint;
    float _investigateTimer;
    PlayerHideController _playerHide;
    bool _caught;
    float _spawnTime;
    Door _waitingDoor;

    readonly List<HideSpot> _searchTargets = new List<HideSpot>();
    int _searchIndex;
    bool _waitingAtSearch;
    float _searchTimer;

    // (2026-11-22, revisión) la persecución ya no es con visión de rayos X: recuerda dónde te vio
    // por última vez; sin verte te sigue un poco (te oye correr) y luego busca desde ahí
    [Tooltip("Segundos que te sigue sin verte antes de ponerse a buscar donde te vio por última vez.")]
    [SerializeField] float memoriaPersecucion = 2f;
    [Tooltip("Si te vio meterte al escondite hace menos de esto, va directo a ese.")]
    [SerializeField] float vioEsconderse = 0.6f;
    [Tooltip("Un ruido de otro piso se oye a través de la losa con esta fracción de su radio.")]
    [SerializeField] float oidoOtroPiso = 0.35f;
    Vector3 _ultimaVista;
    float _ultimaVez = -999f;

    public State CurrentState => _state;

    public void ApplyDifficultyProfile(EnemyDifficultyProfile profile)
    {
        if (profile == null)
            return;

        viewDistance = profile.viewDistance;
        viewAngle = profile.viewAngle;
        hearMultiplier = profile.hearMultiplier;
        wanderSpeed = profile.wanderSpeed;
        investigateSpeed = profile.investigateSpeed;
        chaseSpeed = profile.chaseSpeed;
        searchSpeed = profile.searchSpeed;
        investigateWait = profile.investigateWait;
        catchDistance = profile.catchDistance;
        searchRadius = profile.searchRadius;
        maxSearchSpots = profile.maxSearchSpots;
        searchDwellTime = profile.searchDwellTime;
        activationDelay = profile.activationDelay;

        if (_agent != null && _state != State.Catch && _waitingDoor == null)
            _agent.speed = SpeedForState(_state);

        Debug.Log($"[EnemyBrain] Perfil aplicado: {profile.displayName}", this);
    }

    float SpeedForState(State state)
    {
        switch (state)
        {
            case State.Investigate: return investigateSpeed;
            case State.Chase: return chaseSpeed;
            case State.Search: return searchSpeed;
            default: return wanderSpeed;
        }
    }

    void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        if (eye == null)
            eye = transform;

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p == null)
                p = GameObject.Find("Player");
            if (p != null)
                player = p.transform;
        }

        if (player != null)
            _playerHide = player.GetComponent<PlayerHideController>();
    }

    void OnEnable()
    {
        NoiseBus.OnNoise += HandleNoise;
    }

    void OnDisable()
    {
        NoiseBus.OnNoise -= HandleNoise;
    }

    void Start()
    {
        _spawnTime = Time.time;
        if (_agent != null)
        {
            _agent.isStopped = true;
            _agent.ResetPath();
        }
    }

    bool IsWaitingToActivate()
    {
        return Time.time < _spawnTime + activationDelay;
    }

    void Update()
    {
        if (_caught || player == null || !_agent.isOnNavMesh)
            return;

        if (IsWaitingToActivate())
        {
            _agent.isStopped = true;
            return;
        }

        if (_agent.isStopped && _state != State.Catch && _waitingDoor == null)
            _agent.isStopped = false;

        if (HandleDoorBlocking())
            return;

        if (_state == State.Wander && !_agent.hasPath && !_agent.pathPending)
            GoToNextWaypoint();

        switch (_state)
        {
            case State.Wander:
                TickWander();
                if (CanSeePlayer())
                    SetState(State.Chase);
                break;

            case State.Investigate:
                TickInvestigate();
                if (CanSeePlayer())
                    SetState(State.Chase);
                break;

            case State.Chase:
                TickChase();
                break;

            case State.Search:
                TickSearch();
                if (CanSeePlayer())
                    SetState(State.Chase);
                break;
        }
    }

    void TickWander()
    {
        _agent.speed = wanderSpeed;
        if (!_agent.pathPending && _agent.remainingDistance <= waypointReach)
            GoToNextWaypoint();
    }

    void TickInvestigate()
    {
        _agent.speed = investigateSpeed;
        if (_agent.pathPending)
            return;

        if (_agent.remainingDistance > waypointReach)
            return;

        _investigateTimer -= Time.deltaTime;
        if (_investigateTimer <= 0f)
            SetState(State.Wander);
    }

    void TickChase()
    {
        // (2026-11-22, revisión) antes buscaba desde tu posición real: el casillero donde te
        // metías era siempre el más cercano y te sacaba casi siempre. Ahora, si te vio entrar va
        // directo; si no, busca desde donde te vio por última vez.
        if (IsPlayerHidden())
        {
            bool teVioEntrar = Time.time - _ultimaVez <= vioEsconderse;
            BeginSearch(teVioEntrar ? player.position : _ultimaVista);
            return;
        }

        bool teVe = CanSeePlayer();
        if (teVe)
        {
            _ultimaVista = player.position;
            _ultimaVez = Time.time;
        }

        _agent.speed = chaseSpeed;
        // sin verte te sigue un rato (te oye correr); después, a donde te vio por última vez
        bool teSigue = teVe || Time.time - _ultimaVez <= memoriaPersecucion;
        _agent.SetDestination(teSigue ? player.position : _ultimaVista);

        float dist = HorizontalDistance(transform.position, player.position);
        // (planta alta, 2026-11-21) en planta basta la distancia horizontal, pero con dos pisos el
        // monstruo justo debajo te atrapaba a través del techo: tiene que estar en tu piso
        if (dist <= catchDistance && MismoPiso(transform.position, player.position))
            CatchPlayer();
        else if (!teVe && (!teSigue || dist > viewDistance * 1.25f))
            BeginSearch(_ultimaVista);
    }

    void TickSearch()
    {
        _agent.speed = searchSpeed;

        if (_searchTargets.Count == 0 || _searchIndex >= _searchTargets.Count)
        {
            SetState(State.Wander);
            return;
        }

        HideSpot spot = _searchTargets[_searchIndex];
        if (spot == null)
        {
            AdvanceSearchTarget();
            return;
        }

        if (!_waitingAtSearch)
        {
            if (_agent.pathPending)
                return;

            if (_agent.remainingDistance > waypointReach)
                return;

            _waitingAtSearch = true;
            _searchTimer = searchDwellTime;
            TryCatchHiddenIn(spot);
            Debug.Log($"[EnemyBrain] Search revisa '{spot.name}'.", this);
            return;
        }

        TryCatchHiddenIn(spot);
        _searchTimer -= Time.deltaTime;
        if (_searchTimer > 0f)
            return;

        AdvanceSearchTarget();
    }

    void AdvanceSearchTarget()
    {
        _waitingAtSearch = false;
        _searchIndex++;

        if (_searchIndex >= _searchTargets.Count)
        {
            Debug.Log("[EnemyBrain] Search terminado → Wander", this);
            SetState(State.Wander);
            return;
        }

        HideSpot next = _searchTargets[_searchIndex];
        if (next != null && _agent.isOnNavMesh)
            _agent.SetDestination(next.SearchPosition);
    }

    void BeginSearch(Vector3 around)
    {
        BuildSearchTargets(around);
        _searchIndex = 0;
        _waitingAtSearch = false;
        _searchTimer = 0f;

        if (_searchTargets.Count == 0)
        {
            _investigatePoint = around;
            _investigateTimer = investigateWait;
            SetState(State.Investigate);
            if (_agent.isOnNavMesh)
                _agent.SetDestination(_investigatePoint);
            return;
        }

        SetState(State.Search);
        if (_agent.isOnNavMesh)
            _agent.SetDestination(_searchTargets[0].SearchPosition);

        Debug.Log($"[EnemyBrain] Search: {_searchTargets.Count} escondite(s) cerca.", this);
    }

    void BuildSearchTargets(Vector3 around)
    {
        _searchTargets.Clear();
        HideSpot[] spots = FindObjectsByType<HideSpot>();
        List<HideSpot> candidates = new List<HideSpot>();

        for (int i = 0; i < spots.Length; i++)
        {
            HideSpot spot = spots[i];
            if (spot == null || !spot.isActiveAndEnabled)
                continue;

            // Sellados: el jugador puede esconderse; la IA no los abre.
            if (spot.IsSealedFromEnemy)
                continue;

            // (planta alta) solo los casilleros del piso donde perdió al jugador: los del otro
            // piso quedan a 3.5 m en vertical y se colaban como "los más cercanos"
            if (!MismoPiso(around, spot.transform.position))
                continue;

            float dist = Vector3.Distance(around, spot.SearchPosition);
            if (dist <= searchRadius)
                candidates.Add(spot);
        }

        candidates.Sort((a, b) =>
            Vector3.Distance(around, a.SearchPosition)
                .CompareTo(Vector3.Distance(around, b.SearchPosition)));

        int take = Mathf.Min(maxSearchSpots, candidates.Count);
        for (int i = 0; i < take; i++)
            _searchTargets.Add(candidates[i]);
    }

    void TryCatchHiddenIn(HideSpot spot)
    {
        // (planta alta) tiene que haber llegado de verdad al casillero: si el camino acaba en el
        // piso de abajo, "llegar" no basta para sacarte del de arriba
        if (spot == null || !spot.ContainsHiddenPlayer())
            return;
        if (!MismoPiso(transform.position, spot.transform.position)
            || HorizontalDistance(transform.position, spot.SearchPosition) > 2.5f)
            return;
        CatchPlayer();
    }

    /// <summary>Planta alta (2026-11-21): mismo piso = menos de 1.75 m de diferencia de altura
    /// (los pisos están a 3.50; la mitad cubre la escalera hasta el descanso).</summary>
    static bool MismoPiso(Vector3 a, Vector3 b) => Mathf.Abs(a.y - b.y) < 1.75f;

    bool HandleDoorBlocking()
    {
        // (2026-11-21) las puertas de las salas (PuertaSala): el monstruo ya entra a las salas
        if (HandlePuertaSala())
            return true;

        if (_waitingDoor != null)
        {
            if (_waitingDoor.IsFullyOpen)
            {
                Debug.Log($"[EnemyBrain] Puerta '{_waitingDoor.name}' abierta. Sigue.", this);
                _waitingDoor = null;
                if (_agent != null && _state != State.Catch)
                    _agent.isStopped = false;
                return false;
            }

            if (_agent != null)
                _agent.isStopped = true;
            return true;
        }

        Door door = FindBlockingDoor();
        if (door == null)
            return false;

        if (door.IsLocked)
            return false;

        if (door.IsFullyOpen)
            return false;

        if (!door.TryOpenForEnemy())
            return false;

        _waitingDoor = door;
        if (_agent != null)
            _agent.isStopped = true;
        Debug.Log($"[EnemyBrain] Esperando a que abra '{door.name}'...", this);
        return true;
    }

    /// <summary>
    /// Puertas de sala (2026-11-21). El NavMesh se hornea con las hojas quitadas: pasa por el hueco
    /// aunque la puerta esté cerrada. El agente no choca con los colliders, así que sin esto
    /// atravesaría la hoja. Si tiene una cerrada delante, la abre (suena, como al jugador), espera
    /// a que acabe de girar y sigue. Si tarda más de 2 s, sigue de todos modos.
    /// </summary>
    bool HandlePuertaSala()
    {
        if (_puertaEsperada != null)
        {
            _esperaPuerta -= Time.deltaTime;
            if (_puertaEsperada.AbiertaDelTodo || _esperaPuerta <= 0f)
            {
                _puertaEsperada = null;
                if (_agent != null && _state != State.Catch)
                    _agent.isStopped = false;
                return false;
            }
            if (_agent != null) _agent.isStopped = true;
            return true;
        }

        Vector3 center = transform.position + transform.forward * doorCheckForward + Vector3.up * 1.0f;
        Collider[] hits = Physics.OverlapSphere(center, doorCheckRadius, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            PuertaSala p = hits[i].GetComponentInParent<PuertaSala>();
            if (p == null || p.AbiertaDelTodo) continue;
            if (!MismoPiso(transform.position, p.transform.position)) continue;
            Vector3 hacia = p.transform.position - transform.position;
            hacia.y = 0f;
            if (hacia.sqrMagnitude > 0.01f && Vector3.Dot(transform.forward, hacia.normalized) < 0.2f) continue;
            if (!p.AbrirPorMonstruo()) continue;     // con llave: se queda fuera
            _puertaEsperada = p;
            _esperaPuerta = 2f;
            if (_agent != null) _agent.isStopped = true;
            return true;
        }
        return false;
    }

    PuertaSala _puertaEsperada;
    float _esperaPuerta;

    Door FindBlockingDoor()
    {
        Vector3 center = transform.position + transform.forward * doorCheckForward + Vector3.up * 1.0f;
        Collider[] hits = Physics.OverlapSphere(center, doorCheckRadius, ~0, QueryTriggerInteraction.Ignore);
        Door best = null;
        float bestDist = float.MaxValue;

        for (int i = 0; i < hits.Length; i++)
        {
            Door door = hits[i].GetComponentInParent<Door>();
            if (door == null || door.IsFullyOpen)
                continue;

            Vector3 toDoor = door.transform.position - transform.position;
            toDoor.y = 0f;
            if (toDoor.sqrMagnitude < 0.01f)
                continue;

            if (Vector3.Dot(transform.forward, toDoor.normalized) < 0.2f)
                continue;

            float dist = toDoor.magnitude;
            if (dist < bestDist)
            {
                bestDist = dist;
                best = door;
            }
        }

        return best;
    }

    void HandleNoise(NoiseEvent noise)
    {
        if (_caught || IsWaitingToActivate() || _state == State.Chase || _state == State.Catch)
            return;

        float dist = Vector3.Distance(transform.position, noise.Position);
        float hearRange = noise.Range * hearMultiplier;
        // (2026-11-22) el oído era pura distancia 3D: un ruido fuerte arriba lo bajaba de piso
        if (!MismoPiso(transform.position, noise.Position))
            hearRange *= oidoOtroPiso;
        if (dist > hearRange)
            return;

        // Un ruido fuerte interrumpe Search e Investigate.
        _investigatePoint = noise.Position;
        _investigateTimer = investigateWait;
        SetState(State.Investigate);
        if (_agent.isOnNavMesh)
            _agent.SetDestination(_investigatePoint);

        Debug.Log($"[EnemyBrain] Oyó '{noise.Tag}' → Investigate", this);
    }

    bool CanSeePlayer()
    {
        if (player == null || IsPlayerHidden())
            return false;

        if (IsWaitingToActivate())
            return false;

        Vector3 origin = eye.position;
        Vector3 toPlayer = player.position + Vector3.up * 1.0f - origin;
        float distance = toPlayer.magnitude;
        if (distance > viewDistance)
            return false;

        float angle = Vector3.Angle(transform.forward, toPlayer);
        if (angle > viewAngle * 0.5f)
            return false;

        if (Physics.Raycast(origin, toPlayer.normalized, out RaycastHit hit, distance, visionMask, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform != player && !hit.transform.IsChildOf(player))
                return false;
        }

        return true;
    }

    bool IsPlayerHidden()
    {
        return _playerHide != null && _playerHide.IsHidden;
    }

    static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    void CatchPlayer()
    {
        if (_caught)
            return;

        // (2026-12-03) modo presentación: no atrapa; vuelve a su ronda (Presentacion.cs)
        if (Presentacion.Activa)
        {
            SetState(State.Wander);
            _agent.ResetPath();
            return;
        }

        _caught = true;
        SetState(State.Catch);
        _agent.isStopped = true;
        Debug.Log("[EnemyBrain] ¡Jugador atrapado! GAME OVER", this);

        // (2026-11-22) un segundo de atrapada antes de la pantalla de derrota (AtrapadaJugador)
        AtrapadaJugador.Iniciar(this, () => GameOverDirector.TriggerGameOver("Nadie más estaba de turno esta noche."));
    }

    /// <summary>Cambió de estado (el nuevo): lo usan los sonidos (grito al perseguir, rugido al
    /// atrapar, música de persecución).</summary>
    public event System.Action<State> CambioEstado;

    void SetState(State next)
    {
        if (_state == next)
            return;

        _state = next;
        // entra a perseguir porque te vio: ese es el último lugar donde te vio
        if (next == State.Chase && player != null)
        {
            _ultimaVista = player.position;
            _ultimaVez = Time.time;
        }
        CambioEstado?.Invoke(next);
        if (_agent != null && _agent.isOnNavMesh)
            _agent.isStopped = next == State.Catch;

        if (next == State.Wander)
            GoToNextWaypoint();
    }

    void GoToNextWaypoint()
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            if (NavMesh.SamplePosition(transform.position + Random.insideUnitSphere * 6f, out NavMeshHit hit, 8f, NavMesh.AllAreas))
                _agent.SetDestination(hit.position);
            return;
        }

        _waypointIndex = (_waypointIndex + 1) % waypoints.Length;
        if (waypoints[_waypointIndex] != null)
            _agent.SetDestination(waypoints[_waypointIndex].position);
    }

    void OnDrawGizmosSelected()
    {
        if (!drawGizmos)
            return;

        Gizmos.color = Color.yellow;
        Vector3 origin = eye != null ? eye.position : transform.position;
        Gizmos.DrawWireSphere(origin, viewDistance);
        Gizmos.color = Color.red;
        Gizmos.DrawRay(origin, Quaternion.Euler(0f, viewAngle * 0.5f, 0f) * transform.forward * viewDistance);
        Gizmos.DrawRay(origin, Quaternion.Euler(0f, -viewAngle * 0.5f, 0f) * transform.forward * viewDistance);

        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.35f);
        Gizmos.DrawWireSphere(origin, searchRadius);
    }
}
