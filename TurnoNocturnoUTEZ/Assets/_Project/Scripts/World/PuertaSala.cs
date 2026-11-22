using System.Collections;
using UnityEngine;

/// <summary>
/// Puerta de verdad (ronda 10, 2026-09-23). Sustituye al teletransporte de
/// <see cref="AulaDoor"/>: la hoja GIRA sobre su bisagra, el jugador la cruza caminando y la
/// sala del otro lado ya está cargada (la trae <see cref="CargadorSalas"/> cuando te acercas).
///
/// La hoja es la pieza BK_HojaPuerta, con el origen en la bisagra: basta con girar este
/// transform sobre su eje Y. El collider va en la hoja, así que cerrada estorba y abierta no.
/// </summary>
public class PuertaSala : MonoBehaviour, IInteractable
{
    [Header("Identidad")]
    [SerializeField] string nombre = "Aula";
    [Tooltip("Escena que tiene que estar cargada para poder pasar. Vacío = ninguna.")]
    [SerializeField] string escena = "";

    [Header("Giro")]
    [Tooltip("Grados que abre. El signo decide hacia qué lado.")]
    [SerializeField] float angulo = 95f;
    [SerializeField] float duracion = 0.55f;

    [Header("Estado")]
    [SerializeField] bool abierta;
    [Tooltip("Cerrada con llave: no abre (hasta que algo llame a Desbloquear).")]
    [SerializeField] bool conLlave;

    [Header("Ruido")]
    [SerializeField] float rangoAbrir = 6f;

    Quaternion _cerrada, _abierta;
    bool _moviendo;

    public string Nombre => nombre;
    public bool Abierta => abierta;

    /// <summary>La usa la herramienta de editor Dev_SetupAulasUTEZ.</summary>
    public void Configurar(string nombreSala, string escenaSala, float anguloApertura, bool cerradaConLlave)
    {
        nombre = nombreSala;
        escena = escenaSala;
        angulo = anguloApertura;
        conLlave = cerradaConLlave;
        abierta = false;
    }

    public void Desbloquear() => conLlave = false;

    void Awake()
    {
        _cerrada = transform.localRotation;
        _abierta = _cerrada * Quaternion.Euler(0f, angulo, 0f);
        transform.localRotation = abierta ? _abierta : _cerrada;
    }

    public bool CanInteract(GameObject interactor) => !_moviendo;

    public string GetPrompt()
    {
        if (conLlave) return $"E — {nombre} (cerrada)";
        return abierta ? "E — Cerrar la puerta" : $"E — Abrir ({nombre})";
    }

    public void Interact(GameObject interactor)
    {
        if (_moviendo) return;
        if (conLlave)
        {
            NoiseBus.Emit(transform.position, 3f, "door_locked_rattle", gameObject);
            return;
        }
        StartCoroutine(Girar(!abierta, true));
    }

    /// <summary>Abierta y quieta: el monstruo puede pasar.</summary>
    public bool AbiertaDelTodo => abierta && !_moviendo;

    /// <summary>
    /// El monstruo la abre (2026-11-21: el monstruo ya entra a las salas). No pide la sala al
    /// cargador: si el jugador está lejos, la sala no hace falta (el monstruo camina sobre el
    /// NavMesh) y cargarla solo para que se descargue al rato sería trabajo de más. Suena igual.
    /// Devuelve false si está con llave.
    /// </summary>
    public bool AbrirPorMonstruo()
    {
        if (conLlave) return false;
        if (!abierta && !_moviendo) StartCoroutine(Girar(true, false));
        return true;
    }

    IEnumerator Girar(bool abrir, bool pedirSala)
    {
        _moviendo = true;

        // Si detrás hay una sala que todavía no está cargada, se pide y se espera un poco:
        // así nunca se abre a un agujero negro.
        if (abrir && pedirSala && !string.IsNullOrEmpty(escena) && CargadorSalas.Instancia != null)
        {
            float espera = 0f;
            CargadorSalas.Instancia.Pedir(escena);
            while (!CargadorSalas.Instancia.Cargada(escena) && espera < 3f)
            {
                espera += Time.deltaTime;
                yield return null;
            }
        }

        NoiseBus.Emit(transform.position, rangoAbrir, abrir ? "door_open" : "door_close", gameObject);

        Quaternion desde = transform.localRotation;
        Quaternion hasta = abrir ? _abierta : _cerrada;
        float t = 0f;
        while (t < duracion)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duracion));
            transform.localRotation = Quaternion.Slerp(desde, hasta, k);
            yield return null;
        }
        transform.localRotation = hasta;
        abierta = abrir;
        _moviendo = false;
    }
}
