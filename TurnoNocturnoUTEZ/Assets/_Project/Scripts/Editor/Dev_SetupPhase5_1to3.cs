#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools/TurnoNocturno/Setup Phase 5.1–5.3 (three standalone levels)
/// </summary>
public static class Dev_SetupPhase5_1to3
{
    const string ScenesFolder = "Assets/_Project/Scenes";
    const string SourceScene = "Assets/Scenes/SampleScene.unity";
    const string Level01 = ScenesFolder + "/Level_01.unity";
    const string Level02 = ScenesFolder + "/Level_02.unity";
    const string Level03 = ScenesFolder + "/Level_03.unity";

    [MenuItem("Tools/TurnoNocturno/Setup Phase 5.1-5.3 (Level_01 to 03)")]
    public static void Setup()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[Dev_SetupPhase5_1to3] Sal de Play Mode primero.");
            return;
        }

        if (!AssetDatabase.IsValidFolder("Assets/_Project"))
            AssetDatabase.CreateFolder("Assets", "_Project");
        if (!AssetDatabase.IsValidFolder(ScenesFolder))
            AssetDatabase.CreateFolder("Assets/_Project", "Scenes");

        Duplicate(SourceScene, Level01);
        Duplicate(SourceScene, Level02);
        Duplicate(SourceScene, Level03);

        ConfigureLevel01();
        ConfigureLevel02();
        ConfigureLevel03();

        // Deja SampleScene con todo activo (sandbox post Fase 4)
        RestoreSampleScene();

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(Level01, true),
            new EditorBuildSettingsScene(Level02, true),
            new EditorBuildSettingsScene(Level03, true),
            new EditorBuildSettingsScene(SourceScene, true)
        };

        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(Level01, OpenSceneMode.Single);
        Debug.Log("[Dev_SetupPhase5_1to3] Level_01/02/03 listos. SampleScene restaurado. Abierto Level_01.");
    }

    static void Duplicate(string source, string dest)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(dest) != null)
            AssetDatabase.DeleteAsset(dest);
        if (!AssetDatabase.CopyAsset(source, dest))
            Debug.LogError("No se pudo copiar " + dest);
    }

    static void ConfigureLevel01()
    {
        Scene scene = EditorSceneManager.OpenScene(Level01, OpenSceneMode.Single);

        SetActive("Room_B_Classroom", false);
        SetActive("Door_Hall_to_RoomB_Locked", false);
        SetActive("ElectricalPanel_Substation", false);
        SetActive("ExitGate_Porton", false);
        SetActive("Exit_WinTrigger", false);
        SetActive("Exit_Exterior", false);

        EnsurePickup("Pickup_Key_Aula",
            "Assets/_Project/ScriptableObjects/Items/Item_Key_Aula.asset",
            new Vector3(-5.5f, 0.35f, 4.5f),
            "E — Recoger llave de aula");

        EnsureCompleteTrigger("LevelComplete_L01", "key_aula",
            "Consigue la llave del laboratorio primero.",
            "NIVEL 1 COMPLETO",
            "Fase 5.1 OK — pulsa R para reiniciar. Luego prueba Level_02.");

        EnsureBootstrap("Level_01", LevelBootstrap.StartDifficulty.Easy, true, false,
            "Nivel 1 — Laboratorio",
            new[]
            {
                "1. Explora el laboratorio",
                "2. Consigue la llave",
                "3. Llega al final del pasillo"
            });

        DisableTracker(true);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void ConfigureLevel02()
    {
        Scene scene = EditorSceneManager.OpenScene(Level02, OpenSceneMode.Single);

        SetActive("Room_A_Lab", true);
        SetActive("Room_B_Classroom", true);
        SetActive("Door_Hall_to_RoomB_Locked", true);
        SetActive("ElectricalPanel_Substation", false);
        SetActive("ExitGate_Porton", false);
        SetActive("Exit_WinTrigger", false);
        SetActive("Exit_Exterior", false);

        // Puerta aula abierta para jugar L02 solo
        Door door = FindDoor("Door_Hall_to_RoomB_Locked");
        if (door != null)
            door.SetOpen(true);

        EnsurePickup("Pickup_Fuse",
            "Assets/_Project/ScriptableObjects/Items/Item_Fuse_Industrial.asset",
            new Vector3(5.5f, 0.4f, 4.5f),
            "E — Recoger fusible industrial");

        EnsureCompleteTrigger("LevelComplete_L02", "fuse_industrial",
            "Consigue el fusible en el aula primero.",
            "NIVEL 2 COMPLETO",
            "Fase 5.2 OK — pulsa R para reiniciar. Luego prueba Level_03.");

        EnsureBootstrap("Level_02", LevelBootstrap.StartDifficulty.Medium, true, false,
            "Nivel 2 — Ala de aulas",
            new[]
            {
                "1. Entra al aula",
                "2. Consigue el fusible",
                "3. Llega al final del pasillo"
            });

        DisableTracker(true);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void ConfigureLevel03()
    {
        Scene scene = EditorSceneManager.OpenScene(Level03, OpenSceneMode.Single);

        SetActive("Room_A_Lab", true);
        SetActive("Room_B_Classroom", true);
        SetActive("Door_Hall_to_RoomB_Locked", true);
        SetActive("ElectricalPanel_Substation", true);
        SetActive("ExitGate_Porton", true);
        SetActive("Exit_WinTrigger", true);
        SetActive("Exit_Exterior", true);

        Door door = FindDoor("Door_Hall_to_RoomB_Locked");
        if (door != null)
            door.SetOpen(true);

        // Fusible disponible en aula (nivel standalone)
        EnsurePickup("Pickup_Fuse",
            "Assets/_Project/ScriptableObjects/Items/Item_Fuse_Industrial.asset",
            new Vector3(5.5f, 0.4f, 4.5f),
            "E — Recoger fusible industrial");

        // Sin trigger de "completo intermedio"; victoria = portón
        DestroyByName("LevelComplete_L01");
        DestroyByName("LevelComplete_L02");

        EnsureBootstrap("Level_03", LevelBootstrap.StartDifficulty.Hard, true, true,
            "Nivel 3 — Escape",
            new[]
            {
                "1. Consigue el fusible (aula)",
                "2. Insértalo en el panel",
                "3. Cruza el portón — ¡Victoria!"
            });

        DisableTracker(false);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void RestoreSampleScene()
    {
        Scene scene = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);
        SetActive("Room_A_Lab", true);
        SetActive("Room_B_Classroom", true);
        SetActive("Door_Hall_to_RoomB_Locked", true);
        SetActive("ElectricalPanel_Substation", true);
        SetActive("ExitGate_Porton", true);
        SetActive("Exit_WinTrigger", true);
        SetActive("Exit_Exterior", true);

        DestroyByName("LevelBootstrap");
        DestroyByName("LevelComplete_L01");
        DestroyByName("LevelComplete_L02");

        ObjectiveTracker ot = Object.FindAnyObjectByType<ObjectiveTracker>();
        if (ot != null)
            ot.enabled = true;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void EnsureBootstrap(string levelId, LevelBootstrap.StartDifficulty diff,
        bool hideTracker, bool keepTracker, string title, string[] lines)
    {
        GameObject go = GameObject.Find("LevelBootstrap");
        if (go == null)
            go = new GameObject("LevelBootstrap");

        LevelBootstrap boot = go.GetComponent<LevelBootstrap>();
        if (boot == null)
            boot = go.AddComponent<LevelBootstrap>();

        LevelObjectiveHud hud = go.GetComponent<LevelObjectiveHud>();
        if (hud == null)
            hud = go.AddComponent<LevelObjectiveHud>();

        SerializedObject so = new SerializedObject(boot);
        so.FindProperty("levelId").stringValue = levelId;
        so.FindProperty("startDifficulty").enumValueIndex = (int)diff;
        so.FindProperty("disableDynamicEscalation").boolValue = true;
        so.FindProperty("objectiveHud").objectReferenceValue = hud;
        so.FindProperty("hideGlobalObjectiveTracker").boolValue = hideTracker;
        so.FindProperty("keepGlobalObjectiveTracker").boolValue = keepTracker;
        so.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject soHud = new SerializedObject(hud);
        soHud.FindProperty("levelTitle").stringValue = title;
        SerializedProperty arr = soHud.FindProperty("lines");
        arr.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++)
            arr.GetArrayElementAtIndex(i).stringValue = lines[i];
        soHud.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsureCompleteTrigger(string name, string itemId, string blocked, string title, string hint)
    {
        DestroyByName(name);
        GameObject go = new GameObject(name);
        go.transform.position = new Vector3(0f, 1.2f, 12.2f);
        BoxCollider box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(2.8f, 2.4f, 1.2f);

        LevelCompleteTrigger trig = go.AddComponent<LevelCompleteTrigger>();
        SerializedObject so = new SerializedObject(trig);
        so.FindProperty("requiredItemId").stringValue = itemId;
        so.FindProperty("blockedMessage").stringValue = blocked;
        so.FindProperty("completeTitle").stringValue = title;
        so.FindProperty("completeHint").stringValue = hint;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsurePickup(string name, string itemPath, Vector3 pos, string prompt)
    {
        ItemDefinition item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(itemPath);
        if (item == null)
        {
            Debug.LogWarning("Falta item " + itemPath);
            return;
        }

        GameObject go = GameObject.Find(name);
        if (go == null)
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            SphereCollider sc = go.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 0.65f;
        }

        go.transform.position = pos;
        go.transform.localScale = new Vector3(0.35f, 0.2f, 0.35f);

        ItemPickup pickup = go.GetComponent<ItemPickup>();
        if (pickup == null)
            pickup = go.AddComponent<ItemPickup>();

        SerializedObject so = new SerializedObject(pickup);
        so.FindProperty("item").objectReferenceValue = item;
        so.FindProperty("amount").intValue = 1;
        so.FindProperty("promptOverride").stringValue = prompt;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void DisableTracker(bool disable)
    {
        ObjectiveTracker ot = Object.FindAnyObjectByType<ObjectiveTracker>();
        if (ot != null)
            ot.enabled = !disable;
    }

    static void SetActive(string name, bool active)
    {
        GameObject go = GameObject.Find(name);
        if (go == null)
        {
            Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].hideFlags != HideFlags.None)
                    continue;
                if (all[i].name == name && all[i].gameObject.scene.IsValid())
                {
                    go = all[i].gameObject;
                    break;
                }
            }
        }

        if (go != null)
            go.SetActive(active);
    }

    static Door FindDoor(string name)
    {
        GameObject go = GameObject.Find(name);
        return go != null ? go.GetComponent<Door>() : null;
    }

    static void DestroyByName(string name)
    {
        GameObject go = GameObject.Find(name);
        if (go != null)
            Object.DestroyImmediate(go);
    }
}
#endif
