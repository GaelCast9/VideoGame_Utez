using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Por cada BuildingHideZone elige lockers estáticos sellados (con su propio modelo: verde y con
/// candado; el tinte rojo queda solo si el casillero no trae ese modelo).
/// Regla recomendada: 1 sellado por cada N lockers del edificio (default N=5).
/// </summary>
public class SealedLockerDirector : MonoBehaviour
{
    [Header("Regla por edificio")]
    [Tooltip("1 rojo por cada N lockers del mismo edificio.")]
    [SerializeField] int lockersPerSealed = 5;
    [Tooltip("Si el edificio tiene menos de N, hay chance count/N de 1 sellado.")]
    [SerializeField] bool chanceWhenBelowQuota = true;
    [SerializeField] bool addMarker = true;

    [Header("Debug")]
    [SerializeField] bool logResult = true;

    void Start()
    {
        Apply();
    }

    public void Apply()
    {
        BuildingHideZone[] zones = FindObjectsByType<BuildingHideZone>();

        if (zones.Length == 0)
        {
            Debug.LogWarning("[SealedLockerDirector] No hay BuildingHideZone.", this);
            return;
        }

        int n = Mathf.Max(1, lockersPerSealed);

        for (int z = 0; z < zones.Length; z++)
        {
            BuildingHideZone zone = zones[z];
            zone.CollectLockersIfNeeded();
            IReadOnlyList<HideSpot> spots = zone.GetLockers();
            if (spots == null || spots.Count == 0)
            {
                if (logResult)
                    Debug.Log($"[SealedLockerDirector] '{zone.BuildingId}': 0 lockers.", this);
                continue;
            }

            List<HideSpot> pool = new List<HideSpot>();
            for (int i = 0; i < spots.Count; i++)
            {
                if (spots[i] == null || !spots[i].isActiveAndEnabled)
                    continue;
                pool.Add(spots[i]);
            }

            int sealedCount = ComputeSealedCount(pool.Count, n, chanceWhenBelowQuota);
            if (sealedCount <= 0)
            {
                if (logResult)
                    Debug.Log($"[SealedLockerDirector] '{zone.BuildingId}': {pool.Count} lockers → 0 sellados.", this);
                continue;
            }

            // Shuffle and take first sealedCount
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                HideSpot tmp = pool[i];
                pool[i] = pool[j];
                pool[j] = tmp;
            }

            sealedCount = Mathf.Min(sealedCount, pool.Count);
            List<string> names = new List<string>();
            for (int i = 0; i < sealedCount; i++)
            {
                HideSpot spot = pool[i];
                spot.SetSealedFromEnemy(true);
                // el casillero sellado con modelo propio ya se distingue solo
                if (addMarker && !spot.HasSealedVisual)
                    EnsureMarker(spot.transform);
                names.Add(spot.name);
            }

            string joined = string.Join(", ", names);
            if (logResult)
                Debug.Log($"[SealedLockerDirector] '{zone.BuildingId}': {pool.Count} lockers → sellados [{joined}]", this);
        }
    }

    static int ComputeSealedCount(int lockerCount, int perSealed, bool chanceWhenBelow)
    {
        if (lockerCount <= 0 || perSealed <= 0)
            return 0;

        int guaranteed = lockerCount / perSealed;
        if (guaranteed > 0)
            return guaranteed;

        if (!chanceWhenBelow)
            return 0;

        float p = (float)lockerCount / perSealed;
        return Random.value < p ? 1 : 0;
    }

    static void EnsureMarker(Transform parent)
    {
        Transform existing = parent.Find("SealedMarker");
        if (existing != null)
        {
            existing.gameObject.SetActive(true);
            return;
        }

        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.name = "SealedMarker";
        marker.transform.SetParent(parent, false);
        marker.transform.localPosition = new Vector3(0f, 2.6f, 0f);
        marker.transform.localScale = Vector3.one * 0.45f;

        Collider col = marker.GetComponent<Collider>();
        if (col != null)
            Object.Destroy(col);

        Renderer rend = marker.GetComponent<Renderer>();
        if (rend == null)
            return;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        Color red = new Color(1f, 0.05f, 0.05f, 1f);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", red);
        else
            mat.color = red;
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", red * 2f);
        }
        rend.material = mat;
    }
}
