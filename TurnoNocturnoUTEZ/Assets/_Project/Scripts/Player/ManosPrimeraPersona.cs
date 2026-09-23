using UnityEngine;

/// <summary>
/// Fase 7.3 — La mano de primera persona (2026-09-18, ronda 5).
///
/// Una sola mano, la DERECHA, como en la referencia del usuario: empuña la linterna como
/// antorcha o lleva lo del acceso rápido. Si no lleva nada no se ve; al recoger algo del suelo
/// sale rápido, lo toma y se va.
///
/// Trae su armadura (props/15_manos_fp.py: antebrazo, mano, tres falanges por dedo y pulgar) y
/// aquí se mueve todo por código, cada cuadro desde su pose de reposo:
///   · dos colocaciones que calcula el Setup con los agarres del modelo: la de la linterna (la
///     pose del modelo, el puño cerrado sobre el tubo) y la de un objeto (los dedos se abren lo
///     que dice `abrirObjeto`, para una lata de 6.8 cm); de una a otra pasa con suavidad,
///   · sube desde abajo al tomar algo y baja al guardarlo,
///   · se queda atrás al girar la vista (el brazo gira desde el codo), se mece al paso y con la
///     respiración, la muñeca tiembla: poco siempre, mucho con el monstruo cerca,
///   · aprieta la linterna de vez en cuando, da el latigazo al lanzar (y lo lanzado desaparece
///     de la mano), se estira al usar algo.
/// Lo que lleva cuelga de un ancla que copia el movimiento de la mano: la linterna (con su luz,
/// así el haz tiembla con el miedo) de AnclaLinterna y lo demás de AnclaMano.
///
/// Los ejes de los dedos se sacan de la pose de reposo (cruz entre falanges): no depende de
/// cómo vengan orientados los huesos en el FBX.
/// </summary>
public class ManosPrimeraPersona : MonoBehaviour
{
    [Header("Referencias (las pone Dev_SetupPersonajeUTEZ)")]
    [SerializeField] Transform mano;
    [Tooltip("De aquí cuelga lo del acceso rápido (QuickBar.handAnchor).")]
    [SerializeField] Transform anclaMano;
    [Tooltip("De aquí cuelgan la linterna y su luz.")]
    [SerializeField] Transform anclaLinterna;

    [Header("Colocación (la calcula el Setup con los agarres del modelo)")]
    [SerializeField] Vector3 posLinterna;
    [SerializeField] Quaternion rotLinterna = Quaternion.identity;
    [SerializeField] Vector3 posObjeto;
    [SerializeField] Quaternion rotObjeto = Quaternion.identity;
    [Tooltip("Grados que se abre cada articulación para sujetar un objeto en vez de la linterna: " +
             "índice, medio, anular, meñique y pulgar, de la base a la punta.")]
    [SerializeField] float[] abrirObjeto = new float[15];

    [Header("Mirar")]
    [Tooltip("Grados de retraso por cada grado/segundo que gira la vista.")]
    [SerializeField] float retraso = 0.022f;
    [SerializeField] float retrasoMax = 4f;

    [Header("Paso y respiración")]
    [SerializeField] float zancada = 1.45f;
    [SerializeField] float mecer = 0.010f;
    [SerializeField] float respiracion = 0.0022f;

    [Header("Miedo")]
    [SerializeField] float temblorBase = 0.22f;
    [SerializeField] float temblorMiedo = 2.4f;
    [SerializeField] float distanciaMiedo = 10f;

    [Header("Mostrar y recoger")]
    [Tooltip("Segundos en subir o bajar la mano.")]
    [SerializeField] float subir = 0.22f;
    [Tooltip("Segundos de la tomada de algo del suelo.")]
    [SerializeField] float recoger = 0.62f;

    Transform[][] _dedos;            // índice, medio, anular, meñique, pulgar
    Quaternion[][] _reposo;
    Vector3[][] _eje;                // eje de doblez de cada falange, en su espacio local
    Vector3 _codo;                   // la cabeza del antebrazo, en el espacio de la mano
    Renderer[] _render;

    PlayerMotor _motor;
    CharacterController _cc;
    QuickBar _barra;
    FlashlightController _linterna;
    PlayerHideController _escondite;
    Transform _cam;

    float _fase, _yaw, _pitch;
    Vector2 _lag, _lagVel;
    float _visible, _objeto, _abrir, _miedo, _apretar, _proximoApretar;
    float _lanzado = -10f, _usado = -10f, _recogido = -10f;
    Vector3 _haciaRecoger = new Vector3(0f, -0.5f, 1f);
    EnemyBrain[] _enemigos;
    float _buscarEnemigos;

    static readonly string[] Dedos = { "Indice", "Medio", "Anular", "Menique", "Pulgar" };
    // lo que se abre la mano, además, para tomar algo del suelo (de la base a la punta)
    static readonly float[] AbrirDedo = { 24f, 30f, 16f };
    static readonly float[] AbrirPulgar = { 10f, 14f, 8f };
    // en una mano que se abre, el anular y el meñique quedan más doblados
    static readonly float[] AbrirPorDedo = { 1f, 0.92f, 0.76f, 0.6f, 1f };
    const float Semilla = 0.3f;

    void Awake()
    {
        _motor = GetComponentInParent<PlayerMotor>();
        _cc = GetComponentInParent<CharacterController>();
        _barra = GetComponentInParent<QuickBar>();
        _linterna = GetComponentInParent<FlashlightController>();
        _escondite = GetComponentInParent<PlayerHideController>();
        _cam = transform.parent;
        if (_cam != null)
        {
            _yaw = _cam.eulerAngles.y;
            _pitch = _cam.eulerAngles.x;
        }
        _proximoApretar = Time.time + 3f;
        if (mano == null) return;
        _render = mano.GetComponentsInChildren<Renderer>(true);
        // la mano se armó en la colocación de la linterna: de ahí salen el codo y los ejes
        mano.SetLocalPositionAndRotation(posLinterna, rotLinterna);
        Armar();
        _objeto = Objeto() ? 1f : 0f;
        _visible = Lleva() ? 1f : 0f;
    }

    void OnEnable()
    {
        DistractorThrower.Lanzado += AlLanzar;
        Interactor.Interactuo += AlUsar;
        ItemPickup.Recogido += AlRecoger;
    }

    void OnDisable()
    {
        DistractorThrower.Lanzado -= AlLanzar;
        Interactor.Interactuo -= AlUsar;
        ItemPickup.Recogido -= AlRecoger;
    }

    void AlLanzar() => _lanzado = Time.time;

    void AlUsar()
    {
        // recoger del suelo ya tiene su propio gesto
        if (Time.time - _recogido > 0.05f)
            _usado = Time.time;
    }

    void AlRecoger(Vector3 donde)
    {
        _recogido = Time.time;
        if (_cam != null)
            _haciaRecoger = _cam.InverseTransformPoint(donde).normalized;
    }

    void Armar()
    {
        var todos = mano.GetComponentsInChildren<Transform>(true);
        _codo = new Vector3(0f, 0f, -0.3f);
        foreach (var t in todos)
            if (t.name == "Antebrazo")
            {
                _codo = mano.InverseTransformPoint(t.position);
                break;
            }
        _dedos = new Transform[Dedos.Length][];
        _reposo = new Quaternion[Dedos.Length][];
        _eje = new Vector3[Dedos.Length][];
        var ejes = new Vector3[Dedos.Length];
        Vector3 suma = Vector3.zero;
        for (int d = 0; d < Dedos.Length; d++)
        {
            var h = new Transform[3];
            for (int i = 0; i < 3; i++)
                foreach (var t in todos)
                    if (t.name == Dedos[d] + (i + 1)) { h[i] = t; break; }
            if (h[0] == null || h[1] == null || h[2] == null) continue;
            _dedos[d] = h;
            // el doblez: la cruz entre la primera y la segunda falange (el modelo viene en puño).
            // Ángulo positivo = cierra
            Vector3 d1 = h[1].position - h[0].position, d2 = h[2].position - h[1].position;
            Vector3 eje = Vector3.Cross(d1, d2);
            if (eje.magnitude > 0.05f * d1.magnitude * d2.magnitude)
            {
                ejes[d] = eje.normalized;
                if (d < 4) suma += ejes[d];
            }
        }
        for (int d = 0; d < Dedos.Length; d++)
        {
            var h = _dedos[d];
            if (h == null) continue;
            // un dedo casi derecho no dice hacia dónde dobla: el de los demás
            Vector3 eje = ejes[d] != Vector3.zero ? ejes[d] : suma.normalized;
            if (eje == Vector3.zero) { _dedos[d] = null; continue; }
            _reposo[d] = new Quaternion[3];
            _eje[d] = new Vector3[3];
            for (int i = 0; i < 3; i++)
            {
                _reposo[d][i] = h[i].localRotation;
                _eje[d][i] = Quaternion.Inverse(h[i].rotation) * eje;
            }
        }
    }

    /// <summary>Lo que va en la mano: la linterna equipada o un objeto con modelo.</summary>
    bool Lleva() => ConLinterna() || Objeto();

    bool ConLinterna() => _linterna != null && _linterna.Equipped;

    bool Objeto()
    {
        ItemDefinition it = _barra != null ? _barra.Held : null;
        return it != null && it.HandModel != null && it.ItemType != ItemType.Flashlight;
    }

    void LateUpdate()
    {
        if (mano == null || _dedos == null) return;
        float dt = Mathf.Max(Time.deltaTime, 1e-4f);
        float t = Time.time;

        // --- qué lleva y si se ve (escondido en un casillero, nada)
        bool escondido = _escondite != null && _escondite.IsHidden;
        bool objeto = Objeto();
        bool lleva = !escondido && Lleva();
        float sRecoger = t - _recogido;
        bool recogiendo = sRecoger < recoger && !escondido;
        // vacía, solo sale a recoger; con algo en la mano, se agacha tantito por lo que recoge
        bool salirARecoger = recogiendo && !lleva;
        _visible = Mathf.MoveTowards(_visible, lleva || (salirARecoger && sRecoger < recoger * 0.6f) ? 1f : 0f,
                                     dt / Mathf.Max(0.05f, salirARecoger ? subir * 0.6f : subir));
        if (lleva)
            _objeto = Mathf.MoveTowards(_objeto, objeto ? 1f : 0f, dt / Mathf.Max(0.05f, subir));
        else if (salirARecoger)
            _objeto = 1f;
        bool seVe = _visible > 0.001f;
        foreach (var r in _render)
            if (r != null && r.enabled != seVe) r.enabled = seVe;

        // --- mirar: la mano se queda atrás del giro y vuelve con resorte
        Vector2 objetivo = Vector2.zero;
        if (_cam != null)
        {
            Vector3 e = _cam.eulerAngles;
            float dYaw = Mathf.DeltaAngle(_yaw, e.y) / dt, dPitch = Mathf.DeltaAngle(_pitch, e.x) / dt;
            _yaw = e.y;
            _pitch = e.x;
            objetivo = new Vector2(Mathf.Clamp(-dPitch * retraso, -retrasoMax, retrasoMax),
                                   Mathf.Clamp(-dYaw * retraso, -retrasoMax, retrasoMax));
        }
        _lag = Vector2.SmoothDamp(_lag, objetivo, ref _lagVel, 0.09f, Mathf.Infinity, dt);

        // --- paso: la fase avanza con lo recorrido
        Vector3 v = _cc != null ? _cc.velocity : Vector3.zero;
        v.y = 0f;
        float rapidez = v.magnitude;
        _fase += rapidez / Mathf.Max(0.2f, zancada) * Mathf.PI * 2f * dt;
        float k = Mathf.Clamp01(rapidez / 3.5f) * (_motor != null && _motor.IsSprinting ? 1.6f : 1f);
        bool agachado = _motor != null && _motor.IsCrouching;

        // --- miedo: el monstruo cerca (más si persigue)
        _miedo = Mathf.MoveTowards(_miedo, Miedo(), dt * 0.8f);

        // --- dedos: con un objeto se abren a su medida; para recoger, bien abiertos y luego
        // cierran sobre lo que toman; al lanzar, sueltan
        float sLanzar = t - _lanzado;
        float abrir = 0f;
        if (salirARecoger)
            abrir = sRecoger < recoger * 0.3f ? 1f : 0f;
        else if (sLanzar < 0.35f && objeto)
            abrir = 1f;
        _abrir = Mathf.MoveTowards(_abrir, abrir, dt * (abrir > _abrir ? 9f : 7f));
        if (t >= _proximoApretar)
        {
            _apretar = 1f;
            _proximoApretar = t + Random.Range(2.5f, 7f);
        }
        _apretar = Mathf.MoveTowards(_apretar, 0f, dt * 2.5f);

        // --- dónde va la mano: entre la colocación de la linterna y la del objeto
        Vector3 pos0 = Vector3.Lerp(posLinterna, posObjeto, _objeto);
        Quaternion rot0 = Quaternion.Slerp(rotLinterna, rotObjeto, _objeto);
        Vector3 codo = pos0 + rot0 * _codo;

        // el brazo se mueve desde el CODO (retraso al mirar, paso, aliento, latigazo, subir y
        // bajar); el temblor es de la muñeca
        float aliento = Mathf.Sin(t * 1.3f + Semilla);
        Quaternion brazo = Quaternion.Euler(_lag.x + aliento * 0.5f * (1f - k), _lag.y, Mathf.Sin(_fase) * 1.8f * k);
        Vector3 mover = new Vector3(Mathf.Sin(_fase + 0.4f) * mecer * k,
                                    -Mathf.Abs(Mathf.Cos(_fase)) * mecer * 1.2f * k + aliento * respiracion * (1f - k), 0f);
        if (agachado) mover += new Vector3(0f, -0.012f, -0.01f);

        // latigazo al lanzar; estirarse al usar algo
        float g = Pulso(sLanzar, 0.07f, 0.40f);
        mover += new Vector3(-0.01f, -0.01f, 0.06f) * g;
        brazo = Quaternion.Euler(22f * g, -8f * g, 0f) * brazo;
        float u = Pulso(t - _usado, 0.10f, 0.28f) * (lleva ? 1f : 0f);
        mover += new Vector3(-0.02f, 0.01f, 0.07f) * u;
        brazo = Quaternion.Euler(-6f * u, 0f, 0f) * brazo;

        // recoger: la mano entra a la parte baja de la vista, hacia el lado de lo que se toma,
        // abre, cierra y se va. (Lo del piso queda casi siempre fuera del cuadro: si la mano
        // fuera hasta allá, no se vería)
        if (recogiendo)
        {
            float alcance = Pulso(sRecoger, recoger * 0.3f, recoger * 0.7f) * (lleva ? 0.35f : 1f);
            float lado = Mathf.Clamp(_haciaRecoger.x / Mathf.Max(0.2f, _haciaRecoger.z), -0.6f, 0.6f);
            mover += new Vector3(-0.08f + 0.07f * lado, 0.06f, 0.09f) * alcance;
            brazo = Quaternion.Euler(12f * alcance, 0f, 0f) * brazo;
        }

        // subir y bajar: escondida, la mano queda abajo a la derecha, fuera de la vista
        float oculta = 1f - Mathf.SmoothStep(0f, 1f, _visible);
        mover += new Vector3(0.06f, -0.30f, -0.08f) * oculta;
        brazo = Quaternion.Euler(30f * oculta, 0f, 0f) * brazo;

        float tiembla = temblorBase + temblorMiedo * _miedo * _miedo;
        Quaternion muneca = Quaternion.Euler(new Vector3(Mathf.PerlinNoise(t * 9f, Semilla) - 0.5f,
                                                         Mathf.PerlinNoise(t * 10f, Semilla + 3f) - 0.5f,
                                                         Mathf.PerlinNoise(t * 8f, Semilla + 6f) - 0.5f) * (2f * tiembla));

        Quaternion rot = brazo * muneca * rot0;
        Vector3 pos = codo + brazo * (pos0 - codo) + mover;
        mano.SetLocalPositionAndRotation(pos, rot);

        // las anclas: lo que va en la mano copia su movimiento desde su propia colocación
        Colgar(anclaLinterna, pos, rot, posLinterna, rotLinterna, 1f);
        // al soltar, lo lanzado ya no está en la mano: la barra saca el siguiente, que aparece
        // cuando la mano regresa
        Colgar(anclaMano, pos, rot, posObjeto, rotObjeto,
               sLanzar < 0.06f ? 1f : Mathf.Clamp01((sLanzar - 0.5f) / 0.2f));

        // --- dedos
        for (int d = 0; d < Dedos.Length; d++)
        {
            if (_dedos[d] == null) continue;
            bool pulgar = d == 4;
            float inquieto = 2f * (Mathf.PerlinNoise(t * 0.7f, Semilla + d * 1.7f) - 0.5f)
                             + 1.2f * tiembla * (Mathf.PerlinNoise(t * 11f, Semilla + d) - 0.5f);
            for (int i = 0; i < 3; i++)
            {
                float ang = inquieto * (i == 0 ? 1f : 0.6f)
                            - _objeto * Abrir(d, i)
                            - _abrir * AbrirPorDedo[d] * (pulgar ? AbrirPulgar[i] : AbrirDedo[i])
                            + _apretar * (1f - _objeto) * (pulgar ? 3f : 5f);
                _dedos[d][i].localRotation = _reposo[d][i] * Quaternion.AngleAxis(ang, _eje[d][i]);
            }
        }
    }

    float Abrir(int d, int i)
    {
        int n = d * 3 + i;
        return abrirObjeto != null && n < abrirObjeto.Length ? abrirObjeto[n] : 0f;
    }

    /// <summary>El ancla toma el movimiento que lleva la mano desde la colocación (pos0, rot0)
    /// en la que lo que cuelga de ella queda justo en el puño.</summary>
    static void Colgar(Transform ancla, Vector3 pos, Quaternion rot, Vector3 pos0, Quaternion rot0, float escala)
    {
        if (ancla == null) return;
        Quaternion delta = rot * Quaternion.Inverse(rot0);
        ancla.SetLocalPositionAndRotation(pos - delta * pos0, delta);
        ancla.localScale = Vector3.one * escala;
    }

    /// <summary>0 -> 1 en `sube` segundos, de vuelta a 0 en `baja`.</summary>
    static float Pulso(float s, float sube, float baja)
    {
        if (s < 0f || s > sube + baja) return 0f;
        if (s < sube) return Mathf.SmoothStep(0f, 1f, s / sube);
        return 1f - Mathf.SmoothStep(0f, 1f, (s - sube) / baja);
    }

    float Miedo()
    {
        if (Time.time >= _buscarEnemigos)
        {
            _enemigos = FindObjectsByType<EnemyBrain>(FindObjectsInactive.Exclude);
            _buscarEnemigos = Time.time + 2f;
        }
        if (_enemigos == null || _cam == null) return 0f;
        float m = 0f;
        foreach (var e in _enemigos)
        {
            if (e == null || !e.isActiveAndEnabled) continue;
            float d = Vector3.Distance(e.transform.position, _cam.position);
            float cerca = Mathf.Clamp01(1f - d / distanciaMiedo);
            if (e.CurrentState != EnemyBrain.State.Wander) cerca = Mathf.Max(cerca, 0.55f) * 1.2f;
            m = Mathf.Max(m, Mathf.Clamp01(cerca));
        }
        return m;
    }
}
