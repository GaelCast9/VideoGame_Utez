#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.AI.Navigation;

/// <summary>
/// Menú: Tools/TurnoNocturno/Apply Locker Slits And Exit Pad
/// </summary>
public static class Dev_ApplyLockerAndExitFixes
{
    [MenuItem("Tools/TurnoNocturno/Apply Locker Slits And Exit Pad")]
    public static void Apply()
    {
        Material matLocker = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_Locker.mat");
        Material matGround = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_Ground.mat");
        Material matBlockFloor = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_BlockFloor.mat");
        Material matWall = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_BlockWall.mat");

        HideSpot[] hides = Object.FindObjectsByType<HideSpot>(FindObjectsInactive.Exclude);
        for (int i = 0; i < hides.Length; i++)
            RebuildLocker(hides[i], matLocker);

        GameObject lab = GameObject.Find("Locker_Lab_01");
        if (lab != null)
            PrefabUtility.SaveAsPrefabAsset(lab, "Assets/_Project/Prefabs/Interactables/Locker_HideSpot.prefab");

        EnsureDoorObstacles();
        DisableDoorOffMeshLinks();
        ApplySlowerEnemyDefaults();

        GameObject hall = GameObject.Find("Hallway");
        Transform wallFar = hall != null ? hall.transform.Find("Wall_End_Far") : null;
        if (wallFar != null)
            wallFar.gameObject.SetActive(false);

        GameObject exterior = GameObject.Find("Exit_Exterior");
        if (exterior == null)
            exterior = new GameObject("Exit_Exterior");
        if (hall != null)
            exterior.transform.SetParent(hall.transform, true);

        if (exterior.transform.Find("Floor_ExitPad") == null)
        {
            Material floorMat = matBlockFloor != null ? matBlockFloor : matGround;
            GameObject pad = MakeBox("Floor_ExitPad", exterior.transform, Vector3.zero, Vector3.one, floorMat, true);
            pad.transform.position = new Vector3(0f, -0.05f, 17.5f);
            pad.transform.localScale = new Vector3(4.5f, 0.1f, 8f);

            GameObject wl = MakeBox("Wall_Exit_L", exterior.transform, Vector3.zero, Vector3.one, matWall, true);
            wl.transform.position = new Vector3(-2.2f, 1.5f, 17.5f);
            wl.transform.localScale = new Vector3(0.2f, 3f, 8f);

            GameObject wr = MakeBox("Wall_Exit_R", exterior.transform, Vector3.zero, Vector3.one, matWall, true);
            wr.transform.position = new Vector3(2.2f, 1.5f, 17.5f);
            wr.transform.localScale = new Vector3(0.2f, 3f, 8f);
        }

        Transform hallFloor = hall != null ? hall.transform.Find("Floor") : null;
        if (hallFloor != null)
        {
            hallFloor.position = new Vector3(0f, -0.05f, 7.0f);
            hallFloor.localScale = new Vector3(3.0f, 0.1f, 20.0f);
        }

        GameObject winGo = GameObject.Find("Exit_WinTrigger");
        if (winGo == null)
            winGo = new GameObject("Exit_WinTrigger");
        winGo.transform.position = new Vector3(0f, 1.2f, 15.2f);
        BoxCollider winCol = winGo.GetComponent<BoxCollider>();
        if (winCol == null)
            winCol = winGo.AddComponent<BoxCollider>();
        winCol.isTrigger = true;
        winCol.size = new Vector3(3.0f, 2.5f, 1.2f);

        ExitWinTrigger winTrig = winGo.GetComponent<ExitWinTrigger>();
        if (winTrig == null)
            winTrig = winGo.AddComponent<ExitWinTrigger>();

        ExitGate gate = Object.FindAnyObjectByType<ExitGate>();
        if (gate != null)
        {
            SerializedObject soGate = new SerializedObject(gate);
            soGate.FindProperty("winTrigger").objectReferenceValue = winCol;
            soGate.FindProperty("openOffset").vector3Value = new Vector3(3.5f, 0f, 0f);
            soGate.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject soWin = new SerializedObject(winTrig);
            soWin.FindProperty("gate").objectReferenceValue = gate;
            soWin.ApplyModifiedPropertiesWithoutUndo();
        }

        NavMeshSurface[] surfaces = Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Exclude);
        for (int i = 0; i < surfaces.Length; i++)
            surfaces[i].BuildNavMesh();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[Dev_ApplyLockerAndExitFixes] Listo: 1 rejilla, puertas con obstacle, IA más lenta.");
    }

    static void ApplySlowerEnemyDefaults()
    {
        EnemyBrain[] brains = Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Exclude);
        for (int i = 0; i < brains.Length; i++)
        {
            SerializedObject so = new SerializedObject(brains[i]);
            so.FindProperty("wanderSpeed").floatValue = 1.55f;
            so.FindProperty("investigateSpeed").floatValue = 2.15f;
            so.FindProperty("chaseSpeed").floatValue = 2.85f;
            so.FindProperty("searchSpeed").floatValue = 2.0f;
            so.FindProperty("catchDistance").floatValue = 1.15f;
            so.FindProperty("investigateWait").floatValue = 2.6f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(brains[i]);
        }
    }

    static void EnsureDoorObstacles()
    {
        Door[] doors = Object.FindObjectsByType<Door>(FindObjectsInactive.Exclude);
        for (int i = 0; i < doors.Length; i++)
        {
            Door door = doors[i];
            UnityEngine.AI.NavMeshObstacle obs = door.GetComponent<UnityEngine.AI.NavMeshObstacle>();
            if (obs == null)
                obs = door.gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obs.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            obs.center = new Vector3(0f, 1.1f, 0f);
            obs.size = new Vector3(1.2f, 2.3f, 0.4f);
            obs.carving = true;
            obs.carveOnlyStationary = false;

            SerializedObject so = new SerializedObject(door);
            so.FindProperty("obstacle").objectReferenceValue = obs;
            so.FindProperty("openSpeed").floatValue = 120f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(door);
        }
    }

    static void DisableDoorOffMeshLinks()
    {
        // OffMeshLink está obsoleto en Unity 6; NavMeshObstacle en Door ya bloquea el paso.
        Debug.Log("[Dev_ApplyLockerAndExitFixes] Skip OffMeshLink (API obsoleta). Usar Door NavMeshObstacle.");
    }

    static void RebuildLocker(HideSpot spot, Material matLocker)
    {
        Transform root = spot.transform;
        string[] kill = { "Body", "DoorVisual", "Shell", "DoorSlats", "InteractTrigger" };
        for (int k = 0; k < kill.Length; k++)
        {
            Transform old = root.Find(kill[k]);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
        }

        GameObject shell = new GameObject("Shell");
        shell.transform.SetParent(root, false);
        MakeBox("Back", shell.transform, new Vector3(0f, 1.1f, -0.28f), new Vector3(0.72f, 2.2f, 0.06f), matLocker, true);
        MakeBox("Left", shell.transform, new Vector3(-0.33f, 1.1f, 0f), new Vector3(0.06f, 2.2f, 0.56f), matLocker, true);
        MakeBox("Right", shell.transform, new Vector3(0.33f, 1.1f, 0f), new Vector3(0.06f, 2.2f, 0.56f), matLocker, true);
        MakeBox("Top", shell.transform, new Vector3(0f, 2.18f, 0f), new Vector3(0.72f, 0.06f, 0.56f), matLocker, true);
        MakeBox("Bottom", shell.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.72f, 0.06f, 0.56f), matLocker, true);

        // Una sola rejilla a altura de ojos (~1.25–1.45).
        GameObject slats = new GameObject("DoorSlats");
        slats.transform.SetParent(root, false);
        const float zDoor = 0.30f;
        MakeBox("Door_Lower", slats.transform, new Vector3(0f, 0.62f, zDoor), new Vector3(0.66f, 1.24f, 0.05f), matLocker, true);
        MakeBox("Door_Upper", slats.transform, new Vector3(0f, 1.82f, zDoor), new Vector3(0.66f, 0.76f, 0.05f), matLocker, true);
        // Hueco intencional entre y≈1.24 y y≈1.44 (sin mesh).

        GameObject trigGo = new GameObject("InteractTrigger");
        trigGo.transform.SetParent(root, false);
        BoxCollider box = trigGo.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(0.85f, 2.2f, 0.9f);
        box.center = new Vector3(0f, 1.1f, 0.1f);

        Transform hp = root.Find("HidePoint");
        if (hp == null)
        {
            GameObject hpGo = new GameObject("HidePoint");
            hpGo.transform.SetParent(root, false);
            hp = hpGo.transform;
        }
        hp.localPosition = new Vector3(0f, 1.34f, 0.05f);
        hp.localRotation = Quaternion.identity;

        Transform ep = root.Find("ExitPoint");
        if (ep == null)
        {
            GameObject epGo = new GameObject("ExitPoint");
            epGo.transform.SetParent(root, false);
            ep = epGo.transform;
        }
        ep.localPosition = new Vector3(0f, 0f, 1.15f);

        SerializedObject so = new SerializedObject(spot);
        so.FindProperty("hidePoint").objectReferenceValue = hp;
        so.FindProperty("exitPoint").objectReferenceValue = ep;
        so.FindProperty("interactCollider").objectReferenceValue = box;
        SerializedProperty sealedProp = so.FindProperty("sealedFromEnemy");
        if (sealedProp != null)
            sealedProp.boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(spot);
    }

    static GameObject MakeBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool withCollider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = localScale;
        Renderer r = go.GetComponent<Renderer>();
        if (r != null && mat != null)
            r.sharedMaterial = mat;
        if (!withCollider)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null)
                Object.DestroyImmediate(col);
        }
        return go;
    }
}
#endif
