using System.Text;
using UnityEngine;

/// <summary>
/// El tablero de evacuación de la explanada (2026-11-28): un letrero en el andador que dice qué
/// edificios ya se evacuaron, cuáles están abiertos, cuáles cerrados y por qué, y el estado del
/// portón. Con E lo lee en voz alta (en la franja de avisos). Lo arma
/// <c>Tools → TurnoNocturno → Campaña → 1</c> (<c>Dev_Explanada</c>); el texto lo escribe en el juego.
/// El texto es un TextMesh (sin luz: se lee a oscuras).
/// </summary>
public class TableroEvacuacion : MonoBehaviour, IInteractable
{
    [SerializeField] TextMesh texto;

    ElectricalPanel _gabinete;
    ExitGate _porton;
    float _siguiente;

    public void Configurar(TextMesh t) => texto = t;

    void Start()
    {
        _gabinete = FindAnyObjectByType<ElectricalPanel>();
        _porton = FindAnyObjectByType<ExitGate>();
        Font fuente = TemaUI.FuenteFuerte;
        if (texto != null && fuente != null)
        {
            texto.font = fuente;
            TextoMundo.Aplicar(texto);      // tapado por lo que tenga delante (ver TextoMundo)
        }
        Escribir();
    }

    void Update()
    {
        if (Time.unscaledTime < _siguiente) return;
        _siguiente = Time.unscaledTime + 0.5f;
        Escribir();
    }

    static string Estado(Campana.Edificio e, out string color)
    {
        if (Campana.Terminado(e.id)) { color = "#C8DCFF"; return "EVACUADO"; }
        if (Campana.Abierto(e)) { color = "#5CFF7A"; return "ABIERTO"; }
        color = "#FF5A48";
        return "CERRADO";
    }

    string Porton()
    {
        if (_porton != null && _porton.HasEscaped) return "<color=#C8DCFF>ABIERTO</color>";
        if (_gabinete != null && _gabinete.IsPowered) return "<color=#5CFF7A>CON CORRIENTE: CRÚZALO</color>";
        if (Campana.Todos) return "<color=#FFE36E>LISTO: METE EL FUSIBLE EN EL GABINETE</color>";
        return $"<color=#FF5A48>SIN CORRIENTE ({Campana.Cuantos}/{Campana.Total})</color>";
    }

    void Escribir()
    {
        if (texto == null) return;
        var sb = new StringBuilder();
        // \n a mano: AppendLine en Windows mete \r\n y TextMesh dibuja el \r
        sb.Append("<color=#FFE36E>TABLERO DE EVACUACIÓN</color>\n");
        sb.Append("<color=#9E978A>UTEZ · TURNO NOCTURNO</color>\n\n");
        foreach (Campana.Edificio e in Campana.Edificios)
        {
            string estado = Estado(e, out string color);
            sb.Append(e.nombre.ToUpperInvariant()).Append("   <color=").Append(color).Append('>').Append(estado).Append("</color>\n");
        }
        sb.Append('\n');
        sb.Append("PORTÓN   ").Append(Porton());
        texto.text = sb.ToString();
    }

    public string GetPrompt() => "E — Leer el tablero de evacuación";

    public bool CanInteract(GameObject interactor) => true;

    public void Interact(GameObject interactor)
    {
        SonidosJuego.Clic();
        string aviso;
        if (Campana.Todos)
            aviso = _gabinete != null && _gabinete.IsPowered
                ? $"Los {Campana.Total} edificios evacuados y el portón con corriente: crúzalo."
                : $"Los {Campana.Total} edificios evacuados. Mete el fusible en el gabinete de la esquina noreste.";
        else
        {
            Campana.Edificio sig = Campana.Siguiente();
            aviso = $"Evacuados {Campana.Cuantos} de {Campana.Total}. Faltan: {Campana.Faltantes()}."
                    + (sig != null ? $" Sigue: {sig.nombre} (su puerta tiene la luz verde)." : "");
        }
        GameplayHud hud = FindAnyObjectByType<GameplayHud>();
        if (hud != null) hud.ShowFeedback(aviso, 6f);
    }
}
