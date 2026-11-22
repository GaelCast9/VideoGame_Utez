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
    [SerializeField] string completeHint = "Pulsa E o ESPACIO para continuar";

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
        bool continuePressed = kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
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
            SceneManager.LoadScene(nextSceneName);
        }
    }

    void OnGUI()
    {
        if (!_completed)
            return;

        Rect box = new Rect(Screen.width * 0.5f - 220f, Screen.height * 0.36f, 440f, 110f);
        GUI.Box(box, completeTitle);

        string hint = string.IsNullOrEmpty(nextSceneName)
            ? "Pulsa R para reiniciar este nivel"
            : completeHint + "\n(R reinicia este nivel)";

        GUI.Label(new Rect(box.x + 20f, box.y + 40f, 400f, 55f), hint);
    }
}
