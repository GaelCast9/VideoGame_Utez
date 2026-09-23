using UnityEngine;

/// <summary>
/// Fase 7.3 — Cuerpo visible del jugador (2026-09-17; con huesos desde 2026-09-18).
///
/// El juego es en primera persona, así que el cuerpo existe para lo que uno NO ve directo:
/// la sombra en el piso y el reflejo en el vidrio (EspejoPlano). La cámara lo deja fuera con
/// la capa "Jugador", para no ver el interior de la cabeza.
///
/// El modelo (SM_Personaje, hecho desde la hoja de referencia) trae huesos pero no
/// animaciones: aquí se mueven por código, cada cuadro desde la pose de reposo. Se nota el
/// paso (con la rodilla que se dobla al llevar la pierna), la respiración (con los hombros), el
/// agacharse (las rodillas se doblan lo que baja la cadera, así los pies no se hunden), la
/// cabeza que sigue a la mirada y el brazo DERECHO que sube la linterna cuando está equipada
/// (ronda 5: como en la hoja y como la mano de primera persona).
/// Quieto (ronda 5) pasa el peso de un pie al otro y la cabeza mira un poco alrededor: de pie
/// frente al espejo ya no es un maniquí.
///
/// Los giros se hacen en ejes del mundo tomados del cuerpo (derecha = transform.right): no
/// depende de cómo vengan orientados los huesos en el FBX.
/// </summary>
public class CuerpoJugador : MonoBehaviour
{
    [Header("Paso")]
    [Tooltip("Metros de una zancada completa (los dos pies).")]
    [SerializeField] float zancada = 1.45f;
    [SerializeField] float anguloPierna = 22f;
    [SerializeField] float doblaRodilla = 30f;
    [SerializeField] float anguloBrazo = 14f;
    [Tooltip("Rapidez a la que el paso ya va a tope (la de caminar).")]
    [SerializeField] float rapidezPlena = 3.5f;
    [SerializeField] float reboteVertical = 0.03f;

    [Header("Quieto")]
    [Tooltip("Grados que sube y baja el pecho al respirar.")]
    [SerializeField] float respiracion = 1.6f;
    [SerializeField] float balanceo = 2.0f;
    [Tooltip("Metros que la cadera se va de lado al pasar el peso de un pie al otro.")]
    [SerializeField] float cambioPeso = 0.018f;
    [Tooltip("Grados que la cabeza mira alrededor, sola, cuando uno está quieto.")]
    [SerializeField] float mirarAlrededor = 4f;

    [Header("Agachado")]
    [Tooltip("Cuánto baja la cadera; las rodillas se doblan lo mismo, así los pies no se hunden.")]
    [SerializeField] float bajarAgachado = 0.34f;
    [SerializeField] float inclinarAgachado = 14f;

    [Header("Mirada")]
    [Tooltip("La cámara del jugador: su inclinación mueve cuello y cabeza.")]
    [SerializeField] Transform camara;
    [SerializeField] float mirarMax = 55f;

    [Header("Linterna")]
    [Tooltip("Si está equipada, el brazo derecho se levanta como si la llevara.")]
    [SerializeField] FlashlightController linterna;
    [Tooltip("La linterna que se ve en la mano del cuerpo (en el espejo).")]
    [SerializeField] GameObject linternaEnMano;
    [Tooltip("Cuánto se adelanta el brazo con la linterna (como en la hoja: abajo, al costado).")]
    [SerializeField] float anguloLinterna = 20f;
    [Tooltip("Lo que se dobla el codo. La muñeca compensa brazo + codo: la linterna, que va en " +
             "el puño hacia adelante, sigue apuntando al frente.")]
    [SerializeField] float codoLinterna = 18f;

    Transform _espalda, _pecho, _cuello, _cabeza;
    Transform _claviculaR, _claviculaL, _cadera;
    Transform _brazoR, _brazoL, _antebrazoR, _manoR;
    readonly Pierna _der = new Pierna(), _izq = new Pierna();
    Transform[] _huesos;
    Quaternion[] _reposo;

    PlayerMotor _motor;
    CharacterController _cc;
    Vector3 _base;
    float _fase;
    float _agachado;
    float _linternaArriba;

    class Pierna
    {
        public Transform muslo, rodilla, pie;
        public float l1, l2, largo;     // muslo, pantorrilla y cadera-tobillo en reposo
    }

    void Awake()
    {
        _motor = GetComponentInParent<PlayerMotor>();
        _cc = GetComponentInParent<CharacterController>();
        _base = transform.localPosition;
        if (linterna == null && _motor != null)
            linterna = _motor.GetComponentInChildren<FlashlightController>(true);
        if (camara == null && _motor != null)
        {
            var c = _motor.GetComponentInChildren<Camera>(true);
            if (c != null) camara = c.transform;
        }

        var todos = GetComponentsInChildren<Transform>(true);
        _espalda = Hueso(todos, "Espalda");
        _pecho = Hueso(todos, "Pecho");
        _cuello = Hueso(todos, "Cuello");
        _cabeza = Hueso(todos, "Cabeza");
        _claviculaR = Hueso(todos, "Clavicula.R");
        _claviculaL = Hueso(todos, "Clavicula.L");
        _cadera = Hueso(todos, "Cadera");
        _brazoR = Hueso(todos, "Brazo.R");
        _brazoL = Hueso(todos, "Brazo.L");
        _antebrazoR = Hueso(todos, "Antebrazo.R");
        _manoR = Hueso(todos, "Mano.R");
        ArmarPierna(_der, todos, "R");
        ArmarPierna(_izq, todos, "L");

        var lista = new System.Collections.Generic.List<Transform>();
        foreach (var t in new[] { _espalda, _pecho, _cuello, _cabeza, _claviculaR, _claviculaL, _cadera,
                                  _brazoR, _brazoL, _antebrazoR, _manoR,
                                  _der.muslo, _der.rodilla, _der.pie, _izq.muslo, _izq.rodilla, _izq.pie })
            if (t != null) lista.Add(t);
        _huesos = lista.ToArray();
        _reposo = new Quaternion[_huesos.Length];
        for (int i = 0; i < _huesos.Length; i++)
            _reposo[i] = _huesos[i].localRotation;
    }

    static Transform Hueso(Transform[] todos, string nombre)
    {
        foreach (var t in todos)
            if (t.name == nombre) return t;
        return null;
    }

    static void ArmarPierna(Pierna p, Transform[] todos, string lado)
    {
        p.muslo = Hueso(todos, "Muslo." + lado);
        p.rodilla = Hueso(todos, "Pierna." + lado);
        p.pie = Hueso(todos, "Pie." + lado);
        if (p.muslo == null || p.rodilla == null || p.pie == null) return;
        p.l1 = Vector3.Distance(p.muslo.position, p.rodilla.position);
        p.l2 = Vector3.Distance(p.rodilla.position, p.pie.position);
        p.largo = Vector3.Distance(p.muslo.position, p.pie.position);
    }

    void LateUpdate()
    {
        if (_huesos == null) return;
        // sin Animator: cada cuadro se parte de la pose de reposo
        for (int i = 0; i < _huesos.Length; i++)
            _huesos[i].localRotation = _reposo[i];

        float dt = Time.deltaTime;
        Vector3 v = _cc != null ? _cc.velocity : Vector3.zero;
        v.y = 0f;
        float rapidez = v.magnitude;
        float k = Mathf.Clamp01(rapidez / Mathf.Max(0.1f, rapidezPlena));

        // la fase avanza con lo que se recorre, no con el tiempo: al frenar, el paso frena
        _fase += rapidez / Mathf.Max(0.2f, zancada) * Mathf.PI * 2f * dt;
        float s = Mathf.Sin(_fase), c = Mathf.Cos(_fase);
        float t = Time.time;

        bool agachado = _motor != null && _motor.IsCrouching;
        _agachado = Mathf.MoveTowards(_agachado, agachado ? 1f : 0f, dt * 4f);
        bool conLinterna = linterna != null && linterna.Equipped;
        _linternaArriba = Mathf.MoveTowards(_linternaArriba, conLinterna ? 1f : 0f, dt * 3f);
        if (linternaEnMano != null && linternaEnMano.activeSelf != conLinterna)
            linternaEnMano.SetActive(conLinterna);

        // cadera: rebote del paso y lo que baja agachado
        float baja = bajarAgachado * _agachado;
        transform.localPosition = _base + Vector3.up * (reboteVertical * k * Mathf.Abs(c) - baja);

        Vector3 der = transform.right;          // eje de los giros "adelante/atrás"
        // (girar sobre la derecha con ángulo positivo lleva hacia ATRÁS lo que cuelga)

        // espalda y pecho: se inclina al agacharse; el pecho respira quieto y los hombros suben
        // con cada respiración
        float aliento = Mathf.Sin(t * 1.35f) * (1f - k);
        Girar(_espalda, der, inclinarAgachado * _agachado);
        Girar(_pecho, der, -respiracion * aliento);
        Vector3 frente = transform.forward;       // girar sobre él con ángulo positivo lleva la derecha hacia arriba
        Girar(_claviculaR, frente, 0.9f * aliento);
        Girar(_claviculaL, frente, -0.9f * aliento);

        // quieto: el peso pasa de un pie al otro, despacio. La cadera se va de lado, las piernas
        // se ladean para que los pies no se muevan, la espalda compensa y la cabeza queda
        // derecha (sin esto, de pie en el espejo parecía un maniquí)
        float quieto = (1f - k) * (1f - _agachado);
        float dx = cambioPeso * quieto * Mathf.Sin(t * 0.5f + 0.7f * Mathf.Sin(t * 0.21f));
        transform.localPosition += Vector3.right * dx;
        float ladeo = Mathf.Asin(Mathf.Clamp(dx / 0.86f, -0.2f, 0.2f)) * Mathf.Rad2Deg;
        float compensa = Mathf.Atan2(dx, 0.5f) * Mathf.Rad2Deg;
        Girar(_espalda, frente, compensa);
        Girar(_cuello, frente, -compensa * 0.8f);

        // piernas: el muslo va y viene, la rodilla se dobla al llevarla adelante; agachado,
        // las dos rodillas se doblan lo que baja la cadera
        Paso(_der, der, anguloPierna * k * s, doblaRodilla * k * Mathf.Max(0f, -c), baja);
        Paso(_izq, der, -anguloPierna * k * s, doblaRodilla * k * Mathf.Max(0f, c), baja);
        Girar(_der.muslo, frente, -ladeo);
        Girar(_der.pie, frente, ladeo);
        Girar(_izq.muslo, frente, -ladeo);
        Girar(_izq.pie, frente, ladeo);

        // brazos: al contrario de las piernas; quietos, se mecen despacio
        float mecerse = balanceo * (1f - k) * Mathf.Sin(t * 1.1f);
        Girar(_brazoR, der, (-anguloBrazo * k * s + mecerse) * (1f - 0.7f * _linternaArriba)
                            - anguloLinterna * _linternaArriba);
        Girar(_brazoL, der, anguloBrazo * k * s - mecerse);
        Girar(_antebrazoR, der, -codoLinterna * _linternaArriba);
        Girar(_manoR, der, (anguloLinterna + codoLinterna) * _linternaArriba);

        // cabeza: sigue la inclinación de la cámara (mirar arriba / abajo)
        if (camara != null)
        {
            float cabeceo = Mathf.Clamp(Mathf.DeltaAngle(0f, camara.localEulerAngles.x), -mirarMax, mirarMax);
            Girar(_cuello, der, cabeceo * 0.35f);
            Girar(_cabeza, der, cabeceo * 0.65f);
        }
        // y quieto, la cabeza mira un poco alrededor, sola
        float mira = (Mathf.PerlinNoise(t * 0.12f, 5.1f) - 0.5f) * 2f * mirarAlrededor * quieto;
        Girar(_cuello, transform.up, mira * 0.4f);
        Girar(_cabeza, transform.up, mira * 0.6f);
    }

    void Paso(Pierna p, Vector3 der, float angulo, float rodilla, float baja)
    {
        if (p.muslo == null) return;
        // agachado: con el largo que queda entre cadera y tobillo, los ángulos del triángulo
        // muslo-pantorrilla (ley de cosenos) dicen cuánto sube el muslo y se dobla la rodilla
        float adelante = 0f, dobla = 0f;
        if (baja > 0.001f && p.l1 > 0f && p.l2 > 0f)
        {
            float d = Mathf.Clamp(p.largo - baja, Mathf.Abs(p.l1 - p.l2) + 0.02f, p.l1 + p.l2 - 0.001f);
            float cadera0 = Angulo(p.l1, p.largo, p.l2), cadera1 = Angulo(p.l1, d, p.l2);
            float rodilla0 = Angulo(p.l1, p.l2, p.largo), rodilla1 = Angulo(p.l1, p.l2, d);
            adelante = cadera1 - cadera0;
            dobla = rodilla0 - rodilla1;
        }
        Girar(p.muslo, der, angulo - adelante);
        Girar(p.rodilla, der, rodilla + dobla);
        // el pie queda plano: deshace lo que giraron muslo y rodilla
        Girar(p.pie, der, -(angulo - adelante) - (rodilla + dobla));
    }

    /// <summary>Ángulo (grados) opuesto al lado c en un triángulo de lados a, b, c.</summary>
    static float Angulo(float a, float b, float c)
    {
        float cos = (a * a + b * b - c * c) / (2f * a * b);
        return Mathf.Acos(Mathf.Clamp(cos, -1f, 1f)) * Mathf.Rad2Deg;
    }

    static void Girar(Transform t, Vector3 eje, float grados)
    {
        if (t != null && grados != 0f)
            t.rotation = Quaternion.AngleAxis(grados, eje) * t.rotation;
    }
}
