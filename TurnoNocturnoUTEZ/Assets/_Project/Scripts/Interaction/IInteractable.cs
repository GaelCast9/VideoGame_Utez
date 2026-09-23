using UnityEngine;

/// <summary>
/// Contrato para cualquier cosa con la que el jugador pueda usar la tecla E.
/// Puertas, pickups, lockers, paneles, etc. implementan esta interfaz.
/// </summary>
public interface IInteractable
{
    /// <summary>Texto tipo "E — Abrir puerta".</summary>
    string GetPrompt();

    /// <summary>Si en este momento se puede interactuar.</summary>
    bool CanInteract(GameObject interactor);

    /// <summary>Acción al pulsar E.</summary>
    void Interact(GameObject interactor);
}
