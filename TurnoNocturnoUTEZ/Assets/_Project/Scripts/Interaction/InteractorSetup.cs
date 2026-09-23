using UnityEngine;

/// <summary>
/// Enlaza Interactor a la cámara del jugador al iniciar (junto a PlayerSetup).
/// </summary>
[DefaultExecutionOrder(-90)]
public class InteractorSetup : MonoBehaviour
{
    [SerializeField] Interactor interactor;
    [SerializeField] Transform rayOrigin;

    void Awake()
    {
        if (interactor == null)
            interactor = GetComponent<Interactor>();

        if (rayOrigin == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null)
                rayOrigin = cam.transform;
        }

        if (interactor != null && rayOrigin != null)
            interactor.SetRayOrigin(rayOrigin);
    }
}
