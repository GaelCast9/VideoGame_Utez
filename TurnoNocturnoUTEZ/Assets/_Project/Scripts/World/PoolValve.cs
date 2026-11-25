using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Válvula hidráulica de drenaje en las Poolrooms (hay 3 repartidas en las alas Oeste, Este y Norte).
/// Al girarlas con E hacen ruido (lo que atrae a la Araña Jefe por el techo/paredes) y al activar
/// las 3 se desbloquea la jaula del fusible y la esclusa de salida al Norte.
/// </summary>
public class PoolValve : MonoBehaviour, IInteractable
{
    public static int ValvesActivated { get; private set; }
    public static int TotalValves { get; private set; }

    public static event Action<PoolValve> OnValveTurned;

    [SerializeField] string valveTitle = "Válvula Oeste";
    [SerializeField] Transform wheel;
    [SerializeField] Light statusLight;
    [SerializeField] float turnDuration = 1.35f;
    [SerializeField] float noiseRadius = 26f;
    [SerializeField] GameObject[] objetosDesbloquearAlCompletar;

    bool _activated;
    bool _turning;

    public bool IsActivated => _activated;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        ValvesActivated = 0;
        TotalValves = 0;
    }

    public void Configurar(string titulo, Transform volante, Light luz, GameObject[] desbloquear = null)
    {
        valveTitle = titulo;
        wheel = volante;
        statusLight = luz;
        if (desbloquear != null)
            objetosDesbloquearAlCompletar = desbloquear;
    }

    void Awake()
    {
        TotalValves = 0;
        ValvesActivated = 0;
    }

    void Start()
    {
        TotalValves++;
        if (wheel == null)
            wheel = transform.Find("Visual/Wheel") ?? transform.Find("Wheel");
        if (statusLight != null)
            statusLight.color = new Color(1f, 0.18f, 0.12f);
    }

    public string GetPrompt()
    {
        if (_activated)
            return $"{valveTitle} — Presión liberada ({ValvesActivated}/{Mathf.Max(3, TotalValves)})";
        if (_turning)
            return "Girando válvula...";
        return $"E — Girar {valveTitle} ({ValvesActivated}/{Mathf.Max(3, TotalValves)})";
    }

    public bool CanInteract(GameObject interactor)
    {
        return !_activated && !_turning;
    }

    public void Interact(GameObject interactor)
    {
        if (_activated || _turning)
            return;

        StartCoroutine(TurnRoutine());
    }

    IEnumerator TurnRoutine()
    {
        _turning = true;

        // Emitir ruido fuerte que la Araña Jefe escucha desde lejos
        NoiseBus.Emit(transform.position, noiseRadius, "door_open", gameObject);

        float elapsed = 0f;
        Quaternion startRot = wheel != null ? wheel.localRotation : Quaternion.identity;
        while (elapsed < turnDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / turnDuration));
            if (wheel != null)
                wheel.localRotation = startRot * Quaternion.Euler(0f, 720f * t, 0f);
            yield return null;
        }

        _turning = false;
        _activated = true;
        ValvesActivated++;

        if (statusLight != null)
        {
            statusLight.color = new Color(0.20f, 1.0f, 0.45f);
            statusLight.intensity = 2.8f;
        }

        SonidosJuego.Confirmar();
        NoiseBus.Emit(transform.position, noiseRadius * 1.2f, "power_restored", gameObject);

        int total = Mathf.Max(3, TotalValves);
        if (ValvesActivated >= total && objetosDesbloquearAlCompletar != null)
        {
            foreach (GameObject go in objetosDesbloquearAlCompletar)
            {
                if (go != null)
                    go.SetActive(false);
            }
        }

        string msg = ValvesActivated >= total
            ? $"¡Válvulas completadas ({ValvesActivated}/{total})! Esclusa Norte y Fusible desbloqueados."
            : $"{valveTitle} activada ({ValvesActivated}/{total}). ¡Cuidado, la araña escuchó la tubería!";

        GameplayHud hud = FindAnyObjectByType<GameplayHud>();
        if (hud != null)
            hud.ShowFeedback(msg, 3.6f);

        ActualizarObjetivosHud(total);
        OnValveTurned?.Invoke(this);
    }

    static void ActualizarObjetivosHud(int total)
    {
        LevelObjectiveHud objHud = FindAnyObjectByType<LevelObjectiveHud>();
        if (objHud == null)
            return;

        if (ValvesActivated >= total)
        {
            objHud.SetLines(
                "Poolrooms UTEZ — ¡Esclusa Abierta!",
                new[]
                {
                    $"1. Válvulas hidráulicas abiertas ({ValvesActivated}/{total}) — COMPLETADO",
                    "2. Ve a la Cámara Norte (al fondo del Santuario) y recoge el Fusible",
                    "3. Cruza la puerta norte para escapar de la Araña"
                });
        }
        else
        {
            objHud.SetLines(
                "Poolrooms UTEZ — El Nido de la Araña",
                new[]
                {
                    $"1. Explora las 3 alas y gira las válvulas en lo seco ({ValvesActivated}/{total})",
                    "2. El agua te protege en el suelo: la Araña solo camina por lo seco, paredes y techo",
                    "3. Abre las 3 válvulas para desbloquear el Fusible y la salida Norte"
                });
        }
    }
}
