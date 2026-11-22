using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Pruebas del build (2026-11-21): opciones de línea de comandos para el `.exe`. Sin ellas no
/// hace nada.
///
///   TurnoNocturnoUTEZ.exe -nivel Level_02     abre ese nivel directo (salta el menú)
///   TurnoNocturnoUTEZ.exe -salir-en 40        se cierra solo a los 40 s (pruebas automáticas)
///   TurnoNocturnoUTEZ.exe -nivel Level_01 -intro   ese nivel con su introducción (Prologo),
///                                             como al empezar una partida o llegar desde el anterior
///
/// Sirve para probar un nivel sin jugar los anteriores y para revisar el Player.log de cada
/// nivel. El log está en %USERPROFILE%\AppData\LocalLow\&lt;compañía&gt;\&lt;producto&gt;\Player.log.
/// </summary>
public static class ArranqueDirecto
{
    static bool _hecho;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() => _hecho = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Arrancar()
    {
        if (_hecho || Application.isEditor) return;
        _hecho = true;

        string[] args = Environment.GetCommandLineArgs();
        string nivel = Valor(args, "-nivel");
        string salir = Valor(args, "-salir-en");
        bool intro = Array.Exists(args, a => string.Equals(a, "-intro", StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrEmpty(salir) && float.TryParse(salir, out float segundos) && segundos > 0f)
        {
            var go = new GameObject("ArranqueDirecto_Salida");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<SalidaProgramada>().segundos = segundos;
            Debug.Log($"[Arranque] Se cierra solo en {segundos:0} s.");
        }

        if (!string.IsNullOrEmpty(nivel))
        {
            if (Application.CanStreamedLevelBeLoaded(nivel))
            {
                Debug.Log($"[Arranque] -nivel {nivel}: se abre directo{(intro ? ", con su introducción" : "")}.");
                if (intro) Prologo.Pedir(nivel);
                SceneManager.LoadScene(nivel);
            }
            else Debug.LogWarning($"[Arranque] -nivel {nivel}: esa escena no está en el build.");
        }
    }

    static string Valor(string[] args, string clave)
    {
        for (int i = 0; i < args.Length - 1; i++)
            if (string.Equals(args[i], clave, StringComparison.OrdinalIgnoreCase))
                return args[i + 1];
        return null;
    }

    class SalidaProgramada : MonoBehaviour
    {
        public float segundos;

        void Update()
        {
            if (Time.realtimeSinceStartup < segundos) return;
            Debug.Log($"[Arranque] {segundos:0} s: fin de la prueba. FPS ahora: {1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f):0}.");
            Application.Quit();
            enabled = false;
        }
    }
}
