using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class CedimPrototipo : MonoBehaviour
{
    [SerializeField] Light[] pasillo;
    [SerializeField] Light[] taller;
    [SerializeField] Transform operador;
    [SerializeField] Transform[] ruta;
    Transform jugador;
    int tramo;
    bool tallerActivo;
    bool energiaRecuperada;
    bool enviado;
    float cambiarEn;
    string mensaje = "Lee el aviso en vigilancia";

    public void Configurar(Light[] lucesPasillo, Light[] lucesTaller, Transform figura, Transform[] recorrido)
    {
        pasillo = lucesPasillo;
        taller = lucesTaller;
        operador = figura;
        ruta = recorrido;
    }

    void Start()
    {
        jugador = FindAnyObjectByType<PlayerMotor>().transform;
        ActualizarLuces();
    }

    void Update()
    {
        if (cambiarEn > 0 && Time.time >= cambiarEn)
        {
            cambiarEn = 0;
            tallerActivo = !tallerActivo;
            ActualizarLuces();
            SonidosJuego.Confirmar();
        }

        // Los tramos 0 y 2 reciben corriente de circuitos distintos.
        // Los cruces de los extremos comparten un circuito auxiliar.
        if (tramo == 0 && tallerActivo || tramo == 2 && !tallerActivo)
            return;

        Vector3 destino = ruta[(tramo + 1) % ruta.Length].position;
        Vector3 rumbo = destino - operador.position;
        if (rumbo.sqrMagnitude > .001f)
            operador.rotation = Quaternion.LookRotation(rumbo);
        operador.position = Vector3.MoveTowards(operador.position, destino, 2.4f * Time.deltaTime);
        if (operador.position == destino)
            tramo = (tramo + 1) % ruta.Length;

        if (Time.deltaTime > 0 && (jugador.position - operador.position).sqrMagnitude < .75f * .75f)
            GameOverDirector.TriggerGameOver("El Operador te alcanzó. Corta la corriente de su ruta.");
    }

    void ActualizarLuces()
    {
        foreach (Light luz in pasillo) luz.enabled = !tallerActivo;
        foreach (Light luz in taller) luz.enabled = tallerActivo;
    }

    public void Usar(CedimEstacion.Tipo tipo)
    {
        switch (tipo)
        {
            case CedimEstacion.Tipo.Aviso:
                mensaje = "Recupera la alimentación en el taller del fondo. La consola está en el laboratorio.";
                break;
            case CedimEstacion.Tipo.Tablero:
                if (cambiarEn > 0) return;
                cambiarEn = Time.time + 1.1f;
                SonidosJuego.Cambiar();
                break;
            case CedimEstacion.Tipo.Alimentacion:
                if (!tallerActivo || cambiarEn > 0)
                {
                    mensaje = "Energiza los talleres antes de rearmar la alimentación";
                    SonidosJuego.Error();
                    return;
                }
                energiaRecuperada = true;
                mensaje = "Vuelve al laboratorio y transmite la orden";
                SonidosJuego.Confirmar();
                break;
            case CedimEstacion.Tipo.Consola:
                if (!energiaRecuperada)
                {
                    mensaje = "Falta rearmar la alimentación en el taller";
                    SonidosJuego.Error();
                    return;
                }
                enviado = true;
                mensaje = "Orden enviada. Usa la salida de servicio de recepción";
                SonidosJuego.Confirmar();
                break;
            case CedimEstacion.Tipo.Salida:
                if (enviado) SceneManager.LoadScene("Level_03");
                else mensaje = "Envía la orden desde el laboratorio para abrir la salida";
                break;
        }
    }

    void OnGUI()
    {
        const float margen = 24;
        GUI.Box(new Rect(margen, margen, 500, 81), GUIContent.none);
        string circuito = tallerActivo ? "TALLERES" : "PASILLO";
        string siguiente = tallerActivo ? "PASILLO" : "TALLERES";
        GUI.Label(new Rect(36, 36, 480, 23), cambiarEn > 0 ? "Conmutando a " + siguiente : "Energía · " + circuito);
        GUI.Label(new Rect(36, 62, 480, 32), mensaje);
    }
}

