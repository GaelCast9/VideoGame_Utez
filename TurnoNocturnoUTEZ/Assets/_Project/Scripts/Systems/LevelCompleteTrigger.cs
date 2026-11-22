using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Completa el nivel. Si nextSceneName tiene valor, pasa al siguiente (Fase 5.4).
/// </summary>
[RequireComponent(typeof(Collider))]
public class LevelCompleteTrigger : MonoBehaviour
{
    [Header("Requisito")]
    [SerializeField] string requiredItemId = "key_aula";
    [SerializeField] string blockedMessage = "Te falta un objetivo para avanzar.";

    [Header("Mensaje")]
    [SerializeField] string completeTitle = "NIVEL COMPLETO";

    [Header("Flujo 5.4")]
    [Tooltip("Vacío = no carga otra escena (solo reinicio con R).")]
    [SerializeField] string nextSceneName = "Level_02";
    [SerializeField] float autoContinueSeconds = 2.5f;

    bool _completed;
    float _continueAt;
    GameObject _player;

    public bool IsCompleted => _completed;

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (_completed)
            return;

        PlayerMotor motor = other.GetComponentInParent<PlayerMotor>();
        if (motor == null)
            return;

        if (!string.IsNullOrEmpty(requiredItemId))
        {
            Inventory inv = motor.GetComponent<Inventory>();
            bool has = inv != null && inv.HasItemId(requiredItemId);
            if (!has && RunProgress.Instance != null)
                has = false; // el ítem debe estar en inventario de esta escena
            if (!has)
            {
                Debug.Log($"[LevelCompleteTrigger] {blockedMessage}", this);
                // (2026-11-21) antes solo iba a la consola: el jugador llegaba a la salida y no
                // pasaba nada. Ahora lo ve en pantalla.
                GameplayHud hud = FindAnyObjectByType<GameplayHud>();
                if (hud != null) hud.ShowFeedback(blockedMessage, 3.5f);
                return;
            }
        }

        Complete(motor.gameObject);
    }

    void Complete(GameObject player)
    {
        if (_completed)
            return;

        _completed = true;
        _player = player;
        _continueAt = Time.unscaledTime + autoContinueSeconds;
        Debug.Log($"[LevelCompleteTrigger] {completeTitle} → next='{nextSceneName}'", this);

        Inventory inv = player.GetComponent<Inventory>();
        if (inv != null)
            RunProgress.Ensure().RememberFromInventory(inv);

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        PlayerMotor motor = player.GetComponent<PlayerMotor>();
        if (motor != null) motor.enabled = false;
        PlayerLook look = player.GetComponent<PlayerLook>();
        if (look != null) look.enabled = false;
    }

    void Update()
    {
        if (!_completed)
            return;

        Keyboard kb = Keyboard.current;
        bool continuePressed = (kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) || Mando.Aceptar;
        bool restartPressed = kb != null && kb.rKey.wasPressedThisFrame;

        if (restartPressed)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        bool auto = !string.IsNullOrEmpty(nextSceneName) && Time.unscaledTime >= _continueAt;
        if (!string.IsNullOrEmpty(nextSceneName) && (continuePressed || auto))
        {
            Time.timeScale = 1f;
            Prologo.Pedir(nextSceneName);
            SceneManager.LoadScene(nextSceneName);
        }
    }

    // (2026-11-22) tarjeta de capítulo: la pantalla se va a negro y aparece el nombre del nivel
    // que sigue; una raya fina marca cuánto falta para seguir solo
    void OnGUI()
    {
        if (!_completed)
            return;

        TemaUI.Usar();
        float total = Mathf.Max(0.01f, autoContinueSeconds);
        float t = Mathf.Clamp01(1f - (_continueAt - Time.unscaledTime) / total);
        TemaUI.Velo(new Color(0.005f, 0.005f, 0.008f, Mathf.Clamp01(t * 3f) * 0.96f));

        float ancho = TemaUI.Escalar(out float alto);
        float a = Mathf.Clamp01(t * 2.5f - 0.2f);
        Color antes = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, a);

        var encabezado = new GUIStyle(TemaUI.Encabezado) { alignment = TextAnchor.MiddleCenter, fontSize = 18 };
        TemaUI.ConSombra(new Rect(0f, alto * 0.36f, ancho, 28f), completeTitle.ToUpperInvariant(), encabezado);

        bool sigue = !string.IsNullOrEmpty(nextSceneName);
        string siguiente = sigue ? TemaUI.NombreNivel(nextSceneName) : "Fin";
        var titulo = new GUIStyle(TemaUI.Titulo) { fontSize = 64, alignment = TextAnchor.MiddleCenter };
        TemaUI.ConSombra(new Rect(0f, alto * 0.36f + 34f, ancho, 90f), siguiente, titulo);

        // la raya avanza con la cuenta para seguir solo
        float raya = 420f;
        TemaUI.Raya(ancho * 0.5f - raya * 0.5f, alto * 0.36f + 134f, raya * (sigue ? t : 1f), a);

        var nota = new GUIStyle(TemaUI.Nota) { alignment = TextAnchor.MiddleCenter };
        // texto fijo: el "completeHint" que traían las escenas se copió de nivel en nivel y nombraba
        // la escena equivocada ("→ Level_02" al salir del nivel 2)
        string hint = sigue ? "E / Espacio: seguir ya   ·   R: repetir este nivel" : "R: repetir este nivel";
        TemaUI.ConSombra(new Rect(0f, alto * 0.36f + 150f, ancho, 26f), hint, nota);

        GUI.color = antes;
        TemaUI.SinEscala();
    }
}
