#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools/TurnoNocturno/Setup Phase 5 Full (1–5)
/// Encadena L01→L02→L03 + victoria.
/// </summary>
public static class Dev_SetupPhase5Full
{
    const string ScenesFolder = "Assets/_Project/Scenes";
    const string Source = "Assets/Scenes/SampleScene.unity";
    const string L01 = ScenesFolder + "/Level_01.unity";
    const string L02 = ScenesFolder + "/Level_02.unity";
    const string L03 = ScenesFolder + "/Level_03.unity";

    [MenuItem("Tools/TurnoNocturno/Setup Phase 5 Full (chain levels)")]
    public static void Setup()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("Sal de Play Mode primero.");
            return;
        }

        if (!AssetDatabase.IsValidFolder(ScenesFolder))
            AssetDatabase.CreateFolder("Assets/_Project", "Scenes");

        EnsureCopy(Source, L01);
        EnsureCopy(Source, L02);
        EnsureCopy(Source, L03);

        ConfigL01();
        ConfigL02();
        ConfigL03();
        RestoreSample();

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(L01, true),
            new EditorBuildSettingsScene(L02, true),
            new EditorBuildSettingsScene(L03, true),
            new EditorBuildSettingsScene(Source, true)
        };

        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(L01, OpenSceneMode.Single);
        Debug.Log("[Phase5Full] Listo. Abre Level_01 → Play → toda la run.");
    }

    static void EnsureCopy(string src, string dst)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(dst) == null)
            AssetDatabase.CopyAsset(src, dst);
    }

    static ItemDefinition Key() =>
        AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Project/ScriptableObjects/Items/Item_Key_Aula.asset");
    static ItemDefinition Fuse() =>
        AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Project/ScriptableObjects/Items/Item_Fuse_Industrial.asset");

    static void ConfigL01()
    {
        Scene s = EditorSceneManager.OpenScene(L01, OpenSceneMode.Single);
        SetActive("Room_B_Classroom", false);
        SetActive("Door_Hall_to_RoomB_Locked", false);
        SetActive("ElectricalPanel_Substation", false);
        SetActive("ExitGate_Porton", false);
        SetActive("Exit_WinTrigger", false);
        SetActive("Exit_Exterior", false);

        EnsurePickup("Pickup_Key_Aula", Key(), new Vector3(-5.5f, 0.35f, 4.5f), "E — Recoger llave de aula");
        EnsureComplete("LevelComplete_L01", "key_aula",
            "Consigue la llave del laboratorio primero.",
            "NIVEL 1 COMPLETO",
            "Pulsa E o ESPACIO → Level_02",
            "Level_02");

        EnsureBoot("Level_01", LevelBootstrap.StartDifficulty.Easy, true, false, true, false,
            "Nivel 1 — Laboratorio",
            new[] { "1. Explora el laboratorio", "2. Consigue la llave", "3. Llega al final del pasillo → Level_02" });

        SetTracker(false);
        EditorSceneManager.SaveScene(s);
    }

    static void ConfigL02()
    {
        Scene s = EditorSceneManager.OpenScene(L02, OpenSceneMode.Single);
        SetActive("Room_B_Classroom", true);
        SetActive("Door_Hall_to_RoomB_Locked", true);
        SetActive("ElectricalPanel_Substation", false);
        SetActive("ExitGate_Porton", false);
        SetActive("Exit_WinTrigger", false);
        SetActive("Exit_Exterior", false);

        Door door = FindDoor("Door_Hall_to_RoomB_Locked");
        if (door != null) door.SetOpen(true);

        EnsurePickup("Pickup_Fuse", Fuse(), new Vector3(5.5f, 0.4f, 4.5f), "E — Recoger fusible industrial");
        EnsureComplete("LevelComplete_L02", "fuse_industrial",
            "Consigue el fusible en el aula primero.",
            "NIVEL 2 COMPLETO",
            "Pulsa E o ESPACIO → Level_03",
            "Level_03");

        EnsureBoot("Level_02", LevelBootstrap.StartDifficulty.Medium, true, false, false, true,
            "Nivel 2 — Ala de aulas",
            new[] { "1. Entra al aula", "2. Consigue el fusible", "3. Final del pasillo → Level_03" });

        SetTracker(false);
        EditorSceneManager.SaveScene(s);
    }

    static void ConfigL03()
    {
        Scene s = EditorSceneManager.OpenScene(L03, OpenSceneMode.Single);
        SetActive("Room_B_Classroom", true);
        SetActive("Door_Hall_to_RoomB_Locked", true);
        SetActive("ElectricalPanel_Substation", true);
        SetActive("ExitGate_Porton", true);
        SetActive("Exit_WinTrigger", true);
        SetActive("Exit_Exterior", true);

        Door door = FindDoor("Door_Hall_to_RoomB_Locked");
        if (door != null) door.SetOpen(true);

        EnsurePickup("Pickup_Fuse", Fuse(), new Vector3(5.5f, 0.4f, 4.5f), "E — Recoger fusible industrial");

        DestroyName("LevelComplete_L01");
        DestroyName("LevelComplete_L02");

        EnsureBoot("Level_03", LevelBootstrap.StartDifficulty.Hard, false, true, false, true,
            "Nivel 3 — Escape",
            new[] { "1. Fusible (aula o inventario)", "2. Panel de energía", "3. Cruza el portón — ¡Victoria!" });

        // Victoria director
        GameObject vd = GameObject.Find("VictoryDirector");
        if (vd == null) vd = new GameObject("VictoryDirector");
        if (vd.GetComponent<VictoryDirector>() == null)
            vd.AddComponent<VictoryDirector>();

        SetTracker(true);
        EditorSceneManager.SaveScene(s);
    }

    static void RestoreSample()
    {
        Scene s = EditorSceneManager.OpenScene(Source, OpenSceneMode.Single);
        string[] on = { "Room_A_Lab", "Room_B_Classroom", "Door_Hall_to_RoomB_Locked",
            "ElectricalPanel_Substation", "ExitGate_Porton", "Exit_WinTrigger", "Exit_Exterior" };
        for (int i = 0; i < on.Length; i++) SetActive(on[i], true);
        DestroyName("LevelBootstrap");
        DestroyName("LevelComplete_L01");
        DestroyName("LevelComplete_L02");
        DestroyName("VictoryDirector");
        SetTracker(true);
        EditorSceneManager.SaveScene(s);
    }

    static void EnsureBoot(string id, LevelBootstrap.StartDifficulty diff, bool hideTracker, bool keepTracker,
        bool clearRun, bool restore, string title, string[] lines)
    {
        GameObject go = GameObject.Find("LevelBootstrap");
        if (go == null) go = new GameObject("LevelBootstrap");
        LevelBootstrap boot = go.GetComponent<LevelBootstrap>() ?? go.AddComponent<LevelBootstrap>();
        LevelObjectiveHud hud = go.GetComponent<LevelObjectiveHud>() ?? go.AddComponent<LevelObjectiveHud>();

        SerializedObject so = new SerializedObject(boot);
        so.FindProperty("levelId").stringValue = id;
        so.FindProperty("startDifficulty").enumValueIndex = (int)diff;
        so.FindProperty("disableDynamicEscalation").boolValue = true;
        so.FindProperty("objectiveHud").objectReferenceValue = hud;
        so.FindProperty("hideGlobalObjectiveTracker").boolValue = hideTracker;
        so.FindProperty("keepGlobalObjectiveTracker").boolValue = keepTracker;
        so.FindProperty("clearRunProgressOnThisLevel").boolValue = clearRun;
        so.FindProperty("restoreRunItems").boolValue = restore;
        SerializedProperty cat = so.FindProperty("itemCatalog");
        cat.arraySize = 2;
        cat.GetArrayElementAtIndex(0).objectReferenceValue = Key();
        cat.GetArrayElementAtIndex(1).objectReferenceValue = Fuse();
        so.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject sh = new SerializedObject(hud);
        sh.FindProperty("levelTitle").stringValue = title;
        SerializedProperty arr = sh.FindProperty("lines");
        arr.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++)
            arr.GetArrayElementAtIndex(i).stringValue = lines[i];
        sh.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsureComplete(string name, string itemId, string blocked, string title, string hint, string next)
    {
        DestroyName(name);
        GameObject go = new GameObject(name);
        go.transform.position = new Vector3(0f, 1.2f, 12.2f);
        BoxCollider box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(2.8f, 2.4f, 1.2f);
        LevelCompleteTrigger t = go.AddComponent<LevelCompleteTrigger>();
        SerializedObject so = new SerializedObject(t);
        so.FindProperty("requiredItemId").stringValue = itemId;
        so.FindProperty("blockedMessage").stringValue = blocked;
        so.FindProperty("completeTitle").stringValue = title;
        so.FindProperty("completeHint").stringValue = hint;
        so.FindProperty("nextSceneName").stringValue = next;
        so.FindProperty("autoContinueSeconds").floatValue = 2.5f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsurePickup(string name, ItemDefinition item, Vector3 pos, string prompt)
    {
        if (item == null) return;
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
        ItemPickup p = go.GetComponent<ItemPickup>() ?? go.AddComponent<ItemPickup>();
        SerializedObject so = new SerializedObject(p);
        so.FindProperty("item").objectReferenceValue = item;
        so.FindProperty("amount").intValue = 1;
        so.FindProperty("promptOverride").stringValue = prompt;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetTracker(bool enabled)
    {
        ObjectiveTracker ot = Object.FindAnyObjectByType<ObjectiveTracker>();
        if (ot != null) ot.enabled = enabled;
    }

    static void SetActive(string name, bool active)
    {
        GameObject go = GameObject.Find(name);
        if (go == null)
        {
            Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].hideFlags != HideFlags.None) continue;
                if (all[i].name == name && all[i].gameObject.scene.IsValid())
                { go = all[i].gameObject; break; }
            }
        }
        if (go != null) go.SetActive(active);
    }

    static Door FindDoor(string name)
    {
        GameObject go = GameObject.Find(name);
        return go != null ? go.GetComponent<Door>() : null;
    }

    static void DestroyName(string name)
    {
        GameObject go = GameObject.Find(name);
        if (go != null) Object.DestroyImmediate(go);
    }
}
#endif
