using UnityEngine;

/// <summary>El Vigilante avanza hacia la placa mientras el jugador lo mantiene a la vista.</summary>
public sealed class VigilanteMirada : MonoBehaviour
{
    [SerializeField] Transform placa;
    [SerializeField] GameObject reja;
    [SerializeField] Renderer indicador;
    [SerializeField] Material luzActiva;
    [SerializeField] Transform salida;
    [SerializeField] Transform figura;
    [SerializeField] float velocidad = 1.8f;

    public bool EnLaPlaca { get; private set; }
    public Vector3 PosicionPlaca => placa.position;
    public Vector3 PosicionSalida => salida.position;
    bool _atrapado;
    float _paso;

    public void Configurar(Transform destino, GameObject bloqueo, Renderer luz, Material material,
        Transform puerta, Transform visual)
    {
        placa = destino;
        reja = bloqueo;
        indicador = luz;
        luzActiva = material;
        salida = puerta;
        figura = visual;
    }

    void LateUpdate()
    {
        if (EnLaPlaca || _atrapado || Time.deltaTime <= 0f || Prologo.Abierto ||
            MapaNivel.Abierto || InventarioUI.IsOpen)
            return;

        Camera camara = Camera.main;
        if (camara == null)
            return;

        Vector3 torso = transform.position + Vector3.up * 1.35f;
        Vector3 pantalla = camara.WorldToViewportPoint(torso);
        if (pantalla.z <= 0f || Mathf.Abs(pantalla.x - 0.5f) > 0.19f ||
            Mathf.Abs(pantalla.y - 0.5f) > 0.23f ||
            Physics.Linecast(camara.transform.position, torso, out _, ~0, QueryTriggerInteraction.Ignore))
            return;

        Vector3 destino = new Vector3(placa.position.x, transform.position.y, placa.position.z);
        transform.position = Vector3.MoveTowards(transform.position, destino, velocidad * Time.deltaTime);
        if (figura != null)
        {
            _paso += 8f * Time.deltaTime;
            figura.localPosition = Vector3.up * (0.045f * Mathf.Abs(Mathf.Sin(_paso)));
            figura.localRotation = Quaternion.Euler(0, 0, 3f * Mathf.Sin(_paso));
        }

        Vector3 alJugador = camara.transform.position - transform.position;
        alJugador.y = 0f;
        if (alJugador.sqrMagnitude < 1.05f * 1.05f)
        {
            _atrapado = true;
            GameOverDirector.TriggerGameOver("El Vigilante te alcanzó. Atráelo desde el andén lateral.");
            return;
        }

        if (transform.position != destino)
            return;

        RestaurarPlaca();
        SonidosJuego.Confirmar();
    }

    public void RestaurarPlaca()
    {
        Vector3 destino = placa.position;
        destino.y = transform.position.y;
        transform.position = destino;
        if (figura != null)
            figura.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        EnLaPlaca = true;
        indicador.sharedMaterial = luzActiva;
        reja.SetActive(false);
    }
}
