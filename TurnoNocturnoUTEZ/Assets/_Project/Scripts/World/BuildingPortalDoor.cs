using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Puerta de acceso a otro edificio o nivel (por ejemplo, del Exterior Level_03 hacia Level_Poolrooms).
/// </summary>
public class BuildingPortalDoor : MonoBehaviour, IInteractable
{
    [Header("Destino")]
    [SerializeField] string portalName = "Complejo Poolrooms";
    [SerializeField] string targetSceneName = "Level_Poolrooms";

    [Header("Acceso")]
    [SerializeField] string requiredItemId = "";
    [SerializeField] string lockedPrompt = "E — Bloqueado";
    [SerializeField] string enterPrompt = "E — Entrar a Poolrooms";
    [SerializeField] string lockedFeedback = "La puerta está cerrada con llave.";
    [SerializeField] ElectricalPanel cerrarSiTieneCorriente;

    [SerializeField] VigilanteMirada controlEvacuacion;

    public void RequerirEvacuacion(VigilanteMirada control)
    {
        controlEvacuacion = control;
        lockedFeedback = lockedPrompt = "Activa el control en el laboratorio de planta alta";
    }

    Inventory _cachedInventory;

    bool HasAccess(GameObject interactor)
    {
        if (controlEvacuacion != null && !controlEvacuacion.PlacaActivada) return false;
        if (cerrarSiTieneCorriente != null && cerrarSiTieneCorriente.IsPowered)
            return false;
        if (string.IsNullOrEmpty(requiredItemId))
            return true;

        Inventory inv = interactor != null ? interactor.GetComponent<Inventory>() : _cachedInventory;
        if (inv == null)
        {
            _cachedInventory = FindAnyObjectByType<Inventory>();
            inv = _cachedInventory;
        }

        return inv != null && inv.HasItemId(requiredItemId);
    }

    public void CerrarAlActivar(ElectricalPanel gabinete, string aviso)
    {
        cerrarSiTieneCorriente = gabinete;
        lockedPrompt = aviso;
        lockedFeedback = aviso;
    }

    public void Configurar(string nombre, string escenaDestino, string itemRequerido, string promptBloqueado, string promptEntrar)
    {
        portalName = nombre;
        targetSceneName = escenaDestino;
        requiredItemId = itemRequerido;
        lockedPrompt = promptBloqueado;
        enterPrompt = promptEntrar;
    }

    public string GetPrompt()
    {
        return HasAccess(null) ? enterPrompt : lockedPrompt;
    }

    public bool CanInteract(GameObject interactor)
    {
        return !string.IsNullOrEmpty(targetSceneName);
    }

    public void Interact(GameObject interactor)
    {
        if (interactor == null || string.IsNullOrEmpty(targetSceneName))
            return;

        if (!HasAccess(interactor))
        {
            NoiseBus.Emit(transform.position, 3f, "door_locked_rattle", gameObject);
            SonidosJuego.Error();
            GameplayHud hud = FindAnyObjectByType<GameplayHud>();
            if (hud != null)
                hud.ShowFeedback(lockedFeedback, 2.6f);
            return;
        }

        Inventory inv = interactor.GetComponent<Inventory>();
        if (inv != null)
            RunProgress.Ensure().RememberFromInventory(inv);

        NoiseBus.Emit(transform.position, 5f, "door_open", gameObject);
        SonidosJuego.Confirmar();
        Prologo.Pedir(targetSceneName);
        SceneManager.LoadScene(targetSceneName);
    }
}
