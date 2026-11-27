using System.Collections.Generic;
using UnityEngine;

// La cuadrícula se recorta con los colliders reales. La búsqueda sólo expande
// celdas con corriente, incluso si el jugador está detrás de un tabique.
public sealed class CedimOperador : MonoBehaviour
{
    const int Ancho = 43, Alto = 25;
    const float Radio = .49f;
    [SerializeField] Transform busto, brazoIzq, brazoDer, piernaIzq, piernaDer;
    [SerializeField] AudioSource voz;
    [SerializeField] AudioClip[] pasos;
    CedimPrototipo red;
    Transform jugador;
    readonly bool[] libre = new bool[Ancho * Alto];
    readonly int[] anterior = new int[Ancho * Alto];
    readonly Queue<int> cola = new Queue<int>();
    readonly Stack<int> camino = new Stack<int>();
    static readonly Vector2Int[] Vecinos = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
    float buscarEn, fase;
    int marcaPaso;
    bool recalcular, encontroGaleria;
    public void Configurar(Transform torso, Transform bi, Transform bd, Transform pi, Transform pd, AudioSource audio, AudioClip[] golpes)
    {
        busto = torso; brazoIzq = bi; brazoDer = bd; piernaIzq = pi; piernaDer = pd;
        voz = audio; pasos = golpes;
    }
    static Vector3 Punto(int i) => new Vector3(i % Ancho - 21, 0, i / Ancho - 12);
    static int Indice(Vector3 p) => Mathf.Clamp(Mathf.RoundToInt(p.x)+21,0,Ancho-1)
        + Ancho * Mathf.Clamp(Mathf.RoundToInt(p.z)+12,0,Alto-1);
    public void Iniciar(CedimPrototipo controlador, Transform objetivo)
    {
        red = controlador; jugador = objetivo;
        Physics.SyncTransforms();
        for (int i = 0; i < libre.Length; i++)
        {
            Vector3 p = Punto(i);
            libre[i] = CedimPrototipo.CircuitoEn(p) >= 0 &&
                !Physics.CheckCapsule(p+Vector3.up*.57f, p+Vector3.up*2.15f, Radio, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }
    }
    public void Recalcular() { camino.Clear(); recalcular = true; }
    void Buscar()
    {
        camino.Clear(); cola.Clear();
        System.Array.Fill(anterior, -1);
        int inicio = Indice(transform.position), mejor = inicio;
        Vector3 meta = jugador.position;
        float cerca = (Punto(inicio)-meta).sqrMagnitude;
        anterior[inicio] = inicio;
        cola.Enqueue(inicio);
        while (cola.Count > 0)
        {
            int i = cola.Dequeue();
            Vector3 p = Punto(i);
            float d = (p-meta).sqrMagnitude;
            if (d < cerca) { mejor = i; cerca = d; }
            if (i == Indice(meta)) break;
            foreach (var v in Vecinos)
            {
                int x = i % Ancho + v.x, z = i / Ancho + v.y;
                if (x < 0 || x >= Ancho || z < 0 || z >= Alto) continue;
                int n = x + z * Ancho;
                if (anterior[n] >= 0 || !libre[n] || !red.Energizado(Punto(n))) continue;
                anterior[n] = i;
                cola.Enqueue(n);
            }
        }
        for (int n = mejor; n != inicio; n = anterior[n]) camino.Push(n);
        buscarEn = Time.time + .65f;
        recalcular = false;
    }
    void Update()
    {
        if (!jugador || Time.deltaTime <= 0 || !red.Energizado(transform.position)) return;
        if (!encontroGaleria)
        {
            encontroGaleria = Mathf.Abs(jugador.position.z) < 4.2f;
            if (!encontroGaleria) return;
        }
        Vector3 objetivo = jugador.position; objetivo.y = 0;
        if ((objetivo-transform.position).sqrMagnitude < 1.05f && red.Energizado(objetivo) &&
            (!Physics.Linecast(transform.position+Vector3.up, objetivo+Vector3.up, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(jugador)))
        {
            GameOverDirector.TriggerGameOver("El Operador te encontró en un tramo con corriente.");
            return;
        }
        if (recalcular || Time.time >= buscarEn && (camino.Count == 0 || Vector3.Distance(transform.position,Punto(Indice(transform.position))) < .18f)) Buscar();
        if (camino.Count == 0) return;
        Vector3 destino = Punto(camino.Peek());
        if (!red.Energizado(destino)) { Recalcular(); return; }
        Vector3 rumbo = destino - transform.position;
        if (rumbo.sqrMagnitude < .005f) { camino.Pop(); return; }
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(rumbo), 195 * Time.deltaTime);
        float avance = Mathf.Min(rumbo.magnitude, 2.8f * Time.deltaTime);
        transform.position += rumbo.normalized * avance;
        fase += avance * 3.6f;
        float onda = Mathf.Sin(fase);
        busto.localRotation = Quaternion.Euler(4, 4*onda, -3+2*Mathf.Cos(fase));
        piernaIzq.localRotation = Quaternion.Euler(16*onda,0,-2);
        piernaDer.localRotation = Quaternion.Euler(-16*onda,0,3);
        brazoIzq.localRotation = Quaternion.Euler(-10*onda-9,0,-5);
        brazoDer.localRotation = Quaternion.Euler(13*onda+4,0,7);
        int pulso = Mathf.FloorToInt(fase / Mathf.PI);
        if (pulso != marcaPaso)
        {
            marcaPaso = pulso;
            voz.pitch = pulso % 2 == 0 ? .72f : .93f;
            voz.PlayOneShot(pasos[pulso % pasos.Length], .58f);
        }
    }
}