#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools/TurnoNocturno/Setup Difficulty 4.7
/// </summary>
public static class Dev_SetupDifficulty47
{
    const string Folder = "Assets/_Project/ScriptableObjects/Enemy";

    [MenuItem("Tools/TurnoNocturno/Setup Difficulty 4.7")]
    public static void Setup()
    {
        EnsureFolder();

        EnemyDifficultyProfile easy = CreateOrLoad(
            Folder + "/EnemyDifficulty_Easy.asset",
            EnemyDifficultyProfile.Tier.Easy,
            "Fácil",
            "La entidad patrulla lento. Aún tienes margen.",
            viewDistance: 10f, viewAngle: 60f, hear: 0.8f,
            wander: 1.35f, investigate: 1.85f, chase: 2.35f, search: 1.7f,
            investigateWait: 2.9f, catchDist: 1.15f,
            searchRadius: 11f, maxSpots: 2, dwell: 1.5f, activation: 12f);

        EnemyDifficultyProfile medium = CreateOrLoad(
            Folder + "/EnemyDifficulty_Medium.asset",
            EnemyDifficultyProfile.Tier.Medium,
            "Media",
            "Escuchó tu progreso. Patrulla más rápido e investiga mejor.",
            viewDistance: 12.5f, viewAngle: 70f, hear: 1.0f,
            wander: 1.7f, investigate: 2.25f, chase: 2.9f, search: 2.05f,
            investigateWait: 2.4f, catchDist: 1.15f,
            searchRadius: 14f, maxSpots: 3, dwell: 1.7f, activation: 8f);

        EnemyDifficultyProfile hard = CreateOrLoad(
            Folder + "/EnemyDifficulty_Hard.asset",
            EnemyDifficultyProfile.Tier.Hard,
            "Alta",
            "La energía despertó su furia. Corre. Escóndete. Escapa.",
            viewDistance: 15f, viewAngle: 80f, hear: 1.25f,
            wander: 2.1f, investigate: 2.7f, chase: 3.5f, search: 2.5f,
            investigateWait: 2.0f, catchDist: 1.2f,
            searchRadius: 16f, maxSpots: 4, dwell: 1.4f, activation: 4f);

        GameObject dirGo = GameObject.Find("DifficultyDirector");
        if (dirGo == null)
            dirGo = new GameObject("DifficultyDirector");

        DifficultyDirector director = dirGo.GetComponent<DifficultyDirector>();
        if (director == null)
            director = dirGo.AddComponent<DifficultyDirector>();

        SerializedObject so = new SerializedObject(director);
        so.FindProperty("easyProfile").objectReferenceValue = easy;
        so.FindProperty("mediumProfile").objectReferenceValue = medium;
        so.FindProperty("hardProfile").objectReferenceValue = hard;
        so.FindProperty("keyItemId").stringValue = "key_aula";
        so.FindProperty("escalateOnKey").boolValue = true;
        so.FindProperty("escalateOnPower").boolValue = true;
        so.FindProperty("showAlert").boolValue = true;
        so.FindProperty("alertDuration").floatValue = 4.5f;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(director);

        if (!Application.isPlaying)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }
        AssetDatabase.SaveAssets();

        Debug.Log("[Dev_SetupDifficulty47] Perfiles Easy/Medium/Hard + DifficultyDirector listos.");
    }

    static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Project/ScriptableObjects"))
            AssetDatabase.CreateFolder("Assets/_Project", "ScriptableObjects");
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/_Project/ScriptableObjects", "Enemy");
    }

    static EnemyDifficultyProfile CreateOrLoad(
        string path,
        EnemyDifficultyProfile.Tier tier,
        string displayName,
        string alert,
        float viewDistance, float viewAngle, float hear,
        float wander, float investigate, float chase, float search,
        float investigateWait, float catchDist,
        float searchRadius, int maxSpots, float dwell, float activation)
    {
        EnemyDifficultyProfile asset = AssetDatabase.LoadAssetAtPath<EnemyDifficultyProfile>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<EnemyDifficultyProfile>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.tier = tier;
        asset.displayName = displayName;
        asset.alertMessage = alert;
        asset.viewDistance = viewDistance;
        asset.viewAngle = viewAngle;
        asset.hearMultiplier = hear;
        asset.wanderSpeed = wander;
        asset.investigateSpeed = investigate;
        asset.chaseSpeed = chase;
        asset.searchSpeed = search;
        asset.investigateWait = investigateWait;
        asset.catchDistance = catchDist;
        asset.searchRadius = searchRadius;
        asset.maxSearchSpots = maxSpots;
        asset.searchDwellTime = dwell;
        asset.activationDelay = activation;
        EditorUtility.SetDirty(asset);
        return asset;
    }
}
#endif
