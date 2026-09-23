using UnityEngine;

/// <summary>
/// Proyectil de distractor. Al chocar emite ruido en NoiseBus (la IA lo escuchará).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class DistractorProjectile : MonoBehaviour
{
    [SerializeField] float noiseRange = 14f;
    [SerializeField] string noiseTag = "distractor_impact";
    [Tooltip("Segundos que sigue en escena tras el golpe. 0 = se queda tirado en el piso.")]
    [SerializeField] float lifeAfterImpact = 0.15f;
    [Tooltip("Segundos maximos en escena aunque no choque. 0 = sin limite.")]
    [SerializeField] float maxLifetime = 8f;

    [Header("Rompible (opcional)")]
    [Tooltip("Si se asigna, al primer golpe el objeto se cambia por estas piezas rotas, en el piso.")]
    [SerializeField] GameObject brokenPrefab;
    [Tooltip("0 = los pedazos se quedan en el piso.")]
    [SerializeField] float brokenLifetime = 0f;
    [Tooltip("Cuanto se apartan los pedazos del muro contra el que se rompio (su radio).")]
    [SerializeField] float brokenWallGap = 0.13f;

    [Header("Sonido")]
    [Tooltip("Golpes del material (se elige uno al azar). Los sintetiza 05-arte/audio.")]
    [SerializeField] AudioClip[] impactClips;
    [SerializeField] float impactVolume = 0.9f;

    bool _impacted;

    void Start()
    {
        if (maxLifetime > 0f)
            Destroy(gameObject, maxLifetime);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (_impacted)
            return;

        _impacted = true;
        Vector3 point = transform.position;
        Vector3 away = Vector3.zero;
        if (collision.contactCount > 0)
        {
            ContactPoint contact = collision.GetContact(0);
            point = contact.point;
            away = Vector3.ProjectOnPlane(contact.normal, Vector3.up);
        }

        NoiseBus.Emit(point, noiseRange, noiseTag, gameObject);

        // el volumen va con el golpe: un roce no suena como un estrellon
        float fuerza = Mathf.Clamp01(0.30f + collision.relativeVelocity.magnitude / 9f);
        Sonido.Reproducir(Sonido.Azar(impactClips), point, impactVolume * fuerza);

        Debug.Log($"[DistractorProjectile] Impacto → ruido '{noiseTag}' rango {noiseRange}", this);
        if (brokenPrefab != null)
        {
            // contra un muro, los pedazos se apartan de el (si no, la mitad lo atraviesa)
            Vector3 spot = point + (away.sqrMagnitude > 0.01f ? away.normalized * brokenWallGap : Vector3.zero);
            GameObject pieces = Instantiate(brokenPrefab, FloorBelow(spot),
                                            Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            if (brokenLifetime > 0f)
                Destroy(pieces, brokenLifetime);
            Destroy(gameObject);
            return;
        }

        if (lifeAfterImpact > 0f)
            Destroy(gameObject, lifeAfterImpact);
    }

    /// <summary>El piso debajo del golpe (si choco contra un muro, los pedazos caen abajo).</summary>
    Vector3 FloorBelow(Vector3 point)
    {
        RaycastHit[] hits = Physics.RaycastAll(point + Vector3.up * 0.25f, Vector3.down, 3f,
                                               ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        Vector3 floor = point;
        foreach (RaycastHit h in hits)
        {
            if (h.collider.transform.IsChildOf(transform) || h.distance >= best)
                continue;
            best = h.distance;
            floor = h.point;
        }
        return floor;
    }
}
