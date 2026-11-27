using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class CedimPrototipo : MonoBehaviour
{
    [Serializable]
    public class Circuito
    {
        public bool activo;
        public Light[] luces;
        public Renderer[] pilotos;
        [NonSerialized] public float conmutacion;
        [NonSerialized] public float respaldoEn;
    }

    [SerializeField] Circuito[] circuitos;
    [SerializeField] CedimOperador operador;
    [SerializeField] Texture2D plano;
    [SerializeField] AudioClip rele;
    [SerializeField] AudioSource interfonoCorte;
    float escuchaHasta;
    // Punto de integración para la orden del portón, independiente de su alimentación.
    [SerializeField] UnityEvent alTransmitir = new UnityEvent();
    public bool OrdenEnviada { get; private set; }
    Transform jugador;
    enum Entrada { Espera, Corte, Reserva, Libre }
    Entrada entrada;
    const int GaleriaEste = 4;
    bool aviso, alimentacion, mapa;
    public float VelocidadOperador => OrdenEnviada ? 3.25f : alimentacion ? 3.0f : 2.55f;
    public bool EncuentroIniciado => entrada != Entrada.Espera;
    string mensaje = "Lee el parte en vigilancia";
    float mostrarHasta;
    MaterialPropertyBlock bloque;

    public void Configurar(Circuito[] red, CedimOperador figura, Texture2D mapaEdificio, AudioClip clic, AudioSource interfono)
    {
        circuitos = red;
        operador = figura;
        plano = mapaEdificio;
        rele = clic;
        interfonoCorte = interfono;
    }
    public static int CircuitoEn(Vector3 p)
    {
        if (p.x < -20.8f || p.x > 20.5f || Mathf.Abs(p.z) > 11.8f || (p.x > 17.8f && p.z < -4.5f)) return -1;
        int sector = p.x < -7 ? 0 : p.x < 7 ? 1 : 2;
        return 2 * sector + (Mathf.Abs(p.z) > 4.5f ? 1 : 0);
    }
    public bool Energizado(Vector3 p)
    {
        int id = CircuitoEn(p);
        return id >= 0 && circuitos[id].activo;
    }
    void Start()
    {
        bloque = new MaterialPropertyBlock();
        jugador = FindAnyObjectByType<PlayerMotor>().transform;
        for (int i = 0; i < circuitos.Length; i++) Iluminar(i);
        operador.Iniciar(this, jugador);
    }
    void Update()
    {
        if (Time.timeScale <= 0) { mapa = false; return; }
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame || Mando.Mapa) mapa = !mapa;
        EnsayarCorte();
        for (int i = 0; i < circuitos.Length; i++)
        {
            var c = circuitos[i];
            if (c.respaldoEn > 0 && Time.time >= c.respaldoEn - 1.35f)
                Programar(i, true, Mathf.Max(.01f, c.respaldoEn - Time.time));
            if (c.conmutacion <= 0) continue;
            if (Time.time >= c.conmutacion)
            {
                c.activo = !c.activo;
                c.conmutacion = 0;
                if (!c.activo && alimentacion) c.respaldoEn = Time.time + (OrdenEnviada ? 6f : 11f);
                operador.Recalcular();
                AudioSource.PlayClipAtPoint(rele, c.pilotos[0].transform.position, .65f);
            }
            Iluminar(i);
        }
    }
    void EnsayarCorte()
    {
        // El umbral de vigilancia queda fuera del área energizada. Desde aquí
        // se ve al Operador avanzar en la galería y detenerse al caer el relé.
        Vector3 p = jugador.position;
        if (entrada == Entrada.Espera && p.z > -9.5f)
        {
            entrada = Entrada.Corte;
            Programar(GaleriaEste, false, 1.35f);
        }
        else if (entrada == Entrada.Corte && !circuitos[GaleriaEste].activo)
        {
            entrada = Entrada.Reserva;
            Decir("Galería C sin corriente. Observa al Operador desde vigilancia.");
        }
        else if (entrada == Entrada.Reserva && (p.x < 16.8f || p.z > -2.55f))
        {
            entrada = Entrada.Libre;
            Programar(GaleriaEste, true, 2.0f);
            Decir("Galería C en reserva. Piloto ámbar: va a volver la corriente.");
        }
    }

    // Las maniobras de campaña fijan un destino explícito. Una orden repetida
    // nunca invierte el estado por accidente ni prolonga el tiempo de respaldo.
    void Programar(int id, bool encender, float avisoPrevio)
    {
        var c = circuitos[id];
        c.respaldoEn = 0;
        c.conmutacion = c.activo == encender ? 0 : Time.time + avisoPrevio;
        Iluminar(id);
        if (c.conmutacion > 0) AudioSource.PlayClipAtPoint(rele, c.pilotos[0].transform.position, .65f);
    }
    void Reconectar(bool evacuacion)
    {
        for (int id = 0; id < circuitos.Length; id++)
            Programar(id, true, evacuacion ? 2.0f : 1.5f + id / 2);
        AudioSource.PlayClipAtPoint(rele, jugador.position, .65f);
    }
    // El interfono del gabinete reproduce los primeros pasos reales tras el rearme.
    public void PasoEnLinea(AudioClip paso, float tono)
    {
        if (Time.time >= escuchaHasta || !interfonoCorte) return;
        interfonoCorte.pitch = tono;
        interfonoCorte.PlayOneShot(paso,.36f);
    }
    public string EstadoTablero(int id)
    {
        var c = circuitos[id];
        if (c.conmutacion > 0) return c.activo ? "corte anunciado" : "reconexión anunciada";
        if (c.respaldoEn > 0) return "reserva en " + Mathf.CeilToInt(c.respaldoEn - Time.time) + " s";
        return c.activo ? "con corriente" : "sin corriente";
    }
    void Iluminar(int i)
    {
        var c = circuitos[i];
        foreach (var luz in c.luces) luz.enabled = c.activo;
        Color tono = c.conmutacion > 0 ? Color.Lerp(Color.black, Color.yellow, Mathf.PingPong(Time.time * 8, 1)) :
            c.activo ? new Color(.24f, 1f, .59f) : new Color(.34f, .10f, .055f);
        bloque.SetColor("_BaseColor", tono);
        bloque.SetColor("_EmissionColor", tono * 1.8f);
        foreach (var piloto in c.pilotos) piloto.SetPropertyBlock(bloque);
    }
    public void Usar(CedimEstacion.Tipo estacion, int circuito)
    {
        switch (estacion)
        {
            case CedimEstacion.Tipo.Aviso:
                aviso = true;
                Decir("Parte de guardia: rearma CORTE 01 al oeste. Transmite desde CÓMPUTO 05.");
                break;
            case CedimEstacion.Tipo.Tablero:
                var c = circuitos[circuito];
                if (c.conmutacion > 0) return;
                if (circuito == GaleriaEste) entrada = Entrada.Libre;
                Programar(circuito, !c.activo, .95f);
                Decir(c.activo ? "Corte en curso. El Operador se detiene donde se apaga la luz." :
                    "Conexión en curso. El Operador podrá seguirte por este tramo.");
                AudioSource.PlayClipAtPoint(rele, jugador.position, .5f);
                break;
            case CedimEstacion.Tipo.Alimentacion:
                if (alimentacion) { Decir("La línea ya tiene respaldo. Transmite en Cómputo 05."); break; }
                alimentacion = true;
                entrada = Entrada.Libre;
                Reconectar(false);
                escuchaHasta = Time.time + 9f;
                Decir("Respaldo A → B → C. Los cortes duran 11 s. Vuelve a Cómputo 05.");
                SonidosJuego.Confirmar();
                break;
            case CedimEstacion.Tipo.Consola:
                if (!alimentacion) { Decir("Sin alimentación. Rearma el gabinete en CORTE 01."); break; }
                if (!OrdenEnviada)
                {
                    OrdenEnviada = true;
                    Reconectar(true);
                    alTransmitir.Invoke();
                    SonidosJuego.Confirmar();
                }
                Decir("Evacuación activa. Los cortes duran 6 s. Salida OESTE al final de la galería.");
                break;
            case CedimEstacion.Tipo.Salida:
                if (OrdenEnviada) SceneManager.LoadScene("Level_03");
                else Decir("Salida bloqueada. Envía la orden desde CÓMPUTO 05.");
                break;
        }
    }
    void Decir(string texto) { mensaje = texto; mostrarHasta = Time.time + 7; }
    void OnGUI()
    {
        if (!jugador || Time.timeScale <= 0 || InventarioUI.IsOpen) return;
        var anterior = GUI.matrix;
        float factor = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        GUI.matrix = Matrix4x4.Scale(Vector3.one * factor);
        float w = Screen.width / factor, h = Screen.height / factor;
        string objetivo = OrdenEnviada ? "Salida oeste" : alimentacion ? "Transmitir en Cómputo 05" : aviso ? "Rearmar Corte 01" : "Leer vigilancia";
        GUI.Box(new Rect((w - 254) / 2, 17, 254, 32), "CEDIM   /   " + objetivo + "     [M]");
        if (mostrarHasta > Time.time) GUI.Box(new Rect((w-630)/2,h-82,630,36), mensaje);
        if (mapa)
        {
            Rect r = new Rect((w-800)/2,(h-520)/2,800,520);
            GUI.DrawTexture(r, plano);
            Vector3 p = jugador.position;
            float x = r.x + (p.x + 25) * 14;
            float y = r.y + (15 - p.z) * 14 + 12;
            GUI.color = Color.yellow;
            GUI.DrawTexture(new Rect(x-4,y-4,8,8), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        GUI.matrix = anterior;
    }
}
