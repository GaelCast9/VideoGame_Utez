using UnityEngine;

public sealed class CedimEstacion : MonoBehaviour, IInteractable
{
    public enum Tipo { Aviso, Tablero, Alimentacion, Consola, Salida }

    [SerializeField] CedimPrototipo control;
    [SerializeField] Tipo tipo;
    [SerializeField] string accion;

    public void Configurar(CedimPrototipo nivel, Tipo estacion, string texto)
    {
        control = nivel;
        tipo = estacion;
        accion = texto;
    }

    public bool CanInteract(GameObject interactor) => true;
    public string GetPrompt() => "E — " + accion;
    public void Interact(GameObject interactor) => control.Usar(tipo);
}

