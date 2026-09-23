#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools/TurnoNocturno/Setup Building Lockers (5 per zone)
/// </summary>
public static class Dev_SetupBuildingLockers
{
    [MenuItem("Tools/TurnoNocturno/Setup Building Lockers (5 per zone)")]
    public static void Setup()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_Project/Prefabs/Interactables/Locker_HideSpot.prefab");
        if (prefab == null)
        {
            Debug.LogError("[Dev_SetupBuildingLockers] Falta Locker_HideSpot.prefab");
            return;
        }

        DestroyByName("Locker_Lab_01");
        DestroyByName("Locker_Aula_01");
        DestroyByName("Locker_Jammed_Runtime");

        GameObject oldSpawner = GameObject.Find("JammedLocker_Spawner");
        if (oldSpawner != null)
        {
            oldSpawner.SetActive(false);
            oldSpawner.name = "JammedLocker_Spawner_OBSOLETE";
        }

        GameObject labRoom = GameObject.Find("Room_A_Lab");
        GameObject aulaRoom = GameObject.Find("Room_B_Classroom");
        if (labRoom == null || aulaRoom == null)
        {
            Debug.LogError("[Dev_SetupBuildingLockers] Faltan salas Lab/Aula");
            return;
        }

        BuildingHideZone labZone = EnsureZone(labRoom.transform, "Building_Lab", "Lab");
        BuildingHideZone aulaZone = EnsureZone(aulaRoom.transform, "Building_Aula", "Aula");

        ClearChildLockers(labZone.transform);
        ClearChildLockers(aulaZone.transform);

        float[] zs = { 2.6f, 3.8f, 5.0f, 6.0f, 6.9f };
        HideSpot[] labSpots = new HideSpot[5];
        HideSpot[] aulaSpots = new HideSpot[5];

        for (int i = 0; i < 5; i++)
        {
            GameObject labL = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            labL.name = "Locker_Lab_" + (i + 1).ToString("00");
            labL.transform.SetParent(labZone.transform, true);
            labL.transform.position = new Vector3(-6.8f, 0f, zs[i]);
            labL.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            labSpots[i] = labL.GetComponent<HideSpot>();

            GameObject aulaL = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            aulaL.name = "Locker_Aula_" + (i + 1).ToString("00");
            aulaL.transform.SetParent(aulaZone.transform, true);
            aulaL.transform.position = new Vector3(6.8f, 0f, zs[i]);
            aulaL.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            aulaSpots[i] = aulaL.GetComponent<HideSpot>();
        }

        AssignLockers(labZone, labSpots);
        AssignLockers(aulaZone, aulaSpots);

        GameObject dirGo = GameObject.Find("SealedLockerDirector");
        if (dirGo == null)
            dirGo = new GameObject("SealedLockerDirector");
        SealedLockerDirector director = dirGo.GetComponent<SealedLockerDirector>();
        if (director == null)
            director = dirGo.AddComponent<SealedLockerDirector>();

        SerializedObject soDir = new SerializedObject(director);
        soDir.FindProperty("lockersPerSealed").intValue = 5;
        soDir.FindProperty("chanceWhenBelowQuota").boolValue = true;
        soDir.FindProperty("addMarker").boolValue = true;
        soDir.FindProperty("showOnScreenHint").boolValue = true;
        soDir.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[Dev_SetupBuildingLockers] Lab=5, Aula=5, regla 1/5 por edificio.");
    }

    static void DestroyByName(string name)
    {
        GameObject go = GameObject.Find(name);
        if (go != null)
            Object.DestroyImmediate(go);
    }

    static BuildingHideZone EnsureZone(Transform room, string childName, string buildingId)
    {
        Transform t = room.Find(childName);
        GameObject zoneGo = t != null ? t.gameObject : new GameObject(childName);
        if (t == null)
            zoneGo.transform.SetParent(room, false);

        BuildingHideZone zone = zoneGo.GetComponent<BuildingHideZone>();
        if (zone == null)
            zone = zoneGo.AddComponent<BuildingHideZone>();

        SerializedObject so = new SerializedObject(zone);
        so.FindProperty("buildingId").stringValue = buildingId;
        so.ApplyModifiedPropertiesWithoutUndo();
        return zone;
    }

    static void ClearChildLockers(Transform zone)
    {
        for (int i = zone.childCount - 1; i >= 0; i--)
        {
            Transform ch = zone.GetChild(i);
            if (ch.GetComponent<HideSpot>() != null || ch.name.StartsWith("Locker_"))
                Object.DestroyImmediate(ch.gameObject);
        }
    }

    static void AssignLockers(BuildingHideZone zone, HideSpot[] spots)
    {
        SerializedObject so = new SerializedObject(zone);
        SerializedProperty arr = so.FindProperty("lockers");
        arr.arraySize = spots.Length;
        for (int i = 0; i < spots.Length; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = spots[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(zone);
    }
}
#endif
