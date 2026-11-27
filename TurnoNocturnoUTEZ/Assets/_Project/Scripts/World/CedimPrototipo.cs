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
    }

    [SerializeField] Circuito[] circuitos;
    [SerializeField] CedimOperador operador;
    [SerializeField] Texture2D plano;
    [SerializeField] AudioClip rele;
    // Punto de integración para la orden del portón, independiente de su alimentación.
    [SerializeField] UnityEvent alTransmitir = new UnityEvent();
    public bool OrdenEnviada { get; private set; }
    Transform jugador;
    bool aviso, alimentacion, mapa;
    string mensaje = "Lee el parte en vigilancia";
    float mostrarHasta;
    MaterialPropertyBlock bloque;

    public void Configurar(Circuito[] red, CedimOperador figura, Texture2D mapaEdificio, AudioClip clic)
    {
        circuitos = red;
        operador = figura;
        plano = mapaEdificio;
        rele = clic;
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
        for (int i = 0; i < circuitos.Length; i++)
        {
            var c = circuitos[i];
            if (c.conmutacion <= 0) continue;
            if (Time.time >= c.conmutacion)
            {
                c.activo = !c.activo;
                c.conmutacion = 0;
                operador.Recalcular();
                AudioSource.PlayClipAtPoint(rele, c.pilotos[0].transform.position, .65f);
            }
            Iluminar(i);
        }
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
                c.conmutacion = Time.time + .95f;
                Decir(c.activo ? "Corte en curso. El Operador se detiene donde se apaga la luz." :
                    "Conexión en curso. El Operador podrá seguirte por este tramo.");
                AudioSource.PlayClipAtPoint(rele, jugador.position, .5f);
                break;
            case CedimEstacion.Tipo.Alimentacion:
                alimentacion = true;
                Decir("Línea restablecida. Vuelve a CÓMPUTO 05, junto al baño.");
                SonidosJuego.Confirmar();
                break;
            case CedimEstacion.Tipo.Consola:
                if (!alimentacion) { Decir("Sin alimentación. Rearma el gabinete en CORTE 01."); break; }
                if (!OrdenEnviada)
                {
                    OrdenEnviada = true;
                    // La orden enciende el alumbrado de evacuación una vez. Los
                    // seccionadores vuelven a quedar bajo el control del jugador.
                    foreach (var tramo in circuitos)
                        tramo.conmutacion = tramo.activo ? 0 : Time.time + 3f;
                    AudioSource.PlayClipAtPoint(rele, jugador.position, .65f);
                    alTransmitir.Invoke();
                    SonidosJuego.Confirmar();
                }
                Decir("Orden enviada. Se restablece el alumbrado de evacuación. Sal por el OESTE.");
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