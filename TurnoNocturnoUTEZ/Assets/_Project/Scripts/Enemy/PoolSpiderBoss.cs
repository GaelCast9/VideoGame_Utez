using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Jefe de las Poolrooms: Araña Gigante que camina por el SUELO SECO (pasarelas/puentes),
/// PAREDES/COLUMNAS y el TECHO, pero NUNCA pisa el agua (piscinas inundadas).
///
/// Mecánica:
///   · Si el jugador está en el AGUA (y < 0.28 m), la araña NO baja al piso inundado: trepa por
///     el muro o columna más cercana hacia las PAREDES o el TECHO (y = 4.10 m) y acecha desde arriba.
///   · En cuanto el jugador sube a una plataforma o puente SECO (donde están las 3 válvulas, los
///     casilleros, la grabadora y la salida), o hace ruido al girar una válvula, la araña baja por la
///     pared/columna hacia la plataforma seca o corre por el suelo seco sin cruzar el agua.
///   · Anima proceduralmente sus 8 patas (Leg_L0..3, Leg_R0..3), sus colmillos (Mandible_L/R) y la
///     orientación completa de su cuerpo (suelo normal = +Y, pared = normal horizontal, techo = -Y).
/// </summary>
public class PoolSpiderBoss : MonoBehaviour
{
    public enum CrawlSurface
    {
        DryFloor,
        Wall,
        Ceiling
    }

    public enum BossState
    {
        PatrolCeiling,
        PatrolDry,
        StalkAboveWater,
        ClimbToCeiling,
        DescendToDry,
        ChaseDry,
        InvestigateNoise,
        Catch
    }

    [Header("Referencias")]
    [SerializeField] Transform player;
    [SerializeField] Transform visualRoot;

    [Header("Alturas de las Poolrooms")]
    [SerializeField] float dryFloorY = 0.46f;
    [SerializeField] float waterMaxY = 0.28f;
    [SerializeField] float ceilingY = 4.08f;

    [Header("Velocidades")]
    [SerializeField] float dryPatrolSpeed = 2.6f;
    [SerializeField] float dryChaseSpeed = 4.35f;
    [SerializeField] float wallClimbSpeed = 4.8f;
    [SerializeField] float ceilingCrawlSpeed = 4.6f;
    [SerializeField] float catchDistance = 1.45f;
    [SerializeField] float sightRange = 15.5f;

    [Header("Mapa de Celdas (4x4 m)")]
    [SerializeField] Vector2[] dryCellCenters;
    [SerializeField] Vector2[] wallWaypoints;

    CrawlSurface _surface = CrawlSurface.Ceiling;
    BossState _state = BossState.PatrolCeiling;

    Vector3 _targetPos;
    Vector3 _desiredUp = Vector3.down;
    Vector3 _smoothedUp = Vector3.down;
    Vector3 _smoothedFwd = Vector3.forward;

    Transform[] _legsL = new Transform[4];
    Transform[] _legsR = new Transform[4];
    Quaternion[] _legBaseRotL = new Quaternion[4];
    Quaternion[] _legBaseRotR = new Quaternion[4];
    Transform _mandibleL;
    Transform _mandibleR;
    Transform _body;

    PlayerHideController _playerHide;
    HashSet<Vector2Int> _dryGrid = new HashSet<Vector2Int>();
    float _gaitPhase;
    float _stateTimer;
    float _stepSoundTimer;
    Vector3 _lastNoisePos;
    bool _hasNoiseTarget;
    bool _caught;

    public CrawlSurface CurrentSurface => _surface;
    public BossState CurrentState => _state;

    public void ConfigurarCeldas(Vector2[] celdasSecas, Vector2[] puntosMuro)
    {
        dryCellCenters = celdasSecas;
        wallWaypoints = puntosMuro;
        RebuildGridLookup();
    }

    void Awake()
    {
        RebuildGridLookup();
        CacheBodyParts();
    }

    void Start()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
            if (p != null) player = p.transform;
        }
        if (player != null)
        {
            _playerHide = player.GetComponent<PlayerHideController>();
            // En las Poolrooms (mapa grande de 68x76 m) la bateria dura 5 veces mas (0.8/s = ~125 s continuos)
            FlashlightController flash = player.GetComponent<FlashlightController>();
            if (flash != null)
                flash.ConfigurarConsumo(0.8f, 24f);
        }

        // Empieza en el techo de la Gran Rotonda mirando hacia abajo
        _surface = CrawlSurface.Ceiling;
        _state = BossState.PatrolCeiling;
        _desiredUp = Vector3.down;
        _smoothedUp = Vector3.down;
        transform.position = new Vector3(0f, ceilingY, 4f);
        PickNextCeilingPatrolTarget();
    }

    void OnEnable()
    {
        NoiseBus.OnNoise += HandleNoise;
        PoolValve.OnValveTurned += HandleValveTurned;
    }

    void OnDisable()
    {
        NoiseBus.OnNoise -= HandleNoise;
        PoolValve.OnValveTurned -= HandleValveTurned;
    }

    void RebuildGridLookup()
    {
        _dryGrid.Clear();
        if (dryCellCenters == null) return;
        foreach (Vector2 c in dryCellCenters)
        {
            int ix = Mathf.RoundToInt(c.x / 4f);
            int iz = Mathf.RoundToInt(c.y / 4f);
            _dryGrid.Add(new Vector2Int(ix, iz));
        }
    }

    void CacheBodyParts()
    {
        Transform root = visualRoot != null ? visualRoot : transform;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Body") _body = t;
            else if (t.name == "Mandible_L") _mandibleL = t;
            else if (t.name == "Mandible_R") _mandibleR = t;
            else
            {
                for (int i = 0; i < 4; i++)
                {
                    if (t.name == $"Leg_L{i}") { _legsL[i] = t; _legBaseRotL[i] = t.localRotation; }
                    if (t.name == $"Leg_R{i}") { _legsR[i] = t; _legBaseRotR[i] = t.localRotation; }
                }
            }
        }
    }

    /// <summary>True SOLO si la coordenada XZ en mundo pertenece a una plataforma o puente SECO (nunca agua).</summary>
    public bool IsDryFloorAt(Vector3 worldPos)
    {
        // Fuera de los limites de las Poolrooms
        if (Mathf.Abs(worldPos.x) > 33.5f || Mathf.Abs(worldPos.z) > 37.5f)
            return false;

        if (_dryGrid.Count > 0)
        {
            int ix = Mathf.RoundToInt(worldPos.x / 4f);
            int iz = Mathf.RoundToInt(worldPos.z / 4f);
            if (!_dryGrid.Contains(new Vector2Int(ix, iz)))
                return false;
        }

        // Verificacion fisica adicional: el piso debajo debe ser plataforma seca (y >= 0.30), nunca piso inundado (y ~ 0.0)
        if (Physics.Raycast(new Vector3(worldPos.x, 1.8f, worldPos.z), Vector3.down, out RaycastHit hit, 2.5f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.point.y < waterMaxY)
                return false;
        }
        return true;
    }

    bool IsPlayerInWater()
    {
        if (player == null) return false;
        return player.position.y < waterMaxY || !IsDryFloorAt(player.position);
    }

    bool IsPlayerHidden()
    {
        return _playerHide != null && _playerHide.IsHidden;
    }

    bool CanSeePlayer()
    {
        if (player == null || IsPlayerHidden()) return false;
        Vector3 eyePos = transform.position + _smoothedUp * 0.45f;
        Vector3 targetPos = player.position + Vector3.up * 1.1f;
        Vector3 toPlayer = targetPos - eyePos;
        float dist = toPlayer.magnitude;
        if (dist > sightRange) return false;

        Vector3 dir = toPlayer.normalized;
        // Cono de vision frontal (~120 grados), salvo que el jugador este muy cerca (< 4.5 m)
        if (dist > 4.5f && Vector3.Dot(_smoothedFwd, dir) < -0.15f)
            return false;

        if (Physics.Raycast(eyePos, dir, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform != player && !hit.transform.IsChildOf(player))
                return false;
        }
        return true;
    }

    void HandleNoise(NoiseEvent e)
    {
        if (_caught || _state == BossState.Catch) return;

        // Si el jugador camina o chapotea dentro del agua, la araña no lo acosa: sigue deambulando
        if (e.Tag != null && e.Tag.StartsWith("footstep") && !IsDryFloorAt(e.Position))
            return;

        float dist = Vector3.Distance(transform.position, e.Position);
        if (dist <= e.Range * 1.25f + 6f)
        {
            _lastNoisePos = e.Position;
            _hasNoiseTarget = true;
            if (_state != BossState.ChaseDry && _state != BossState.DescendToDry)
            {
                _state = BossState.InvestigateNoise;
                _stateTimer = 7f;
            }
        }
    }

    void HandleValveTurned(PoolValve valve)
    {
        if (_caught || valve == null) return;
        _lastNoisePos = valve.transform.position;
        _hasNoiseTarget = true;
        _state = BossState.InvestigateNoise;
        _stateTimer = 12f;
    }

    void Update()
    {
        if (_caught || AtrapadaJugador.Activa)
            return;
        if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            return;
        if (player == null)
            return;

        bool playerInWater = IsPlayerInWater();
        bool seesPlayerOnDry = !playerInWater && CanSeePlayer();

        // Comprobar atrapada (solo si el jugador está en suelo seco y la araña no está en el techo)
        if (!IsPlayerHidden() && !playerInWater)
        {
            float distToPlayer = Vector3.Distance(transform.position, player.position + Vector3.up * 0.8f);
            if (_surface != CrawlSurface.Ceiling && distToPlayer < catchDistance)
            {
                TriggerSpiderCatch();
                return;
            }
        }

        // Solo inicia o mantiene persecución si ve al jugador en SUELO SECO.
        // Si el jugador se mete al agua, la araña NO se queda encima de él: sigue deambulando por el mapa.
        if (seesPlayerOnDry)
        {
            if (_surface == CrawlSurface.DryFloor)
            {
                _state = BossState.ChaseDry;
            }
            else if (_state != BossState.DescendToDry && _state != BossState.ClimbToCeiling)
            {
                float horizDist = Vector2.Distance(
                    new Vector2(transform.position.x, transform.position.z),
                    new Vector2(player.position.x, player.position.z));
                if (horizDist < 13f)
                    BeginDescendToDry(player.position);
                else
                {
                    _lastNoisePos = player.position;
                    _hasNoiseTarget = true;
                    _state = BossState.InvestigateNoise;
                    _stateTimer = 6f;
                }
            }
        }

        float moveSpeed = ExecuteStateLogic(playerInWater);
        AnimateSpider(moveSpeed);
    }

    float ExecuteStateLogic(bool playerInWater)
    {
        switch (_state)
        {
            case BossState.PatrolCeiling:
            case BossState.StalkAboveWater:
                _surface = CrawlSurface.Ceiling;
                _desiredUp = Vector3.down;
                MoveAlongCeiling(_targetPos, ceilingCrawlSpeed * 0.75f);
                if (Vector3.Distance(transform.position, _targetPos) < 1.4f)
                {
                    // Al llegar a otra ala por el techo, 45% de probabilidad de bajar por una pared/columna a caminar por lo seco
                    if (Random.value < 0.45f && dryCellCenters != null && dryCellCenters.Length > 0)
                    {
                        BeginDescendToDry(new Vector3(_targetPos.x, dryFloorY, _targetPos.z));
                    }
                    else
                    {
                        PickNextCeilingPatrolTarget();
                    }
                }
                return ceilingCrawlSpeed * 0.75f;

            case BossState.InvestigateNoise:
                _stateTimer -= Time.deltaTime;
                if (_stateTimer <= 0f || !_hasNoiseTarget)
                {
                    _hasNoiseTarget = false;
                    if (_surface == CrawlSurface.Ceiling)
                    {
                        _state = BossState.PatrolCeiling;
                        PickNextCeilingPatrolTarget();
                        return ceilingCrawlSpeed * 0.75f;
                    }
                    BeginClimbToCeiling();
                    return wallClimbSpeed;
                }
                if (_surface == CrawlSurface.Ceiling)
                {
                    Vector3 aboveNoise = new Vector3(_lastNoisePos.x, ceilingY, _lastNoisePos.z);
                    MoveAlongCeiling(aboveNoise, ceilingCrawlSpeed);
                    float hDist = Vector2.Distance(
                        new Vector2(transform.position.x, transform.position.z),
                        new Vector2(_lastNoisePos.x, _lastNoisePos.z));
                    if (hDist < 4.5f)
                    {
                        if (IsDryFloorAt(_lastNoisePos))
                            BeginDescendToDry(_lastNoisePos);
                        else
                        {
                            // El ruido vino del agua: no se queda encima, se va a patrullar otra ala
                            _hasNoiseTarget = false;
                            _state = BossState.PatrolCeiling;
                            PickNextCeilingPatrolTarget();
                        }
                    }
                    return ceilingCrawlSpeed;
                }
                else if (_surface == CrawlSurface.DryFloor)
                {
                    if (!MoveAlongDryFloor(_lastNoisePos, dryChaseSpeed * 0.85f))
                        BeginClimbToCeiling();
                    if (Vector3.Distance(transform.position, _lastNoisePos) < 1.6f)
                    {
                        _hasNoiseTarget = false;
                        _state = BossState.PatrolDry;
                        _stateTimer = 8f;
                        PickNextDryPatrolTarget();
                    }
                    return dryChaseSpeed * 0.85f;
                }
                else
                {
                    BeginClimbToCeiling();
                    return wallClimbSpeed;
                }

            case BossState.ClimbToCeiling:
                return UpdateClimbToCeiling();

            case BossState.DescendToDry:
                return UpdateDescendToDry();

            case BossState.ChaseDry:
                if (playerInWater || IsPlayerHidden())
                {
                    // El jugador saltó al agua o se escondió: la araña lo pierde, sube al techo y se va a deambular a otra ala
                    _hasNoiseTarget = false;
                    BeginClimbToCeiling();
                    return wallClimbSpeed;
                }
                _surface = CrawlSurface.DryFloor;
                _desiredUp = Vector3.up;
                Vector3 chaseTarget = new Vector3(player.position.x, dryFloorY, player.position.z);
                if (!MoveAlongDryFloor(chaseTarget, dryChaseSpeed))
                {
                    // Hay agua bloqueando el paso: sube al techo y cambia de ruta
                    BeginClimbToCeiling();
                }
                return dryChaseSpeed;

            case BossState.PatrolDry:
                _surface = CrawlSurface.DryFloor;
                _desiredUp = Vector3.up;
                _stateTimer -= Time.deltaTime;
                if (_stateTimer <= 0f)
                {
                    BeginClimbToCeiling();
                    return wallClimbSpeed;
                }
                if (!MoveAlongDryFloor(_targetPos, dryPatrolSpeed) || Vector3.Distance(transform.position, _targetPos) < 1.1f)
                {
                    if (Random.value < 0.65f)
                        PickNextDryPatrolTarget();
                    else
                        BeginClimbToCeiling();
                }
                return dryPatrolSpeed;
        }
        return 0f;
    }

    void PickNextCeilingPatrolTarget()
    {
        if (dryCellCenters != null && dryCellCenters.Length > 0)
        {
            Vector2 curXZ = new Vector2(transform.position.x, transform.position.z);
            // Elegir un destino en otra ala (al menos a 16 m de distancia) para que deambule por todo el nivel
            for (int attempt = 0; attempt < 12; attempt++)
            {
                Vector2 candidate = dryCellCenters[Random.Range(0, dryCellCenters.Length)];
                if (Vector2.Distance(curXZ, candidate) >= 16f)
                {
                    _targetPos = new Vector3(candidate.x, ceilingY, candidate.y);
                    return;
                }
            }
            Vector2 c = dryCellCenters[Random.Range(0, dryCellCenters.Length)];
            _targetPos = new Vector3(c.x, ceilingY, c.y);
        }
        else
        {
            _targetPos = new Vector3(Random.Range(-24f, 24f), ceilingY, Random.Range(-28f, 28f));
        }
    }

    void PickNextDryPatrolTarget()
    {
        if (dryCellCenters != null && dryCellCenters.Length > 0)
        {
            Vector2 curXZ = new Vector2(transform.position.x, transform.position.z);
            // Buscar una celda seca cercana (entre 4 y 14 m) para caminar por las pasarelas secas
            for (int attempt = 0; attempt < 15; attempt++)
            {
                Vector2 candidate = dryCellCenters[Random.Range(0, dryCellCenters.Length)];
                float d = Vector2.Distance(curXZ, candidate);
                if (d >= 3.5f && d <= 14f)
                {
                    _targetPos = new Vector3(candidate.x, dryFloorY, candidate.y);
                    return;
                }
            }
            Vector2 c = dryCellCenters[Random.Range(0, dryCellCenters.Length)];
            _targetPos = new Vector3(c.x, dryFloorY, c.y);
        }
        else
        {
            _targetPos = transform.position + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-8f, 8f));
            _targetPos.y = dryFloorY;
        }
    }

    Vector3 FindNearestWallAnchor(Vector3 fromPos, out Vector3 wallNormal)
    {
        wallNormal = Vector3.forward;
        float bestDist = float.MaxValue;
        Vector3 bestPoint = new Vector3(fromPos.x, fromPos.y, fromPos.z);

        // Lanzar rayos en 8 direcciones horizontales para encontrar el muro o columna más cercana
        for (int i = 0; i < 8; i++)
        {
            float ang = i * Mathf.PI * 0.25f;
            Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
            Vector3 origin = new Vector3(fromPos.x, 1.8f, fromPos.z);
            if (Physics.Raycast(origin, dir, out RaycastHit hit, 14f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (Mathf.Abs(hit.normal.y) < 0.35f && hit.distance < bestDist)
                {
                    bestDist = hit.distance;
                    wallNormal = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
                    bestPoint = hit.point + wallNormal * 0.48f;
                }
            }
        }
        return bestPoint;
    }

    Vector3 _wallAnchorXZ;
    Vector3 _wallNormal = Vector3.forward;
    Vector3 _descendDryTarget;

    void BeginClimbToCeiling()
    {
        Vector3 anchor = FindNearestWallAnchor(transform.position, out _wallNormal);
        _wallAnchorXZ = new Vector3(anchor.x, transform.position.y, anchor.z);
        _surface = CrawlSurface.Wall;
        _state = BossState.ClimbToCeiling;
    }

    float UpdateClimbToCeiling()
    {
        _surface = CrawlSurface.Wall;
        _desiredUp = _wallNormal.sqrMagnitude > 0.01f ? _wallNormal : Vector3.up;

        Vector3 wallTop = new Vector3(_wallAnchorXZ.x, ceilingY, _wallAnchorXZ.z);
        Vector3 next = Vector3.MoveTowards(transform.position, wallTop, wallClimbSpeed * Time.deltaTime);
        MoveTransformWithFacing(next, Vector3.up);

        if (Mathf.Abs(transform.position.y - ceilingY) < 0.15f)
        {
            _surface = CrawlSurface.Ceiling;
            _desiredUp = Vector3.down;
            _state = BossState.PatrolCeiling;
            PickNextCeilingPatrolTarget();
        }
        return wallClimbSpeed;
    }

    void BeginDescendToDry(Vector3 dryTargetWorld)
    {
        if (!IsDryFloorAt(dryTargetWorld))
        {
            // Buscar la celda seca más cercana al punto pedido
            if (dryCellCenters != null && dryCellCenters.Length > 0)
            {
                float best = float.MaxValue;
                Vector2 bestC = dryCellCenters[0];
                foreach (Vector2 c in dryCellCenters)
                {
                    float d = Vector2.SqrMagnitude(new Vector2(dryTargetWorld.x, dryTargetWorld.z) - c);
                    if (d < best) { best = d; bestC = c; }
                }
                dryTargetWorld = new Vector3(bestC.x, dryFloorY, bestC.y);
            }
        }

        _descendDryTarget = new Vector3(dryTargetWorld.x, dryFloorY, dryTargetWorld.z);
        Vector3 anchor = FindNearestWallAnchor(_descendDryTarget, out _wallNormal);
        // Asegurar que la base del muro caiga sobre suelo seco
        if (IsDryFloorAt(anchor))
            _wallAnchorXZ = new Vector3(anchor.x, ceilingY, anchor.z);
        else
            _wallAnchorXZ = new Vector3(_descendDryTarget.x, ceilingY, _descendDryTarget.z);

        _state = BossState.DescendToDry;
    }

    float UpdateDescendToDry()
    {
        // 1) Si aún está lejos en XZ en el techo, acercarse por el techo al punto de bajada
        Vector2 curXZ = new Vector2(transform.position.x, transform.position.z);
        Vector2 ancXZ = new Vector2(_wallAnchorXZ.x, _wallAnchorXZ.z);
        if (Vector2.Distance(curXZ, ancXZ) > 0.6f && transform.position.y > ceilingY - 0.4f)
        {
            _surface = CrawlSurface.Ceiling;
            _desiredUp = Vector3.down;
            MoveAlongCeiling(new Vector3(_wallAnchorXZ.x, ceilingY, _wallAnchorXZ.z), ceilingCrawlSpeed);
            return ceilingCrawlSpeed;
        }

        // 2) Bajar verticalmente por la pared/columna hacia la plataforma seca
        _surface = CrawlSurface.Wall;
        _desiredUp = _wallNormal.sqrMagnitude > 0.01f ? _wallNormal : Vector3.forward;
        Vector3 wallBottom = new Vector3(_descendDryTarget.x, dryFloorY, _descendDryTarget.z);
        Vector3 next = Vector3.MoveTowards(transform.position, wallBottom, wallClimbSpeed * Time.deltaTime);
        MoveTransformWithFacing(next, Vector3.down);

        if (Mathf.Abs(transform.position.y - dryFloorY) < 0.12f)
        {
            _surface = CrawlSurface.DryFloor;
            _desiredUp = Vector3.up;
            transform.position = wallBottom;
            if (!IsPlayerInWater() && CanSeePlayer())
            {
                _state = BossState.ChaseDry;
            }
            else
            {
                _state = BossState.PatrolDry;
                _stateTimer = 10f;
                PickNextDryPatrolTarget();
            }
        }
        return wallClimbSpeed;
    }

    void MoveAlongCeiling(Vector3 target, float speed)
    {
        target.y = ceilingY;
        target.x = Mathf.Clamp(target.x, -30.5f, 30.5f);
        target.z = Mathf.Clamp(target.z, -34.5f, 34.5f);

        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f)
            return;

        Vector3 step = dir.normalized * (speed * Time.deltaTime);
        Vector3 next = transform.position + step;
        next.y = ceilingY;
        MoveTransformWithFacing(next, dir.normalized);
    }

    /// <summary>
    /// Avanza sobre plataforma seca (y = dryFloorY). Si el paso siguiente caería al AGUA,
    /// devuelve false y NO pisa el agua.
    /// </summary>
    bool MoveAlongDryFloor(Vector3 target, float speed)
    {
        target.y = dryFloorY;
        Vector3 toTarget = target - transform.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude < 0.01f)
            return true;

        Vector3 dir = toTarget.normalized;
        float stepDist = speed * Time.deltaTime;
        Vector3 candidate = transform.position + dir * stepDist;
        candidate.y = dryFloorY;

        // Verificar un poco por delante (0.65 m) para no meter las patas al agua
        Vector3 probeAhead = transform.position + dir * Mathf.Max(0.65f, stepDist);
        if (!IsDryFloorAt(candidate) || !IsDryFloorAt(probeAhead))
        {
            // Intentar deslizarse a lo largo del borde seco en X o en Z
            Vector3 tryX = transform.position + new Vector3(Mathf.Sign(dir.x) * stepDist, 0f, 0f);
            Vector3 probeX = transform.position + new Vector3(Mathf.Sign(dir.x) * 0.65f, 0f, 0f);
            if (Mathf.Abs(dir.x) > 0.2f && IsDryFloorAt(tryX) && IsDryFloorAt(probeX))
            {
                MoveTransformWithFacing(tryX, new Vector3(Mathf.Sign(dir.x), 0f, 0f));
                return true;
            }

            Vector3 tryZ = transform.position + new Vector3(0f, 0f, Mathf.Sign(dir.z) * stepDist);
            Vector3 probeZ = transform.position + new Vector3(0f, 0f, Mathf.Sign(dir.z) * 0.65f);
            if (Mathf.Abs(dir.z) > 0.2f && IsDryFloorAt(tryZ) && IsDryFloorAt(probeZ))
            {
                MoveTransformWithFacing(tryZ, new Vector3(0f, 0f, Mathf.Sign(dir.z)));
                return true;
            }

            // Agua enfrente: no puede avanzar por el piso
            return false;
        }

        MoveTransformWithFacing(candidate, dir);
        return true;
    }

    void MoveTransformWithFacing(Vector3 nextPos, Vector3 moveDir)
    {
        transform.position = nextPos;
        _smoothedUp = Vector3.Slerp(_smoothedUp, _desiredUp, 9f * Time.deltaTime).normalized;

        Vector3 fwdOnPlane = Vector3.ProjectOnPlane(moveDir, _smoothedUp);
        if (fwdOnPlane.sqrMagnitude > 0.001f)
            _smoothedFwd = Vector3.Slerp(_smoothedFwd, fwdOnPlane.normalized, 10f * Time.deltaTime).normalized;
        else
            _smoothedFwd = Vector3.ProjectOnPlane(transform.forward, _smoothedUp).normalized;

        if (_smoothedFwd.sqrMagnitude > 0.001f && _smoothedUp.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(_smoothedFwd, _smoothedUp);
    }

    void AnimateSpider(float moveSpeed)
    {
        _gaitPhase += moveSpeed * Time.deltaTime * 4.2f;
        float t = Time.time;

        // 8 patas en marcha tetrapoda alternada
        for (int i = 0; i < 4; i++)
        {
            float phaseL = _gaitPhase + (i % 2 == 0 ? 0f : Mathf.PI) + i * 0.35f;
            float phaseR = _gaitPhase + (i % 2 == 0 ? Mathf.PI : 0f) + i * 0.35f;

            float amp = Mathf.Clamp01(moveSpeed / 2.2f);
            if (_legsL[i] != null)
            {
                float swing = Mathf.Sin(phaseL) * 18f * amp;
                float lift = Mathf.Max(0f, Mathf.Cos(phaseL)) * 15f * amp;
                _legsL[i].localRotation = _legBaseRotL[i] * Quaternion.Euler(lift, swing, lift * 0.5f);
            }
            if (_legsR[i] != null)
            {
                float swing = Mathf.Sin(phaseR) * 18f * amp;
                float lift = Mathf.Max(0f, Mathf.Cos(phaseR)) * 15f * amp;
                _legsR[i].localRotation = _legBaseRotR[i] * Quaternion.Euler(lift, -swing, -lift * 0.5f);
            }
        }

        // Quelíceros / colmillos
        float snapSpeed = (_state == BossState.ChaseDry || _state == BossState.StalkAboveWater) ? 9.5f : 3.2f;
        float snapAngle = Mathf.Sin(t * snapSpeed) * 14f;
        if (_mandibleL != null) _mandibleL.localRotation = Quaternion.Euler(0f, 0f, snapAngle);
        if (_mandibleR != null) _mandibleR.localRotation = Quaternion.Euler(0f, 0f, -snapAngle);

        // Sonido 3D de patas quitinosas en el azulejo / techo
        if (moveSpeed > 0.2f)
        {
            _stepSoundTimer -= Time.deltaTime * moveSpeed;
            if (_stepSoundTimer <= 0f)
            {
                _stepSoundTimer = 0.75f;
                BancoSonidos b = BancoSonidos.Cargar();
                if (b != null && b.monstruoPaso != null && b.monstruoPaso.Length > 0)
                {
                    AudioClip clip = BancoSonidos.Azar(b.monstruoPaso);
                    if (clip != null)
                        Sonido.Reproducir(clip, transform.position, 0.42f, 1.5f, 22f, 1.25f, 1.45f);
                }
            }
        }
    }

    void TriggerSpiderCatch()
    {
        if (_caught) return;
        _caught = true;
        _state = BossState.Catch;
        StartCoroutine(CatchRoutine());
    }

    IEnumerator CatchRoutine()
    {
        if (_playerHide != null && _playerHide.IsHidden)
            _playerHide.ExitHide();

        PlayerMotor motor = player.GetComponent<PlayerMotor>();
        if (motor != null) motor.enabled = false;
        PlayerLook look = player.GetComponent<PlayerLook>();
        if (look != null) look.enabled = false;

        BancoSonidos b = BancoSonidos.Cargar();
        if (b != null && b.monstruoAtrapa != null)
            Sonido.Reproducir(b.monstruoAtrapa, transform.position, 0.95f, 1.5f, 25f, 1.10f, 1.20f);

        Camera cam = Camera.main;
        if (cam != null)
        {
            Quaternion r0 = cam.transform.rotation;
            float fov0 = cam.fieldOfView;
            float elapsed = 0f;
            const float dur = 0.95f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                Vector3 eyesPos = transform.position + _smoothedUp * 0.52f + _smoothedFwd * 0.45f;
                Vector3 toSpider = eyesPos - cam.transform.position;
                Quaternion targetRot = toSpider.sqrMagnitude > 0.001f
                    ? Quaternion.LookRotation(toSpider, Vector3.up)
                    : r0;
                Quaternion q = Quaternion.Slerp(r0, targetRot, Mathf.SmoothStep(0f, 1f, elapsed / 0.25f));
                float shake = 3.5f * Mathf.Clamp01(elapsed / 0.4f);
                q *= Quaternion.Euler(
                    (Mathf.PerlinNoise(elapsed * 28f, 0f) - 0.5f) * shake,
                    (Mathf.PerlinNoise(0f, elapsed * 28f) - 0.5f) * shake,
                    0f);
                cam.transform.rotation = q;
                cam.fieldOfView = Mathf.Lerp(fov0, fov0 - 14f, Mathf.Clamp01(elapsed / dur));
                yield return null;
            }
        }

        GameOverDirector.TriggerGameOver("La Araña de las Poolrooms te alcanzó en suelo seco.");
    }
}
