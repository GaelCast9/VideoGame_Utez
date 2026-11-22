using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Nivel 2 — Apagón (2026-11-21). Es el mismo edificio que el nivel 1, pero se fue la luz:
///   · las lámparas de terror pasan a "Muriendo" (casi siempre apagadas, con chispazos de vez en
///     cuando); una de cada <see cref="vivas"/> sigue parpadeando,
///   · las luces normales (si el proyecto está en el tema normal) se apagan,
///   · se encienden luces de emergencia rojas, que laten despacio, en pasillos, vestíbulo y ala
///     de Soporte. Con la niebla volumétrica hacen halos rojos.
/// La luna (por las ventanas), la linterna y la luz de la grabadora se quedan como están.
/// Las salas se cargan al acercarse: cada escena que llega se apaga al entrar (sceneLoaded).
/// Lo pone Dev_Nivel2Apagon en Level_02.
/// </summary>
public class Apagon : MonoBehaviour
{
    [Tooltip("Dónde van las luces de emergencia (mundo).")]
    [SerializeField] Vector3[] emergencias = new Vector3[0];
    [SerializeField] Color colorEmergencia = new(1f, 0.13f, 0.08f);
    [SerializeField] float intensidad = 0.9f;
    [SerializeField] float rango = 7f;
    [Tooltip("Fracción de lámparas de terror que siguen parpadeando (el resto, muriendo).")]
    [Range(0f, 1f)] [SerializeField] float vivas = 0.15f;

    readonly List<Light> _emergencia = new();
    readonly HashSet<Light> _hechas = new();

    void OnEnable() => SceneManager.sceneLoaded += AlCargar;
    void OnDisable() => SceneManager.sceneLoaded -= AlCargar;

    void Start()
    {
        CrearEmergencias();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene s = SceneManager.GetSceneAt(i);
            if (s.isLoaded) Apagar(s);
        }
    }

    void AlCargar(Scene escena, LoadSceneMode modo) => Apagar(escena);

    void CrearEmergencias()
    {
        for (int i = 0; i < emergencias.Length; i++)
        {
            var go = new GameObject($"Emergencia_{i:00}");
            go.transform.SetParent(transform, false);
            go.transform.position = emergencias[i];
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = colorEmergencia;
            l.intensity = intensidad;
            l.range = rango;
            l.shadows = LightShadows.None;
            _emergencia.Add(l);
        }
    }

    void Apagar(Scene escena)
    {
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            foreach (Light l in raiz.GetComponentsInChildren<Light>(true))
            {
                if (l == null || _hechas.Contains(l) || _emergencia.Contains(l)) continue;
                if (l.type == LightType.Directional || l.type == LightType.Spot) continue;   // linterna, luna
                if (l.name.StartsWith("Moon") || l.name == "LuzCalida") continue;
                if (l.GetComponentInParent<PlayerMotor>() != null) continue;
                _hechas.Add(l);

                LamparaTerror lt = l.GetComponent<LamparaTerror>();
                if (lt != null)
                {
                    // misma lámpara, misma suerte cada vez que se carga su sala
                    lt.modo = Azar(l.transform.position) < vivas ? LamparaTerror.Modo.Parpadea : LamparaTerror.Modo.Muriendo;
                }
                else
                {
                    l.enabled = false;
                }
            }
        }
    }

    static float Azar(Vector3 p)
    {
        float h = Mathf.Sin(p.x * 12.9898f + p.y * 4.1414f + p.z * 78.233f) * 43758.5453f;
        return h - Mathf.Floor(h);
    }

    void Update()
    {
        // laten despacio, cada una a su ritmo
        float t = Time.time;
        for (int i = 0; i < _emergencia.Count; i++)
        {
            Light l = _emergencia[i];
            if (l == null) continue;
            l.intensity = intensidad * (0.72f + 0.28f * Mathf.Sin(t * 1.4f + i * 1.7f));
        }
    }
}
