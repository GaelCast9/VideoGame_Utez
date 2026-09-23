using UnityEngine;

/// <summary>
/// Oreja de prueba: si un NoiseEvent cae dentro de su radio, loguea en Console.
/// Simula lo que más adelante hará la IA del enemigo.
/// </summary>
public class NoiseListenerDebug : MonoBehaviour
{
    [SerializeField] float hearRadius = 15f;
    [SerializeField] bool drawGizmo = true;
    [SerializeField] bool logToConsole = true;

    void OnEnable()
    {
        NoiseBus.OnNoise += HandleNoise;
    }

    void OnDisable()
    {
        NoiseBus.OnNoise -= HandleNoise;
    }

    void HandleNoise(NoiseEvent noise)
    {
        float distance = Vector3.Distance(transform.position, noise.Position);
        if (distance > hearRadius)
            return;

        // El ruido también tiene su propio alcance; ambos deben "alcanzarse".
        if (distance > noise.Range)
            return;

        if (logToConsole)
        {
            Debug.Log(
                $"[NoiseListenerDebug] Oyó '{noise.Tag}' a {distance:0.0}m (rango ruido {noise.Range:0.0}, oreja {hearRadius:0.0})",
                this);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (!drawGizmo)
            return;

        Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, hearRadius);
    }
}
