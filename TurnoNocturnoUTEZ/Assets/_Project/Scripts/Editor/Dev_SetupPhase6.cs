#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools/TurnoNocturno/Setup Phase 6 (menus UI save)
/// </summary>
public static class Dev_SetupPhase6
{
    const string ScenesFolder = "Assets/_Project/Scenes";
    const string MainMenuPath = ScenesFolder + "/MainMenu.unity";
    const string L01 = ScenesFolder + "/Level_01.unity";
    const string L02 = ScenesFolder + "/Level_02.unity";
    const string L03 = ScenesFolder + "/Level_03.unity";
    const string Sample = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Tools/TurnoNocturno/Setup Phase 6 (menus UI save)")]
    public static void Setup()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("Sal de Play Mode primero.");
            return;
        }

        if (!AssetDatabase.IsValidFolder(ScenesFolder))
            AssetDatabase.CreateFolder("Assets/_Project", "Scenes");

        CreateMainMenu();
        PatchLevel(L01, true);
        PatchLevel(L02, true);
        PatchLevel(L03, true);
        PatchLevel(Sample, false);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MainMenuPath, true),
            new EditorBuildSettingsScene(L01, true),
            new EditorBuildSettingsScene(L02, true),
            new EditorBuildSettingsScene(L03, true),
            new EditorBuildSettingsScene(Sample, true)
        };

        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
        Debug.Log("[Phase6] Listo. Abre MainMenu → Play. Nueva partida → Level_01. ESC pausa.");
    }

    static void CreateMainMenu()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Luz / cámara ya vienen en DefaultGameObjects
        Camera cam = Object.FindAnyObjectByType<Camera>();
        if (cam != null)
        {
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.08f);
            cam.clearFlags = CameraClearFlags.SolidColor;
        }

        GameObject gm = new GameObject("GameManager");
        gm.AddComponent<GameManager>();

        GameObject menu = new GameObject("MainMenu");
        menu.AddComponent<MainMenuController>();

        // Atmósfera mínima
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "MenuFloor";
        floor.transform.position = new Vector3(0f, -1.2f, 0f);
        floor.transform.localScale = new Vector3(2f, 1f, 2f);

        EditorSceneManager.SaveScene(scene, MainMenuPath);
    }

    static void PatchLevel(string path, bool addCheckpoint)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
        {
            Debug.LogWarning($"[Phase6] Escena no encontrada: {path}");
            return;
        }

        Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        EnsureComponentOnNew("PauseMenu", typeof(PauseMenuController));
        EnsureComponentOnNew("GameplayHud", typeof(GameplayHud));

        if (addCheckpoint)
            EnsureCheckpoint();

        // Asegurar GameOverDirector presente
        if (Object.FindAnyObjectByType<GameOverDirector>() == null)
            EnsureComponentOnNew("GameOverDirector", typeof(GameOverDirector));

        EditorSceneManager.SaveScene(s);
    }

    static void EnsureComponentOnNew(string name, System.Type type)
    {
        Object existing = Object.FindAnyObjectByType(type);
        if (existing != null)
            return;

        GameObject go = GameObject.Find(name);
        if (go == null)
            go = new GameObject(name);
        if (go.GetComponent(type) == null)
            go.AddComponent(type);
    }

    static void EnsureCheckpoint()
    {
        GameObject go = GameObject.Find("Checkpoint_PC");
        if (go == null)
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Checkpoint_PC";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.2f, 1.4f, 1.2f);
        }

        string sceneName = SceneManager.GetActiveScene().name;
        // L01: lab (aula apagada). L02/L03: aula.
        if (sceneName == "Level_01")
            go.transform.position = new Vector3(-6.8f, 0.7f, 5.0f);
        else
            go.transform.position = new Vector3(7.2f, 0.7f, 5.2f);

        go.transform.localScale = new Vector3(0.7f, 1.1f, 0.55f);
        go.SetActive(true);

        if (go.GetComponent<CheckpointTerminal>() == null)
            go.AddComponent<CheckpointTerminal>();
    }
}
#endif
