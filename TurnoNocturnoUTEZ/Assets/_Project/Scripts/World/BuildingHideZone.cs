using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Zona / edificio con escondites propios.
/// La selección de lockers sellados se hace POR edificio, no global.
/// </summary>
public class BuildingHideZone : MonoBehaviour
{
    [SerializeField] string buildingId = "Edificio";
    [Tooltip("Si está vacío, recoge HideSpot en hijos (incluye inactivos).")]
    [SerializeField] HideSpot[] lockers;

    public string BuildingId => string.IsNullOrEmpty(buildingId) ? name : buildingId;

    public void CollectLockersIfNeeded()
    {
        if (lockers != null && lockers.Length > 0)
            return;

        lockers = GetComponentsInChildren<HideSpot>(true);
    }

    public IReadOnlyList<HideSpot> GetLockers()
    {
        CollectLockersIfNeeded();
        return lockers;
    }
}
