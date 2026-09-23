#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools/TurnoNocturno/Setup Phase 5.1 (Level_01 only)
/// Copia SampleScene → Level_01. No modifica el contenido de SampleScene.
/// </summary>
public static class Dev_SetupPhase51
{
    const string ScenesFolder = "Assets/_Project/Scenes";
    const string SourceScene = "Assets/Scenes/SampleScene.unity";
    const string Level01 = ScenesFolder + "/Level_01.unity";

    [MenuItem("Tools/TurnoNocturno/Setup Phase 5.1 (Level_01 only)")]
    public static void Setup()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[Dev_SetupPhase51] Sal de Play Mode primero.");
            return;
        }

        if (!AssetDatabase.IsValidFolder("Assets/_Project"))
            AssetDatabase.CreateFolder("Assets", "_Project");
        if (!AssetDatabase.IsValidFolder(ScenesFolder))
            AssetDatabase.CreateFolder("Assets/_Project", "Scenes");

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Level01) != null)
            AssetDatabase.DeleteAsset(Level01);

        if (!AssetDatabase.CopyAsset(SourceScene, Level01))
        {
            Debug.LogError("[Dev_SetupPhase51] No se pudo copiar SampleScene → Level_01");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(Level01, OpenSceneMode.Single);

        // Solo Lab + pasillo en ESTA escena (SampleScene intacta en disco)
        SetActiveByName("Room_B_Classroom", false);
        SetActiveByName("Door_Hall_to_RoomB_Locked", false);
        SetActiveByName("ElectricalPanel_Substation", false);
        SetActiveByName("ExitGate_Porton", false);
        SetActiveByName("Exit_WinTrigger", false);
        SetActiveByName("Exit_Exterior", false);

        EnsureKeyPickup();
        EnsureCompleteTrigger();
        EnsureBootstrap();

        ObjectiveTracker tracker = Object.FindAnyObjectByType<ObjectiveTracker>();
        if (tracker != null)
            tracker.enabled = false;

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(Level01, true),
            new EditorBuildSettingsScene(SourceScene, true)
        };

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("[Dev_SetupPhase51] Level_01 listo. SampleScene no se modificó.");
    }

    static void EnsureKeyPickup()
    {
        ItemDefinition key = AssetDatabase.LoadAssetAtPath<ItemDefinition>(
            "Assets/_Project/ScriptableObjects/Items/Item_Key_Aula.asset");
        if (key == null)
        {
            Debug.LogError("[Dev_SetupPhase51] Falta Item_Key_Aula.asset");
            return;
        }

        GameObject go = GameObject.Find("Pickup_Key_Aula");
        if (go == null)
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Pickup_Key_Aula";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            SphereCollider sc = go.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 0.65f;
        }

        go.transform.position = new Vector3(-5.5f, 0.35f, 4.5f);
        go.transform.localScale = new Vector3(0.35f, 0.2f, 0.35f);

        ItemPickup pickup = go.GetComponent<ItemPickup>();
        if (pickup == null)
            pickup = go.AddComponent<ItemPickup>();

        SerializedObject so = new SerializedObject(pickup);
        so.FindProperty("item").objectReferenceValue = key;
        so.FindProperty("amount").intValue = 1;
        so.FindProperty("promptOverride").stringValue = "E — Recoger llave de aula";
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsureCompleteTrigger()
    {
        GameObject existing = GameObject.Find("LevelComplete_L01");
        if (existing != null)
            Object.DestroyImmediate(existing);

        GameObject go = new GameObject("LevelComplete_L01");
        go.transform.position = new Vector3(0f, 1.2f, 12.2f);
        BoxCollider box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(2.8f, 2.4f, 1.2f);

        LevelCompleteTrigger trig = go.AddComponent<LevelCompleteTrigger>();
        SerializedObject so = new SerializedObject(trig);
        so.FindProperty("requiredItemId").stringValue = "key_aula";
        so.FindProperty("blockedMessage").stringValue = "Consigue la llave del laboratorio primero.";
        so.FindProperty("completeTitle").stringValue = "NIVEL 1 COMPLETO";
        so.FindProperty("completeHint").stringValue = "Fase 5.1 OK — pulsa R para reiniciar este nivel";
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsureBootstrap()
    {
        GameObject go = GameObject.Find("LevelBootstrap");
        if (go == null)
            go = new GameObject("LevelBootstrap");

        if (go.GetComponent<LevelBootstrap>() == null)
            go.AddComponent<LevelBootstrap>();
        if (go.GetComponent<LevelObjectiveHud>() == null)
            go.AddComponent<LevelObjectiveHud>();
    }

    static void SetActiveByName(string name, bool active)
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
}
#endif
