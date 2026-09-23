using UnityEngine;

/// <summary>
/// OBSOLETO: el spawn random fuera del mapa se reemplazó por SealedLockerDirector
/// + BuildingHideZone (lockers estáticos por edificio).
/// Se deja deshabilitado por compatibilidad.
/// </summary>
[System.Obsolete("Usa SealedLockerDirector + BuildingHideZone.")]
public class RandomJammedLockerSpawner : MonoBehaviour
{
    void Awake()
    {
        Debug.LogWarning("[RandomJammedLockerSpawner] Obsoleto. Usa SealedLockerDirector.", this);
        enabled = false;
    }
}
