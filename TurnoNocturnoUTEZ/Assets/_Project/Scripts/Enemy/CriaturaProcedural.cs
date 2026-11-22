using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Anima al monstruo sin clips de animación (2026-09-18).
///
/// El modelo viene de Blender con su armadura (props/11_monstruo.py): 73 huesos con nombre.
/// Aquí se mueven por código, que para una criatura así se ve más inquietante que una
/// animación en bucle:
///   · las 4 extremidades que tocan el piso (2 brazos que reptan y 2 piernas) se plantan y
///     dan pasos en diagonal con IK de dos huesos: la mano se queda pegada al suelo mientras
///     el cuerpo avanza y, cuando se aleja demasiado, salta en arco a su nueva posición;
///   · la cabeza sigue al jugador cuando lo persigue o lo atrapa (buscando no sabe dónde está) y el
///     cuello la acompaña; cada estado de la IA tiene además su postura (ver "postura por estado");
///   · cola, tentáculos, orejas, alas y respiración con ondas que no se repiten igual.
///
/// No sabe nada de IA: lee cuánto se movió el transform que mueve el NavMeshAgent.
/// Todo se calcula en espacio de mundo, así que no importa cómo vengan orientados los
/// huesos del FBX (ni la escala x100 que le pone Unity al nodo de la armadura).
/// </summary>
public class CriaturaProcedural : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Lo que mueve la IA (el enemigo). Vacío = el padre.")]
    [SerializeField] Transform raiz;
    [SerializeField] EnemyBrain cerebro;
    [Tooltip("A quién mira. Vacío = la cámara principal.")]
    [SerializeField] Transform objetivo;
    [SerializeField] LayerMask suelo = ~0;

    [Header("Paso")]
    [SerializeField] float distanciaPaso = 0.42f;
    [SerializeField] float alturaPaso = 0.16f;
    [SerializeField] float tiempoPaso = 0.30f;
    [Tooltip("Cuánto se adelanta el pie según la velocidad (segundos de camino).")]
    [SerializeField] float anticipo = 0.28f;

    [Header("Cuerpo")]
    [SerializeField] float balanceo = 0.035f;
    [SerializeField] float respiracion = 4f;
    [SerializeField] float mirarMax = 70f;

    [Header("Vida (que nunca esté quieto)")]
    [Tooltip("Espasmos: la cabeza, un ala o una mano dan un tirón brusco, se quedan y vuelven.")]
    [SerializeField] Vector2 cadaEspasmo = new(1.2f, 4.5f);
    [SerializeField] float fuerzaEspasmo = 28f;
    [Tooltip("Temblor fino y constante de cabeza y manos (grados).")]
    [SerializeField] float temblor = 1.6f;
    [Tooltip("Los ojos que brillan (se ponen solos al armar el prefab).")]
    [SerializeField] Renderer[] ojos;
    [SerializeField] Color brilloOjos = new(1f, 0.55f, 0.18f);

    // un tirón: el hueso gira de golpe, se queda y vuelve despacio
    struct Espasmo
    {
        public Transform hueso;
        public Vector3 eje;          // en espacio de la raíz
        public float grados, t0, subida, quieto, bajada;
        public bool vibra;           // estremecimiento: vibra en vez de quedarse torcido
    }

    readonly List<Espasmo> _espasmos = new();
    float _proximo;
    Transform[] _dedosMano;
    MaterialPropertyBlock _bloque;

    class Pata
    {
        public Transform a, b, c;
        public Vector3 casaLocal;         // dónde cae la mano/pie en reposo, en espacio de raíz
        public float alto;                // altura de la muñeca/tobillo sobre el piso en reposo
        public Vector3 poloLocal;
        public Quaternion cRel;           // giro de la mano respecto a la raíz (queda plana)
        public Vector3 plantado, desde, hacia;
        public float t = 1f;
        public bool moviendo;
        public int grupo;
        public bool mano;                 // brazo (pisa más suave) o pierna
    }

    /// <summary>Una mano o un pie tocó el piso (dónde, y si fue mano): los pasos que se oyen
    /// (VozMonstruo) caen justo cuando la pata se planta.</summary>
    public event System.Action<Vector3, bool> Pisada;

    readonly List<Pata> _patas = new();
    readonly Dictionary<Transform, Quaternion> _reposo = new();
    Transform _cadera, _pecho, _cuello2, _cuello3, _cabeza;
    Transform[] _cola, _orejas, _alas, _dedosAla;
    readonly List<(Transform a, Transform b, float fase)> _tentaculos = new();
    Vector3 _caderaRepLocal, _ultimaPos, _vel, _mira;
    float _semilla;

    // (2026-11-22, recta final paso 5) postura según lo que hace la IA, para que se lea sin HUD:
    //   investiga: se yergue un poco y ladea la cabeza para oír,
    //   persigue: se agacha, el pecho al frente, respira rápido,
    //   busca: olfatea pegada al piso a tirones y barre a los lados con el cuello,
    //   atrapa: se yergue, se lanza y los brazos de adelante van por el jugador.
    // Cada peso entra y sale suave; el de atrapar sigue su propio reloj.
    float _wInvestiga, _wPersigue, _wBusca;
    float _tAtrapa = -1f;
    float _erguir, _lanzar;

    /// <summary>La cabeza (la mira la cámara del jugador cuando lo atrapan).</summary>
    public Transform Cabeza => _cabeza;
    readonly RaycastHit[] _golpes = new RaycastHit[8];

    void Awake()
    {
        if (raiz == null) raiz = transform.parent != null ? transform.parent : transform;
        if (cerebro == null) cerebro = raiz.GetComponentInParent<EnemyBrain>();
        _semilla = Random.value * 100f;

        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            _reposo[t] = t.localRotation;

        _cadera = Hueso("Cadera");
        _pecho = Hueso("Pecho");
        _cuello2 = Hueso("Cuello2");
        _cuello3 = Hueso("Cuello3");
        _cabeza = Hueso("Cabeza");
        _cola = new[] { Hueso("Cola1"), Hueso("Cola2"), Hueso("Cola3"), Hueso("Cola4"), Hueso("Cola5") };
        _orejas = new[] { Hueso("Oreja.R"), Hueso("Oreja.L") };
        _alas = new[] { Hueso("AlaHumero.R"), Hueso("AlaHumero.L"), Hueso("AlaAntebrazo.R"), Hueso("AlaAntebrazo.L") };
        _dedosAla = new[] { Hueso("AlaA1.R"), Hueso("AlaA1.L"), Hueso("AlaB1.R"), Hueso("AlaB1.L") };
        for (int k = 1; k <= 8; k++)
            _tentaculos.Add((Hueso($"Tent{k}a"), Hueso($"Tent{k}b"), k * 0.83f));
        var dedos = new List<Transform>();
        foreach (string lado in new[] { "R", "L" })
            for (int k = 1; k <= 5; k++)
            {
                Transform d = Hueso($"Dedo{k}.{lado}");
                if (d != null) dedos.Add(d);
            }
        _dedosMano = dedos.ToArray();
        if (_cadera != null) _caderaRepLocal = _cadera.localPosition;
        _proximo = Time.time + Random.Range(cadaEspasmo.x, cadaEspasmo.y);
        _bloque = new MaterialPropertyBlock();

        // en diagonal: brazo derecho con pierna izquierda y al revés
        NuevaPata("Brazo.R", "Antebrazo.R", "Mano.R", 0);
        NuevaPata("Brazo.L", "Antebrazo.L", "Mano.L", 1);
        NuevaPata("Muslo.L", "Pierna.L", "Pie.L", 0);
        NuevaPata("Muslo.R", "Pierna.R", "Pie.R", 1);

        _ultimaPos = raiz.position;
        _mira = raiz.forward;
    }

    void Start()
    {
        // la sangre gotea desde que aparece (las manchas las suelta cada gota al caer)
        foreach (var ps in GetComponentsInChildren<ParticleSystem>(true))
            if (ps.emission.rateOverTimeMultiplier > 0f && !ps.isPlaying)
                ps.Play(false);
    }

    Transform Hueso(string n)
    {
        foreach (var kv in _reposo)
            if (kv.Key.name == n) return kv.Key;
        return null;
    }

    void NuevaPata(string a, string b, string c, int grupo)
    {
        Transform ta = Hueso(a), tb = Hueso(b), tc = Hueso(c);
        if (ta == null || tb == null || tc == null) return;
        float piso = Piso(tc.position, out _);
        Vector3 medio = (ta.position + tc.position) * 0.5f;
        Vector3 polo = tb.position + (tb.position - medio).normalized * 0.6f;
        _patas.Add(new Pata
        {
            a = ta, b = tb, c = tc, grupo = grupo, mano = c.StartsWith("Mano"),
            casaLocal = raiz.InverseTransformPoint(tc.position),
            alto = Mathf.Max(0.02f, tc.position.y - piso),
            poloLocal = raiz.InverseTransformPoint(polo),
            cRel = Quaternion.Inverse(raiz.rotation) * tc.rotation,
            plantado = tc.position,
        });
    }

    float Piso(Vector3 p, out bool hay)
    {
        int n = Physics.RaycastNonAlloc(p + Vector3.up * 1.2f, Vector3.down, _golpes, 3.5f, suelo,
                                        QueryTriggerInteraction.Ignore);
        float mejor = float.NegativeInfinity;
        hay = false;
        for (int i = 0; i < n; i++)
        {
            if (_golpes[i].collider.transform.IsChildOf(raiz)) continue;   // su propia cápsula no
            if (_golpes[i].point.y > mejor) { mejor = _golpes[i].point.y; hay = true; }
        }
        return hay ? mejor : raiz.position.y - 1f;
    }

    void LateUpdate()
    {
        float dt = Mathf.Max(Time.deltaTime, 1e-4f);
        _vel = Vector3.Lerp(_vel, (raiz.position - _ultimaPos) / dt, dt * 8f);
        _ultimaPos = raiz.position;
        Vector3 velPlana = new Vector3(_vel.x, 0f, _vel.z);
        float rapidez = velPlana.magnitude;
        float t = Time.time + _semilla;

        // 1) todo a reposo: lo de abajo se suma cada cuadro, no se acumula
        foreach (var kv in _reposo)
            kv.Key.localRotation = kv.Value;

        // 1b) postura por estado
        EnemyBrain.State estado = cerebro != null ? cerebro.CurrentState : EnemyBrain.State.Wander;
        float suave = 1f - Mathf.Exp(-dt * 4f);
        _wInvestiga = Mathf.Lerp(_wInvestiga, estado == EnemyBrain.State.Investigate ? 1f : 0f, suave);
        _wPersigue = Mathf.Lerp(_wPersigue, estado == EnemyBrain.State.Chase ? 1f : 0f, suave);
        _wBusca = Mathf.Lerp(_wBusca, estado == EnemyBrain.State.Search ? 1f : 0f, suave);
        bool atrapa = estado == EnemyBrain.State.Catch;
        if (atrapa && _tAtrapa < 0f) _tAtrapa = Time.time;
        else if (!atrapa) _tAtrapa = -1f;
        float tAtr = atrapa ? Time.time - _tAtrapa : 0f;
        // 0 → 0.3 s se yergue; 0.3 → 0.55 s se lanza y se queda encima
        _lanzar = atrapa ? Mathf.SmoothStep(0f, 1f, (tAtr - 0.3f) / 0.25f) : 0f;
        _erguir = atrapa ? Mathf.SmoothStep(0f, 1f, tAtr / 0.3f) * (1f - _lanzar) : 0f;

        // 2) cuerpo: rebote al andar, respiración
        if (_cadera != null)
        {
            float rebote = balanceo * Mathf.Clamp01(rapidez / 2f) * Mathf.Abs(Mathf.Sin(t * 7f))
                           + 0.012f * Mathf.Sin(t * 1.3f);
            _cadera.localPosition = _caderaRepLocal;
            _cadera.position += Vector3.up * rebote;
            // agachado al perseguir, erguido al oír, al ras al olfatear; al atrapar se levanta
            // y luego se echa encima
            float alto = -0.20f * _wPersigue + 0.06f * _wInvestiga - 0.07f * _wBusca + 0.30f * _erguir - 0.10f * _lanzar;
            _cadera.position += Vector3.up * alto + raiz.forward * (0.38f * _lanzar - 0.06f * _erguir);
        }
        if (_pecho != null)
        {
            float exalta = _erguir + _lanzar;
            float frecuencia = 1.25f * (1f + 1.4f * _wPersigue + 2.2f * exalta);
            float aire = respiracion * (1f + 0.8f * _wPersigue + exalta);
            Girar(_pecho, raiz.right, aire * Mathf.Sin(t * frecuencia)
                                      + 20f * _wPersigue - 7f * _wInvestiga + 10f * _wBusca
                                      - 28f * _erguir + 24f * _lanzar);
        }

        // 3) cola, tentáculos, orejas, alas
        for (int k = 0; k < _cola.Length; k++)
            if (_cola[k] != null)
                Girar(_cola[k], raiz.up, (5f + 4f * k) * Mathf.Sin(t * 1.4f - k * 0.7f) * (1f + rapidez * 0.3f));
        // tentáculos: se retuercen sin parar (tres ondas que no se sincronizan), más si caza
        bool cazando = cerebro != null && cerebro.CurrentState != EnemyBrain.State.Wander;
        float ansia = (cazando ? 1.6f : 1f) + 1.4f * (_erguir + _lanzar);
        foreach (var (ta, tb, fase) in _tentaculos)
        {
            if (ta != null)
            {
                Girar(ta, raiz.right, ansia * (14f * Mathf.Sin(t * 1.7f + fase) + 6f * Mathf.Sin(t * 3.7f + fase * 2f)));
                Girar(ta, raiz.forward, ansia * 8f * Mathf.Sin(t * 1.1f + fase * 0.7f));
            }
            if (tb != null) Girar(tb, raiz.forward, ansia * (24f * Mathf.Sin(t * 2.3f + fase * 1.3f)
                                                              + 10f * Mathf.Sin(t * 5.3f + fase)));
        }
        for (int k = 0; k < _orejas.Length; k++)
        {
            if (_orejas[k] == null) continue;
            float tic = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 0.9f + k * 2f)), 12f) * 22f;
            Girar(_orejas[k], raiz.up, (k == 0 ? 1f : -1f) * (3f * Mathf.Sin(t * 0.8f + k) + tic));
        }
        float aletea = 4f + 6f * Mathf.Clamp01(rapidez / 2.5f);
        for (int k = 0; k < _alas.Length; k++)
        {
            if (_alas[k] == null) continue;
            float lado = (k % 2 == 0) ? 1f : -1f;
            // cazando, las alas se abren y tiemblan
            float abre = cazando && k < 2 ? 12f + 3f * (Mathf.PerlinNoise(t * 6f, k) - 0.5f) : 0f;
            Girar(_alas[k], raiz.forward, lado * (aletea * Mathf.Sin(t * 0.9f + k * 0.5f) + abre));
        }
        for (int k = 0; k < _dedosAla.Length; k++)
            if (_dedosAla[k] != null) Girar(_dedosAla[k], raiz.right, 5f * Mathf.Sin(t * 1.1f + k * 1.9f));

        // 4) mirada: al jugador si lo persigue o lo busca, si no hacia donde camina
        Transform obj = objetivo != null ? objetivo : (Camera.main != null ? Camera.main.transform : null);
        // (2026-11-22) solo te clava la mirada cuando te persigue o te atrapa: buscando o
        // investigando no sabe dónde estás, y antes la cabeza te seguía igual (te delataba)
        bool alerta = cerebro == null || estado == EnemyBrain.State.Chase || atrapa;
        Vector3 deseo = raiz.forward;
        if (alerta && obj != null && _cabeza != null)
        {
            Vector3 a = obj.position - _cabeza.position;
            if (a.sqrMagnitude > 0.01f && Vector3.Angle(raiz.forward, a) < 150f) deseo = a.normalized;
        }
        else if (rapidez > 0.1f)
            deseo = velPlana.normalized;
        _mira = Vector3.Slerp(_mira, deseo, dt * 3f);
        Vector3 limitada = Vector3.RotateTowards(raiz.forward, _mira, mirarMax * Mathf.Deg2Rad, 0f);
        Quaternion q = Quaternion.FromToRotation(raiz.forward, limitada);
        if (_cuello2 != null) _cuello2.rotation = Quaternion.Slerp(Quaternion.identity, q, 0.3f) * _cuello2.rotation;
        if (_cuello3 != null) _cuello3.rotation = Quaternion.Slerp(Quaternion.identity, q, 0.3f) * _cuello3.rotation;
        if (_cabeza != null) _cabeza.rotation = Quaternion.Slerp(Quaternion.identity, q, 0.4f) * _cabeza.rotation;

        // 4b) cabeza según el estado
        if (_cabeza != null)
        {
            // investiga: ladea la cabeza para oír, con pausas (se queda quieta escuchando)
            float escucha = Mathf.Clamp01(Mathf.Abs(Mathf.Sin(t * 0.35f)) * 1.6f);
            Girar(_cabeza, raiz.forward, _wInvestiga * 24f * Mathf.Sin(t * 0.7f) * escucha);
            // busca: nariz al piso, olfateo a tirones y barrido a los lados con el cuello
            float olfateo = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 9f)), 8f) * 10f;
            Girar(_cabeza, raiz.right, _wBusca * (24f + olfateo));
            if (_cuello2 != null)
            {
                Girar(_cuello2, raiz.up, _wBusca * 34f * Mathf.Sin(t * 0.8f));
                // persigue: el cuello se estira al frente (compensa el pecho que se inclinó)
                Girar(_cuello2, raiz.right, -10f * _wPersigue - 18f * _erguir);
            }
        }

        // 5) patas: pasos en diagonal y IK
        float tPaso = Mathf.Lerp(tiempoPaso, tiempoPaso * 0.55f, Mathf.Clamp01(rapidez / 3f));
        float dPaso = distanciaPaso + rapidez * 0.08f;
        foreach (var p in _patas)
        {
            Vector3 casa = raiz.TransformPoint(p.casaLocal) + velPlana * anticipo;
            float piso = Piso(casa, out _);
            casa.y = piso + p.alto;

            if (p.moviendo)
            {
                p.t += dt / tPaso;
                if (p.t >= 1f)
                {
                    p.t = 1f;
                    p.moviendo = false;
                    p.plantado = p.hacia;
                    Pisada?.Invoke(p.plantado, p.mano);
                }
            }
            else
            {
                bool otrosQuietos = true;
                foreach (var o in _patas)
                    if (o.moviendo && o.grupo != p.grupo) { otrosQuietos = false; break; }
                if (otrosQuietos && Vector3.Distance(p.plantado, casa) > dPaso)
                {
                    p.moviendo = true;
                    p.t = 0f;
                    p.desde = p.plantado;
                    p.hacia = casa;
                }
            }

            Vector3 meta = p.plantado;
            if (p.moviendo)
            {
                p.hacia = Vector3.Lerp(p.hacia, casa, dt * 6f);   // corrige si la IA gira a medio paso
                float s = Mathf.SmoothStep(0f, 1f, p.t);
                meta = Vector3.Lerp(p.desde, p.hacia, s) + Vector3.up * (Mathf.Sin(p.t * Mathf.PI) * alturaPaso);
            }
            // atrapa: los brazos de adelante se despegan del piso y van por el jugador
            if (p.mano && obj != null && (_erguir + _lanzar) > 0.001f)
            {
                float lado = p.casaLocal.x >= 0f ? 1f : -1f;
                Vector3 agarre = obj.position + raiz.right * (0.28f * lado) + Vector3.down * (0.25f + 0.25f * _erguir);
                Vector3 alzada = p.plantado + Vector3.up * 0.55f + raiz.forward * 0.2f;
                meta = Vector3.Lerp(Vector3.Lerp(meta, alzada, _erguir), agarre, _lanzar);
            }
            IK(p.a, p.b, p.c, meta, raiz.TransformPoint(p.poloLocal));
            p.c.rotation = raiz.rotation * p.cRel;
            if (p.moviendo)   // la mano se levanta de punta y se vuelve a plantar
                Girar(p.c, raiz.right, -25f * Mathf.Sin(p.t * Mathf.PI));
        }

        // 6) vida: temblor fino, dedos que se crispan, espasmos y ojos que titilan
        if (_cabeza != null && temblor > 0f)
        {
            Girar(_cabeza, raiz.right, temblor * 2f * (Mathf.PerlinNoise(t * 7f, 0.3f) - 0.5f));
            Girar(_cabeza, raiz.up, temblor * 2f * (Mathf.PerlinNoise(t * 8f, 5.1f) - 0.5f));
        }
        for (int k = 0; k < _dedosMano.Length; k++)
        {
            Transform d = _dedosMano[k];
            Transform hijo = d.childCount > 0 ? d.GetChild(0) : null;
            Vector3 dir = hijo != null ? (hijo.position - d.position) : d.up;
            Vector3 eje = Vector3.Cross(dir, raiz.up);
            if (eje.sqrMagnitude < 1e-6f) continue;
            float crispa = 6f * Mathf.Sin(t * 0.7f + k * 1.3f) + 10f * (Mathf.PerlinNoise(t * 2.5f, k * 3.7f) - 0.3f);
            Girar(d, eje.normalized, crispa);
        }
        Espasmos(Time.time, cazando);
        if (ojos != null && ojos.Length > 0)
        {
            float luz = (0.55f + 0.45f * Mathf.PerlinNoise(t * 3f, 9.1f)) * (cazando ? 2.4f : 1.2f) * (1f + 1.5f * (_erguir + _lanzar));
            _bloque.SetColor("_BaseColor", brilloOjos * luz);
            foreach (var r in ojos)
                if (r != null) r.SetPropertyBlock(_bloque);
        }
    }

    void Espasmos(float ahora, bool cazando)
    {
        if (ahora >= _proximo)
        {
            float cada = cazando ? 0.6f : 1f;
            _proximo = ahora + Random.Range(cadaEspasmo.x, cadaEspasmo.y) * cada;
            int tipo = Random.Range(0, 6);
            float g = fuerzaEspasmo * Random.Range(0.6f, 1.2f) * (Random.value < 0.5f ? -1f : 1f);
            Vector3 eje = Random.onUnitSphere;
            switch (tipo)
            {
                case 0: case 1: Nuevo(_cabeza, eje, g, 0.05f); break;                        // la cabeza da un tirón
                case 2: Nuevo(_cuello2, eje, g * 0.6f, 0.07f); break;                        // el cuello truena
                case 3: Nuevo(_alas[Random.Range(0, 2)], Vector3.forward, g * 0.8f, 0.08f); break;
                case 4: Nuevo(Hueso(Random.value < 0.5f ? "Mano.R" : "Mano.L"), Vector3.right, g, 0.06f); break;
                default:                                                                    // se estremece entero
                    foreach (string n in new[] { "Espalda1", "Espalda2", "Pecho", "Cuello1" })
                        Nuevo(Hueso(n), Vector3.forward, 9f * (Random.value < 0.5f ? -1f : 1f), 0.04f, 0.55f, true);
                    break;
            }
        }
        for (int i = _espasmos.Count - 1; i >= 0; i--)
        {
            var e = _espasmos[i];
            float s = ahora - e.t0;
            if (e.hueso == null || s > e.subida + e.quieto + e.bajada) { _espasmos.RemoveAt(i); continue; }
            float k;
            if (s < e.subida) k = 1f - (1f - s / e.subida) * (1f - s / e.subida);           // de golpe
            else if (s < e.subida + e.quieto) k = 1f;
            else k = 1f - Mathf.SmoothStep(0f, 1f, (s - e.subida - e.quieto) / e.bajada);
            // el estremecimiento vibra; los demás se quedan torcidos un momento
            float vib = e.vibra ? Mathf.Sin(s * 55f) : 1f;
            Girar(e.hueso, raiz.TransformDirection(e.eje), e.grados * k * vib);
        }
    }

    void Nuevo(Transform hueso, Vector3 ejeLocal, float grados, float subida, float quieto = -1f, bool vibra = false)
    {
        if (hueso == null) return;
        _espasmos.Add(new Espasmo
        {
            hueso = hueso, eje = ejeLocal.normalized, grados = grados, t0 = Time.time, subida = subida,
            quieto = quieto >= 0f ? quieto : Random.Range(0.15f, 0.7f), bajada = Random.Range(0.3f, 0.6f),
            vibra = vibra,
        });
    }

    static void Girar(Transform t, Vector3 eje, float grados)
    {
        t.rotation = Quaternion.AngleAxis(grados, eje) * t.rotation;
    }

    /// <summary>IK analítico de dos huesos (ley de cosenos) con vector polo, en mundo.</summary>
    static void IK(Transform a, Transform b, Transform c, Vector3 meta, Vector3 polo)
    {
        Vector3 pa = a.position;
        float la = Vector3.Distance(pa, b.position);
        float lb = Vector3.Distance(b.position, c.position);
        Vector3 hacia = meta - pa;
        float d = Mathf.Clamp(hacia.magnitude, Mathf.Abs(la - lb) + 1e-3f, la + lb - 1e-3f);
        Vector3 dir = hacia.sqrMagnitude > 1e-8f ? hacia.normalized : Vector3.down;
        float angA = Mathf.Acos(Mathf.Clamp((la * la + d * d - lb * lb) / (2f * la * d), -1f, 1f));
        Vector3 plano = Vector3.Cross(dir, polo - pa);
        if (plano.sqrMagnitude < 1e-8f) plano = Vector3.Cross(dir, Vector3.up);
        Vector3 lateral = Vector3.Cross(plano.normalized, dir).normalized;
        Vector3 codo = pa + (dir * Mathf.Cos(angA) + lateral * Mathf.Sin(angA)) * la;
        a.rotation = Quaternion.FromToRotation(b.position - pa, codo - pa) * a.rotation;
        b.rotation = Quaternion.FromToRotation(c.position - b.position, pa + dir * d - b.position) * b.rotation;
    }
}
