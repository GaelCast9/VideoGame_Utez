using UnityEngine;

public sealed class CedimEstacion : MonoBehaviour, IInteractable
{
    public enum Tipo { Aviso, Tablero, Alimentacion, Consola, Salida }
    [SerializeField] CedimPrototipo control;
    [SerializeField] Tipo tipo;
    [SerializeField] int circuito;
    [SerializeField] string accion;
    public Tipo Funcion => tipo;
    public void Configurar(CedimPrototipo nivel, Tipo estacion, string texto, int sector = 0)
    {
        control = nivel;
        tipo = estacion;
        accion = texto;
        circuito = sector;
    }
    public bool CanInteract(GameObject interactor) => true;
    public string GetPrompt()
    {
        if (tipo == Tipo.Tablero) return "E — " + accion + " · " + control.EstadoTablero(circuito);
        if (tipo == Tipo.Alimentacion) return "E — " + accion + " · conecta A → B → C";
        return "E — " + accion;
    }
    public void Interact(GameObject interactor) => control.Usar(tipo, circuito);
}
