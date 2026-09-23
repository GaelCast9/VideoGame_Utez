using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Game Over (Fase 6.3). R reintenta, M / E menú principal.
/// </summary>
public class GameOverDirector : MonoBehaviour
{
    static GameOverDirector _instance;

    [SerializeField] bool isGameOver;
    [SerializeField] string message = "GAME OVER";

    public bool IsGameOver => isGameOver;

    public static void TriggerGameOver(string reason)
    {
        if (_instance == null)
        {
            GameObject go = new GameObject("GameOverDirector");
            _instance = go.AddComponent<GameOverDirector>();
        }

        _instance.Show(reason);
    }

    void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
    }

    public void Show(string reason)
    {
        isGameOver = true;
        message = string.IsNullOrEmpty(reason) ? "GAME OVER" : reason;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (GameManager.Instance != null)
            GameManager.Instance.SetBlockGameplayInput(true);

        PlayerMotor motor = FindAnyObjectByType<PlayerMotor>();
        if (motor != null) motor.enabled = false;
        PlayerLook look = FindAnyObjectByType<PlayerLook>();
        if (look != null) look.enabled = false;
    }

    void Update()
    {
        if (!isGameOver)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.rKey.wasPressedThisFrame)
        {
            Time.timeScale = 1f;
            GameManager.Ensure().RestartCurrentScene();
        }
        else if (keyboard.mKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
        {
            GameManager.Ensure().LoadMainMenu();
        }
    }

    void OnGUI()
    {
        if (!isGameOver)
            return;

        Rect box = new Rect(Screen.width * 0.5f - 180f, Screen.height * 0.4f, 360f, 110f);
        GUI.Box(box, "GAME OVER");
        GUI.Label(new Rect(box.x + 20f, box.y + 30f, 320f, 24f), message);
        GUI.Label(new Rect(box.x + 20f, box.y + 55f, 320f, 24f), "R — Reintentar");
        GUI.Label(new Rect(box.x + 20f, box.y + 75f, 320f, 24f), "E / M — Menú principal");
    }
}
