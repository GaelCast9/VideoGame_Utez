using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Núcleo de flujo Fase 6: menú ↔ niveles, pausa, salir.
/// </summary>
public class GameManager : MonoBehaviour
{
    public const string MainMenuSceneName = "MainMenu";
    public const string FirstLevelSceneName = "Level_01";

    public static GameManager Instance { get; private set; }

    public bool IsPaused { get; private set; }
    public bool BlockGameplayInput { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Time.timeScale = 1f;
        if (Instance != null)
        {
            Instance.IsPaused = false;
            Instance.BlockGameplayInput = false;
        }

        bool inMenu = scene.name == MainMenuSceneName;
        Cursor.lockState = inMenu ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = inMenu;
    }

    public static GameManager Ensure()
    {
        if (Instance != null)
            return Instance;

        GameObject go = new GameObject("GameManager");
        return go.AddComponent<GameManager>();
    }

    public void NewGame()
    {
        Ensure();
        if (RunProgress.Instance != null)
            RunProgress.Instance.Clear();
        else
            RunProgress.Ensure().Clear();

        IsPaused = false;
        BlockGameplayInput = false;
        Time.timeScale = 1f;
        Prologo.Pedir(FirstLevelSceneName);        // la introducción (2026-11-22)
        SceneManager.LoadScene(FirstLevelSceneName);
    }

    public void ContinueFromCheckpoint()
    {
        Ensure();
        if (!SaveSystem.HasCheckpoint())
        {
            NewGame();
            return;
        }

        IsPaused = false;
        BlockGameplayInput = false;
        Time.timeScale = 1f;
        SaveSystem.LoadCheckpoint();
    }

    public void LoadMainMenu()
    {
        Ensure();
        IsPaused = false;
        BlockGameplayInput = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(MainMenuSceneName);
    }

    public void RestartCurrentScene()
    {
        Ensure();
        IsPaused = false;
        BlockGameplayInput = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void SetPaused(bool paused)
    {
        if (SceneManager.GetActiveScene().name == MainMenuSceneName)
            return;

        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;

        // Evita que PlayerLook / motor coman input en pausa
        PlayerLook look = FindAnyObjectByType<PlayerLook>();
        if (look != null)
            look.enabled = !paused;

        PlayerMotor motor = FindAnyObjectByType<PlayerMotor>();
        if (motor != null)
            motor.enabled = !paused;

        Debug.Log($"[GameManager] Paused={paused} cursor={Cursor.lockState}");
    }

    public void SetBlockGameplayInput(bool block)
    {
        BlockGameplayInput = block;
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
