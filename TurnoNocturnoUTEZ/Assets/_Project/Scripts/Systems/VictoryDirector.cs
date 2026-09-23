using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Fase 5.5 / 6.3 — Victoria al escapar.
/// </summary>
public class VictoryDirector : MonoBehaviour
{
    [SerializeField] string title = "¡VICTORIA!";
    [SerializeField] string hint = "Escapaste del campus.\nE / Espacio / M = Menú principal\nR = reiniciar este nivel";

    bool _show;

    public bool IsShowing => _show;

    void Update()
    {
        ExitGate gate = FindAnyObjectByType<ExitGate>();
        if (gate != null && gate.HasEscaped && !_show)
            Show();

        if (!_show)
            return;

        Keyboard kb = Keyboard.current;
        if (kb == null)
            return;

        if (kb.rKey.wasPressedThisFrame)
        {
            Time.timeScale = 1f;
            GameManager.Ensure().RestartCurrentScene();
        }
        else if (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.mKey.wasPressedThisFrame)
        {
            if (RunProgress.Instance != null)
                RunProgress.Instance.Clear();
            GameManager.Ensure().LoadMainMenu();
        }
    }

    public void Show()
    {
        if (_show)
            return;
        _show = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (GameManager.Instance != null)
            GameManager.Instance.SetBlockGameplayInput(true);
        Debug.Log("[VictoryDirector] ¡VICTORIA!", this);
    }

    void OnGUI()
    {
        if (!_show)
            return;

        Rect box = new Rect(Screen.width * 0.5f - 220f, Screen.height * 0.34f, 440f, 130f);
        GUI.Box(box, title);
        GUI.Label(new Rect(box.x + 20f, box.y + 40f, 400f, 70f), hint);
    }
}
